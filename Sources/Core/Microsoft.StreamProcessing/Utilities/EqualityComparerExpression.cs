// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.StreamProcessing.Internal;

namespace Microsoft.StreamProcessing
{
    /// <summary>
    /// An interface that provides an expression-based way
    /// to specify the same thing that <see cref="IComparer&lt;T&gt;"/>
    /// does: a function for equality and a function for computing
    /// a hash.
    /// </summary>
    /// <typeparam name="T">The type over which equality is being defined.</typeparam>
    public interface IEqualityComparerExpression<T>
    {
        /// <summary>
        /// A function encoding equality over type <typeparamref name="T"/>
        /// </summary>
        /// <returns>true iff the two values should be considered equal.</returns>
        Expression<Func<T, T, bool>> GetEqualsExpr();

        /// <summary>
        /// A function that computes a hash value over type <typeparamref name="T"/>
        /// </summary>
        /// <returns>Any integer, but it is much more useful if it returns the same
        /// number only for values of type <typeparamref name="T"/> that are considered
        /// equal.</returns>
        Expression<Func<T, int>> GetGetHashCodeExpr();
    }

    internal static class EqualityComparerExpressionCache
    {
        private static readonly ConcurrentDictionary<Type, object> typeComparerCache = new ConcurrentDictionary<Type, object>();
        private static readonly ConcurrentDictionary<Type, object> equalsCache = new ConcurrentDictionary<Type, object>();
        private static readonly ConcurrentDictionary<Type, object> getHashCodeCache = new ConcurrentDictionary<Type, object>();

        // For each type whose default comparer compares it by its members or parts, the member comparisons that comparer
        // holds; a type not here holds none.
        private static readonly ConcurrentDictionary<Type, int> memberComparisonCounts = new ConcurrentDictionary<Type, int>();

        static EqualityComparerExpressionCache()
        {
            typeComparerCache.TryAdd(typeof(byte), new PrimitiveEqualityComparerExpression<byte>((x, y) => x == y, (obj) => obj));
            typeComparerCache.TryAdd(typeof(sbyte), new PrimitiveEqualityComparerExpression<sbyte>((x, y) => x == y, (obj) => obj));
            typeComparerCache.TryAdd(typeof(char), new PrimitiveEqualityComparerExpression<char>((x, y) => x == y, (obj) => obj));
            typeComparerCache.TryAdd(typeof(short), new PrimitiveEqualityComparerExpression<short>((x, y) => x == y, (obj) => obj));
            typeComparerCache.TryAdd(typeof(ushort), new PrimitiveEqualityComparerExpression<ushort>((x, y) => x == y, (obj) => obj));
            typeComparerCache.TryAdd(typeof(int), new PrimitiveEqualityComparerExpression<int>((x, y) => x == y, (obj) => obj));
            typeComparerCache.TryAdd(typeof(uint), new PrimitiveEqualityComparerExpression<uint>((x, y) => x == y, (obj) => (int)obj));
            typeComparerCache.TryAdd(typeof(long), new PrimitiveEqualityComparerExpression<long>((x, y) => x == y, (obj) => (int)obj));
            typeComparerCache.TryAdd(typeof(ulong), new PrimitiveEqualityComparerExpression<ulong>((x, y) => x == y, (obj) => (int)obj));
            typeComparerCache.TryAdd(typeof(decimal), new ComparerExpressionForIEquatable<decimal>());
            typeComparerCache.TryAdd(typeof(string), new StringEqualityComparerExpression());
            typeComparerCache.TryAdd(typeof(TimeSpan), new ComparerExpressionForIEquatable<TimeSpan>());
            typeComparerCache.TryAdd(typeof(DateTime), new ComparerExpressionForIEquatable<DateTime>());
            typeComparerCache.TryAdd(typeof(DateTimeOffset), new ComparerExpressionForIEquatable<DateTimeOffset>());
            typeComparerCache.TryAdd(typeof(Empty), new PrimitiveEqualityComparerExpression<Empty>((x, y) => true, (obj) => 0));
        }

        public static bool TryGetCachedComparer<T>(out IEqualityComparerExpression<T> comparer)
        {
            var t = typeof(T);
            comparer = null;
            if (typeComparerCache.TryGetValue(t, out object temp))
            {
                comparer = (IEqualityComparerExpression<T>)temp;
                return true;
            }
            return false;
        }

        public static bool TryGetCachedEqualsFunction<T>(out Func<T, T, bool> equalsFunction)
        {
            var t = typeof(T);
            equalsFunction = null;
            if (equalsCache.TryGetValue(t, out object temp))
            {
                equalsFunction = (Func<T, T, bool>)temp;
                return true;
            }
            return false;
        }

        public static bool TryGetCachedGetHashCodeFunction<T>(out Func<T, int> getHashCodeFunction)
        {
            var t = typeof(T);
            if (getHashCodeCache.TryGetValue(t, out object temp))
            {
                getHashCodeFunction = (Func<T, int>)temp;
                return true;
            }
            getHashCodeFunction = null;
            return false;
        }

        public static void Add<T>(IEqualityComparerExpression<T> comparer) => typeComparerCache.TryAdd(typeof(T), comparer);

        public static void Add<T>(Func<T, T, bool> equalsFunction) => equalsCache.TryAdd(typeof(T), equalsFunction);

        public static void Add<T>(Func<T, int> getHashCodeFunction) => getHashCodeCache.TryAdd(typeof(T), getHashCodeFunction);

        public static int MemberComparisons(Type t) => memberComparisonCounts.TryGetValue(t, out var count) ? count : 0;

        public static void AddMemberComparisons(Type t, long count) => memberComparisonCounts.TryAdd(t, (int)Math.Min(count, int.MaxValue));

        // A member whose type Trill compares by its members is compared in one of two ways: its comparison is copied into
        // the comparer that holds the member (inlined), or the comparer calls the type's own compiled functions,
        // MemberEquality<X>. The choice depends on the member's type and on the holder's count of member comparisons
        // (see MemberComparisons), never on which type is asked for first, so a type's comparer is the same whichever
        // type is asked for first. Both ways give the same answers and the same hash values.

        // A type whose equals and hash expressions hold more than this many nodes together is called, not inlined.
        internal const int NodeBudget = 256;

        // A class of more members than this combines them in groups of this many, then the groups (and so on), so that
        // the comparison's depth does not grow with the member count. Up to this many members the expressions are the
        // same either way.
        internal const int WideChunk = 64;

        // A type's nodes, counted up to NodeBudget + 1: only whether the count passes NodeBudget is used.
        private static readonly ConcurrentDictionary<Type, int> nodeCounts = new ConcurrentDictionary<Type, int>();

        public static int Nodes(Type t) => nodeCounts.TryGetValue(t, out var nodes) ? nodes : 0;

        public static void AddNodes(Type t, System.Linq.Expressions.Expression equals, System.Linq.Expressions.Expression hash)
        {
            var counter = new NodeCounter();
            counter.Visit(equals);
            counter.Visit(hash);
            nodeCounts.TryAdd(t, counter.Nodes);
        }

