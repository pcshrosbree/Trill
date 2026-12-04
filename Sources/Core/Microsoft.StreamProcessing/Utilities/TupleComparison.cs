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
    public static class TupleComparison<T>
    {
        private static readonly Comparison<T> Compiled = TupleComparisonSource<T>.Source().Compile();

        /// <summary>
        /// Currently for internal use only - do not use directly.
        /// </summary>
        /// <param name="x">A value.</param>
        /// <param name="y">Another value.</param>
        /// <returns>Negative, zero or positive, as <paramref name="x"/> sorts before, with or after <paramref name="y"/>.</returns>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static int Compare(T x, T y) => Compiled(x, y);
    }

    /// <summary>
    /// The comparison that <see cref="TupleComparison{T}"/> compiles, set when Trill chooses the tuple type's default
    /// comparison, before any code can call <see cref="TupleComparison{T}.Compare(T, T)"/>.
    /// </summary>
    internal static class TupleComparisonSource<T>
    {
        internal static Func<Expression<Comparison<T>>> Source;
    }
}
