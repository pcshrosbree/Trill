// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Text;

namespace Microsoft.StreamProcessing
{
    internal static class TypeExtensions
    {
        static TypeExtensions()
        {
            OperatorNameLookup["+"] = "op_Addition";
            OperatorNameLookup["-"] = "op_Subtraction";
            OperatorNameLookup["*"] = "op_Multiply";
            OperatorNameLookup["*d"] = "op_Multiply";
            OperatorNameLookup["/"] = "op_Division";
            OperatorNameLookup["/d"] = "op_Division";
            OperatorNameLookup["%"] = "op_Modulus";
            OperatorNameLookup["%d"] = "op_Modulus";

            foreach (var pair in OperatorNameLookup)
            {
                KnownSupportedOperators.TryAdd(
                    pair.Key, new HashSet<Type> { typeof(long), typeof(ulong), typeof(int), typeof(uint), typeof(short), typeof(ushort), typeof(double), typeof(float), typeof(decimal), typeof(byte), typeof(sbyte) });
            }
        }

        public static PropertyInfo GetPropertyByName(this Type type, string name)
            => type.GetTypeInfo().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

        public static MethodInfo GetMethodByName(this Type type, string shortName, params Type[] arguments)
        {
            var result = type.GetTypeInfo()
                .GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .SingleOrDefault(m => m.Name == shortName && m.GetParameters().Select(p => p.ParameterType).SequenceEqual(arguments));

            return result ?? type.GetTypeInfo()
                                 .GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                                 .FirstOrDefault(m => (m.Name.EndsWith(shortName, StringComparison.Ordinal) ||
                                      m.Name.EndsWith("." + shortName, StringComparison.Ordinal))
                                   && m.GetParameters().Select(p => p.ParameterType).SequenceEqual(arguments));
        }

        public static bool CanContainNull(this Type type)
            => !type.GetTypeInfo().IsValueType || Nullable.GetUnderlyingType(type) != null;

        public static bool CanBeKnownTypeOf(this Type type, Type baseType)
        {
            var typeInfo = type.GetTypeInfo();
            var baseTypeInfo = baseType.GetTypeInfo();

            return !typeInfo.IsAbstract
                && !type.IsUnsupported()
                && (typeInfo.IsSubclassOf(baseType)
                    || type == baseType
                    || (baseTypeInfo.IsInterface && baseTypeInfo.IsAssignableFrom(type))
                    || (baseTypeInfo.IsGenericType && baseTypeInfo.IsInterface && baseType.GenericIsAssignable(type)
                        && typeInfo.GetGenericArguments()
                                   .Zip(baseTypeInfo.GetGenericArguments(), (type1, type2) => new Tuple<Type, Type>(type1, type2))
                                   .ToList()
                                   .TrueForAll(tuple => CanBeKnownTypeOf(tuple.Item1, tuple.Item2))));
        }

        private static bool GenericIsAssignable(this Type type, Type instanceType)
        {
            if (!type.GetTypeInfo().IsGenericType || !instanceType.GetTypeInfo().IsGenericType) return false;

            var args = type.GetTypeInfo().GetGenericArguments();
            var typeDefinition = instanceType.GetGenericTypeDefinition();
            var args2 = typeDefinition.GetTypeInfo().GetGenericArguments();
            return args.Any() && args.Length == args2.Length && type.GetTypeInfo().IsAssignableFrom(typeDefinition.MakeGenericType(args));
        }

        public static IEnumerable<Type> GetAllKnownTypes(this Type t)
        {
            var types = t.GetTypeInfo().GetCustomAttributes(true)
                .OfType<KnownTypeAttribute>()
                .SelectMany(a =>
                    a.Type != null
                    ? new Type[] { a.Type }
                    : (IEnumerable<Type>)t.GetTypeInfo().GetMethod(a.MethodName, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, Array.Empty<object>()));
            if (t.GetTypeInfo().BaseType != null) types = types.Concat(GetAllKnownTypes(t.GetTypeInfo().BaseType));
            return types;
        }

        public static string GetValidIdentifier(this Type t) => t.GetCSharpSourceSyntax().CleanUpIdentifierName();

        public static int ReadAllRequiredBytes(this Stream stream, byte[] buffer, int offset, int count)
        {
            int toRead = count;
            int currentOffset = offset;
            int currentRead;
            do
            {
                currentRead = stream.Read(buffer, currentOffset, toRead);
                currentOffset += currentRead;
                toRead -= currentRead;
            }
            while (toRead > 0 && currentRead != 0);
            return currentOffset - offset;
        }

        public static Tuple<IEnumerable<MyFieldInfo>, bool> GetAnnotatedFields(this Type t)
        {
            var fields = t.ResolveMembers();
            return fields.Any()
                ? Tuple.Create(fields, false)
                : Tuple.Create(new MyFieldInfo(t).Yield(), true);
        }

        private static readonly ConcurrentDictionary<string, string> OperatorNameLookup = new ConcurrentDictionary<string, string>();

        private static readonly ConcurrentDictionary<string, HashSet<Type>> KnownSupportedOperators = new ConcurrentDictionary<string, HashSet<Type>>();