        // Stops once it has counted NodeBudget + 1 nodes: a type nested in many others would otherwise be walked again
        // in the expressions of each type that inlines it.
        private sealed class NodeCounter : System.Linq.Expressions.ExpressionVisitor
        {
            public int Nodes;

            public override System.Linq.Expressions.Expression Visit(System.Linq.Expressions.Expression node)
            {
                if (node == null || this.Nodes > NodeBudget) return node;
                this.Nodes++;
                return base.Visit(node);
            }
        }

        // The types that may be called: a struct compared by its fields and a class compared by its members, each of which
        // generated code can name.
        private static readonly ConcurrentDictionary<Type, bool> callableTypes = new ConcurrentDictionary<Type, bool>();

        public static void AddCallable(Type t) => callableTypes.TryAdd(t, true);

        // Whether a comparer that holds a member of type T calls MemberEquality<T>. T's default comparer is built first.
        // MemberEquality takes its arguments by reference, so a struct of any size may be called.
        public static bool IsCalled(Type t) => callableTypes.ContainsKey(t) && Nodes(t) > NodeBudget;

        // A struct larger than this, read through a property, is compared in a function of its own (PropertyEquality):
        // each read copies it into the frame of the method that reads it, and generated code may read it many times in
        // one method.
        internal const int PropertyCopyBytes = 1024;

        public static bool IsLargeStruct(Type t)
            => t.GetTypeInfo().IsValueType && System.Runtime.CompilerServices.RuntimeHelpers.SizeOf(t.TypeHandle) > PropertyCopyBytes;

        // A property's getter returns its struct by value: unless the JIT inlines the getter, each read copies the struct
        // into the reading frame. The getter of a C# auto-property only returns its backing field, so PropertyEquality
        // reads that field in place instead, with no copy. Only a getter the compiler wrote and no subclass can override
        // qualifies, with the backing field C# names for it; any other property (a written getter, a virtual one, an F#
        // auto-property, whose field has another name) is read through its getter.
        public static Expression ReadInPlace(Expression holder, PropertyInfo property)
        {
            var getter = property.GetMethod;
            if (getter == null || !getter.IsDefined(typeof(CompilerGeneratedAttribute), false) || (getter.IsVirtual && !getter.IsFinal))
                return Expression.Property(holder, property);
            var field = property.DeclaringType.GetTypeInfo().GetField("<" + property.Name + ">k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
            return field != null ? Expression.Field(holder, field) : Expression.Property(holder, property);
        }

        // MemberEquality and PropertyEquality take their arguments by reference. Compiled code passes a property through
        // a temporary and then assigns the temporary back to the property, so a comparer that writes its argument would
        // write the property. Passed as a value (a conversion to its own type), the property is read once and never
        // assigned. A field is still passed by reference.
        public static Expression AsValue(Expression e)
            => e is MemberExpression m && m.Member is PropertyInfo ? Expression.Convert(e, e.Type) : e;

        // PropertyEquality takes its holder, the comparer's own parameter, by reference. Inlining that comparer into an
        // outer class's puts the outer class's read of the holder in the parameter's place, so a holder read from a
        // property is passed as a value too. (MemberEquality's arguments are member reads, wrapped when the call is made.)
        public static Expression AsValueInHelperCalls(Expression body, params Expression[] substituted)
            => substituted.Any(s => s is MemberExpression m && m.Member is PropertyInfo) ? new HolderArguments().Visit(body) : body;

        private sealed class HolderArguments : ExpressionVisitor
        {
            protected override Expression VisitMethodCall(MethodCallExpression node)
            {
                node = (MethodCallExpression)base.VisitMethodCall(node);
                var type = node.Method.DeclaringType;
                if (!type.GetTypeInfo().IsGenericType || type.GetGenericTypeDefinition() != typeof(PropertyEquality<>))
                    return node;
                var arguments = node.Arguments.Select(AsValue).ToList();
                return arguments.SequenceEqual(node.Arguments) ? node : node.Update(node.Object, arguments);
            }
        }

        // MemberEquality and PropertyEquality compile comparisons whose parameters are references. A compiled lambda
        // cannot close over a reference parameter, and a type's own IEqualityComparerExpression may hold a lambda that
        // uses its arguments. When a lambda in the body uses one of the parameters, the body reads copies of the
        // arguments instead; otherwise it is returned as it is.
        public static Expression CopyIfClosedOver(Expression body, params ParameterExpression[] byReference)
        {
            var finder = new ClosureFinder(byReference);
            finder.Visit(body);
            if (!finder.Found) return body;
            var copies = byReference.Select(p => Expression.Variable(p.Type, p.Name)).ToArray();
            var reads = ParameterSubstituter.Replace(Array.AsReadOnly(byReference), body, copies);
            return Expression.Block(copies, copies.Select((c, i) => (Expression)Expression.Assign(c, byReference[i])).Append(reads));
        }

        private sealed class ClosureFinder : ExpressionVisitor
        {
            private readonly ParameterExpression[] parameters;
            private int depth;

            public ClosureFinder(ParameterExpression[] parameters) => this.parameters = parameters;

            public bool Found { get; private set; }

            protected override Expression VisitLambda<TDelegate>(Expression<TDelegate> node)
            {
                this.depth++;
                base.VisitLambda(node);
                this.depth--;
                return node;
            }

            protected override Expression VisitParameter(ParameterExpression node)
            {
                if (this.depth > 0 && Array.IndexOf(this.parameters, node) >= 0) this.Found = true;
                return node;
            }
        }
    }

    /// <summary>
    /// Provides an implementation for wrapping two functions
    /// into an <see cref="IEqualityComparerExpression&lt;T&gt;"/>.
    /// </summary>
    /// <typeparam name="T">The type for which the equality comparers are defined.</typeparam>
    public class EqualityComparerExpression<T> : IEqualityComparerExpression<T>
    {
        // The most types the walk for a member that can hold its tuple or class visits before it stops and answers yes.
        private const int CanHoldTypeLimit = 256;

        // A type whose comparison holds at most this many member comparisons keeps the comparer it had under #254's limit:
        // every member inlined. Past it, a member whose type IsCalled is called.
        private const int CallPastComparisons = 64;

        private static readonly object sentinel = new object();
        private static readonly object equalsSentinel = new object();
        private static readonly object getHashCodeSentinel = new object();

        private readonly Expression<Func<T, T, bool>> EqualsExpr;
        private readonly Expression<Func<T, int>> GetHashCodeExpr;

        /// <summary>
        /// Creates an instance to be used as an argument for many of the query methods.
        /// </summary>
        /// <param name="equalsExpr">
        /// A function used to test equality on type <typeparamref name="T"/>.
        /// </param>
        /// <param name="getHashCodeExpr">
        /// A function used to compute hash values for values of type <typeparamref name="T"/>.
        /// </param>
        public EqualityComparerExpression(Expression<Func<T, T, bool>> equalsExpr, Expression<Func<T, int>> getHashCodeExpr)
        {
            this.EqualsExpr = equalsExpr;
            this.GetHashCodeExpr = getHashCodeExpr;
        }

