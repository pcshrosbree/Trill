// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Microsoft.StreamProcessing.Internal
{
    /// <summary>
    /// Currently for internal use only - do not use directly.
    /// The ordered combination of member hashes behind the default hash of a tuple. Every function is a pure function
    /// of its arguments, so equal inputs give equal results in every process.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static class HashMix
    {
        private const ulong Seed = 0x517CC1B727220A95UL;

        private const ulong Multiplier = 0x9E3779B97F4A7C15UL;

        private static readonly MethodInfo StartMethod = typeof(HashMix).GetMethod(nameof(Start));
        private static readonly MethodInfo StepMethod = typeof(HashMix).GetMethod(nameof(Step));
        private static readonly MethodInfo FinishMethod = typeof(HashMix).GetMethod(nameof(Finish));
        private static readonly MethodInfo CombineMethod = typeof(HashMix).GetMethod(nameof(Combine));

        /// <summary>
        /// Currently for internal use only - do not use directly.
        /// Combines the hashes of two members. The result depends on the order.
        /// </summary>
        /// <param name="first">The hash of the first member.</param>
        /// <param name="second">The hash of the second member.</param>
        /// <returns>The combined hash.</returns>
        [EditorBrowsable(EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Combine(int first, int second) => unchecked((int)Fmix64(((ulong)(uint)first << 32) | (uint)second));

        /// <summary>
        /// Currently for internal use only - do not use directly.
        /// The 64-bit finalizer of MurmurHash3: a bijection in which every input bit affects every output bit.
        /// </summary>
        /// <param name="k">The value to mix.</param>
        /// <returns>The mixed value.</returns>
        [EditorBrowsable(EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong Fmix64(ulong k)
        {
            unchecked
            {
                k ^= k >> 33;
                k *= 0xFF51AFD7ED558CCDUL;
                k ^= k >> 33;
                k *= 0xC4CEB9FE1A85EC53UL;
                k ^= k >> 33;
                return k;
            }
        }

        /// <summary>
        /// Currently for internal use only - do not use directly.
        /// Starts an accumulation with the hash of the first of three or more members.
        /// </summary>
        /// <param name="hash">The hash of the first member.</param>
        /// <returns>The accumulator.</returns>
        [EditorBrowsable(EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong Start(int hash) => Step(Seed, hash);

        /// <summary>
        /// Currently for internal use only - do not use directly.
        /// Adds the hash of the next member to an accumulation.
        /// </summary>
        /// <param name="acc">The accumulator so far.</param>
        /// <param name="hash">The hash of the next member.</param>
        /// <returns>The accumulator.</returns>
        [EditorBrowsable(EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ulong Step(ulong acc, int hash) => unchecked((acc ^ (uint)hash) * Multiplier);

        /// <summary>
        /// Currently for internal use only - do not use directly.
        /// Finishes an accumulation: mixes it and returns the low 32 bits.
        /// </summary>
        /// <param name="acc">The accumulator.</param>
        /// <returns>The hash.</returns>
        [EditorBrowsable(EditorBrowsableState.Never)]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Finish(ulong acc) => unchecked((int)Fmix64(acc));

        /// <summary>
        /// Builds the expression that combines the hashes of a value's members, in the order given: one member gives its
        /// own hash, two are packed and mixed, three or more are accumulated.
        /// </summary>
        /// <param name="hashes">One expression of type <see cref="int"/> for each member.</param>
        /// <returns>An expression of type <see cref="int"/>.</returns>
        internal static Expression CombineMemberHashes(IReadOnlyList<Expression> hashes)
        {
            if (hashes.Count == 1) return hashes[0];
            if (hashes.Count == 2) return Expression.Call(CombineMethod, hashes[0], hashes[1]);
            Expression acc = Expression.Call(StartMethod, hashes[0]);
            for (int i = 1; i < hashes.Count; i++) acc = Expression.Call(StepMethod, acc, hashes[i]);
            return Expression.Call(FinishMethod, acc);
        }
    }
}