        public static bool SupportsOperator(this Type t, string @operator)
        {
            if (OperatorNameLookup.TryGetValue(@operator, out string methodName))
            {
                if (KnownSupportedOperators[@operator].Contains(t)) return true;

                // Get all operator methods that have the correct name for the given operator and have the given type as the first parameter and return type.
                var secondParameter = @operator.EndsWith("d", StringComparison.Ordinal) ? typeof(double) : t;
                var operatorMethods = t.GetTypeInfo().GetMethods(BindingFlags.Static | BindingFlags.Public)
                    .Where(o => o.CallingConvention == CallingConventions.Standard
                        && o.IsSpecialName
                        && o.Name == methodName
                        && o.ReturnType == t)
                    .Select(o => o.GetParameters())
                    .Where(o => o.Length == 2
                        && o[0].ParameterType == t
                        && o[1].ParameterType == secondParameter);
                if (operatorMethods.Any())
                {
                    KnownSupportedOperators[@operator].Add(t);
                    return true;
                }
                return false;

            }
            throw new InvalidOperationException("Unknown operator: " + @operator);
        }

        public static Type InstantiateAsNecessary(this Type type, params Type[] types)
        {
            Contract.Requires(type != null);
            Contract.Requires(types != null);

            if (type == null) throw new NullReferenceException(nameof(type));
            var genericArgs = types
                .Distinct()
                .Where(g => IsAnonymousType(g));
            return !genericArgs.Any()
                ? type
                : type.MakeGenericType(genericArgs.ToArray());
        }

        public static bool IsAnonymousTypeName(this Type type)
        {
            Contract.Requires(type != null);

            return type.GetTypeInfo().IsClass
                && type.GetTypeInfo().IsDefined(typeof(CompilerGeneratedAttribute))
                && !type.IsNested
                && type.Name.StartsWith("<>", StringComparison.Ordinal)
                && type.Name.Contains("__Anonymous");
        }

        /// <summary>
        /// Returns true if <paramref name="type"/> is an anonymous type or is a generic type
        /// with an anonymous type somewhere in the type tree(s) of its type arguments.
        /// REVIEW: Is there a better way to tell if a type represents an anonymous type?
        /// </summary>
        [Pure]
        public static bool IsAnonymousType(this Type type)
        {
            Contract.Requires(type != null);

            return type.IsAnonymousTypeName()
                || type.GetTypeInfo().Assembly.IsDynamic
                || (type.GetTypeInfo().IsGenericType && type.GenericTypeArguments.Any(t => t.IsAnonymousType()));
        }

        public static bool HasSupportedParameterizedConstructor(this Type type)
        {
            // There are certain built-in types that have no parameterless constructor but can still be supported.
            // This method enumerates those cases.
            // Pattern: Constructor whose types and cardinality match the names and number of read-only properties.

            // Case 1: Anonymous types
            if (type.IsAnonymousTypeName()) return true;

            // Case 2: Key-Value pairs
            if (type.GetTypeInfo().IsGenericType
                && type.GetGenericTypeDefinition() == typeof(KeyValuePair<,>)) return true;

            // Case 3: Tuples
            if (type.GetTypeInfo().IsGenericType)
            {
                var baseType = type.GetGenericTypeDefinition();
                if (
                    baseType == typeof(Tuple<>) ||
                    baseType == typeof(Tuple<,>) ||
                    baseType == typeof(Tuple<,,>) ||
                    baseType == typeof(Tuple<,,,>) ||
                    baseType == typeof(Tuple<,,,,>) ||
                    baseType == typeof(Tuple<,,,,,>) ||
                    baseType == typeof(Tuple<,,,,,,>) ||
                    baseType == typeof(Tuple<,,,,,,,>)) return true;
            }

            return false;
        }

        // True only if the IL is nops, ldarg.0, a call to a trivial base parameterless constructor, nops and ret.
        public static bool IsTrivialParameterlessConstructor(this ConstructorInfo constructor)
        {
            if (constructor.DeclaringType == typeof(object)) return true;
            if (constructor.IsStatic || constructor.GetParameters().Length != 0) return false;

            byte[] il;
            MethodBase callee;
            try
            {
                il = constructor.GetMethodBody()?.GetILAsByteArray();
                if (il == null) return false;

                int i = 0;
                while (i < il.Length && il[i] == 0x00) i++;
                if (i + 6 > il.Length || il[i] != 0x02 || il[i + 1] != 0x28) return false;
                int token = BitConverter.ToInt32(il, i + 2);
                i += 6;
                while (i < il.Length && il[i] == 0x00) i++;
                if (i != il.Length - 1 || il[i] != 0x2A) return false;

                var type = constructor.DeclaringType;
                callee = constructor.Module.ResolveMethod(token, type.IsGenericType ? type.GetGenericArguments() : null, null);
            }
            catch (Exception)
            {
                return false;
            }

            return callee is ConstructorInfo baseConstructor
                && baseConstructor.DeclaringType == constructor.DeclaringType.BaseType
                && baseConstructor.IsTrivialParameterlessConstructor();
        }