        /// <summary>
        /// A default equality comparer.
        /// </summary>
        public static IEqualityComparerExpression<T> Default
        {
            get
            {
                var type = typeof(T).GetTypeInfo();

                lock (sentinel)
                {
                    if (EqualityComparerExpressionCache.TryGetCachedComparer(out IEqualityComparerExpression<T> comparer))
                        return comparer;

                    if (type.ImplementsIEqualityComparerExpression())
                    {
                        if (type.IsValueType)
                        {
                            comparer = BoxedDefault();
                            EqualityComparerExpressionCache.Add(comparer);
                            return comparer;
                        }
                        var ctor = type.GetConstructor(Type.EmptyTypes);
                        if (ctor != null)
                        {
                            var result = ctor.Invoke(Array.Empty<object>());
                            comparer = (IEqualityComparerExpression<T>)result;
                            EqualityComparerExpressionCache.Add(comparer);
                            return comparer;
                        }
                    }

                    if (type.ImplementsIEqualityComparer())
                    {
                        // then fall back to using lambdas of the form:
                        // (x,y) => o.IEqualityComparer<T>.Equals(x,y)
                        // (x) => o.IEqualityComparer<T>.GetHashCode(x)
                        // for an arbitrary o that is created of type T by calling its nullary ctor (if such a ctor exists)
                        var genericInstanceOfComparerExpressionForIEqualityComparer = typeof(ComparerExpressionForIEqualityComparer<>).MakeGenericType(type);
                        var ctorForComparerExpressionForIEqualityComparer = genericInstanceOfComparerExpressionForIEqualityComparer.GetTypeInfo().GetConstructor(new Type[] { type });
                        if (ctorForComparerExpressionForIEqualityComparer != null)
                        {
                            var ctorForType = type.GetConstructor(Type.EmptyTypes);
                            if (ctorForType != null)
                            {
                                var instanceOfType = ctorForType.Invoke(Array.Empty<object>());
                                if (instanceOfType != null)
                                {
                                    var result = ctorForComparerExpressionForIEqualityComparer.Invoke(new object[] { instanceOfType, });
                                    comparer = (IEqualityComparerExpression<T>)result;
                                    EqualityComparerExpressionCache.Add(comparer);
                                    return comparer;
                                }
                            }
                        }
                    }

                    var tupleExpressions = ExpressionsForTuple(typeof(T));
                    if (tupleExpressions != null)
                    {
                        comparer = new EqualityComparerExpression<T>(tupleExpressions.Item1, tupleExpressions.Item2);
                        EqualityComparerExpressionCache.Add(comparer);
                        return comparer;
                    }

                    if (type.ImplementsIEquatable())
                    {
                        // then fall back to using lambdas of the form:
                        // (x,y) => EqualityComparer<T>.Default.Equals(x, y)
                        // (x) => EqualityComparer<T>.Default.GetHashCode(x)
                        var genericInstanceOfComparerExpressionForIEquatable = typeof(ComparerExpressionForIEquatable<>).MakeGenericType(type);
                        var ctorForComparerExpressionForIEquatable = genericInstanceOfComparerExpressionForIEquatable.GetTypeInfo().GetConstructor(new[] { typeof(bool) });
                        var comparerExpression = ctorForComparerExpressionForIEquatable.Invoke(new object[] { true });
                        comparer = (IEqualityComparerExpression<T>)comparerExpression;
                        EqualityComparerExpressionCache.Add(comparer);
                        return comparer;
                    }

                    if (type.IsCompoundGroupKey(out var t1, out var t2))
                    {
                        // equivalent to: return new CompoundGroupKeyEqualityComparer<T1, T2>(EqualityComparerExpression<T1>.Default, EqualityComparerExpression<T2>.Default);
                        var equalityComparerExpressionOfT1 = typeof(EqualityComparerExpression<>).MakeGenericType(t1);
                        var defaultPropertyForT1 = equalityComparerExpressionOfT1.GetTypeInfo().GetProperty("Default");
                        var default1 = defaultPropertyForT1.GetValue(null);

                        var equalityComparerExpressionOfT2 = typeof(EqualityComparerExpression<>).MakeGenericType(t2);
                        var defaultPropertyForT2 = equalityComparerExpressionOfT2.GetTypeInfo().GetProperty("Default");
                        var default2 = defaultPropertyForT2.GetValue(null);

                        var cgkec = typeof(CompoundGroupKeyEqualityComparer<,>);
                        var genericInstance = cgkec.MakeGenericType(t1, t2);
                        var ctor = genericInstance.GetTypeInfo().GetConstructor(new Type[] { equalityComparerExpressionOfT1, equalityComparerExpressionOfT2, });
                        var result = ctor.Invoke(new object[] { default1, default2, });
                        comparer = (IEqualityComparerExpression<T>)result;
                        EqualityComparerExpressionCache.AddMemberComparisons(typeof(T), MemberComparisons(t1) + MemberComparisons(t2));
                        EqualityComparerExpressionCache.Add(comparer);
                        return comparer;
                    }

                    if (type.IsGenericType && type.GenericTypeArguments.Length == 1 && type.GetGenericTypeDefinition() == typeof(PartitionKey<>))
                    {
                        var t = type.GenericTypeArguments[0];
                        var equalityComparerExpressionOfT = typeof(EqualityComparerExpression<>).MakeGenericType(t);
                        var defaultPropertyForT = equalityComparerExpressionOfT.GetTypeInfo().GetProperty("Default");
                        var default1 = defaultPropertyForT.GetValue(null);

                        var pkec = typeof(ComparerExpressionForPartitionKey<>);
                        var genericInstance = pkec.MakeGenericType(t);
                        var ctor = genericInstance.GetTypeInfo().GetConstructor(new Type[] { equalityComparerExpressionOfT, });
                        var result = ctor.Invoke(new object[] { default1, });
                        comparer = (IEqualityComparerExpression<T>)result;
                        EqualityComparerExpressionCache.AddMemberComparisons(typeof(T), MemberComparisons(t));
                        EqualityComparerExpressionCache.Add(comparer);
                        return comparer;
                    }

                    if (type.IsAnonymousTypeName())
                    {
                        var tup = ExpressionsForAnonymousType(type);
                        comparer = new EqualityComparerExpression<T>(tup.Item1, tup.Item2);
                        EqualityComparerExpressionCache.Add(comparer);
                        return comparer;
                    }

                    if (IsSimpleStruct(type))
                    {
                        var tup = ExpressionsForTypeByFields(type);
                        comparer = new EqualityComparerExpression<T>(tup.Item1, tup.Item2);
                        EqualityComparerExpressionCache.Add(comparer);
                        return comparer;
                    }

                    var classExpressions = ExpressionsForClassByMembers(type);
                    if (classExpressions != null)
                    {
                        comparer = new EqualityComparerExpression<T>(classExpressions.Item1, classExpressions.Item2);
                        EqualityComparerExpressionCache.Add(comparer);
                        return comparer;
                    }

                    comparer = new GenericEqualityComparerExpression<T>();
                    EqualityComparerExpressionCache.Add(comparer);
                    return comparer;
                }
            }
        }

