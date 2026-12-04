using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Linq.Expressions;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    public static class NoChangeHelpers
    {
        public static bool Above(ref int value, int bound) => value > bound;
    }

    public struct NoChangeInner
    {
        public int B;

        public int Twice() => this.B * 2;

        public readonly int Thrice() => this.B * 3;
    }

    public struct NoChangeRow
    {
        public int A;
        public NoChangeInner Inner;
    }

    public sealed class NoChangeRowClass
    {
        public int A;
        public NoChangeInner Inner;
    }

    // A parameterless constructor that is not trivial.
    public struct NoChangeConstructedRow
    {
        public int A;
        public NoChangeInner Inner;

        public NoChangeConstructedRow()
        {
            this.A = 0;
            this.Inner = default;
        }
    }

    // Each lambda here changes nothing: it calls Twice or Thrice, which only read, on a struct field, passes a field by
    // ref to Above, which only reads it, or compares its argument with itself. So each query is valid and must give
    // LINQ to Objects' answer in every mode. The input has A = 10, 20, 30, 40 and Inner.B = 1, 2, 3, 4 at times 1 to 4.
    public abstract class WhereNoChangeTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        private readonly bool columnar;
        private ConcurrentQueue<RowModeReport> reports;
        private Action<RowModeReport> savedReporter;

        internal WhereNoChangeTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
            => this.columnar = columnar;

        // A refusing operator falls back to row mode even when fallback is disabled, so each columnar case except the
        // constructor case, which asserts row mode and one report, also checks that no operator reported a fallback.
        [TestInitialize]
        public void StartCollecting()
        {
            this.savedReporter = Config.RowModeReporter;
            var queue = new ConcurrentQueue<RowModeReport>();
            this.reports = queue;
            Config.RowModeReporter = queue.Enqueue;
        }

        [TestCleanup]
        public void StopCollecting() => Config.RowModeReporter = this.savedReporter;

        [TestMethod, TestCategory("Gated")]
        public void SeparateStructMethodOnAField()
            => Check("30:3 40:4", Rows(), p => p.Inner.Twice() > 4, Separate);

        [TestMethod, TestCategory("Gated")]
        public void FusedStructMethodOnAField()
            => Check("30:3 40:4", Rows(), p => p.Inner.Twice() > 4, Fused);

        [TestMethod, TestCategory("Gated")]
        public void SeparateStructReadonlyMethodOnAField()
            => Check("30:3 40:4", Rows(), p => p.Inner.Thrice() > 6, Separate);

        [TestMethod, TestCategory("Gated")]
        public void SeparateStructFieldByReference()
            => Check("30:3 40:4", Rows(), p => NoChangeHelpers.Above(ref p.A, 20), Separate);

        [TestMethod, TestCategory("Gated")]
        public void FusedStructFieldByReference()
            => Check("30:3 40:4", Rows(), p => NoChangeHelpers.Above(ref p.A, 20), Fused);

        [TestMethod, TestCategory("Gated")]
        public void SeparateStructNestedFieldByReference()
            => Check("30:3 40:4", Rows(), p => NoChangeHelpers.Above(ref p.Inner.B, 2), Separate);

        [TestMethod, TestCategory("Gated")]
        public void SeparateClassMethodOnAStructField()
            => Check("30:3 40:4", ClassRows(), p => p.Inner.Twice() > 4, Separate);

        [TestMethod, TestCategory("Gated")]
        public void SeparateClassFieldByReference()
            => Check("30:3 40:4", ClassRows(), p => NoChangeHelpers.Above(ref p.A, 20), Separate);

        // Within one evaluation, the lambda's argument is one object (#111), so every row is kept.
        [TestMethod, TestCategory("Gated")]
        public void SeparateClassSameReference()
            => Check("10:1 20:2 30:3 40:4", ClassRows(), p => ReferenceEquals(p, p), Separate);

        // ColumnWriteFinder takes the ref argument for a write, so the Where refuses columnar mode for this type and
        // falls back to row mode, even when fallback is disabled. This pins today's fallback and its reason.
        // That is a current limitation: a fix that keeps this Where columnar will turn this test red, and the test
        // should then change with the fix.
        [TestMethod, TestCategory("Gated")]
        public void SeparateStructWithAConstructorFieldByReference()
        {
            var values = Enumerable.Range(1, 4).Select(i => new NoChangeConstructedRow { A = 10 * i, Inner = new NoChangeInner { B = i } }).ToArray();
            Expression<Func<NoChangeConstructedRow, bool>> predicate = p => NoChangeHelpers.Above(ref p.A, 20);
            Func<NoChangeConstructedRow, string> show = p => p.A + ":" + p.Inner.B;
            Assert.AreEqual("30:3 40:4", string.Join(" ", values.Where(predicate.Compile()).Select(show)));
            var query = Separate(values).Where(predicate);
            Assert.IsFalse(query.Properties.IsColumnar);
            Assert.AreEqual("30:3 40:4", string.Join(" ", query.ToStreamEventObservable().ToEnumerable().Where(e => e.IsData).Select(e => show(e.Payload))));
            var expected = this.columnar ? "WhereStreamable NotSupported: the predicate can change a struct payload whose parameterless constructor is not trivial" : string.Empty;
            Assert.AreEqual(expected, string.Join("; ", this.reports.Select(r => r.Operator.GetType().Name.Split('`')[0] + " " + r.Reason + ": " + r.Detail)));
        }

        private static NoChangeRow[] Rows()
            => Enumerable.Range(1, 4).Select(i => new NoChangeRow { A = 10 * i, Inner = new NoChangeInner { B = i } }).ToArray();

        private static NoChangeRowClass[] ClassRows()
            => Enumerable.Range(1, 4).Select(i => new NoChangeRowClass { A = 10 * i, Inner = new NoChangeInner { B = i } }).ToArray();

        private static IStreamable<Empty, T> Fused<T>(T[] values)
            => values.Select((v, i) => StreamEvent.CreatePoint(i + 1, v)).ToObservable().ToStreamable();

        // The Union keeps the Where out of the ingress, so it runs as a separate operator.
        private static IStreamable<Empty, T> Separate<T>(T[] values)
            => Fused(values).Union(Array.Empty<StreamEvent<T>>().ToObservable().ToStreamable());

        private static string Show(NoChangeRow p) => p.A + ":" + p.Inner.B;

        private static string Show(NoChangeRowClass p) => p.A + ":" + p.Inner.B;

        // Checks that LINQ to Objects gives the expected rows, then that the query gives them in this class's mode.
        private void Check(string expected, NoChangeRow[] values, Expression<Func<NoChangeRow, bool>> predicate, Func<NoChangeRow[], IStreamable<Empty, NoChangeRow>> source)
        {
            Assert.AreEqual(expected, string.Join(" ", values.Where(predicate.Compile()).Select(Show)));
            var query = source(values).Where(predicate);
            Assert.AreEqual(this.columnar, query.Properties.IsColumnar);
            Assert.AreEqual(expected, string.Join(" ", query.ToStreamEventObservable().ToEnumerable().Where(e => e.IsData).Select(e => Show(e.Payload))));
            Assert.AreEqual(string.Empty, string.Join("; ", this.reports));
        }

        private void Check(string expected, NoChangeRowClass[] values, Expression<Func<NoChangeRowClass, bool>> predicate, Func<NoChangeRowClass[], IStreamable<Empty, NoChangeRowClass>> source)
        {
            Assert.AreEqual(expected, string.Join(" ", values.Where(predicate.Compile()).Select(Show)));
            var query = source(values).Where(predicate);
            Assert.AreEqual(this.columnar, query.Properties.IsColumnar);
            Assert.AreEqual(expected, string.Join(" ", query.ToStreamEventObservable().ToEnumerable().Where(e => e.IsData).Select(e => Show(e.Payload))));
            Assert.AreEqual(string.Empty, string.Join("; ", this.reports));
        }
    }

    [TestClass]
    public class WhereNoChangeTestsRow : WhereNoChangeTestsBase
    {
        public WhereNoChangeTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class WhereNoChangeTestsColumnar : WhereNoChangeTestsBase
    {
        public WhereNoChangeTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class WhereNoChangeTestsColumnarStrict : WhereNoChangeTestsBase
    {
        public WhereNoChangeTestsColumnarStrict() : base(true, true) { }
    }
}