        /// <summary>
        /// Gets all fields of the type.
        /// </summary>
        /// <param name="t">The type.</param>
        /// <returns>Collection of fields.</returns>
        public static IEnumerable<FieldInfo> GetAllFields(this Type t)
        {
            if (t == null) return Enumerable.Empty<FieldInfo>();

            const BindingFlags Flags =
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly;
            var returnValue = t
                .GetTypeInfo()
                .GetFields(Flags)
                .Where(f => !f.IsDefined(typeof(CompilerGeneratedAttribute), false))
                .Concat(GetAllFields(t.GetTypeInfo().BaseType));
            if (!t.HasSupportedParameterizedConstructor()) returnValue = returnValue.OrderBy(o => o.Name);
            return returnValue;
        }

        /// <summary>
        /// Gets all properties of the type.
        /// </summary>
        /// <param name="t">The type.</param>
        /// <returns>Collection of properties.</returns>
        public static IEnumerable<PropertyInfo> GetAllProperties(this Type t)
        {
            if (t == null) return Enumerable.Empty<PropertyInfo>();

            const BindingFlags Flags =
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly;
            var returnValue = t
                .GetTypeInfo()
                .GetProperties(Flags)
                .Where(p => !p.IsDefined(typeof(CompilerGeneratedAttribute), false)
                            && p.GetIndexParameters().Length == 0
                            && !p.IsSpecialName
                            && p.CanRead && p.CanWrite)
                .Concat(GetAllProperties(t.GetTypeInfo().BaseType));
            if (!t.HasSupportedParameterizedConstructor()) returnValue = returnValue.OrderBy(o => o.Name);
            return returnValue;
        }

        private static void GetAnonymousTypes(Type t, List<Type> partialList)
        {
            if (t.IsAnonymousTypeName()) partialList.Add(t);
            else if (t.GetTypeInfo().IsGenericType)
            {
                foreach (var genericArgument in t.GenericTypeArguments)
                {
                    GetAnonymousTypes(genericArgument, partialList);
                }
            }
        }

        public static List<Type> GetAnonymousTypes(this Type t)
        {
            Contract.Requires(t != null);

            var list = new List<Type>();
            GetAnonymousTypes(t, list);
            return list;
        }

        public static bool MemoryPoolHasGetMethodFor(this Type type) => type == typeof(int) || type == typeof(long) || type == typeof(string);

        /// <summary>
        /// Returns true iff <paramref name="keyType"/> is a type for which
        /// a generated memory pool is needed. That is needed when the
        /// <paramref name="keyType"/> is either an atomic type for which
        /// the memory pool does not have a Get method for or is a CompoundGroupKey
        /// whose TOuterKey or TInnerKey requires a generated memory pool.
        /// </summary>
        /// <param name="keyType"></param>
        /// <returns></returns>
        public static bool KeyTypeNeedsGeneratedMemoryPool(this Type keyType)
        {
            if (keyType == typeof(Empty)) return false;
            if (keyType.GetTypeInfo().IsGenericType)
            {
                if (keyType.GetGenericTypeDefinition() != typeof(CompoundGroupKey<,>)) return true;
                else
                {
                    var outerKeyType = keyType.GetTypeInfo().GetField("outerGroup").FieldType;
                    var innerKeyType = keyType.GetTypeInfo().GetField("innerGroup").FieldType;
                    return outerKeyType.KeyTypeNeedsGeneratedMemoryPool() || innerKeyType.KeyTypeNeedsGeneratedMemoryPool();
                }
            }
            return keyType.NeedGeneratedMemoryPool();
        }

        /// <summary>
        /// Returns true iff <paramref name="type"/> is a type for which,
        /// if it is decomposed into its columns, has a type that is not
        /// handled by the base MemoryPool type (i.e., something that is
        /// not a long, int, or string).
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        private static bool NeedGeneratedMemoryPool(this Type type)
        {
            Contract.Requires(type != null);

            if (type.MemoryPoolHasGetMethodFor()) return false;

            if (type.HasSupportedParameterizedConstructor())
            {
                foreach (var p in type.GetTypeInfo().GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    var t = p.PropertyType;
                    if (t != typeof(int) && t != typeof(long) && t != typeof(string))
                        return true;
                }
            }
            else
            {
                foreach (var f in type.GetTypeInfo().GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    var t = f.FieldType;
                    if (t != typeof(int) && t != typeof(long) && t != typeof(string))
                        return true;
                }
            }

            return false; // didn't find a type for which the base MemoryPool can't handle
        }