        /// <summary>
        /// Returns an expression that computes the default equality function for the given type.
        /// </summary>
        public static Func<T, T, bool> DefaultEqualsFunction
        {
            get
            {
                Func<T, T, bool> equals;
                lock (equalsSentinel)
                {
                    if (!EqualityComparerExpressionCache.TryGetCachedEqualsFunction(out equals))
                    {
                        equals = Default.GetEqualsExpr().Compile();
                        EqualityComparerExpressionCache.Add(equals);
                    }
                }
                return equals;
            }
        }

        /// <summary>
        /// Returns an expression that computes the default hash code
        /// </summary>
        public static Func<T, int> DefaultGetHashCodeFunction
        {
            get
            {
                Func<T, int> getHashCode;
                lock (getHashCodeSentinel)
                {
                    if (!EqualityComparerExpressionCache.TryGetCachedGetHashCodeFunction(out getHashCode))
                    {
                        getHashCode = Default.GetGetHashCodeExpr().Compile();
                        EqualityComparerExpressionCache.Add(getHashCode);
                    }
                }
                return getHashCode;
            }
        }

        // A struct's default value as its own comparer. Kept out of Default so that Default's stack frame holds no T: with
        // room for a T in it, Default overflows the stack for a struct as large as the stack, whichever branch it takes.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static IEqualityComparerExpression<T> BoxedDefault() => (IEqualityComparerExpression<T>)default(T);

        /// <summary>
        /// Determines if <paramref name="type"/> is just a struct of fields, public or not,
        /// compared and hashed by each of its instance fields. It may have an override for
        /// ToString, but not overrides for GetHashCode or Equals. It also may not have any
        /// public properties at all, and generated code must be able to read each field.
        /// </summary>
        private static bool IsSimpleStruct(TypeInfo type)
            => type.IsValueType
            && !type.IsPrimitive
            && !Recursive(type)
            && type.GetMethod("GetHashCode").DeclaringType == typeof(ValueType)
            && type.GetMethod("Equals").DeclaringType == typeof(ValueType)
            && type.GetProperties().Length == 0
            && type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).All(f => CanReadField(type, f));

        // Generated C# names each field and compares it by its own type's comparer, so the field needs a name C# can
        // write (not an auto-property's backing field, a captured primary-constructor parameter or a keyword), a type
        // that can be a generic argument (not a pointer), no fixed-size buffer, which would be read only in part, and,
        // in a System.Private.CoreLib struct, to be public, since generated code cannot waive CoreLib's access checks.
        // The name checks use no compiler assembly: row mode, which generates no code, must not need one.
        private static bool CanReadField(TypeInfo type, FieldInfo field)
            => IsIdentifier(field.Name)
            && !IsReservedKeyword(field.Name)
            && !field.FieldType.IsPointer && !field.FieldType.IsFunctionPointer && !field.FieldType.IsByRef
            && !field.IsDefined(typeof(System.Runtime.CompilerServices.FixedBufferAttribute))
            && (field.IsPublic || type.Assembly != typeof(object).Assembly);

        // An identifier by the C# grammar (ECMA-334, 6.4.3): a letter or an underscore, then letters, decimal digits,
        // connectors and combining marks, each by its Unicode category. Each UTF-16 unit is classed alone, as the
        // compiler classes it. A metadata name carries no @ prefix and no Unicode escape. A format character, which the
        // grammar allows, is refused: the compiler drops it from the name it reads, so generated code would name a
        // different field.
        private static bool IsIdentifier(string name)
            => !string.IsNullOrEmpty(name)
            && (name[0] == '_' || IsLetter(name[0]))
            && name.Skip(1).All(c => IsLetter(c) || CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.DecimalDigitNumber
                or UnicodeCategory.ConnectorPunctuation or UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark);

        private static bool IsLetter(char c)
            => CharUnicodeInfo.GetUnicodeCategory(c) is UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter
                or UnicodeCategory.TitlecaseLetter or UnicodeCategory.ModifierLetter or UnicodeCategory.OtherLetter
                or UnicodeCategory.LetterNumber;

        // A keyword C# reserves (ECMA-334, 6.4.4), or one of the compiler's keywords that begin with two underscores,
        // which 6.4.3 reserves for the implementation. A contextual keyword, such as var, may name a field.
        private static bool IsReservedKeyword(string name)
            => name is "abstract" or "as" or "base" or "bool" or "break"
                or "byte" or "case" or "catch" or "char" or "checked"
                or "class" or "const" or "continue" or "decimal" or "default"
                or "delegate" or "do" or "double" or "else" or "enum"
                or "event" or "explicit" or "extern" or "false" or "finally"
                or "fixed" or "float" or "for" or "foreach" or "goto"
                or "if" or "implicit" or "in" or "int" or "interface"
                or "internal" or "is" or "lock" or "long" or "namespace"
                or "new" or "null" or "object" or "operator" or "out"
                or "override" or "params" or "private" or "protected" or "public"
                or "readonly" or "ref" or "return" or "sbyte" or "sealed"
                or "short" or "sizeof" or "stackalloc" or "static" or "string"
                or "struct" or "switch" or "this" or "throw" or "true"
                or "try" or "typeof" or "uint" or "ulong" or "unchecked"
                or "unsafe" or "ushort" or "using" or "virtual" or "void"
                or "volatile" or "while"
                or "__arglist" or "__makeref" or "__reftype" or "__refvalue";

        private static bool Recursive(TypeInfo type)
        {
            var hashSet = new HashSet<TypeInfo> { type };
            return RecursiveHelper(type, hashSet);
        }

        private static bool RecursiveHelper(TypeInfo type, HashSet<TypeInfo> hashSet)
        {
            var fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (var field in fields)
            {
                var t = field.FieldType.GetTypeInfo();
                if (!t.IsValueType || t.IsPrimitive) continue;
                if (hashSet.Contains(t)) return true;
                hashSet.Add(t);
                var b = RecursiveHelper(t, hashSet);
                if (b) return true;
                hashSet.Remove(t);
            }
            return false;
        }

        /// <summary>
        /// An accessor for the equals function.
        /// </summary>
        /// <returns>The function used for equality tests.</returns>
        public Expression<Func<T, T, bool>> GetEqualsExpr() => this.EqualsExpr;

        /// <summary>
        /// An accessor for the hash function.
        /// </summary>
        /// <returns>The function used for computing hashes.</returns>
        public Expression<Func<T, int>> GetGetHashCodeExpr() => this.GetHashCodeExpr;

