// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.ComponentModel;
using System.Linq.Expressions;
using System.Threading;

namespace Microsoft.StreamProcessing.Internal
{
    /// <summary>
    /// Currently for internal use only - do not use directly.
    /// The comparisons of those members of T that are large structs read through a property. Reading such a property
    /// copies the struct into the frame of the method that reads it, and generated code may compare a key in many places
    /// in one method. Each comparison here reads the property in a frame of its own, which is freed when it returns.
    /// </summary>
    /// <typeparam name="T">A type that holds a large struct as a property.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static class PropertyEquality<T>
    {
        private static readonly object Gate = new object();
        private static EqualsByReference[] equals = Array.Empty<EqualsByReference>();
        private static HashByReference[] hashes = Array.Empty<HashByReference>();

        private delegate bool EqualsByReference(in T x, in T y);

        private delegate int HashByReference(in T x);

        /// <summary>
        /// Currently for internal use only - do not use directly.
        /// </summary>
        /// <param name="x">A value.</param>
        /// <param name="y">Another value.</param>
        /// <param name="member">The number Trill gave the member's comparison.</param>
        /// <returns>Whether the member of <paramref name="x"/> and that of <paramref name="y"/> are equal.</returns>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static bool AreEqual(in T x, in T y, int member) => Volatile.Read(ref equals)[member](in x, in y);

        /// <summary>
        /// Currently for internal use only - do not use directly.
        /// </summary>
        /// <param name="x">A value.</param>
        /// <param name="member">The number Trill gave the member's comparison.</param>
        /// <returns>The hash of the member of <paramref name="x"/>.</returns>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static int GetHash(in T x, int member) => Volatile.Read(ref hashes)[member](in x);

        // Compiles one member's comparison, whose parameters are references to T, and returns the number that names it.
        internal static int Add(ParameterExpression x, ParameterExpression y, Expression equalsBody, ParameterExpression a, Expression hashBody)
        {
            var e = Expression.Lambda<EqualsByReference>(EqualityComparerExpressionCache.CopyIfClosedOver(equalsBody, x, y), x, y).Compile();
            var h = Expression.Lambda<HashByReference>(EqualityComparerExpressionCache.CopyIfClosedOver(hashBody, a), a).Compile();
            lock (Gate)
            {
                var n = equals.Length;
                var newEquals = new EqualsByReference[n + 1];
                var newHashes = new HashByReference[n + 1];
                Array.Copy(equals, newEquals, n);
                Array.Copy(hashes, newHashes, n);
                newEquals[n] = e;
                newHashes[n] = h;
                Volatile.Write(ref hashes, newHashes);
                Volatile.Write(ref equals, newEquals);
                return n;
            }
        }
    }
}