        private static bool HasAutoPropertyBackingField(PropertyInfo p)
            => p.DeclaringType.GetField("<" + p.Name + ">k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance) != null;

        // Returns the first field that a base class of type declares and that no column holds, or null. A public
        // field is held if ColumnMembers lists it; an auto-property's backing field is held if ColumnMembers lists
        // the property, matched by declaring class and name.
        private static string BaseClassStateWithoutColumn(Type type)
        {
            var columns = ColumnarRepresentation.ColumnMembers(type).ToList();
            for (var baseType = type.GetTypeInfo().BaseType; baseType != null && baseType != typeof(object); baseType = baseType.GetTypeInfo().BaseType)
            {
                var declared = baseType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                foreach (var field in declared)
                {
                    var property = AutoPropertyOf(field);
                    if (property == null)
                    {
                        if (!columns.Any(m => m is FieldInfo held && held.DeclaringType == baseType && held.Name == field.Name))
                            return "field " + field.Name + " of base class " + baseType.Name + " has no column";
                    }
                    else if (!columns.Any(m => m is PropertyInfo held && held.DeclaringType == baseType && held.Name == property))
                    {
                        return "property " + property + " of base class " + baseType.Name + " has no column";
                    }
                }
            }

            return null;
        }

        // The name of the auto-property whose backing field this is, or null for any other field.
        private static string AutoPropertyOf(FieldInfo field)
        {
            const string Suffix = ">k__BackingField";
            var name = field.Name;
            return name.StartsWith("<", StringComparison.Ordinal) && name.EndsWith(Suffix, StringComparison.Ordinal)
                ? name.Substring(1, name.Length - 1 - Suffix.Length)
                : null;
        }

        /// <summary>
        /// Returns true iff <paramref name="type"/> can be used as a *non* key
        /// type for code gen. (All types can be used as key types.)
        /// </summary>
        public static bool CanRepresentAsColumnar(this Type type) => type.ColumnarRefusal() == null;

        /// <summary>
        /// Returns null if <paramref name="type"/> can be used as a *non* key type for code gen,
        /// as <see cref="CanRepresentAsColumnar"/>; otherwise the rule the type breaks.
        /// </summary>
        internal static string ColumnarRefusal(this Type type)
        {
            Contract.Requires(type != null);

            // If any public instance fields are anonymous types, then they
            // cannot be represented as columns.
            var typeInfo = type.GetTypeInfo();
            var fields = typeInfo.GetFields(BindingFlags.Public | BindingFlags.Instance);
            var anonymousField = fields.FirstOrDefault(f => f.FieldType.IsAnonymousTypeName());
            if (anonymousField != null) return "field " + anonymousField.Name + " has an anonymous type";

            // However, an anonymous type can be decomposed into its "fields" (NOTE: anonymous types
            // have public properties, not fields) as long as they themselves are not anonymous types.
            if (type.IsAnonymousTypeName())
            {
                var props = typeInfo.GetProperties(BindingFlags.Public | BindingFlags.Instance);
                var anonymousProperty = props.FirstOrDefault(p => p.PropertyType.IsAnonymousTypeName());
                return anonymousProperty == null ? null : "property " + anonymousProperty.Name + " has an anonymous type";
            }

            // If the type isn't visible outside of its assembly, then code gen can't compile
            // since it has to have a reference to the type in the code.
            // Need to check this after the anonymous test because anonymous
            // types say they are not visible.
            if (!type.IsVisible) return "the type is not public";

            // An inline array holds more elements than the one field reflection returns, so its columns would keep
            // only the first. The attribute is matched by name, because not every target framework defines it.
            if (typeInfo.GetCustomAttributesData().Any(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.InlineArrayAttribute"))
                return "the type is an inline array";

            // The type must be an "open" container: that is, its state is just the value
            // of all of its fields and autoprops. Otherwise we cannot guarantee that we can
            // reconstitute a value from its columnar representation.
            if (!type.IsPrimitive)
            {
                var hiddenField = type
                    .GetFields(BindingFlags.NonPublic | BindingFlags.Instance)
                    .Where(f => !(f.Name.StartsWith("<", StringComparison.Ordinal) && f.Name.EndsWith(">k__BackingField", StringComparison.Ordinal))) // ignore backing fields for autoprops
                    .FirstOrDefault();

                // An F# record holds its state in non-public fields named "X@", so it stops here.
                if (hiddenField != null) return "field " + hiddenField.Name + " is not public";

                // A public instance field only works if columnar reconstitution can assign it
                // directly; a readonly field (as in a "readonly struct" or a hand-written
                // immutable type) can only be set from a constructor, which we do not generate.
                var readOnlyField = fields.FirstOrDefault(f => f.IsInitOnly);
                if (readOnlyField != null) return "field " + readOnlyField.Name + " is read-only";

                // Check only the autoprops: any non-autoprop will not be able to depend on non-public fields
                // due to the check for non-public fields.
                var allProperties = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                foreach (var p in allProperties)
                {
                    var getMethod = p.GetMethod;
                    if (getMethod == null) continue;
                    if (!getMethod.IsDefined(typeof(CompilerGeneratedAttribute))) continue;
                    var setMethod = p.SetMethod;
                    if (setMethod == null)
                    {
                        // A get-only autoprop (no setter at all) cannot be assigned during
                        // columnar reconstitution, which sets each property via a plain
                        // assignment, so its value would be lost, whatever the getter's visibility.
                        // A compiler-generated getter without a backing field holds no state:
                        // every `record` (but not `record struct`) synthesizes one,
                        // `protected virtual Type EqualityContract => typeof(T);`.
                        if (HasAutoPropertyBackingField(p)) return "property " + p.Name + " has no setter";
                        continue;
                    }
                    if (!setMethod.IsDefined(typeof(CompilerGeneratedAttribute))) continue;

                    // p is definitely an autoprop. Cannot columnarize if the property is not visible.
                    if (!(getMethod.IsPublic && setMethod.IsPublic)) return "property " + p.Name + " is not public";

                    // An init-only setter (`{ get; init; }`) has IsExternalInit among its return
                    // parameter's required custom modifiers. It is public and compiler-generated
                    // like a normal autoprop setter, but callable only from a constructor or an
                    // object initializer - not from the plain assignment columnar reconstitution
                    // generates - so it must be excluded explicitly.
                    // A C# positional record's properties have init-only setters, so it stops here.
                    if (setMethod.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit)))
                        return "property " + p.Name + " has an init-only setter";
                }

                // Each public field and auto-property gets a column named after it. A class that uses `new` to
                // hide an inherited field, or an inherited auto-property of another type, has two such members of
                // one name, and reflection returns both. One layout cannot hold both columns, and keeping only the
                // derived member would lose the base member's value.
                var duplicate = ColumnarRepresentation.ColumnMembers(type)
                    .GroupBy(m => m.Name, StringComparer.Ordinal)
                    .FirstOrDefault(g => g.Count() > 1);
                if (duplicate != null) return "more than one member is named " + duplicate.Key;

                // The rules above see only what reflection returns on the type itself. That leaves out a base
                // class's private fields, and the backing field of a base auto-property hidden by a property of the
                // same type. Such state has no column, so columnar mode would lose it.
                var lostState = BaseClassStateWithoutColumn(type);
                if (lostState != null) return lostState;
            }

            if (type.IsValueType) // we can always create instances of a struct
                return null;

            if (type.IsAbstract || type.IsInterface) // until we determine how we do columnar over a polymorphic set, we cannot do columnar over an abstract type or an interface
                return "the type is abstract or an interface";

            // otherwise it must have a nullary ctor that can be called
            // when a query cannot be transformed to a columnar representation
            // (and so instances of the type must be dynamically generated
            // as part of the query processing)
            var ctor = type.GetConstructor(Type.EmptyTypes);
            return ctor != null ? null : "the type has no public parameterless constructor";
        }

        public static Type GetPartitionType(this Type type)
        {
            if (type.IsConstructedGenericType)
            {
                if (type.GetGenericTypeDefinition() == typeof(CompoundGroupKey<,>))
                    return GetPartitionType(type.GenericTypeArguments[0]);
                if (type.GetGenericTypeDefinition() == typeof(PartitionKey<>))
                    return type.GenericTypeArguments[0];
            }
            return null;
        }

        private static string TurnTypeIntoCSharpSource(Type t, ref List<string> introducedGenericTypeParameters)
        {
            Contract.Requires(t != null);
            Contract.Requires(introducedGenericTypeParameters != null);

            var typeName = t.FullName.Replace('#', '_').Replace('+', '.');
            if (t.IsAnonymousTypeName())
            {
                var newGenericTypeParameter = t.FullName.CleanUpIdentifierName(); // "A" + introducedGenericTypeParameters.Count.ToString(CultureInfo.InvariantCulture);
                introducedGenericTypeParameters.Add(newGenericTypeParameter);
                return newGenericTypeParameter;
            }
            if (!t.GetTypeInfo().IsGenericType) // need to test after anonymous because deserialized anonymous types are *not* generic (but unserialized anonymous types *are* generic)
                return typeName;
            var isDynamic = t.GetTypeInfo().Assembly.IsDynamic;
            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(t.Namespace))
            {
                sb.Append(t.Namespace);
                sb.Append(".");
            }
            var genericArgs = new List<string>();
            foreach (var genericArgument in t.GenericTypeArguments)
            {
                string name = TurnTypeIntoCSharpSource(genericArgument, ref introducedGenericTypeParameters);
                genericArgs.Add(name);
            }

            // Need to handle nested types, e.g., T1<X,Y>.T2<A,B,C> in C#
            // The names look like this: T1`2.T2`3 where there are 5 generic arguments
            // The generic arguments go into different places in the source version of the type name.
            var indexIntoGenericArguments = 0;
            var listOfTypes = new List<Type>();
            var t2 = t;
            while (t2 != null)
            {
                listOfTypes.Add(t2);
                t2 = t2.DeclaringType;
            }
            listOfTypes.Reverse(); // start at the root of the nested type chain
            for (int typeIndex = 0; typeIndex < listOfTypes.Count; typeIndex++)
            {
                var currentType = listOfTypes[typeIndex];
                var currentName = currentType.Name;
                var indexOfBackTick = currentType.Name.IndexOf('`');

                if (typeIndex > 0) sb.Append(".");
                sb.Append(indexOfBackTick > 0 ? currentName.Substring(0, indexOfBackTick) : currentName);
                if (indexOfBackTick > 0)
                {
                    var j = indexOfBackTick + 1;
                    while (j < currentName.Length && char.IsDigit(currentName[j])) j++;
                    var numberOfGenerics = int.Parse(currentName.Substring(indexOfBackTick + 1, j - (indexOfBackTick + 1)));
                    sb.Append("<");
                    if (!isDynamic)
                    {
                        for (int i = 0; i < numberOfGenerics; i++)
                        {
                            if (i > 0) { sb.Append(", "); }
                            sb.Append(genericArgs[indexIntoGenericArguments]);
                            indexIntoGenericArguments++;
                        }
                    }
                    else indexIntoGenericArguments += numberOfGenerics;
                    sb.Append(">");
                }
            }

            typeName = sb.ToString();
            return typeName;
        }

