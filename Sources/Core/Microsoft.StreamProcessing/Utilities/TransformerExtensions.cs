// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Microsoft.StreamProcessing
{
    internal static class Extensions
    {
        public static string CleanUpIdentifierName(this string s)
        {
            Contract.Requires(s != null);

            return s.Replace('`', '_').Replace('.', '_').Replace('<', '_').Replace('>', '_').Replace(',', '_').Replace(' ', '_').Replace('`', '_').Replace('[', '_').Replace(']', '_').Replace('=', '_').Replace('+', '_');
        }

        public static string AddNumberOfNecessaryGenericArguments(this string s, params Type[] types)
        {
            Contract.Requires(types != null);
            var i = types.Count(t => t.IsAnonymousType());
            return i > 0
                ? s + "`" + i.ToString(CultureInfo.InvariantCulture)
                : s;
        }

        public static bool OptimizeString(this MyFieldInfo field) => Config.UseMultiString && field.Type == typeof(string);

        /// <summary>
        /// Returns true iff the equality and hashcode functions defined in
        /// <paramref name="payloadEqualityComparer"/> can be used in columnar codegen.
        /// </summary>
        /// <typeparam name="T">The type of the payload</typeparam>
        /// <param name="payloadEqualityComparer">The equality and hashcode functions
        /// represented as lambda expressions.</param>
        /// <returns>True iff both the equality and hashcode functions can be used in columnar
        /// codegen operators.</returns>
        public static bool CanUsePayloadEquality<T>(this IEqualityComparerExpression<T> payloadEqualityComparer)
        {
            var typeofT = typeof(T);

            // If T is a struct, then even if the user defined equality function calls a method on the struct,
            // it can still be used because the active events will have a field of type T.
            if (typeofT.GetTypeInfo().IsValueType) return true;

            // If T is a type for which the columnar representation is just a pseudo-field, e.g., string,
            // then the payload is not really represented as a set of its fields, but is an instance of T
            if (new ColumnarRepresentation(typeofT).noFields) return true;

            // If T is a reference type, then codegen is going to define a structurally-equivalent type T'
            // and the active events will have a field of type T'. So if the equality or hash functions ever
            // use a value of type T (other than to dereference it for a field/property) then it cannot be used.
            var equalsIsBad = ParameterInstanceFinder.FoundInstance(payloadEqualityComparer.GetEqualsExpr());
            var hashIsBad = ParameterInstanceFinder.FoundInstance(payloadEqualityComparer.GetGetHashCodeExpr());
            return !equalsIsBad && !hashIsBad;
        }

        /// <summary>
        /// Returns true iff <paramref name="input"/> may give rows converted from columnar batches, its payload comparer
        /// may compare references, and the payload's class has members that get columns. The conversion builds a new
        /// object for each payload that is not null, so such a comparer does not match a converted end edge to its start
        /// edge. A comparer may compare references when it is the default for a class in whose hierarchy no type
        /// overrides Equals(object), or when Trill did not build it to compare values and its expressions use the
        /// payload itself, not only its fields or properties: a comparer set with SetProperty().PayloadEqualityComparer,
        /// the type's own IEqualityComparerExpression, or the default that calls the type's own IEqualityComparer, may
        /// do so. (A struct is copied whole; a batch holds a class with no such members as the object itself.)
        /// </summary>
        public static bool LosesPayloadIdentity<TKey, TPayload>(this IStreamable<TKey, TPayload> input)
            => input.Properties.PayloadsBuiltFromColumns
            && MayCompareReferences(input.Properties.PayloadEqualityComparer)
            && !new ColumnarRepresentation(typeof(TPayload)).noFields;

        // Shared by LosesPayloadIdentity and the operators that refuse a payload comparer when the query is built.
        internal static bool MayCompareReferences<T>(IEqualityComparerExpression<T> comparer)
            => comparer is GenericEqualityComparerExpression<T>
                ? !OverridesObjectEquals(typeof(T))
                : !comparer.CanUsePayloadEquality() && !BuiltByTrillToCompareValues(comparer);

        // The comparer EqualityComparerExpression<T>.Default built (by members, through IEquatable<T>, for a tuple or an
        // anonymous type), which may use the payload itself to test for null, but compares values. Not the default when
        // it is the type itself, or calls the type's own IEqualityComparer<T>. Default keeps what it builds in the cache,
        // so a look in the cache tells, without building a default for a comparer the user gave.
        private static bool BuiltByTrillToCompareValues<T>(IEqualityComparerExpression<T> comparer)
            => EqualityComparerExpressionCache.TryGetCachedComparer(out IEqualityComparerExpression<T> built)
                && ReferenceEquals(comparer, built)
                && !(comparer is T)
                && !(comparer.GetType().IsGenericType && comparer.GetType().GetGenericTypeDefinition() == typeof(ComparerExpressionForIEqualityComparer<>));

        // Default equality calls the method in object.Equals(object)'s virtual slot; a method that hides it does not count,
        // and a generic Equals<T>(object) is another method.
        internal static bool OverridesObjectEquals(Type type)
        {
            for (var t = type; t.BaseType != null; t = t.BaseType)
            {
                var equals = t.GetMethod(nameof(object.Equals), 0, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, new[] { typeof(object) }, null);
                if (equals != null && equals.GetBaseDefinition().DeclaringType == typeof(object)) return true;
            }

            return false;
        }

        /// <summary>
        /// The exception for an input that <see cref="LosesPayloadIdentity"/>, when the output would depend on whether an
        /// end edge that matched no start edge ended a start edge with its start time and key.
        /// </summary>
        public static InvalidOperationException PayloadIdentityLost(string operatorName, Type payloadType)
            => new InvalidOperationException(
                $"{operatorName} cannot tell whether an end edge of payload type '{payloadType.FullName}' ended a start "
                + "edge with the same start time and key, and its output depends on it. The operator reads rows converted "
                + "from columnar batches, which build a new object for each payload that is not null and has fields. "
                + "The input's payload comparer may compare those objects by reference: either it is the default for a "
                + "type in whose hierarchy no type overrides Equals(object), or Trill did not build it to compare values "
                + "and its expressions use the payload itself, not only its fields or properties. A comparer set with "
                + "SetProperty().PayloadEqualityComparer, the type's own IEqualityComparerExpression<T>, or the type's "
                + "own IEqualityComparer<T> may do so. "
                + "If the end edge was given its start edge's object, it ended such a start edge; if it was not, it has "
                + "no start edge and the input is malformed. "
                + "For the default of a type with no comparer of its own, override Equals(object) and GetHashCode to compare "
                + "values, or implement IEquatable<T>. For any comparer, give the input one whose expressions read only the "
                + "payload's fields or properties, or run the query in row mode (Config.ForceRowBasedExecution).");

        public static bool IsFieldOrAutoProp(this MemberInfo member)
            => member is FieldInfo
            || (member is PropertyInfo p
                && p.GetMethod != null
                && p.GetMethod.IsDefined(typeof(CompilerGeneratedAttribute))
                && p.SetMethod != null
                && p.SetMethod.IsDefined(typeof(CompilerGeneratedAttribute)));

        /// <summary>
        /// Transforms a unary function f, with parameter e of type <typeparamref name="TPayload"/>, into
        /// a columnar representation where all occurrences of "e.f" have been replaced with "f_col[i]"
        /// "f_col" is a new new variable that the caller must define to point to the "col" array within
        /// the ColumnBatch&lt;T&gt; (where T is the type of the field "f") that represents the field f from
        /// the type <typeparamref name="TPayload"/>.
        /// The name "i" is used as the index variable for the column batch, so the caller must also have defined
        /// that variable.
        /// </summary>
        /// <typeparam name="TKey">
        /// The key type of the trill message whose payloads are used for arguments to <paramref name="f"/>
        /// </typeparam>
        /// <typeparam name="TPayload">
        /// The type of the parameter of <paramref name="f"/>
        /// </typeparam>
        /// <param name="f"></param>
        /// <returns>Null if the columnar transformation of f's body fails.</returns>
        public static LambdaExpression/*?*/ TransformUnaryFunction<TKey, TPayload>(LambdaExpression f)
            => TransformFunction<TKey, TPayload>(f, 0);

        /// <summary>
        /// Transforms an n-ary function f, with parameters e_i, into a columnar representation.
        /// One parameter, at position <paramref name="j"/>, is e_j and its type is <typeparamref name="TPayload"/>.
        /// In the resulting lambda, all occurrences of "e_j.f" have been replaced with "x_f_col[i]"
        /// "x_f_col" is a new (array) variable that the caller must define to point to the "col" array within
        /// the ColumnBatch&lt;T&gt; (where T is the type of the field "f") that represents the field f from
        /// the type <typeparamref name="TPayload"/>.
        /// The name "i" is used as the index variable for the column batch, so the caller must also have defined
        /// that variable.
        /// The resulting lambda has all of the same parameter as <paramref name="f"/> *except* for e_j.
        /// </summary>
        /// <typeparam name="TKey">
        /// The key type of the trill message whose payloads are used for arguments to <paramref name="f"/>
        /// </typeparam>
        /// <typeparam name="TPayload">
        /// The type of the parameter of <paramref name="f"/>
        /// </typeparam>
        /// <param name="f"></param>
        /// <param name="j">The index of the parameter e that is to be transformed.</param>
        /// <param name="batchVariableName">
        /// The name to use for "x" in the new variable name. The default is the empty string, in which case
        /// the name does *not* have a leading underscore, but is just "f_col".
        /// </param>
        /// <param name="indexVariableName">
        /// The name to use for the index variable used to access the array. The default is "i".
        /// </param>
        /// <returns>Null if the columnar transformation of f's body fails.</returns>
        public static LambdaExpression/*?*/ TransformFunction<TKey, TPayload>(LambdaExpression f, int j, string batchVariableName = "", string indexVariableName = "i")
        {
            Contract.Requires(j >= 0 && j < f.Parameters.Count);

            var l_prime = MakeOneParameterColumnar<TKey, TPayload>(f, j, indexVariableName, out _);
            var batchNameDictionary = new Dictionary<ParameterExpression, string>
            {
                { l_prime.Parameters[j], batchVariableName }
            };
            var newLambda = IntroduceArrayVariables.Transform(l_prime, batchNameDictionary);
            var n = f.Parameters.Count;
            var remainingParameters = new List<ParameterExpression>();
            for (int i = 0; i < n; i++)
            {
                if (i != j) remainingParameters.Add(f.Parameters[i]);
            }
            return Expression.Lambda(newLambda.Body, remainingParameters);
        }

        /// <summary>
        /// Transforms an n-ary function f, with parameters e_i, into a columnar representation.
        /// The first parameter, at position 0, is e_0 and its type is <typeparamref name="TPayload"/>.
        /// In the resulting lambda, all occurrences of "e_0.f" have been replaced with "b_0.f.col[i]"
        /// "b_0" is a new parameter of type G where G is the generated batch type for a
        /// StreamMessage&lt;<typeparamref name="TKey"/>, <typeparamref name="TPayload"/>&gt;.
        /// "f" is the column batch representing the field f in type TPayload.
        /// The name "i" is used as the index variable for the column batch, so the caller must also have defined
        /// that variable.
        /// The resulting lambda has all of the same parameter as <paramref name="f"/> *except* for e_0.
        /// That parameter has been replaced by b_0.
        /// </summary>
        /// <typeparam name="TKey">
        /// The key type of the trill message whose payloads are used for arguments to <paramref name="f"/>
        /// </typeparam>
        /// <typeparam name="TPayload">
        /// The type of the parameter of <paramref name="f"/>
        /// </typeparam>
        /// <param name="f"></param>
        /// <param name="indexVariableName">
        /// The name to use for the index variable used to access the array.
        /// </param>
        /// <param name="parameterIndex"></param>
        /// <returns>Null if the columnar transformation of f's body fails.</returns>
        public static LambdaExpression/*?*/ TransformFunction<TKey, TPayload>(LambdaExpression f, string indexVariableName, int parameterIndex = 0)
        {
            Contract.Requires(parameterIndex < f.Parameters.Count);
            return MakeOneParameterColumnar<TKey, TPayload>(f, parameterIndex, indexVariableName, out _);
        }

        /// <summary>
        /// Returns true if the columnar form of the unary function <paramref name="f"/> would rebuild its parameter's
        /// value from the columns, because <paramref name="f"/> uses the parameter other than to read one of its columns.
        /// </summary>
        public static bool ReconstructsPayload<TKey, TPayload>(LambdaExpression f)
        {
            MakeOneParameterColumnar<TKey, TPayload>(f, 0, "i", out var reconstructsValue);
            return reconstructsValue;
        }

        /// <summary>
        /// As <see cref="TransformFunction{TKey, TPayload}(LambdaExpression, int, string, string)"/> with the default names,
        /// except that a payload rebuilt from the columns is null for a row that the batch marks as null, when the payload
        /// type can be null. The caller must define "_nullnessvector_col" as the batch's nullness vector array, or
        /// "x__nullnessvector_col" for a <paramref name="batchVariableName"/> x, as it names the column arrays.
        /// </summary>
        public static LambdaExpression/*?*/ TransformFunctionNullAware<TKey, TPayload>(LambdaExpression f, int j, string batchVariableName = "")
        {
            Contract.Requires(j >= 0 && j < f.Parameters.Count);

            var l_prime = MakeOneParameterColumnar<TKey, TPayload>(f, j, "i", out _, nullAwareRebuild: true);
            var newLambda = IntroduceArrayVariables.Transform(l_prime, new Dictionary<ParameterExpression, string> { { l_prime.Parameters[j], batchVariableName } });
            return Expression.Lambda(newLambda.Body, f.Parameters.Where((p, i) => i != j).ToArray());
        }

        private static LambdaExpression/*?*/ MakeOneParameterColumnar<TKey, TPayload>(LambdaExpression f, int index, string indexVariableName, out bool reconstructsValue, bool nullAwareRebuild = false)
        {
            Contract.Requires(index >= 0 && index < f.Parameters.Count);

            var batchType = StreamMessageManager.GetStreamMessageType<TKey, TPayload>();
            var d = new Dictionary<ParameterExpression, ColumnOriented.SubstitutionInformation>();
            var payloadRepresentation = new ColumnarRepresentation(typeof(TPayload));
            d.Add(
                f.Parameters[index],
                new ColumnOriented.SubstitutionInformation
                {
                    columnarRepresentation = payloadRepresentation,
                    nameForIndexVariable = indexVariableName,
                    typeOfBatchVariable = batchType,
                });
            return ColumnOriented.Transform(f, d, nullAwareRebuild, out reconstructsValue);
        }

        public static string AccessExpressionForRowValue(this MyFieldInfo f, string batchVariableName, string indexVariableName)
            => string.Format(CultureInfo.InvariantCulture, "{0}.{1}{2}[{3}]", batchVariableName, f.Name, f.OptimizeString() ? string.Empty : ".col", indexVariableName);

        public static bool IsSimpleFieldOrPropertyAccess(this LambdaExpression function)
            => function.Parameters.Count == 1
            && function.Body is MemberExpression me
            && me.Expression is ParameterExpression param
            && param.Equals(function.Parameters[0])
            && (me.Member is FieldInfo || me.Member is PropertyInfo);

        public static string BracketedCommaSeparatedString(this IEnumerable<string> strings)
        {
            if (!strings.Any()) return string.Empty;
            var commaSeparatedList = string.Join(",", strings);
            return "<" + commaSeparatedList + ">";
        }
    }
}
