// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // A struct key that holds an anonymous object: C# cannot give a non-generic struct a field of anonymous type.
    public struct AnonymousKeyHolder<T>
    {
        public T M;
    }

    public static class AnonymousKeyHolder
    {
        public static AnonymousKeyHolder<T> Of<T>(T m) => new AnonymousKeyHolder<T> { M = m };
    }

    // The same with 64 more int fields: past 64 member comparisons a comparer may call a member's comparer instead of
    // inlining it, and an anonymous type's comparer is still inlined.
    public struct WideAnonymousKeyHolder<T>
    {
        public T M;
        public int F00;
        public int F01;
        public int F02;
        public int F03;
        public int F04;
        public int F05;
        public int F06;
        public int F07;
        public int F08;
        public int F09;
        public int F10;
        public int F11;
        public int F12;
        public int F13;
        public int F14;
        public int F15;
        public int F16;
        public int F17;
        public int F18;
        public int F19;
        public int F20;
        public int F21;
        public int F22;
        public int F23;
        public int F24;
        public int F25;
        public int F26;
        public int F27;
        public int F28;
        public int F29;
        public int F30;
        public int F31;
        public int F32;
        public int F33;
        public int F34;
        public int F35;
        public int F36;
        public int F37;
        public int F38;
        public int F39;
        public int F40;
        public int F41;
        public int F42;
        public int F43;
        public int F44;
        public int F45;
        public int F46;
        public int F47;
        public int F48;
        public int F49;
        public int F50;
        public int F51;
        public int F52;
        public int F53;
        public int F54;
        public int F55;
        public int F56;
        public int F57;
        public int F58;
        public int F59;
        public int F60;
        public int F61;
        public int F62;
        public int F63;
    }

    public static class WideAnonymousKeyHolder
    {
        public static WideAnonymousKeyHolder<T> Of<T>(T m) => new WideAnonymousKeyHolder<T> { M = m };
    }

    // The three modes each test runs in. Both settings are set in each: row mode forced; columnar mode with fallback to
    // row mode; strict columnar mode, with no fallback.
    public enum AnonymousKeyMode
    {
        Row,
        Columnar,
        Strict,
    }

    internal static class AnonymousKeyModes
    {
        internal static ConfigModifier For(AnonymousKeyMode mode)
            => new ConfigModifier().ForceRowBasedExecution(mode == AnonymousKeyMode.Row).DontFallBackToRowBasedExecution(mode == AnonymousKeyMode.Strict);

        // What a query does: its rows, then " | " and the operators that fall back to row mode with their reasons, if any;
        // or, if it throws, "throws", the exception's type and the start of its message, unwrapped from a single
        // AggregateException. The message is cut before its first line break or quoted name, which hold compiler
        // diagnostics and type names that vary with the runtime.
        internal static string Outcome(Func<string> query)
        {
            try
            {
                string rows = null;
                var reports = EquatableKeyHelpers.Fallbacks(() => rows = query());
                var fallbacks = string.Join("; ", reports.Select(r => r.Operator.GetType().Name + " " + r.Reason));
                return fallbacks.Length == 0 ? rows : rows + " | " + fallbacks;
            }
            catch (Exception e)
            {
                var thrown = e is AggregateException a && a.InnerExceptions.Count == 1 ? a.InnerExceptions[0] : e;
                var message = thrown.Message.Split('\n')[0];
                var quote = message.IndexOf(" '", StringComparison.Ordinal);
                return "throws " + thrown.GetType().Name + ": " + (quote < 0 ? message : message.Substring(0, quote)).TrimEnd();
            }
        }
    }

    // Fork issue #249: Trill's default comparer read the properties of an anonymous-type member with no null test, so a
    // struct key whose anonymous-type field was null, or an anonymous key whose anonymous-type property was null, threw
    // NullReferenceException. As with .NET's default comparer, a null member equals only null and hashes to 0, so those
    // keys form one group. An anonymous key that is itself null is not covered: it still throws. Each test also pins
    // the operators that fall back to row mode, and what strict columnar mode does instead, which the change must leave
    // as they were.
    public abstract class AnonymousKeyNullTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        private const string Answer = EquatableKeyHelpers.NullGroupsAnswer;

        // Strict columnar mode refuses an operator whose generated code does not compile.
        private const string CodeGenerationFailed = "throws InvalidOperationException: Code Generation failed when it wasn't supposed to! Operator: ";

        private readonly AnonymousKeyMode mode;

        internal AnonymousKeyNullTestsBase(AnonymousKeyMode mode)
            : base(AnonymousKeyModes.For(mode).MapArity(1).ReduceArity(1)) => this.mode = mode;

        [TestMethod, TestCategory("Gated")]
        public void GroupByStructKeyWithNullAnonymousField()
            => this.Check(
                Answer,
                Answer + " | GroupNestedStreamable`3 CodeGenerationFailed",
                CodeGenerationFailed + "Group. Compiler diagnostics:",
                () => EquatableKeyHelpers.NullGroups(e => AnonymousKeyHolder.Of(e.V % 3 == 0 ? null : new { A = e.V % 2 }), k => (object)k.M == null ? -1 : k.M.A));

        // Start-edge-only input, which GroupAggregate runs as a grouped window.
        [TestMethod, TestCategory("Gated")]
        public void GroupByStructKeyWithNullAnonymousFieldStartEdges()
            => this.Check(
                Answer,
                Answer + " | GroupedWindowStreamable`5 CodeGenerationFailed",
                CodeGenerationFailed + "GroupedWindow. Compiler diagnostics:",
                () => EquatableKeyHelpers.NullGroups(e => AnonymousKeyHolder.Of(e.V % 3 == 0 ? null : new { A = e.V % 2 }), k => (object)k.M == null ? -1 : k.M.A, true));

        // Past 64 member comparisons.
        [TestMethod, TestCategory("Gated")]
        public void GroupByWideStructKeyWithNullAnonymousField()
            => this.Check(
                Answer,
                Answer + " | GroupNestedStreamable`3 CodeGenerationFailed",
                CodeGenerationFailed + "Group. Compiler diagnostics:",
                () => EquatableKeyHelpers.NullGroups(e => WideAnonymousKeyHolder.Of(e.V % 3 == 0 ? null : new { A = e.V % 2 }), k => (object)k.M == null ? -1 : k.M.A));

        // Controls: the same keys, never null.
        [TestMethod, TestCategory("Gated")]
        public void GroupByAnonymousKey()
            => this.Check(
                "A0=3 A1=3",
                "A0=3 A1=3 | UngroupStreamable`4 NotSupported; UngroupStreamable`4 NotSupported",
                "A0=3 A1=3 | UngroupStreamable`4 NotSupported; UngroupStreamable`4 NotSupported",
                () => EquatableKeyHelpers.NullGroups(e => new { A = e.V % 2 }, k => k.A));

        [TestMethod, TestCategory("Gated")]
        public void GroupByStructKeyWithAnonymousField()
            => this.Check(
                "A0=3 A1=3",
                "A0=3 A1=3 | GroupNestedStreamable`3 CodeGenerationFailed",
                CodeGenerationFailed + "Group. Compiler diagnostics:",
                () => EquatableKeyHelpers.NullGroups(e => AnonymousKeyHolder.Of(new { A = e.V % 2 }), k => k.M.A));

        [TestMethod, TestCategory("Gated")]
        public void GroupByStructKeyWithAnonymousFieldStartEdges()
            => this.Check(
                "A0=3 A1=3",
                "A0=3 A1=3 | GroupedWindowStreamable`5 CodeGenerationFailed",
                CodeGenerationFailed + "GroupedWindow. Compiler diagnostics:",
                () => EquatableKeyHelpers.NullGroups(e => AnonymousKeyHolder.Of(new { A = e.V % 2 }), k => k.M.A, true));

        [TestMethod, TestCategory("Gated")]
        public void GroupByWideStructKeyWithAnonymousField()
            => this.Check(
                "A0=3 A1=3",
                "A0=3 A1=3 | GroupNestedStreamable`3 CodeGenerationFailed",
                CodeGenerationFailed + "Group. Compiler diagnostics:",
                () => EquatableKeyHelpers.NullGroups(e => WideAnonymousKeyHolder.Of(new { A = e.V % 2 }), k => k.M.A));

        // What the query does in this test's mode: in row mode, the rows with no fallback; in columnar mode, the rows and
        // the operators that fall back to row mode; in strict columnar mode, the rows or the exception.
        protected void Check(string row, string columnar, string strict, Func<string> query)
            => Assert.AreEqual(this.mode == AnonymousKeyMode.Row ? row : this.mode == AnonymousKeyMode.Columnar ? columnar : strict, AnonymousKeyModes.Outcome(query));
    }

    [TestClass]
    public class AnonymousKeyNullTestsRow : AnonymousKeyNullTestsBase
    {
        public AnonymousKeyNullTestsRow() : base(AnonymousKeyMode.Row) { }

        [TestMethod, TestCategory("Gated")]
        public void GroupByAnonymousKeyWithNullAnonymousProperty()
            => Assert.AreEqual(EquatableKeyHelpers.NullGroupsAnswer, AnonymousKeyModes.Outcome(AnonymousPropertyKeys.WithNull));

        [TestMethod, TestCategory("Gated")]
        public void GroupByAnonymousKeyWithAnonymousProperty()
            => Assert.AreEqual("A0=3 A1=3", AnonymousKeyModes.Outcome(AnonymousPropertyKeys.WithoutNull));
    }

    [TestClass]
    public class AnonymousKeyNullTestsColumnar : AnonymousKeyNullTestsBase
    {
        public AnonymousKeyNullTestsColumnar() : base(AnonymousKeyMode.Columnar) { }
    }

    [TestClass]
    public class AnonymousKeyNullTestsStrict : AnonymousKeyNullTestsBase
    {
        public AnonymousKeyNullTestsStrict() : base(AnonymousKeyMode.Strict) { }
    }

    // An anonymous key whose own anonymous-type property is null, and the same key never null. Row mode gives the
    // groups (AnonymousKeyNullTestsRow). Columnar and strict columnar mode throw MissingMethodException while the query
    // runs, for both keys; without the change, the key never null throws it too.
    internal static class AnonymousPropertyKeys
    {
        internal const string Thrown = "throws MissingMethodException: Constructor on type";

        internal static string WithNull()
            => EquatableKeyHelpers.NullGroups(e => new { B = e.V % 3 == 0 ? null : new { A = e.V % 2 } }, k => (object)k.B == null ? -1 : k.B.A);

        internal static string WithoutNull()
            => EquatableKeyHelpers.NullGroups(e => new { B = new { A = e.V % 2 } }, k => k.B.A);
    }

    // Those keys in columnar and strict columnar mode. The throw leaves pooled memory behind, so these classes have no
    // leak check.
    public abstract class AnonymousKeyWithAnonymousPropertyTestsBase : TestWithConfigSettingsWithoutMemoryLeakDetection
    {
        internal AnonymousKeyWithAnonymousPropertyTestsBase(AnonymousKeyMode mode)
            : base(AnonymousKeyModes.For(mode).MapArity(1).ReduceArity(1)) { }

        [TestMethod, TestCategory("Gated")]
        public void GroupByAnonymousKeyWithNullAnonymousProperty()
            => Assert.AreEqual(AnonymousPropertyKeys.Thrown, AnonymousKeyModes.Outcome(AnonymousPropertyKeys.WithNull));

        [TestMethod, TestCategory("Gated")]
        public void GroupByAnonymousKeyWithAnonymousProperty()
            => Assert.AreEqual(AnonymousPropertyKeys.Thrown, AnonymousKeyModes.Outcome(AnonymousPropertyKeys.WithoutNull));
    }

    [TestClass]
    public class AnonymousKeyWithAnonymousPropertyColumnar : AnonymousKeyWithAnonymousPropertyTestsBase
    {
        public AnonymousKeyWithAnonymousPropertyColumnar() : base(AnonymousKeyMode.Columnar) { }
    }

    [TestClass]
    public class AnonymousKeyWithAnonymousPropertyStrict : AnonymousKeyWithAnonymousPropertyTestsBase
    {
        public AnonymousKeyWithAnonymousPropertyStrict() : base(AnonymousKeyMode.Strict) { }
    }

    // The default comparer's functions, read apart from any query.
    [TestClass]
    public class AnonymousKeyNullComparerTests
    {
        // equals(null, null), equals(null, x), equals(x, null), equals(x, an equal x), equals(x, an unequal y), then the
        // hashes of null and of x. KEY(0) holds a null member; KEY(N) holds a member with N.
        [TestMethod, TestCategory("Gated")]
        public void NullAnonymousFieldComparesAsNull()
            => Assert.AreEqual("True False False True False 0 1", Answers(c => AnonymousKeyHolder.Of(c == 0 ? null : new { A = c })));

        [TestMethod, TestCategory("Gated")]
        public void NullAnonymousFieldOfWideStructComparesAsNull()
            => Assert.AreEqual("True False False True False 0 1", Answers(c => WideAnonymousKeyHolder.Of(c == 0 ? null : new { A = c })));

        [TestMethod, TestCategory("Gated")]
        public void NullAnonymousPropertyComparesAsNull()
            => Assert.AreEqual("True False False True False 0 1", Answers(c => new { B = c == 0 ? null : new { A = c } }));

        // The member's null test reads the member, not the payload: columnar code may still use the comparer.
        [TestMethod, TestCategory("Gated")]
        public void NestedAnonymousComparerIsUsableInColumnarCode()
            => Assert.IsTrue(Usable(new { B = new { A = 1 } }));

        private static bool Usable<T>(T sample) => EqualityComparerExpression<T>.Default.CanUsePayloadEquality();

        private static string Answers<TKey>(Func<int, TKey> key)
        {
            var equals = EqualityComparerExpression<TKey>.DefaultEqualsFunction;
            var hash = EqualityComparerExpression<TKey>.DefaultGetHashCodeFunction;
            return equals(key(0), key(0)) + " " + equals(key(0), key(1)) + " " + equals(key(1), key(0)) + " " + equals(key(1), key(1))
                + " " + equals(key(1), key(2)) + " " + hash(key(0)) + " " + hash(key(1));
        }
    }

    // An anonymous payload made by a Select, its end edges then matched to their start edges by the payload comparer.
    // Each test pins, in each mode, the rows, whether the coalescing operator (EndEdgeFreeOutput) is columnar, and the
    // operators that fall back to row mode with their reasons; the change must leave all of them as they were. Strict
    // columnar mode makes the same fallbacks here and refuses none of them. The Select is inside a Multicast: ingress does not take an anonymous payload type in columnar mode,
    // and would take a Select straight after it into itself. The egress falls back either way.
    public abstract class AnonymousPayloadTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        private const string Rows = "1-10:A0 2-11:A1 3-12:A2";

        private readonly AnonymousKeyMode mode;

        internal AnonymousPayloadTestsBase(AnonymousKeyMode mode)
            : base(AnonymousKeyModes.For(mode)) => this.mode = mode;

        [TestMethod, TestCategory("Gated")]
        public void CoalesceAnonymousPayloadInColumnarCode()
            => this.Check(
                Rows + ", row",
                Rows + ", columnar | StreamEventObservable`1 NotSupported",
                Rows + ", columnar | StreamEventObservable`1 NotSupported",
                e => new { A = e.V },
                p => "A" + p.A);

        // A payload with an anonymous-type property, whose comparer now tests that property for null. Its Select does
        // not run in columnar code, with or without that test, so neither does the coalescing.
        [TestMethod, TestCategory("Gated")]
        public void CoalesceNestedAnonymousPayload()
            => this.Check(
                Rows + ", row",
                Rows + ", row | SelectStreamable`3 TypeNotColumnar; SelectStreamable`3 TypeNotColumnar",
                Rows + ", row | SelectStreamable`3 TypeNotColumnar; SelectStreamable`3 TypeNotColumnar",
                e => new { B = new { A = e.V } },
                p => "A" + p.B.A);

        [TestMethod, TestCategory("Gated")]
        public void CoalesceNestedAnonymousPayloadWithNullMember()
            => this.Check(
                "1-10:A0 2-11:null 3-12:A2, row",
                "1-10:A0 2-11:null 3-12:A2, row | SelectStreamable`3 TypeNotColumnar; SelectStreamable`3 TypeNotColumnar",
                "1-10:A0 2-11:null 3-12:A2, row | SelectStreamable`3 TypeNotColumnar; SelectStreamable`3 TypeNotColumnar",
                e => new { B = e.V == 1 ? null : new { A = e.V } },
                p => (object)p.B == null ? "null" : "A" + p.B.A);

        // What the query does in this test's mode: the rows, then whether the coalescing operator is columnar or row,
        // then any operators that fall back to row mode; or the exception.
        private void Check<T>(string row, string columnar, string strict, Expression<Func<EquatableKeyEvent, T>> select, Func<T, string> show)
            => Assert.AreEqual(this.mode == AnonymousKeyMode.Row ? row : this.mode == AnonymousKeyMode.Columnar ? columnar : strict, AnonymousKeyModes.Outcome(() =>
            {
                var edges = Enumerable.Range(0, 3).SelectMany(i => new[] { StreamEvent.CreateStart(1 + i, new EquatableKeyEvent { V = i }), StreamEvent.CreateEnd(10 + i, 1 + i, new EquatableKeyEvent { V = i }) })
                    .OrderBy(e => e.SyncTime).ToList();
                var coalesced = edges.ToObservable().ToStreamable(DisorderPolicy.Throw()).Multicast(s => s.Select(select)).ToEndEdgeFreeStream();
                var coalescedIn = coalesced.Properties.IsColumnar ? "columnar" : "row";
                var output = coalesced.ToStreamEventObservable().ToEnumerable().Where(e => e.IsData).ToList();
                return string.Join(" ", output.Select(e => e.StartTime + "-" + e.EndTime + ":" + show(e.Payload)).OrderBy(s => s, StringComparer.Ordinal)) + ", " + coalescedIn;
            }));
    }

    [TestClass]
    public class AnonymousPayloadRowTests : AnonymousPayloadTestsBase
    {
        public AnonymousPayloadRowTests() : base(AnonymousKeyMode.Row) { }
    }

    [TestClass]
    public class AnonymousPayloadColumnarTests : AnonymousPayloadTestsBase
    {
        public AnonymousPayloadColumnarTests() : base(AnonymousKeyMode.Columnar) { }
    }

    [TestClass]
    public class AnonymousPayloadStrictTests : AnonymousPayloadTestsBase
    {
        public AnonymousPayloadStrictTests() : base(AnonymousKeyMode.Strict) { }
    }
}
