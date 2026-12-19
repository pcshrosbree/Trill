// *********************************************************************
// Copyright (c) 2026 Peter Shrosbree.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

// The gate below keeps one process-wide stack of Config scopes, which is sound only while tests run one at a time.
[assembly: DoNotParallelize]

namespace Microsoft.StreamProcessing
{
    /// <summary>
    /// One process-wide stack of open Config scopes: a scope opened while another is open nests inside it, and any
    /// thread can close a scope.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The stack has no notion of an owner or of an async flow. That is sound because SimpleTesting runs one test at a
    /// time (the assembly declares <c>DoNotParallelize</c>): the scopes open at any moment belong to the running test,
    /// which opens them in its initialize or its body and closes them in its body or its cleanup, possibly on
    /// different threads, as MSTest 4 does. Work a test starts must finish before its cleanup. A scope that is fully
    /// open when the next test using a base class starts is found there (<see cref="CloseLeakedScopes"/>), which
    /// attempts its restore and fails that test, naming where the scope was opened. A scope opened by escaped work
    /// after that check is not detected.
    /// </para>
    /// <para>
    /// The stack is changed under a private lock, held only for those changes, never while an apply or a restore
    /// runs, and every refusal is thrown after the lock is released. The gate never waits for a scope to close. While
    /// a scope's apply or restore runs, no other scope is admitted: an open from inside those callbacks, or from
    /// another thread meanwhile, is refused. Under the lock, a repeated close of a scope that is closing or closed does
    /// nothing, including when a scope outside it has closed it; as a defensive check, a close of a scope marked open
    /// that is missing from the stack is refused. Closing a scope that has open scopes inside it restores them first,
    /// innermost first, then itself, then throws. Every restore is attempted even if one throws; a restore that throws
    /// may leave its setting changed.
    /// </para>
    /// </remarks>
    internal static class ConfigGate
    {
        private static readonly object StateLock = new object();
        private static Scope innermost;

        private enum ScopeState
        {
            Applying,
            Open,
            Closing,
            Closed,
        }

        /// <summary>
        /// Gets or sets an action that runs at the start of every close, before the stack is read; null except in a
        /// test that makes one thread pause there while another changes the stack.
        /// </summary>
        internal static Action BeforeCloseForTest { get; set; }

        /// <summary>
        /// Opens a scope: pushes it, runs <paramref name="apply"/>, and returns the scope, whose Dispose runs
        /// <paramref name="restore"/>. If <paramref name="apply"/> throws, the scope is popped again and the exception
        /// propagates; undoing a partial apply is the caller's job.
        /// </summary>
        /// <exception cref="InvalidOperationException">The innermost scope's apply or restore is running.</exception>
        internal static IDisposable Enter(Action apply, Action restore, string site)
        {
            Scope scope = null;
            Exception refusal = null;
            lock (StateLock)
            {
                if (innermost != null && innermost.State != ScopeState.Open)
                {
                    refusal = new InvalidOperationException(
                        "Config scope refused at " + site + ": the scope opened at " + innermost.Site + " is "
                        + innermost.State + ". A scope cannot be opened from inside an apply or a restore, or while one runs.");
                }
                else
                {
                    scope = new Scope(innermost, restore, site);
                    innermost = scope;
                }
            }

            // Every refusal is thrown after the lock is released: a caller's exception filter runs before the lock's
            // finally would, and must not run while the lock is held.
            if (refusal != null)
            {
                throw refusal;
            }

            try
            {
                apply();
            }
            catch
            {
                lock (StateLock)
                {
                    scope.State = ScopeState.Closed;
                    innermost = scope.Parent;
                }

                throw;
            }

            lock (StateLock)
            {
                scope.State = ScopeState.Open;
            }

            return scope;
        }