        public static string GetCSharpSourceSyntax(this Type t)
        {
            var list = new List<string>();
            string ret = TurnTypeIntoCSharpSource(t, ref list);
            return ret;
        }

        public static string GetCSharpSourceSyntax(this Type t, ref List<string> introducedGenericTypeParameters)
        {
            if (introducedGenericTypeParameters == null) introducedGenericTypeParameters = new List<string>();
            string ret = TurnTypeIntoCSharpSource(t, ref introducedGenericTypeParameters);
            return ret;
        }

        /// <summary>
        /// http://msdn.microsoft.com/en-us/library/aa664771(v=vs.71).aspx
        /// </summary>
        public static bool CanBeFixed(this Type t)
        {
            var b = !IsManagedType(t);
            return b;
        }

        public static bool IsCompoundGroupKey(this TypeInfo t, out Type outerType, out Type innerType)
        {
            if (t.IsGenericType && t.GenericTypeArguments.Length == 2 && t.GetGenericTypeDefinition() == typeof(CompoundGroupKey<,>))
            {
                outerType = t.GenericTypeArguments[0];
                innerType = t.GenericTypeArguments[1];
                return true;
            }
            else
            {
                outerType = default;
                innerType = default;
                return false;
            }
        }

        public static bool ImplementsIEqualityComparerExpression(this TypeInfo t)
            => t.GetInterfaces()
                .Any(i => i.Namespace.Equals("Microsoft.StreamProcessing") && i.Name.Equals("IEqualityComparerExpression`1") && i.GetTypeInfo().GetGenericArguments().Length == 1 && i.GetTypeInfo().GetGenericArguments()[0] == t);