        /// <summary>
        /// Returns (unfortunately) weakly-typed expressions for the two functions
        /// for checking equality and getting the hash code for the anonymous
        /// type <paramref name="t"/>.
        /// The body of the equals function is the conjunction of calling "equals" on each property contained in the anonymous type.
        /// That is, the first one (for equality) looks like this:
        /// (A a1, A a2) =&gt; "equals"(a1.P1, a2.P1) &amp;&amp; "equals"(a1.P2, a2.P2) &amp;&amp; ... "equals"(a1.Pn, a2.Pn)
        /// The body of the second one (for hash code) is just the xor of calling "getHashCode" on each property contained in the anonymous type.
        /// That is, it looks like this:
        /// (A a) =&gt; "getHashCode"(a.P1) ^ "getHashCode"(a.P2) &amp;&amp; ... "getHashCode"(a.Pn)
        /// where
        ///     - the anonymous type had been defined as new{ P1 = ..., ...., Pn = ...}.
        ///     - "equals" is the expression returned from EqualityComparerExpression&lt;U&gt;.Default.GetEqualsExpr()
        ///     - "getHashCode" is the expression returned EqualityComparerExpression&lt;U&gt;.Default.GetGetHashCodeExpr()
        ///     - U is the type of the corresponding property
        /// So really they are not function calls, but instead expressions
        /// </summary>
        /// <param name="t">
        /// Must be an anonymous type
        /// </param>
        /// <returns>
        /// When <paramref name="t"/> is null or not an anonymous type, then null is
        /// returned. Otherwise, an expression which is defined as above.
        /// </returns>
        private static Tuple<Expression<Func<T, T, bool>>, Expression<Func<T, int>>> ExpressionsForAnonymousType(Type t)
        {
            if (t == null || !t.IsAnonymousTypeName()) return null;
            var properties = t.GetTypeInfo().GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var left = Expression.Parameter(t, "left");
            var right = Expression.Parameter(t, "right");
            var a = Expression.Parameter(t, "a");
            var comparisons = properties.Sum(p => MemberComparisons(p.PropertyType));
            var mayCall = comparisons > CallPastComparisons;
            var clauses = properties.Select(p => MakeEqualityAndHashCodeExpressions(left, right, a, p.PropertyType, p.Name, mayCall));
            var equalsClauses = clauses.Select(c => c.Item1);
            var equalsLambdaBody = equalsClauses.Aggregate((e1, e2) => Expression.AndAlso(e1, e2));
            var hashCodeClauses = clauses.Select(c => c.Item2);
            var hashCodeLambdaBody = hashCodeClauses.Aggregate((e1, e2) => Expression.ExclusiveOr(e1, e2));
            var equalsLambda = Expression.Lambda(equalsLambdaBody, left, right) as Expression<Func<T, T, bool>>;
            var hashCodeLambda = Expression.Lambda(hashCodeLambdaBody, a) as Expression<Func<T, int>>;
            EqualityComparerExpressionCache.AddMemberComparisons(typeof(T), comparisons);
            return Tuple.Create(equalsLambda, hashCodeLambda);
        }

        private static Tuple<Expression<Func<T, T, bool>>, Expression<Func<T, int>>> ExpressionsForTypeByFields(Type t)
        {
            var fields = t.GetTypeInfo().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            var left = Expression.Parameter(t, "left");
            var right = Expression.Parameter(t, "right");
            var a = Expression.Parameter(t, "a");
            if (fields.Length == 0)
            {
                return Tuple.Create(

                    // (l,r) => true
                    Expression.Lambda(Expression.Constant(true, typeof(bool)), left, right) as Expression<Func<T, T, bool>>,

                    // a => 0
                    Expression.Lambda(Expression.Constant(0, typeof(int)), a) as Expression<Func<T, int>>);
            }
            var comparisons = fields.Sum(f => MemberComparisons(f.FieldType));
            var mayCall = comparisons > CallPastComparisons;
            var clauses = fields.Select(f => MakeEqualityAndHashCodeExpressions(f.FieldType, Expression.Field(left, f), Expression.Field(right, f), Expression.Field(a, f), mayCall: mayCall));
            var equalsClauses = clauses.Select(c => c.Item1);
            var equalsLambdaBody = equalsClauses.Aggregate((e1, e2) => Expression.AndAlso(e1, e2));
            var hashCodeClauses = clauses.Select(c => c.Item2);
            var hashCodeLambdaBody = hashCodeClauses.Aggregate((e1, e2) => Expression.ExclusiveOr(e1, e2));
            var equalsLambda = Expression.Lambda(equalsLambdaBody, left, right) as Expression<Func<T, T, bool>>;
            var hashCodeLambda = Expression.Lambda(hashCodeLambdaBody, a) as Expression<Func<T, int>>;
            EqualityComparerExpressionCache.AddMemberComparisons(typeof(T), comparisons);

            // Generated code names the type it calls MemberEquality for, so a type it cannot name stays inlined.
            EqualityComparerExpressionCache.AddNodes(t, equalsLambdaBody, hashCodeLambdaBody);
            if (!t.IsAnonymousType())
                EqualityComparerExpressionCache.AddCallable(t);
            return Tuple.Create(equalsLambda, hashCodeLambda);
        }

        /// <summary>
        /// For a ValueTuple or System.Tuple of 1 to 8 members, or a Nullable of such a ValueTuple, expressions that compare
        /// member by member, each member by its own type's default, and combine the member hashes in order; Rest is the
        /// eighth member. A null System.Tuple, and a Nullable without a value, equal only themselves and hash to 0.
        /// Otherwise, when a member's type leads back to the tuple, or when a member's default cannot be built, null.
        /// </summary>
        private static Tuple<Expression<Func<T, T, bool>>, Expression<Func<T, int>>> ExpressionsForTuple(Type t)
        {
            var inner = Nullable.GetUnderlyingType(t);
            if (!TupleTypes.IsTuple(inner ?? t)) return null;

            // A member whose type leads back to the tuple (struct Node { public Tuple<Node> Next; } in Tuple<Node>) would
            // make the member's default ask for the tuple's again, without end: the tuple keeps .NET's comparer, whichever
            // type is asked for first, and asks for no member's default.
            if ((inner ?? t).GetGenericArguments().Any(m => CanHold(m, t, new HashSet<Type>()) || (inner != null && CanHold(m, inner, new HashSet<Type>()))))
                return null;
            var left = Expression.Parameter(t, "left");
            var right = Expression.Parameter(t, "right");
            var a = Expression.Parameter(t, "a");
            Expression equals;
            Expression hash;
            try
            {
                if (inner != null)
                {
                    var members = TupleMemberExpressions(Expression.Property(left, "Value"), Expression.Property(right, "Value"), Expression.Property(a, "Value"));
                    var rightHasValue = Expression.Property(right, "HasValue");
                    equals = Expression.Condition(Expression.Property(left, "HasValue"), Expression.AndAlso(rightHasValue, members.Item1), Expression.Not(rightHasValue));
                    hash = Expression.Condition(Expression.Property(a, "HasValue"), members.Item2, Expression.Constant(0));
                }
                else
                {
                    var members = TupleMemberExpressions(left, right, a);
                    equals = members.Item1;
                    hash = members.Item2;
                    if (!t.GetTypeInfo().IsValueType)
                    {
                        equals = Expression.Condition(IsNull(left), IsNull(right), Expression.AndAlso(Expression.Not(IsNull(right)), equals));
                        hash = Expression.Condition(IsNull(a), Expression.Constant(0), hash);
                    }
                }
            }
            catch (TargetInvocationException)
            {
                // A member's default could not be built: the tuple keeps .NET's comparer, as its ordering does.
                return null;
            }

            // Generated code calls the compiled functions, which are compiled once per tuple type, not once per use.
            TupleEqualitySource<T>.EqualsExpression = Expression.Lambda<Func<T, T, bool>>(equals, left, right);
            TupleEqualitySource<T>.HashExpression = Expression.Lambda<Func<T, int>>(hash, a);
            var functions = typeof(TupleEquality<T>).GetTypeInfo();
            return Tuple.Create(
                Expression.Lambda<Func<T, T, bool>>(Expression.Call(functions.GetMethod(nameof(TupleEquality<T>.AreEqual)), left, right), left, right),
                Expression.Lambda<Func<T, int>>(Expression.Call(functions.GetMethod(nameof(TupleEquality<T>.GetHash)), a), a));
        }

