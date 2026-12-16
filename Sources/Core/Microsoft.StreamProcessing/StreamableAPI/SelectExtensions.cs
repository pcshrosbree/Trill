// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace Microsoft.StreamProcessing
{
    /// <summary>
    /// Static class for transformations to Streamables
    /// </summary>
    public static partial class Streamable
    {
        /// <summary>
        /// Performs a project over a streamable.
        /// </summary>
        /// <param name="source">Source streamable for the operation.</param>
        /// <param name="selector">Expression over Payload that returns the new Payload.</param>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="selector"/> is
        /// null.</exception>
        public static IStreamable<TKey, TResult> Select<TKey, TPayload, TResult>(
            this IStreamable<TKey, TPayload> source,
            Expression<Func<TPayload, TResult>> selector)
        {
            Invariant.IsNotNull(source, nameof(source));
            Invariant.IsNotNull(selector, nameof(selector));

            selector = selector.InlineCapturedValues();

            return source is IFusibleStreamable<TKey, TPayload> s && s.CanFuseSelect(selector, false, false)
                ? s.FuseSelect(selector)
                : (IStreamable<TKey, TResult>)new SelectStreamable<TKey, TPayload, TResult>(source, selector);
        }

        /// <summary>
        /// Performs a project over a streamable.
        /// </summary>
        /// <param name="source">Source streamable for the operation.</param>
        /// <param name="selector">Expression over StartTime and Payload that returns the new Payload.</param>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="selector"/> is
        /// null.</exception>
        public static IStreamable<TKey, TResult> Select<TKey, TPayload, TResult>(
            this IStreamable<TKey, TPayload> source,
            Expression<Func<long, TPayload, TResult>> selector)
        {
            Invariant.IsNotNull(source, nameof(source));
            Invariant.IsNotNull(selector, nameof(selector));

            selector = selector.InlineCapturedValues();

            return source is IFusibleStreamable<TKey, TPayload> s && s.CanFuseSelect(selector, true, false)
                ? s.FuseSelect(selector)
                : (IStreamable<TKey, TResult>)new SelectStreamable<TKey, TPayload, TResult>(source, selector, hasStartEdge: true);
        }

        /// <summary>
        /// Performs a project over a streamable, relative to the grouping key.
        /// </summary>
        /// <param name="source">Source streamable for the operation.</param>
        /// <param name="selector">Expression over Key and Payload, that returns the new Payload.</param>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="selector"/> is
        /// null.</exception>
        public static IStreamable<TKey, TResult> SelectByKey<TKey, TPayload, TResult>(
            this IStreamable<TKey, TPayload> source,
            Expression<Func<TKey, TPayload, TResult>> selector)
        {
            Invariant.IsNotNull(source, nameof(source));
            Invariant.IsNotNull(selector, nameof(selector));

            selector = selector.InlineCapturedValues();

            return source is IFusibleStreamable<TKey, TPayload> s && s.CanFuseSelect(selector, false, true)
                ? s.FuseSelectWithKey(selector)
                : (IStreamable<TKey, TResult>)new SelectStreamable<TKey, TPayload, TResult>(source, selector, hasKey: true);
        }

        /// <summary>
        /// Performs a project over a streamable, relative to the grouping key.
        /// </summary>
        /// <param name="source">Source streamable for the operation.</param>
        /// <param name="selector">Expression over StartTime, Key, and Payload, that returns the new Payload.</param>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="selector"/> is
        /// null.</exception>
        public static IStreamable<TKey, TResult> SelectByKey<TKey, TPayload, TResult>(
            this IStreamable<TKey, TPayload> source,
            Expression<Func<long, TKey, TPayload, TResult>> selector)
        {
            Invariant.IsNotNull(source, nameof(source));
            Invariant.IsNotNull(selector, nameof(selector));

            selector = selector.InlineCapturedValues();

            return source is IFusibleStreamable<TKey, TPayload> s && s.CanFuseSelect(selector, true, true)
                ? s.FuseSelectWithKey(selector)
                : (IStreamable<TKey, TResult>)new SelectStreamable<TKey, TPayload, TResult>(source, selector, hasStartEdge: true, hasKey: true);
        }

        /// <summary>
        /// Gives a stream whose payloads have the new type <typeparamref name="TNew"/>, with the grouping key type
        /// unchanged. Its expressions take the old payload or no argument. None receives the event's start time or
        /// grouping key as an argument.
        /// </summary>
        /// <remarks>
        /// In this version, for example, when <paramref name="newColumnFormulas"/> has a single entry naming an <c>int</c>
        /// field that only <typeparamref name="TNew"/> has, with an <c>int</c> formula, that field gets the formula's
        /// value for the old payload, and the public fields that the two types share by name, each with the same type in
        /// both, are copied from the old payload.
        /// <para>In this version, no numeric or string conversion is applied to a value bound to a member of
        /// <typeparamref name="TNew"/> (#317). An <c>int</c> expression for a <c>long</c> member throws
        /// <see cref="ArgumentException"/>, and so does an <c>int</c> field of <typeparamref name="TOld"/> copied to a
        /// <c>long</c> field of the same name.</para>
        /// <para>In this version, a key ending in <c>*</c> matches every member name that begins with the rest of the
        /// key (#324). Such a key does not stop a member that <typeparamref name="TOld"/> and
        /// <typeparamref name="TNew"/> share from being copied, even when the key matches it.</para>
        /// </remarks>
        /// <typeparam name="TKey">Type of (mapping) key in the stream</typeparam>
        /// <typeparam name="TOld">Type of the old payload</typeparam>
        /// <typeparam name="TNew">Type of the new payload</typeparam>
        /// <param name="source">Source streamable for the operation.</param>
        /// <param name="initializer">An expression with no arguments that returns a <typeparamref name="TNew"/>. It must be a constructor call alone, with no object initializer, such as <c>() =&gt; new Reading()</c></param>
        /// <param name="newColumnFormulas">Expressions over the old payload, keyed by string. Each key must match
        /// exactly one public member of <typeparamref name="TNew"/>, a field or a property with a setter, and the type
        /// of its expression's body, ignoring a conversion to <see cref="object"/>, must be assignable to that member's
        /// type.</param>
        /// <returns>A stream with the same grouping key type and the payload type <typeparamref name="TNew"/></returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="initializer"/> is
        /// null.</exception>
        /// <exception cref="ArgumentException"><paramref name="initializer"/> is not a constructor call
        /// alone.</exception>
        /// <exception cref="ArgumentException">A key of <paramref name="newColumnFormulas"/> matches no public member
        /// of <typeparamref name="TNew"/>, or matches one that is not a field or a property with a setter; or the type
        /// of its expression's body, ignoring a conversion to <see cref="object"/>, cannot be assigned to the member's
        /// type, since no numeric or string conversion is applied.</exception>
        /// <exception cref="InvalidOperationException">A key of <paramref name="newColumnFormulas"/> matches more than
        /// one public member of <typeparamref name="TNew"/>, as the name of an overloaded method does.</exception>
        /// <exception cref="ArgumentException"><typeparamref name="TOld"/> and <typeparamref name="TNew"/> share the
        /// name of a public instance field or property, not an indexer, and that name is not itself a key of
        /// <paramref name="newColumnFormulas"/>, and in <typeparamref name="TNew"/> it is a property with no setter, or
        /// its type in <typeparamref name="TOld"/> cannot be assigned to its type in <typeparamref name="TNew"/>, since
        /// no numeric or string conversion is applied.</exception>
        public static IStreamable<TKey, TNew> Select<TKey, TOld, TNew>(
            this IStreamable<TKey, TOld> source,
            Expression<Func<TNew>> initializer,
            IDictionary<string, Expression<Func<TOld, object>>> newColumnFormulas = null) where TNew : new()
        {
            Invariant.IsNotNull(source, nameof(source));
            Invariant.IsNotNull(initializer, nameof(initializer));

            // Validate that the dictionary parameter references proper fields
            if (newColumnFormulas == null) newColumnFormulas = new Dictionary<string, Expression<Func<TOld, object>>>();
            Type newType = typeof(TNew);
            foreach (var pair in newColumnFormulas)
            {
                if (newType.GetTypeInfo().GetMember(pair.Key).Length == 0) throw new ArgumentException("Dictionary keys must refer to valid members of the destination type", nameof(newColumnFormulas));
            }

            if (!(initializer.Body is NewExpression newExpression)) throw new ArgumentException("Initializer must return a constructor expression.", nameof(initializer));

            return source.Select(CreateAdjustColumnsExpression<TOld, TNew>(
                newColumnFormulas.ToDictionary(o => o.Key, o => (LambdaExpression)o.Value),
                newExpression));
        }

        /// <summary>
        /// Gives a stream whose payloads have the new type <typeparamref name="TNew"/>, with the grouping key type
        /// unchanged. <paramref name="initializer"/> takes no arguments. <paramref name="fieldInitializer1"/> takes
        /// the old payload. Neither receives the event's start time or grouping key as an argument.
        /// </summary>
        /// <remarks>
        /// In this version, for example, when <paramref name="fieldSelector1"/> selects an <c>int</c> field that only
        /// <typeparamref name="TNew"/> has and <paramref name="fieldInitializer1"/> gives an <c>int</c>, that field
        /// gets its value for the old payload, and the other public fields that the two types share by name, each with
        /// the same type in both, are copied from the old payload.
        /// <para>In this version, only the last member name of <paramref name="fieldSelector1"/> is used (#306). With
        /// <c>n =&gt; n.Inner.Twice</c>, the field or property of <typeparamref name="TNew"/> named <c>Twice</c> is
        /// set, not <c>Inner.Twice</c>, and if <typeparamref name="TNew"/> has no public member of that name,
        /// <see cref="InvalidOperationException"/> is thrown.</para>
        /// <para>In this version, no numeric or string conversion is applied to a value bound to a member of
        /// <typeparamref name="TNew"/> (#317). An <c>int</c> field of <typeparamref name="TOld"/> copied to a
        /// <c>long</c> field of the same name throws <see cref="ArgumentException"/>.</para>
        /// </remarks>
        /// <typeparam name="TKey">Type of (mapping) key in the stream</typeparam>
        /// <typeparam name="TOld">Type of the old payload</typeparam>
        /// <typeparam name="TNew">Type of the new payload</typeparam>
        /// <typeparam name="TField1">Type of the field and of its expression's result</typeparam>
        /// <param name="source">Source streamable for the operation.</param>
        /// <param name="initializer">An expression with no arguments that returns a <typeparamref name="TNew"/>. It must be a constructor call alone, with no object initializer, such as <c>() =&gt; new Reading()</c></param>
        /// <param name="fieldSelector1">An expression whose body is a member access, such as <c>n =&gt; n.Twice</c>.
        /// The name of its last member must match exactly one public member of <typeparamref name="TNew"/>, a field or
        /// a property with a setter.</param>
        /// <param name="fieldInitializer1">An expression over the old payload. The type of its body, ignoring a
        /// conversion to <see cref="object"/>, must be assignable to the type of the member of
        /// <typeparamref name="TNew"/> with the name of the last member in <paramref name="fieldSelector1"/>.</param>
        /// <returns>A stream with the same grouping key type and the payload type <typeparamref name="TNew"/></returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="initializer"/> is
        /// null.</exception>
        /// <exception cref="ArgumentException"><paramref name="initializer"/> is not a constructor call
        /// alone.</exception>
        /// <exception cref="ArgumentException">The body of <paramref name="fieldSelector1"/> is not a member access, or
        /// the member of <typeparamref name="TNew"/> with the name of the last member in
        /// <paramref name="fieldSelector1"/> is not a field or a property with a setter.</exception>
        /// <exception cref="InvalidOperationException"><typeparamref name="TNew"/> has no public member, or more than
        /// one, with the name of the last member in <paramref name="fieldSelector1"/>.</exception>
        /// <exception cref="ArgumentException">The type of the body of <paramref name="fieldInitializer1"/>, ignoring a
        /// conversion to <see cref="object"/>, cannot be assigned to the type of the member of
        /// <typeparamref name="TNew"/> with the name of the last member in <paramref name="fieldSelector1"/>, since no
        /// numeric or string conversion is applied.</exception>
        /// <exception cref="ArgumentException"><typeparamref name="TOld"/> and <typeparamref name="TNew"/> share the
        /// name of a public instance field or property, not an indexer, that <paramref name="fieldSelector1"/> does not
        /// select, and in <typeparamref name="TNew"/> it is a property with no setter, or its type in
        /// <typeparamref name="TOld"/> cannot be assigned to its type in <typeparamref name="TNew"/>, since no numeric
        /// or string conversion is applied.</exception>
        public static IStreamable<TKey, TNew> Select<TKey, TOld, TNew, TField1>(
            this IStreamable<TKey, TOld> source,
            Expression<Func<TNew>> initializer,
            Expression<Func<TNew, TField1>> fieldSelector1,
            Expression<Func<TOld, TField1>> fieldInitializer1) where TNew : new()
        {
            Invariant.IsNotNull(source, nameof(source));
            Invariant.IsNotNull(initializer, nameof(initializer));

            // Validate that the field selector formulas are actually selector expressions
            if (fieldSelector1.Body.NodeType != ExpressionType.MemberAccess)
                throw new ArgumentException("Unable to determine destination field name from selector expression - expected a member selection expression.", nameof(fieldSelector1));

            if (!(initializer.Body is NewExpression newExpression)) throw new ArgumentException("Initializer must return a constructor expression.", nameof(initializer));

            return source.Select(CreateAdjustColumnsExpression<TOld, TNew>(
                new Dictionary<string, LambdaExpression>
                {
                    { ((MemberExpression)(fieldSelector1.Body)).Member.Name, fieldInitializer1 },
                },
                newExpression));
        }

        /// <summary>
        ///
        /// </summary>
        /// <remarks>
        /// <para>In this version, only the last member name of <paramref name="fieldSelector1"/> and of
        /// <paramref name="fieldSelector2"/> is used (#306). With <c>n =&gt; n.Inner.Twice</c>, the field or property
        /// of <typeparamref name="TNew"/> named <c>Twice</c> is set, not <c>Inner.Twice</c>, and if
        /// <typeparamref name="TNew"/> has no public member of that name, <see cref="InvalidOperationException"/> is
        /// thrown.</para>
        /// <para>In this version, no numeric or string conversion is applied to a value bound to a member of
        /// <typeparamref name="TNew"/> (#317). An <c>int</c> field of <typeparamref name="TOld"/> copied to a
        /// <c>long</c> field of the same name throws <see cref="ArgumentException"/>.</para>
        /// </remarks>
        /// <typeparam name="TKey"></typeparam>
        /// <typeparam name="TOld"></typeparam>
        /// <typeparam name="TNew"></typeparam>
        /// <typeparam name="TField1"></typeparam>
        /// <typeparam name="TField2"></typeparam>
        /// <param name="source"></param>
        /// <param name="initializer">It must be a constructor call alone, with no object initializer, such as
        /// <c>() =&gt; new Reading()</c></param>
        /// <param name="fieldSelector1">Its body must be a member access. The name of its last member must match
        /// exactly one public member of <typeparamref name="TNew"/>, a field or a property with a setter.</param>
        /// <param name="fieldInitializer1">The type of its body, ignoring a conversion to <see cref="object"/>, must be
        /// assignable to the type of the member of <typeparamref name="TNew"/> with the name of the last member in
        /// <paramref name="fieldSelector1"/>.</param>
        /// <param name="fieldSelector2">Its body must be a member access. The name of its last member must match
        /// exactly one public member of <typeparamref name="TNew"/>, a field or a property with a setter, and differ
        /// from the name of the last member in <paramref name="fieldSelector1"/>.</param>
        /// <param name="fieldInitializer2">The type of its body, ignoring a conversion to <see cref="object"/>, must be
        /// assignable to the type of the member of <typeparamref name="TNew"/> with the name of the last member in
        /// <paramref name="fieldSelector2"/>.</param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="initializer"/> is
        /// null.</exception>
        /// <exception cref="ArgumentException"><paramref name="initializer"/> is not a constructor call
        /// alone.</exception>
        /// <exception cref="ArgumentException">The body of <paramref name="fieldSelector1"/> is not a member access, or
        /// the member of <typeparamref name="TNew"/> with the name of the last member in
        /// <paramref name="fieldSelector1"/> is not a field or a property with a setter.</exception>
        /// <exception cref="ArgumentException">The body of <paramref name="fieldSelector2"/> is not a member access, or
        /// the member of <typeparamref name="TNew"/> with the name of the last member in
        /// <paramref name="fieldSelector2"/> is not a field or a property with a setter; or the last member in
        /// <paramref name="fieldSelector2"/> has the same name as the last member in
        /// <paramref name="fieldSelector1"/>.</exception>
        /// <exception cref="InvalidOperationException"><typeparamref name="TNew"/> has no public member, or more than
        /// one, with the name of the last member in <paramref name="fieldSelector1"/> or in
        /// <paramref name="fieldSelector2"/>.</exception>
        /// <exception cref="ArgumentException">The type of the body of <paramref name="fieldInitializer1"/>, ignoring a
        /// conversion to <see cref="object"/>, cannot be assigned to the type of the member of
        /// <typeparamref name="TNew"/> with the name of the last member in <paramref name="fieldSelector1"/>, since no
        /// numeric or string conversion is applied.</exception>
        /// <exception cref="ArgumentException">The type of the body of <paramref name="fieldInitializer2"/>, ignoring a
        /// conversion to <see cref="object"/>, cannot be assigned to the type of the member of
        /// <typeparamref name="TNew"/> with the name of the last member in <paramref name="fieldSelector2"/>, since no
        /// numeric or string conversion is applied.</exception>
        /// <exception cref="ArgumentException"><typeparamref name="TOld"/> and <typeparamref name="TNew"/> share the
        /// name of a public instance field or property, not an indexer, that neither field selector selects, and in
        /// <typeparamref name="TNew"/> it is a property with no setter, or its type in <typeparamref name="TOld"/>
        /// cannot be assigned to its type in <typeparamref name="TNew"/>, since no numeric or string conversion is
        /// applied.</exception>
        public static IStreamable<TKey, TNew> Select<TKey, TOld, TNew, TField1, TField2>(
            this IStreamable<TKey, TOld> source,
            Expression<Func<TNew>> initializer,
            Expression<Func<TNew, TField1>> fieldSelector1,
            Expression<Func<TOld, TField1>> fieldInitializer1,
            Expression<Func<TNew, TField2>> fieldSelector2,
            Expression<Func<TOld, TField2>> fieldInitializer2) where TNew : new()
        {
            Invariant.IsNotNull(source, nameof(source));
            Invariant.IsNotNull(initializer, nameof(initializer));

            // Validate that the field selector formulas are actually selector expressions
            if (fieldSelector1.Body.NodeType != ExpressionType.MemberAccess)
                throw new ArgumentException("Unable to determine destination field name from selector expression - expected a member selection expression.", nameof(fieldSelector1));
            if (fieldSelector2.Body.NodeType != ExpressionType.MemberAccess)
                throw new ArgumentException("Unable to determine destination field name from selector expression - expected a member selection expression.", nameof(fieldSelector2));

            if (!(initializer.Body is NewExpression newExpression)) throw new ArgumentException("Initializer must return a constructor expression.", nameof(initializer));

            return source.Select(CreateAdjustColumnsExpression<TOld, TNew>(
                new Dictionary<string, LambdaExpression>
                {
                    { ((MemberExpression)(fieldSelector1.Body)).Member.Name, fieldInitializer1 },
                    { ((MemberExpression)(fieldSelector2.Body)).Member.Name, fieldInitializer2 },
                },
                newExpression));
        }

        private static Expression<Func<TOld, TNew>> CreateAdjustColumnsExpression<TOld, TNew>(
            IDictionary<string, LambdaExpression> newColumnFormulas,
            NewExpression newExpression) where TNew : new()
        {
            Type oldType = typeof(TOld);
            Type newType = typeof(TNew);

            var inputParameter = Expression.Parameter(oldType, "input");

            var oldPublicFields =
                oldType.GetTypeInfo().GetFields(BindingFlags.Public | BindingFlags.Instance).Select(o => o.Name)
                .Union(
                oldType.GetTypeInfo().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.GetIndexParameters().Length == 0).Select(o => o.Name));

            var newPublicFields =
                newType.GetTypeInfo().GetFields(BindingFlags.Public | BindingFlags.Instance).Select(o => o.Name)
                .Union(
                newType.GetTypeInfo().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.GetIndexParameters().Length == 0).Select(o => o.Name));

            var fieldsInCommon = oldPublicFields.Intersect(newPublicFields).Except(newColumnFormulas.Keys);

            var commonFieldAssignments = fieldsInCommon.Select(
                o => BindConverted(newType.GetTypeInfo().GetMember(o).Single(), Expression.PropertyOrField(inputParameter, o)));

            var newFieldAssignments = newColumnFormulas.Select(
                o => BindConverted(newType.GetTypeInfo().GetMember(o.Key).Single(), o.Value.RemoveCastToObject().ReplaceParametersInBody(inputParameter)));

            var member = Expression.MemberInit(newExpression, commonFieldAssignments.Concat(newFieldAssignments).ToArray());
            var lambda = Expression.Lambda<Func<TOld, TNew>>(member, new ParameterExpression[] { inputParameter });
            return lambda;
        }

        // Expression.Bind accepts a value-type expression for an object, interface or nullable member, but the compiled
        // assignment then stores the value without boxing or wrapping it. The conversion boxes or wraps it.
        // The conversion is added wherever the member's type can hold the value's type and is not the same type, so a
        // reference bound to a base type or an interface, such as a string bound to an object member, gets one too; it
        // changes no value. Where the member's type cannot hold the value's type, Expression.Bind throws as before.
        // Pivot's aggregate and key binds and Unpivot's key binds use it too.
        private static MemberAssignment BindConverted(MemberInfo member, Expression value)
        {
            var memberType = member is FieldInfo field ? field.FieldType : (member as PropertyInfo)?.PropertyType;
            return Expression.Bind(member, memberType != null && value.Type != memberType && memberType.IsAssignableFrom(value.Type) ? Expression.Convert(value, memberType) : value);
        }
    }
}