        public static bool ImplementsIEqualityComparer(this TypeInfo t)
            => t.GetInterfaces()
                .Any(i => i.Namespace.Equals("System.Collections.Generic") && i.Name.Equals("IEqualityComparer`1") && i.GetTypeInfo().GetGenericArguments().Length == 1 && i.GetTypeInfo().GetGenericArguments()[0] == t);

        public static bool ImplementsIComparer(this TypeInfo t)
            => t.GetInterfaces()
                .Any(i => i.Namespace.Equals("System.Collections.Generic") && i.Name.Equals("IComparer`1") && i.GetTypeInfo().GetGenericArguments().Length == 1 && i.GetTypeInfo().GetGenericArguments()[0] == t);

        public static bool ImplementsIEquatable(this TypeInfo t)
            => t.GetInterfaces()
                .Any(i => i.Namespace.Equals("System") && i.Name.Equals("IEquatable`1") && i.GetTypeInfo().GetGenericArguments().Length == 1 && i.GetTypeInfo().GetGenericArguments()[0] == t);

        public static bool ImplementsIComparable(this TypeInfo t)
            => t.GetInterfaces()
                .Any(i => i.Namespace.Equals("System") && i.Name.Equals("IComparable`1") && i.GetTypeInfo().GetGenericArguments().Length == 1 && i.GetTypeInfo().GetGenericArguments()[0] == t);

        #region Borrowed from Roslyn

        /// <summary>
        /// IsManagedType is simple for most named types:
        ///     enums are not managed;
        ///     non-enum, non-struct named types are managed;
        ///     generic types and their nested types are managed;
        ///     type parameters are managed;
        ///     all special types have spec'd values (basically, (non-string) primitives) are not managed;
        ///
        /// Only structs are complicated, because the definition is recursive.  A struct type is managed
        /// if one of its instance fields is managed.  Unfortunately, this can result in infinite recursion.
        /// If the closure is finite, and we don't find anything definitely managed, then we return true.
        /// If the closure is infinite, we disregard all but a representative of any expanding cycle.
        ///
        /// Intuitively, this will only return true if there's a specific type we can point to that is would
        /// be managed even if it had no fields.  e.g. struct S { S s; } is not managed, but struct S { S s; object o; }
        /// is because we can point to object.
        /// </summary>
        public static bool IsManagedType(Type type)
        {
            // If this is a type with an obvious answer, return quickly.
            var b = IsManagedTypeHelper(type);
            if (b.HasValue) return b.Value;

            // Otherwise, we have to build and inspect the closure of depended-upon types.
            var closure = new HashSet<Type>();
            bool result = DependsOnDefinitelyManagedType(type, closure);
            closure.Clear();
            return result;
        }

