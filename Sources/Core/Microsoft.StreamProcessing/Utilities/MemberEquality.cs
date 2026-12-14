// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System.ComponentModel;
using System.Linq.Expressions;

namespace Microsoft.StreamProcessing.Internal
{
    /// <summary>
    /// Currently for internal use only - do not use directly.
    /// The default equality and hash of a type that Trill compares by its members, compiled once per type. A comparer
    /// that holds a member of such a type calls these functions instead of holding a copy of the member's comparison.
    /// They take their arguments by reference, so a struct of any size is never copied to call them.
    /// </summary>
    /// <typeparam name="T">A class or struct that Trill compares by its members.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static class MemberEquality<T>
    {
        private static readonly EqualsByReference CompiledEquals = CompileEquals();
        private static readonly HashByReference CompiledHash = CompileHash();

        private delegate bool EqualsByReference(in T x, in T y);

        private delegate int HashByReference(in T x);

        /// <summary>
        /// Currently for internal use only - do not use directly.
        /// </summary>
        /// <param name="x">A value.</param>
        /// <param name="y">Another value.</param>
        /// <returns>Whether <paramref name="x"/> and <paramref name="y"/> are equal.</returns>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static bool AreEqual(in T x, in T y) => CompiledEquals(in x, in y);

        /// <summary>
        /// Currently for internal use only - do not use directly.
        /// </summary>
        /// <param name="x">A value.</param>
        /// <returns>The hash of <paramref name="x"/>.</returns>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static int GetHash(in T x) => CompiledHash(in x);

        // T's default comparison, its parameters made references to T.
        private static EqualsByReference CompileEquals()
        {
            var x = Expression.Parameter(typeof(T).MakeByRefType(), "x");
            var y = Expression.Parameter(typeof(T).MakeByRefType(), "y");
            var body = EqualityComparerExpressionCache.CopyIfClosedOver(EqualityComparerExpression<T>.Default.GetEqualsExpr().ReplaceParametersInBody(x, y), x, y);
            return Expression.Lambda<EqualsByReference>(body, x, y).Compile();
        }

        private static HashByReference CompileHash()
        {
            var x = Expression.Parameter(typeof(T).MakeByRefType(), "x");
            var body = EqualityComparerExpressionCache.CopyIfClosedOver(EqualityComparerExpression<T>.Default.GetGetHashCodeExpr().ReplaceParametersInBody(x), x);
            return Expression.Lambda<HashByReference>(body, x).Compile();
        }
    }
}