        /// <summary>
        /// Does nothing if the stack is empty. If a scope is applying or closing, throws without changing the stack.
        /// Otherwise attempts every restore, innermost first, closes all the scopes and throws, naming where each was
        /// opened. The test base classes call this before opening their own scope, so a scope leaked by an earlier
        /// test fails the next test instead of silently holding its changes.
        /// </summary>
        /// <exception cref="InvalidOperationException">Scopes were open, or one is still applying or closing.</exception>
        internal static void CloseLeakedScopes(string when)
        {
            List<Scope> chain;
            Exception refusal;
            lock (StateLock)
            {
                if (innermost == null)
                {
                    return;
                }

                refusal = Take(innermost, null, "leaked scopes", out chain);
            }

            if (refusal != null)
            {
                throw refusal;
            }

            var errors = RestoreAll(chain);
            Pop(chain, null);
            throw new InvalidOperationException(
                "Config scopes left open by an earlier test were found " + when + ", opened at "
                + string.Join(", ", chain.Select(s => s.Site)) + ". A restore was attempted for each.",
                errors.Count == 0 ? null : new AggregateException(errors));
        }

        private static void Close(Scope scope)
        {
            BeforeCloseForTest?.Invoke();
            List<Scope> chain;
            Exception refusal;
            lock (StateLock)
            {
                if (scope.State != ScopeState.Open)
                {
                    return;
                }

                refusal = Take(innermost, scope, "the scope opened at " + scope.Site, out chain);
            }

            if (refusal != null)
            {
                throw refusal;
            }

            var errors = RestoreAll(chain);
            Pop(chain, scope.Parent);
            if (chain.Count > 1)
            {
                errors.Add(new InvalidOperationException(
                    "The Config scope opened at " + scope.Site + " was closed before the scopes opened inside it, at "
                    + string.Join(", ", chain.Take(chain.Count - 1).Select(s => s.Site)) + ". A restore was attempted for each."));
            }

            if (errors.Count == 1 && chain.Count > 1)
            {
                throw errors[0];
            }

            if (errors.Count > 0)
            {
                throw new AggregateException("Closing the Config scope opened at " + scope.Site + " failed; every restore was attempted.", errors);
            }
        }

        // Under StateLock: sets chain to the scopes from top down to and including last (or to the bottom if last is
        // null), marked Closing, and returns null. Returns the refusal instead, changing nothing, if one of them is not
        // open or last is not on the stack; the caller throws it after releasing the lock.
        private static Exception Take(Scope top, Scope last, string what, out List<Scope> chain)
        {
            chain = new List<Scope>();
            for (var s = top; s != null; s = s.Parent)
            {
                if (s.State != ScopeState.Open)
                {
                    return new InvalidOperationException(
                        "Cannot close " + what + ": the scope opened at " + s.Site + " is " + s.State + ".");
                }

                chain.Add(s);
                if (s == last)
                {
                    break;
                }
            }

            if (last != null && (chain.Count == 0 || chain[chain.Count - 1] != last))
            {
                return new InvalidOperationException("Cannot close " + what + ": it is not on the stack of open scopes.");
            }

            foreach (var s in chain)
            {
                s.State = ScopeState.Closing;
            }

            return null;
        }

        private static List<Exception> RestoreAll(List<Scope> chain)
        {
            var errors = new List<Exception>();
            foreach (var s in chain)
            {
                try
                {
                    s.RunRestore();
                }
                catch (Exception e)
                {
                    errors.Add(e);
                }
            }

            return errors;
        }

        private static void Pop(List<Scope> chain, Scope newTop)
        {
            lock (StateLock)
            {
                foreach (var s in chain)
                {
                    s.State = ScopeState.Closed;
                }

                innermost = newTop;
            }
        }

        private sealed class Scope : IDisposable
        {
            private readonly Action restore;

            public Scope(Scope parent, Action restore, string site)
            {
                this.Parent = parent;
                this.restore = restore;
                this.Site = site;
                this.State = ScopeState.Applying;
            }

            public Scope Parent { get; }

            public string Site { get; }

            // Read and written only under StateLock.
            public ScopeState State { get; set; }

            public void RunRestore() => this.restore();

            public void Dispose() => Close(this);
        }
    }
}
