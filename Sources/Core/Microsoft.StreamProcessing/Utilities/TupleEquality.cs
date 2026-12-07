// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.ComponentModel;
using System.Linq.Expressions;

namespace Microsoft.StreamProcessing.Internal
{
    /// <summary>
    /// Currently for internal use only - do not use directly.
    /// </summary>
    /// <typeparam name="T">A ValueTuple or System.Tuple type, or a Nullable of a ValueTuple type.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static class TupleEquality<T>
    {
        private static readonly Func<T, T, bool> CompiledEquals = TupleEqualitySource<T>.EqualsExpression.Compile();
        private static readonly Func<T, int> CompiledHash = TupleEqualitySource<T>.HashExpression.Compile();

        /// <summary>
        /// Currently for internal use only - do not use directly.
        /// </summary>
        /// <param name="x">A value.</param>
        /// <param name="y">Another value.</param>
        /// <returns>Whether <paramref name="x"/> and <paramref name="y"/> are equal.</returns>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static bool AreEqual(T x, T y) => CompiledEquals(x, y);

        /// <summary>
        /// Currently for internal use only - do not use directly.
        /// </summary>
        /// <param name="x">A value.</param>
        /// <returns>The hash of <paramref name="x"/>.</returns>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static int GetHash(T x) => CompiledHash(x);
    }

    /// <summary>
    /// The equality and hash that <see cref="TupleEquality{T}"/> compiles, set when Trill chooses the tuple type's default
    /// equality comparer, before engine code calls <see cref="TupleEquality{T}.AreEqual(T, T)"/> or
    /// <see cref="TupleEquality{T}.GetHash(T)"/>.
    /// </summary>
    internal static class TupleEqualitySource<T>
    {
        internal static Expression<Func<T, T, bool>> EqualsExpression;
        internal static Expression<Func<T, int>> HashExpression;
    }
}