        private static bool DependsOnDefinitelyManagedType(Type type, HashSet<Type> partialClosure)
        {
            Contract.Requires(type != null);

            // NOTE: unlike in StructDependsClosure, we don't have to check for expanding cycles,
            // because as soon as we see something with non-zero arity we kick out (generic => managed).
            if (partialClosure.Add(type))
            {
                foreach (var field in type.GetTypeInfo().GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance))
                {
                    // Only instance fields (including field-like events) affect the outcome.
                    if (field.IsStatic) continue;

                    var fieldType = field.FieldType;
                    switch (IsManagedTypeHelper(fieldType))
                    {
                        case true:
                            return true;
                        case false:
                            continue;
                        case null:
                            if (DependsOnDefinitelyManagedType(fieldType, partialClosure)) return true;
                            continue;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Returns a boolean value if we can determine whether the type is managed
        /// without looking at its fields and Unset otherwise.
        /// </summary>
        private static bool? IsManagedTypeHelper(Type type)
        {
            // To match dev10, we treat enums as their underlying types.
            if (type.GetTypeInfo().IsEnum) type = Enum.GetUnderlyingType(type);

            if (type.GetTypeInfo().IsEnum) return false;
            if (type.GetTypeInfo().IsPrimitive) return false;
            if (type.GetTypeInfo().IsGenericType) return true;
            if (type.GetTypeInfo().IsValueType) return null;

            return true;
        }
        #endregion

        /// <summary>
        ///     Checks if type t has a public parameter-less constructor.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <returns>True if type t has a public parameter-less constructor, false otherwise.</returns>
        private static bool HasParameterlessConstructor(this Type type)
            => type.GetTypeInfo().GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Any(c => c.GetParameters().Length == 0);

        /// <summary>
        ///     Determines whether the type is definitely unsupported for schema generation.
        /// </summary>
        /// <param name="type">The type.</param>
        /// <returns>
        ///     <c>true</c> if the type is unsupported; otherwise, <c>false</c>.
        /// </returns>
        public static bool IsUnsupported(this Type type)
            => type == typeof(IntPtr)
            || type == typeof(UIntPtr)
            || type == typeof(object)
            || type.GetTypeInfo().ContainsGenericParameters
            || (!type.IsArray
                && !type.GetTypeInfo().IsValueType
                && !type.HasSupportedParameterizedConstructor()
                && !type.HasParameterlessConstructor()
                && type != typeof(string)
                && type != typeof(Uri)
                && !type.GetTypeInfo().IsAbstract
                && !type.GetTypeInfo().IsInterface
                && !(type.GetTypeInfo().IsGenericType && SupportedInterfaces.Contains(type.GetGenericTypeDefinition())));

        private static readonly HashSet<Type> SupportedInterfaces = new HashSet<Type>
        {
            typeof(IList<>),
            typeof(IDictionary<,>)
        };

        /// <summary>
        /// Validates that a type can be serialized.
        /// </summary>
        /// <param name="type">The type to validate.</param>
        /// <returns>
        /// Returns the input back again if it is valid.
        /// </returns>
        public static Type ValidateTypeForSerializer(this Type type)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));
            Contract.EndContractBlock();

            if (type.IsUnsupported())
                throw new SerializationException($"Type '{type}' is not supported by the resolver.");

            return type;
        }