        private static Tuple<Expression, Expression> TupleMemberExpressions(Expression left, Expression right, Expression a)
        {
            var types = left.Type.GetTypeInfo().GetGenericArguments();
            var mayCall = types.Sum(x => MemberComparisons(x)) > CallPastComparisons;
            var clauses = types.Select((type, i) => MakeEqualityAndHashCodeExpressions(
                type, Expression.PropertyOrField(left, TupleTypes.Members[i]), Expression.PropertyOrField(right, TupleTypes.Members[i]), Expression.PropertyOrField(a, TupleTypes.Members[i]), guardNull: true, mayCall: mayCall)).ToList();
            return Tuple.Create(clauses.Select(c => c.Item1).Aggregate(Expression.AndAlso), HashMix.CombineMemberHashes(clauses.Select(c => c.Item2).ToList()));
        }

        /// <summary>
        /// For a class that columnar mode can hold in columns, with at least one column member, no override of
        /// Equals(object) and no column member that can hold the class again, expressions that compare column member by
        /// column member, each member by its own type's default, and combine the member hashes in the ordinal order of the
        /// member names. Null, and a null member of a reference type, equals only null and hashes to 0. Otherwise, when
        /// a member's default cannot be built, null. A member whose type is compared by its members is inlined or
        /// called, as EqualityComparerExpressionCache.IsCalled chooses, so the comparison's size has no limit to keep.
        /// </summary>
        private static Tuple<Expression<Func<T, T, bool>>, Expression<Func<T, int>>> ExpressionsForClassByMembers(TypeInfo type)
        {
            var t = type.AsType();
            if (!type.IsClass || Extensions.OverridesObjectEquals(t) || !t.CanRepresentAsColumnar()) return null;
            var members = ColumnarRepresentation.ColumnMembers(t).OrderBy(m => m.Name, StringComparer.Ordinal).ToList();
            if (members.Count == 0 || members.Any(m => IsPointerLike(ColumnMemberType(m)) || CanHold(ColumnMemberType(m), t, new HashSet<Type>()))) return null;
            var left = Expression.Parameter(t, "left");
            var right = Expression.Parameter(t, "right");
            var a = Expression.Parameter(t, "a");
            List<Tuple<Expression, Expression>> clauses;
            try
            {
                // Counted from the member types' own counts, as if every member were inlined.
                var comparisons = members.Sum(m => MemberComparisons(ColumnMemberType(m)));
                clauses = members.Select(m => MakeEqualityAndHashCodeExpressions(
                    ColumnMemberType(m), Expression.MakeMemberAccess(left, m), Expression.MakeMemberAccess(right, m), Expression.MakeMemberAccess(a, m), guardNull: true, mayCall: comparisons > CallPastComparisons)).ToList();
                EqualityComparerExpressionCache.AddMemberComparisons(t, comparisons);
            }
            catch (TargetInvocationException)
            {
                return null;
            }

            // The same-object test compares references: as objects, so that generated C# does not call the class's own ==.
            var equals = Expression.OrElse(
                Expression.ReferenceEqual(Expression.Convert(left, typeof(object)), Expression.Convert(right, typeof(object))),
                Expression.AndAlso(Expression.AndAlso(Expression.Not(IsNull(left)), Expression.Not(IsNull(right))), InGroups(clauses.Select(c => c.Item1).ToList(), g => g.Aggregate(Expression.AndAlso))));
            var hash = Expression.Condition(IsNull(a), Expression.Constant(0), InGroups(clauses.Select(c => c.Item2).ToList(), HashMix.CombineMemberHashes));
            EqualityComparerExpressionCache.AddNodes(t, equals, hash);
            EqualityComparerExpressionCache.AddCallable(t);
            return Tuple.Create(Expression.Lambda<Func<T, T, bool>>(equals, left, right), Expression.Lambda<Func<T, int>>(hash, a));
        }

        // Combines the parts in order. Past WideChunk parts it combines each run of WideChunk parts, then the results
        // in the same way, so the expression's depth grows with the logarithm of the count, not with the count: a
        // chain of a thousand nested calls overflows a 1 MB stack when it is compiled. The parts are still evaluated
        // from first to last.
        private static Expression InGroups(IReadOnlyList<Expression> parts, Func<IReadOnlyList<Expression>, Expression> combine)
        {
            var size = EqualityComparerExpressionCache.WideChunk;
            while (parts.Count > size)
            {
                var all = parts;
                parts = Enumerable.Range(0, (all.Count + size - 1) / size).Select(i => combine(all.Skip(i * size).Take(size).ToList())).ToList();
            }

            return combine(parts);
        }

        private static Type ColumnMemberType(MemberInfo m) => m is FieldInfo f ? f.FieldType : ((PropertyInfo)m).PropertyType;

        // A pointer or function pointer cannot be a generic argument, so it has no default comparer to build.
        private static bool IsPointerLike(Type x) => x.IsPointer || x.IsFunctionPointer;

        // Whether a value of type X can hold a TARGET: X is TARGET, or TARGET is reached from X through instance fields
        // (public or not, base classes' included), generic arguments and element types. A System.Private.CoreLib type can
        // name a user type only through its generic arguments, so only those are followed there. A field can name an
        // ever larger generic type (class Grow<T> { public Grow<T[]> Next; }), which the walk would follow without end:
        // past CanHoldTypeLimit types the answer is yes, so that the tuple keeps .NET's comparer and the class keeps
        // comparing references.
        private static bool CanHold(Type x, Type target, HashSet<Type> seen)
        {
            if (x == target) return true;
            if (x.IsPrimitive || x.IsEnum || !seen.Add(x)) return false;
            if (seen.Count > CanHoldTypeLimit) return true;
            if (x.HasElementType) return CanHold(x.GetElementType(), target, seen);
            if (x.IsGenericType && x.GetGenericArguments().Any(g => CanHold(g, target, seen))) return true;
            if (x.Assembly == typeof(object).Assembly) return false;
            for (var b = x; b != null; b = b.BaseType)
            {
                if (b.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Any(f => CanHold(f.FieldType, target, seen)))
                    return true;
            }
            return false;
        }

        // The member comparisons a member of type X adds to the comparer that inlines its default comparer: one for the
        // member, and those X's default comparer holds when it compares X by its members or parts (a by-field struct, an
        // anonymous type, a class compared by its members, a PartitionKey or a CompoundGroupKey). Each type's count is
        // kept when its default comparer is built, so a count looks at each member type once, not at each path to it.
        // The count is the same whether the member is then inlined or called: it measures the comparison as if every
        // member were inlined, and a holder whose count passes CallPastComparisons may call its members.
        private static long MemberComparisons(Type x)
        {
            typeof(EqualityComparerExpression<>).MakeGenericType(x).GetTypeInfo().GetProperty("Default").GetValue(null);
            return 1L + EqualityComparerExpressionCache.MemberComparisons(x);
        }

        private static Tuple<Expression, Expression> MakeEqualityAndHashCodeExpressions(ParameterExpression left, ParameterExpression right, ParameterExpression a, Type pType, string pName, bool mayCall)
            => MakeEqualityAndHashCodeExpressions(pType, Expression.PropertyOrField(left, pName), Expression.PropertyOrField(right, pName), Expression.PropertyOrField(a, pName), mayCall: mayCall);

        // With guardNull, a reference-type member gets the null guard below whatever its comparer, not only when it is
        // compared through IEquatable<T>. A tuple asks for it: a member's default may read the member's own members (an
        // anonymous type's properties, say), and .NET's tuple comparer, which tuples used before, handled a null member.
        // A class compared by its members asks for it too: a member's own comparer may read the member, and the class
        // compared references before, which never read a member.
        private static Tuple<Expression, Expression> MakeEqualityAndHashCodeExpressions(Type pType, Expression leftMember, Expression rightMember, Expression member, bool guardNull = false, bool mayCall = false)
        {
            if (leftMember is MemberExpression l && l.Member is PropertyInfo property && rightMember is MemberExpression r && member is MemberExpression m
                && EqualityComparerExpressionCache.IsLargeStruct(pType) && !l.Expression.Type.IsAnonymousType())
            {
                // Each read of the property would copy the struct into the frame of the code that compares: the
                // comparison reads it in a function of its own, PropertyEquality<holder>, which generated code names.
                // There a C# auto-property is read in place (ReadInPlace); any other property through its getter.
                var holder = l.Expression.Type;
                var x = Expression.Parameter(holder.MakeByRefType(), "x");
                var y = Expression.Parameter(holder.MakeByRefType(), "y");
                var h = Expression.Parameter(holder.MakeByRefType(), "a");
                var clauses = MemberClauses(pType, EqualityComparerExpressionCache.ReadInPlace(x, property), EqualityComparerExpressionCache.ReadInPlace(y, property), EqualityComparerExpressionCache.ReadInPlace(h, property), guardNull, mayCall);
                var functions = typeof(PropertyEquality<>).MakeGenericType(holder).GetTypeInfo();
                var number = Expression.Constant(functions.GetMethod("Add", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { x, y, clauses.Item1, h, clauses.Item2 }));
                return Tuple.Create<Expression, Expression>(
                    Expression.Call(functions.GetMethod(nameof(PropertyEquality<T>.AreEqual)), l.Expression, r.Expression, number),
                    Expression.Call(functions.GetMethod(nameof(PropertyEquality<T>.GetHash)), m.Expression, number));
            }

            return MemberClauses(pType, leftMember, rightMember, member, guardNull, mayCall);
        }

        // The member's comparison, inlined or called as IsCalled chooses.
        private static Tuple<Expression, Expression> MemberClauses(Type pType, Expression leftMember, Expression rightMember, Expression member, bool guardNull, bool mayCall)
        {
            var equalityComparerTypeForPropertyType = typeof(EqualityComparerExpression<>).MakeGenericType(pType);
            var equalityComparerDefaultProperty = equalityComparerTypeForPropertyType.GetTypeInfo().GetProperty("Default");
            var getter = equalityComparerDefaultProperty.GetMethod;
            var equalityComparerExpressionObject = getter.Invoke(null, null);
            var equalityComparerExpressionObjectType = equalityComparerExpressionObject.GetType();
            if (mayCall && EqualityComparerExpressionCache.IsCalled(pType))
            {
                // The member's comparison is not copied here: MemberEquality<pType> compiles it once and is called.
                // It needs no null guard: a class compared by its members tests for null itself.
                var functions = typeof(MemberEquality<>).MakeGenericType(pType).GetTypeInfo();
                return Tuple.Create<Expression, Expression>(
                    Expression.Call(functions.GetMethod(nameof(MemberEquality<T>.AreEqual)), EqualityComparerExpressionCache.AsValue(leftMember), EqualityComparerExpressionCache.AsValue(rightMember)),
                    Expression.Call(functions.GetMethod(nameof(MemberEquality<T>.GetHash)), EqualityComparerExpressionCache.AsValue(member)));
            }

            var equalityComparerExpression = (LambdaExpression)equalityComparerExpressionObjectType.GetTypeInfo()
                .GetMethod("GetEqualsExpr").Invoke(equalityComparerExpressionObject, null);
            var hashCodeExpression = (LambdaExpression)equalityComparerExpressionObjectType.GetTypeInfo()
                .GetMethod("GetGetHashCodeExpr").Invoke(equalityComparerExpressionObject, null);
            var inlinedEqualityExpression = EqualityComparerExpressionCache.AsValueInHelperCalls(equalityComparerExpression.ReplaceParametersInBody(leftMember, rightMember), leftMember, rightMember);
            var inlinedHashCodeExpression = EqualityComparerExpressionCache.AsValueInHelperCalls(hashCodeExpression.ReplaceParametersInBody(member), member);
            if (!pType.GetTypeInfo().IsValueType && (guardNull || pType.IsAnonymousTypeName() || (equalityComparerExpressionObjectType.GetTypeInfo().IsGenericType
                && equalityComparerExpressionObjectType.GetGenericTypeDefinition() == typeof(ComparerExpressionForIEquatable<>))))
            {
                // x.Equals(y), x.GetHashCode() and x.A would throw on a null member: null equals only null and hashes to 0.
                // An anonymous type's comparer reads its properties, so a member of anonymous type always gets the guard.
                // (An anonymous value that is itself the key or payload gets none: that test would read the value itself,
                // and CanUsePayloadEquality refuses such a comparer for a class payload held in columns.)
                // The null tests compare references, so they never call the member type's own == operator.
                var leftIsNull = IsNull(leftMember);
                var rightIsNull = IsNull(rightMember);
                inlinedEqualityExpression = Expression.Condition(
                    leftIsNull, rightIsNull, Expression.Condition(rightIsNull, Expression.Constant(false), inlinedEqualityExpression));
                inlinedHashCodeExpression = Expression.Condition(IsNull(member), Expression.Constant(0), inlinedHashCodeExpression);
            }
            return Tuple.Create(inlinedEqualityExpression, inlinedHashCodeExpression);
        }