        /// <summary>
        /// Gets the serialization information about the type members.
        /// </summary>
        /// <param name="type">Type containing members which should be serialized/columnarized.</param>
        /// <returns>
        /// Serialization information about the fields/properties.
        /// </returns>
        public static IEnumerable<MyFieldInfo> ResolveMembers(this Type type)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));
            Contract.EndContractBlock();

            if (type.GetTypeInfo().IsPrimitive) return Enumerable.Empty<MyFieldInfo>();
            else if (type.HasSupportedParameterizedConstructor())
            {
                return type.GetTypeInfo().GetProperties().Where(p => p.GetIndexParameters().Length == 0).Select(o => new MyFieldInfo(o));
            }
            else if (type.GetTypeInfo().IsDefined(typeof(DataContractAttribute)))
            {
                // In DataContract context, return all fields and properties marked with DataMember
                var fields = type.GetAllFields().Where(m => m.IsDefined(typeof(DataMemberAttribute))).Select(o => new MyFieldInfo(o));
                var properties = type.GetAllProperties().Where(m => m.IsDefined(typeof(DataMemberAttribute))).Select(o => new MyFieldInfo(o));
                return fields.Concat(properties);
            }
            else
            {
                // Otherwise, return all fields, as well as all autoproperties
                var fields = type.GetAllFields().Select(o => new MyFieldInfo(o));
                var properties = type.GetAllProperties().Where(m => m.IsFieldOrAutoProp()).Select(o => new MyFieldInfo(o));
                return fields.Concat(properties);
            }
        }

        /// <summary>
        /// Gets the members the state serializer writes for a type. For an ordinary class or struct, these are the
        /// members of <see cref="ResolveMembers"/>, followed by the compiler-generated fields that hold state and that
        /// no written property covers. Columnar code generation keeps using <see cref="ResolveMembers"/>.
        /// </summary>
        /// <param name="type">Type whose values are serialized.</param>
        /// <returns>Serialization information about the fields and properties.</returns>
        /// <exception cref="SerializationException">
        /// Such a field is read-only, which the reader cannot assign; or its name matches another field's when case
        /// is ignored, so the serializer's lookup by name cannot find it.
        /// </exception>
        public static IEnumerable<MyFieldInfo> ResolveSerializerMembers(this Type type)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));
            Contract.EndContractBlock();

            var members = type.ResolveMembers().ToList();
            var typeInfo = type.GetTypeInfo();
            if (typeInfo.IsPrimitive
                || type.HasSupportedParameterizedConstructor()
                || typeInfo.IsDefined(typeof(DataContractAttribute))) return members;

            var written = type.GetAllProperties().Where(p => p.IsFieldOrAutoProp()).ToList();
            var storage = type.GetCompilerGeneratedStorage()
                .Where(f => !written.Any(p => f.IsBackingFieldOf(p)))
                .ToList();
            var readOnly = storage.Where(f => f.IsInitOnly).ToList();
            if (readOnly.Count > 0)
            {
                throw new SerializationException(
                    $"Type '{type}' cannot be serialized: it keeps state in read-only compiler-generated fields "
                    + $"({string.Join(", ", readOnly.Select(f => f.DeclaringType.Name + "." + f.Name))}) that the serializer "
                    + "cannot restore. A C# get-only auto-property has such a field; give it a setter (it may be private "
                    + "or init). F# options and reference unions are not supported by the serializer.");
            }

            var clashes = storage.Where(f => !NameLookupFinds(f)).ToList();
            if (clashes.Count > 0)
            {
                throw new SerializationException(
                    $"Type '{type}' cannot be serialized: the names of its compiler-generated fields "
                    + $"({string.Join(", ", clashes.Select(f => f.DeclaringType.Name + "." + f.Name))}) match another "
                    + "field's name when case is ignored.");
            }

            return members.Concat(storage.Select(f => new MyFieldInfo(f))).ToList();
        }

        /// <summary>
        /// True if looking the field up by name on its declaring type, as the serializer's reader and writer do
        /// (<c>Expression.Field</c>, which ignores case), finds this field.
        /// </summary>
        private static bool NameLookupFinds(FieldInfo field)
        {
            try
            {
                var instance = System.Linq.Expressions.Expression.Default(field.DeclaringType);
                return System.Linq.Expressions.Expression.Field(instance, field.DeclaringType, field.Name).Member.Equals(field);
            }
            catch (AmbiguousMatchException)
            {
                return false;
            }
        }

        /// <summary>
        /// Gets the generated C# backing fields and the generated instance fields of F# records and unions, declared
        /// by the type or its base types.
        /// </summary>
        private static IEnumerable<FieldInfo> GetCompilerGeneratedStorage(this Type type)
        {
            const BindingFlags Flags =
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Instance |
                BindingFlags.DeclaredOnly;
            for (var current = type; current != null; current = current.GetTypeInfo().BaseType)
            {
                var isFSharpRecordOrUnion = current.IsFSharpRecordOrUnion();
                foreach (var field in current.GetTypeInfo().GetFields(Flags)
                    .Where(f => f.IsDefined(typeof(CompilerGeneratedAttribute), false))
                    .Where(f => isFSharpRecordOrUnion || AutoPropertyOf(f) != null)
                    .OrderBy(f => f.Name, StringComparer.Ordinal))
                {
                    yield return field;
                }
            }
        }

        /// <summary>
        /// True if the field stores the property's value: declared by the same type, and named by C#'s
        /// (<c>&lt;P&gt;k__BackingField</c>) or F#'s (<c>P@</c>) convention for a property <c>P</c>.
        /// </summary>
        private static bool IsBackingFieldOf(this FieldInfo field, PropertyInfo property)
            => field.DeclaringType == property.DeclaringType
            && (AutoPropertyOf(field) == property.Name || field.Name == property.Name + "@");

        /// <summary>
        /// True if F# compiled the type as a record or a union: it carries FSharp.Core's
        /// <c>CompilationMappingAttribute</c> whose flags give the kind <c>RecordType</c> or <c>SumType</c>. The
        /// attribute is matched by name, since this assembly does not reference FSharp.Core.
        /// </summary>
        private static bool IsFSharpRecordOrUnion(this Type type)
        {
            const int SumType = 1;
            const int RecordType = 2;
            const int KindMask = 31;
            foreach (var attribute in type.GetTypeInfo().GetCustomAttributesData())
            {
                if (attribute.AttributeType.FullName != "Microsoft.FSharp.Core.CompilationMappingAttribute"
                    || attribute.ConstructorArguments.Count == 0
                    || !(attribute.ConstructorArguments[0].Value is int flags)) continue;
                var kind = flags & KindMask;
                if (kind == SumType || kind == RecordType) return true;
            }

            return false;
        }
    }
}