        private static Expression IsNull(Expression e)
            => Expression.ReferenceEqual(Expression.Convert(e, typeof(object)), Expression.Constant(null, typeof(object)));

        internal static bool IsSimpleDefault(IEqualityComparerExpression<T> input)
            => input == Default && input is PrimitiveEqualityComparerExpression<T>;
    }

    internal sealed class GenericEqualityComparerExpression<T> : EqualityComparerExpression<T>
    {
        public GenericEqualityComparerExpression()
            : base(
                equalsExpr: (x, y) => EqualityComparer<T>.Default.Equals(x, y),
                getHashCodeExpr: ComputeGetHashCodeExpr())
        { }

        private static Expression<Func<T, int>> ComputeGetHashCodeExpr()
        {
            var type = typeof(T);
            if (type.GetTypeInfo().IsGenericType)
            {
                var def = type.GetGenericTypeDefinition();
                if (def.Equals(typeof(Nullable<>)))
                {
                    var args = type.GetTypeInfo().GetGenericArguments();
                    Contract.Assume(args.Length == 1);
                    if (ShouldUseCastToInt(args[0]))
                    {
                        // (a) => a == null ? 0 : (int)a;
                        var a = Expression.Parameter(type, "a");
                        var lambda = Expression.Lambda(
                            Expression.Condition(
                                Expression.Equal(a, Expression.Constant(null, typeof(T))),
                                Expression.Constant(0, typeof(int)),
                                Expression.Convert(a, typeof(int))), a) as Expression<Func<T, int>>;
                        return lambda;
                    }
                }
            }
            return (obj) => EqualityComparer<T>.Default.GetHashCode(obj);
        }

        private static bool ShouldUseCastToInt(Type t)
        {
            if (t == typeof(byte)) return true;
            if (t == typeof(short)) return true;
            if (t == typeof(int)) return true;
            if (t == typeof(long)) return true;
            if (t.GetTypeInfo().IsGenericType)
            {
                var def = t.GetGenericTypeDefinition();
                if (def.Equals(typeof(Nullable<>)))
                {
                    var args = t.GetTypeInfo().GetGenericArguments();
                    Contract.Assume(args.Length == 1);
                    return ShouldUseCastToInt(args[0]);
                }
            }
            return false;
        }
    }

    internal class PrimitiveEqualityComparerExpression<T> : EqualityComparerExpression<T>
    {
        public PrimitiveEqualityComparerExpression(Expression<Func<T, T, bool>> equalsExpr, Expression<Func<T, int>> getHashCodeExpr)
            : base(equalsExpr, getHashCodeExpr) { }
    }

    internal sealed class StringEqualityComparerExpression : PrimitiveEqualityComparerExpression<string>
    {
        public StringEqualityComparerExpression()
            : base(
                  equalsExpr: (x, y) => x == y,
                  getHashCodeExpr: obj => obj == null ? 0 : obj.StableHash())
        { }
    }

    internal sealed class ComparerExpressionForIEqualityComparer<T> : EqualityComparerExpression<T> where T : IEqualityComparer<T>
    {
        public ComparerExpressionForIEqualityComparer(T t)
            : base(
                equalsExpr: (x, y) => t.Equals(x, y),
                getHashCodeExpr: (obj) => t.GetHashCode(obj))
        { }
    }

    internal sealed class ComparerExpressionForIEquatable<T> : PrimitiveEqualityComparerExpression<T> where T : IEquatable<T>
    {
        // For the types registered above, whose Equals(T) and GetHashCode() nothing hides.
        public ComparerExpressionForIEquatable() : this(throughDefaultComparer: false) { }

        // throughDefaultComparer is for any other type that implements IEquatable<T>. Compiled, x.Equals(y) calls
        // IEquatable<T>.Equals and obj.GetHashCode() the virtual method, but generated C# binds them on the type itself,
        // which can pick a public Equals(T) beside an explicit IEquatable<T>.Equals, or a GetHashCode that hides the
        // override. Through EqualityComparer<T>.Default, compiled and generated code call the same methods, and a null
        // equals only null and hashes to 0.
        public ComparerExpressionForIEquatable(bool throughDefaultComparer)
            : base(
                equalsExpr: throughDefaultComparer ? (x, y) => EqualityComparer<T>.Default.Equals(x, y) : (Expression<Func<T, T, bool>>)((x, y) => x.Equals(y)),
                getHashCodeExpr: throughDefaultComparer ? obj => EqualityComparer<T>.Default.GetHashCode(obj) : (Expression<Func<T, int>>)(obj => obj.GetHashCode()))
        { }
    }

    internal sealed class ComparerExpressionForPartitionKey<T> : IEqualityComparerExpression<PartitionKey<T>>
    {
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Security", "CA2104:DoNotDeclareReadOnlyMutableReferenceTypes", Justification = "Comparer is a function and thus immutable")]
        public readonly IEqualityComparerExpression<T> baseComparer;

        public ComparerExpressionForPartitionKey(IEqualityComparerExpression<T> comparer) => this.baseComparer = comparer;

        public Expression<Func<PartitionKey<T>, PartitionKey<T>, bool>> GetEqualsExpr()
        {
            Expression<Func<PartitionKey<T>, T>> keyExtractor1 = o => o.Key;
            Expression<Func<PartitionKey<T>, T>> keyExtractor2 = o => o.Key;
            var baseGetEqualsExpr = this.baseComparer.GetEqualsExpr();
            var newExpressionBody = baseGetEqualsExpr.ReplaceParametersInBody(keyExtractor1.Body, keyExtractor2.Body);
            return Expression.Lambda<Func<PartitionKey<T>, PartitionKey<T>, bool>>(
                newExpressionBody,
                keyExtractor1.Parameters[0],
                keyExtractor2.Parameters[0]);
        }

        public Expression<Func<PartitionKey<T>, int>> GetGetHashCodeExpr()
        {
            Expression<Func<PartitionKey<T>, T>> keyExtractor = o => o.Key;
            var baseGetEqualsExpr = this.baseComparer.GetGetHashCodeExpr();
            var newExpressionBody = baseGetEqualsExpr.ReplaceParametersInBody(keyExtractor.Body);
            return Expression.Lambda<Func<PartitionKey<T>, int>>(
                newExpressionBody,
                keyExtractor.Parameters[0]);
        }
    }
}