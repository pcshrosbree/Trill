// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    internal struct UnpivotStruct1
    {
        public string Key1;
        public string Attribute;
        public int Value;
    }

    internal struct UnpivotStruct1N
    {
        public string Key1;
        public string Attribute;
        public int? Value;
    }

    internal struct UnpivotStruct2
    {
        public string Key1;
        public string Key2;
        public string Attribute;
        public int Value;
    }

    internal struct UnpivotStruct2N
    {
        public string Key1;
        public string Key2;
        public string Attribute;
        public int? Value;
    }

    public sealed class PivotBoxingInput
    {
        public string Key;
        public long KeyNumber;
        public string Attribute;
        public int Value;
        public int? NullableValue;
        public int? GroupNumber;
    }

    public sealed class PivotBoxingTotal
    {
        public string Key;
        public object Total;
    }

    public sealed class PivotBoxingTotalProperty
    {
        public string Key { get; set; }

        public object Total { get; set; }
    }

    public sealed class PivotBoxingCount
    {
        public string Key;
        public ulong? Total;
    }

    public sealed class PivotBoxingInterfaceKey
    {
        public IComparable<long> KeyNumber;
        public int Total;
    }

    public struct PivotBoxingKey
    {
        public long KeyNumber;
    }

    public sealed class PivotUnwrapKey
    {
        public int GroupNumber;
        public int Total;
    }

    /// <summary>
    /// A value-type aggregate bound to an object or nullable member of Pivot's output type, a field or a property,
    /// must arrive boxed or wrapped, on the start edge and on the end edge, and so must a value-type key bound to an
    /// interface or nullable member that cannot also hold the aggregate's result, such as an interface the aggregate's
    /// type does not implement. A key member that can hold it (such as object, or a nullable or interface the
    /// aggregate's type fits) also receives the aggregate, whose bind follows and overwrites the key, as before.
    /// An int? key bound to an int member still throws when the query is built.
    /// </summary>
    internal static class PivotBoxing
    {
        private static IStreamable<Empty, PivotBoxingInput> Input()
            => new[]
            {
                StreamEvent.CreateInterval(1, 10, new PivotBoxingInput { Key = "a", KeyNumber = 1, Attribute = "Total", Value = 5, NullableValue = 5, GroupNumber = 1 }),
                StreamEvent.CreateInterval(1, 10, new PivotBoxingInput { Key = "a", KeyNumber = 1, Attribute = "Total", Value = 7, NullableValue = 7, GroupNumber = 1 }),
            }.ToObservable().ToStreamable();

        private static void OnBothEdges<T>(IStreamable<Empty, T> stream, Action<T> check)
        {
            var events = stream.ToStreamEventObservable().Where(e => e.IsData).ToEnumerable().ToList();
            Assert.IsTrue(events.Any(e => e.IsStart), "no start edge");
            Assert.IsTrue(events.Any(e => e.IsEnd), "no end edge");
            foreach (var e in events) check(e.Payload);
        }

        public static void AggregateToObject()
            => OnBothEdges(
                Input().Pivot(() => new PivotBoxingTotal(), e => e.Key, e => e.Attribute, e => e.Value, w => w.Sum(v => v)),
                p =>
                {
                    Assert.AreEqual("a", p.Key);
                    Assert.IsInstanceOfType(p.Total, typeof(int));
                    Assert.AreEqual(12, (int)p.Total);
                });

        public static void AggregateToObjectProperty()
            => OnBothEdges(
                Input().Pivot(() => new PivotBoxingTotalProperty(), e => e.Key, e => e.Attribute, e => e.Value, w => w.Sum(v => v)),
                p =>
                {
                    Assert.AreEqual("a", p.Key);
                    Assert.IsInstanceOfType(p.Total, typeof(int));
                    Assert.AreEqual(12, (int)p.Total);
                });

        public static void AggregateToNullable()
            => OnBothEdges(
                Input().Pivot(() => new PivotBoxingCount(), e => e.Key, e => e.Attribute, e => e.NullableValue, w => w.Count()),
                p =>
                {
                    Assert.AreEqual("a", p.Key);
                    Assert.AreEqual((ulong?)2, p.Total);
                });

        public static void KeyToInterface()
            => OnBothEdges(
                Input().Pivot(() => new PivotBoxingInterfaceKey(), e => e.KeyNumber, e => e.Attribute, e => e.Value, w => w.Sum(v => v)),
                p =>
                {
                    Assert.IsInstanceOfType(p.KeyNumber, typeof(long));
                    Assert.AreEqual(1L, (long)p.KeyNumber);
                    Assert.AreEqual(12, p.Total);
                });

        public static void InitializerKeyToInterface()
            => OnBothEdges(
                Input().Pivot(() => new PivotBoxingInterfaceKey(), e => new PivotBoxingKey { KeyNumber = e.KeyNumber }, e => e.Attribute, e => e.Value, w => w.Sum(v => v)),
                p =>
                {
                    Assert.IsInstanceOfType(p.KeyNumber, typeof(long));
                    Assert.AreEqual(1L, (long)p.KeyNumber);
                    Assert.AreEqual(12, p.Total);
                });

        public static void AnonymousKeyToInterface()
            => OnBothEdges(
                Input().Pivot(() => new PivotBoxingInterfaceKey(), e => new { e.KeyNumber }, e => e.Attribute, e => e.Value, w => w.Sum(v => v)),
                p =>
                {
                    Assert.IsInstanceOfType(p.KeyNumber, typeof(long));
                    Assert.AreEqual(1L, (long)p.KeyNumber);
                    Assert.AreEqual(12, p.Total);
                });

        /// <summary>
        /// An int? key bound to an int member is not a conversion Pivot makes: building the query throws.
        /// </summary>
        public static void NullableKeyToIntThrows()
        {
            var input = Input();
            var ex = Assert.ThrowsException<ArgumentException>(
                () => input.Pivot(() => new PivotUnwrapKey(), e => e.GroupNumber, e => e.Attribute, e => e.Value, w => w.Sum(v => v)));
            Assert.AreEqual("System.Linq.Expressions", ex.Source);
        }
    }

    [TestClass]
    public class UnpivotTestsRow : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public UnpivotTestsRow() : base(new ConfigModifier()
            .ForceRowBasedExecution(true)
            .DontFallBackToRowBasedExecution(true))
        { }

        [TestMethod, TestCategory("Gated")]
        public void Unpivot1AllRow()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Unpivot(
                    () => new UnpivotStruct1(),
                    e => e.Key1,
                    e => e.Attribute,
                    e => e.Value)
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            var expected = new List<UnpivotStruct1>
            {
                new UnpivotStruct1 { Key1 = "a", Attribute = "i5", Value = 5 },
                new UnpivotStruct1 { Key1 = "a", Attribute = "i9", Value = 9 },
                new UnpivotStruct1 { Key1 = "b", Attribute = "i1", Value = 11 },
                new UnpivotStruct1 { Key1 = "b", Attribute = "i14", Value = 100 },
                new UnpivotStruct1 { Key1 = "b", Attribute = "i2", Value = 9 },
                new UnpivotStruct1 { Key1 = "c", Attribute = "i15", Value = 0 },
                new UnpivotStruct1 { Key1 = "c", Attribute = "o", Value = 9 },
            };

            Assert.IsTrue(input.SequenceEqual(expected));
        }

        [TestMethod, TestCategory("Gated")]
        public void Unpivot2AllRow()
        {
            var input = WideStruct2.GetTestData()
                .ToStreamable()
                .Unpivot(
                    () => new UnpivotStruct2(),
                    e => new { e.Key1, e.Key2 },
                    e => e.Attribute,
                    e => e.Value)
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            var expected = new List<UnpivotStruct2>
            {
                new UnpivotStruct2 { Key1 = "a", Key2 = "d", Attribute = "i5", Value = 5 },
                new UnpivotStruct2 { Key1 = "a", Key2 = "d", Attribute = "i9", Value = 9 },
                new UnpivotStruct2 { Key1 = "b", Key2 = "d", Attribute = "i1", Value = 11 },
                new UnpivotStruct2 { Key1 = "b", Key2 = "d", Attribute = "i14", Value = 100 },
                new UnpivotStruct2 { Key1 = "b", Key2 = "d", Attribute = "i2", Value = 9 },
                new UnpivotStruct2 { Key1 = "c", Key2 = "e", Attribute = "i15", Value = 0 },
                new UnpivotStruct2 { Key1 = "c", Key2 = "e", Attribute = "o", Value = 9 },
            };

            Assert.IsTrue(input.SequenceEqual(expected));
        }
    }

    [TestClass]
    public class PivotTestsRow : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public PivotTestsRow() : base(new ConfigModifier()
            .ForceRowBasedExecution(true)
            .DontFallBackToRowBasedExecution(true))
        { }

        [TestMethod, TestCategory("Gated")]
        public void Pivot1AllRow()
        {
            var input = new List<UnpivotStruct1N>
            {
                new UnpivotStruct1N { Key1 = "a", Attribute = "i5", Value = 5 },
                new UnpivotStruct1N { Key1 = "a", Attribute = "i9", Value = 9 },
                new UnpivotStruct1N { Key1 = "b", Attribute = "i1", Value = 11 },
                new UnpivotStruct1N { Key1 = "b", Attribute = "i2", Value = 9 },
                new UnpivotStruct1N { Key1 = "b", Attribute = "i14", Value = 100 },
                new UnpivotStruct1N { Key1 = "c", Attribute = "i15", Value = 0 },
                new UnpivotStruct1N { Key1 = "c", Attribute = "o", Value = 9 },
            }.ToStreamable()
            .Pivot(
                () => new WideStruct1(),
                o => o.Key1,
                o => o.Attribute,
                o => o.Value,
                o => o.SingleOrDefault())
            .ToAtemporalObservable()
            .ToEnumerable()
            .ToList();

            var expected = WideStruct1.GetTestData();

            Assert.IsTrue(input.OrderBy(o => o.Key1).SequenceEqual(expected));
        }

        [TestMethod, TestCategory("Gated")]
        public void Pivot2AllRow()
        {
            var input = new List<UnpivotStruct2N>
            {
                new UnpivotStruct2N { Key1 = "a", Key2 = "d", Attribute = "i5", Value = 5 },
                new UnpivotStruct2N { Key1 = "a", Key2 = "d", Attribute = "i9", Value = 9 },
                new UnpivotStruct2N { Key1 = "b", Key2 = "d", Attribute = "i1", Value = 11 },
                new UnpivotStruct2N { Key1 = "b", Key2 = "d", Attribute = "i14", Value = 100 },
                new UnpivotStruct2N { Key1 = "b", Key2 = "d", Attribute = "i2", Value = 9 },
                new UnpivotStruct2N { Key1 = "c", Key2 = "e", Attribute = "i15", Value = 0 },
                new UnpivotStruct2N { Key1 = "c", Key2 = "e", Attribute = "o", Value = 9 },
            }.ToStreamable()
            .Pivot(
                () => new WideStruct2(),
                o => new { o.Key1, o.Key2 },
                o => o.Attribute,
                o => o.Value,
                o => o.SingleOrDefault())
            .ToAtemporalObservable()
            .ToEnumerable()
            .ToList();

            var expected = WideStruct2.GetTestData();

            Assert.IsTrue(input.OrderBy(o => o.Key1).SequenceEqual(expected));
        }

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxAggregateRow() => PivotBoxing.AggregateToObject();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxAggregatePropertyRow() => PivotBoxing.AggregateToObjectProperty();

        [TestMethod, TestCategory("Gated")]
        public void PivotWrapAggregateRow() => PivotBoxing.AggregateToNullable();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxInterfaceKeyRow() => PivotBoxing.KeyToInterface();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxInterfaceInitializerKeyRow() => PivotBoxing.InitializerKeyToInterface();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxInterfaceAnonymousKeyRow() => PivotBoxing.AnonymousKeyToInterface();

        [TestMethod, TestCategory("Gated")]
        public void PivotNullableKeyToIntThrowsRow() => PivotBoxing.NullableKeyToIntThrows();
    }

    [TestClass]
    public class UnpivotTestsRowSmallBatch : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public UnpivotTestsRowSmallBatch() : base(new ConfigModifier()
            .DataBatchSize(100)
            .ForceRowBasedExecution(true)
            .DontFallBackToRowBasedExecution(true))
        { }

        [TestMethod, TestCategory("Gated")]
        public void Unpivot1AllRowSmallBatch()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Unpivot(
                    () => new UnpivotStruct1(),
                    e => e.Key1,
                    e => e.Attribute,
                    e => e.Value)
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            var expected = new List<UnpivotStruct1>
            {
                new UnpivotStruct1 { Key1 = "a", Attribute = "i5", Value = 5 },
                new UnpivotStruct1 { Key1 = "a", Attribute = "i9", Value = 9 },
                new UnpivotStruct1 { Key1 = "b", Attribute = "i1", Value = 11 },
                new UnpivotStruct1 { Key1 = "b", Attribute = "i14", Value = 100 },
                new UnpivotStruct1 { Key1 = "b", Attribute = "i2", Value = 9 },
                new UnpivotStruct1 { Key1 = "c", Attribute = "i15", Value = 0 },
                new UnpivotStruct1 { Key1 = "c", Attribute = "o", Value = 9 },
            };

            Assert.IsTrue(input.SequenceEqual(expected));
        }

        [TestMethod, TestCategory("Gated")]
        public void Unpivot2AllRowSmallBatch()
        {
            var input = WideStruct2.GetTestData()
                .ToStreamable()
                .Unpivot(
                    () => new UnpivotStruct2(),
                    e => new { e.Key1, e.Key2 },
                    e => e.Attribute,
                    e => e.Value)
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            var expected = new List<UnpivotStruct2>
            {
                new UnpivotStruct2 { Key1 = "a", Key2 = "d", Attribute = "i5", Value = 5 },
                new UnpivotStruct2 { Key1 = "a", Key2 = "d", Attribute = "i9", Value = 9 },
                new UnpivotStruct2 { Key1 = "b", Key2 = "d", Attribute = "i1", Value = 11 },
                new UnpivotStruct2 { Key1 = "b", Key2 = "d", Attribute = "i14", Value = 100 },
                new UnpivotStruct2 { Key1 = "b", Key2 = "d", Attribute = "i2", Value = 9 },
                new UnpivotStruct2 { Key1 = "c", Key2 = "e", Attribute = "i15", Value = 0 },
                new UnpivotStruct2 { Key1 = "c", Key2 = "e", Attribute = "o", Value = 9 },
            };

            Assert.IsTrue(input.SequenceEqual(expected));
        }
    }

    [TestClass]
    public class PivotTestsRowSmallBatch : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public PivotTestsRowSmallBatch() : base(new ConfigModifier()
            .DataBatchSize(100)
            .ForceRowBasedExecution(true)
            .DontFallBackToRowBasedExecution(true))
        { }

        [TestMethod, TestCategory("Gated")]
        public void Pivot1AllRowSmallBatch()
        {
            var input = new List<UnpivotStruct1N>
            {
                new UnpivotStruct1N { Key1 = "a", Attribute = "i5", Value = 5 },
                new UnpivotStruct1N { Key1 = "a", Attribute = "i9", Value = 9 },
                new UnpivotStruct1N { Key1 = "b", Attribute = "i1", Value = 11 },
                new UnpivotStruct1N { Key1 = "b", Attribute = "i2", Value = 9 },
                new UnpivotStruct1N { Key1 = "b", Attribute = "i14", Value = 100 },
                new UnpivotStruct1N { Key1 = "c", Attribute = "i15", Value = 0 },
                new UnpivotStruct1N { Key1 = "c", Attribute = "o", Value = 9 },
            }.ToStreamable()
            .Pivot(
                () => new WideStruct1(),
                o => o.Key1,
                o => o.Attribute,
                o => o.Value,
                o => o.SingleOrDefault())
            .ToAtemporalObservable()
            .ToEnumerable()
            .ToList();

            var expected = WideStruct1.GetTestData();

            Assert.IsTrue(input.OrderBy(o => o.Key1).SequenceEqual(expected));
        }

        [TestMethod, TestCategory("Gated")]
        public void Pivot2AllRowSmallBatch()
        {
            var input = new List<UnpivotStruct2N>
            {
                new UnpivotStruct2N { Key1 = "a", Key2 = "d", Attribute = "i5", Value = 5 },
                new UnpivotStruct2N { Key1 = "a", Key2 = "d", Attribute = "i9", Value = 9 },
                new UnpivotStruct2N { Key1 = "b", Key2 = "d", Attribute = "i1", Value = 11 },
                new UnpivotStruct2N { Key1 = "b", Key2 = "d", Attribute = "i14", Value = 100 },
                new UnpivotStruct2N { Key1 = "b", Key2 = "d", Attribute = "i2", Value = 9 },
                new UnpivotStruct2N { Key1 = "c", Key2 = "e", Attribute = "i15", Value = 0 },
                new UnpivotStruct2N { Key1 = "c", Key2 = "e", Attribute = "o", Value = 9 },
            }.ToStreamable()
            .Pivot(
                () => new WideStruct2(),
                o => new { o.Key1, o.Key2 },
                o => o.Attribute,
                o => o.Value,
                o => o.SingleOrDefault())
            .ToAtemporalObservable()
            .ToEnumerable()
            .ToList();

            var expected = WideStruct2.GetTestData();

            Assert.IsTrue(input.OrderBy(o => o.Key1).SequenceEqual(expected));
        }

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxAggregateRowSmallBatch() => PivotBoxing.AggregateToObject();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxAggregatePropertyRowSmallBatch() => PivotBoxing.AggregateToObjectProperty();

        [TestMethod, TestCategory("Gated")]
        public void PivotWrapAggregateRowSmallBatch() => PivotBoxing.AggregateToNullable();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxInterfaceKeyRowSmallBatch() => PivotBoxing.KeyToInterface();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxInterfaceInitializerKeyRowSmallBatch() => PivotBoxing.InitializerKeyToInterface();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxInterfaceAnonymousKeyRowSmallBatch() => PivotBoxing.AnonymousKeyToInterface();

        [TestMethod, TestCategory("Gated")]
        public void PivotNullableKeyToIntThrowsRowSmallBatch() => PivotBoxing.NullableKeyToIntThrows();
    }

    [TestClass]
    public class UnpivotTestsColumnar : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public UnpivotTestsColumnar() : base(new ConfigModifier()
            .ForceRowBasedExecution(false)
            .DontFallBackToRowBasedExecution(true))
        { }

        [TestMethod, TestCategory("Gated")]
        public void Unpivot1AllColumnar()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Unpivot(
                    () => new UnpivotStruct1(),
                    e => e.Key1,
                    e => e.Attribute,
                    e => e.Value)
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            var expected = new List<UnpivotStruct1>
            {
                new UnpivotStruct1 { Key1 = "a", Attribute = "i5", Value = 5 },
                new UnpivotStruct1 { Key1 = "a", Attribute = "i9", Value = 9 },
                new UnpivotStruct1 { Key1 = "b", Attribute = "i1", Value = 11 },
                new UnpivotStruct1 { Key1 = "b", Attribute = "i14", Value = 100 },
                new UnpivotStruct1 { Key1 = "b", Attribute = "i2", Value = 9 },
                new UnpivotStruct1 { Key1 = "c", Attribute = "i15", Value = 0 },
                new UnpivotStruct1 { Key1 = "c", Attribute = "o", Value = 9 },
            };

            Assert.IsTrue(input.SequenceEqual(expected));
        }

        [TestMethod, TestCategory("Gated")]
        public void Unpivot2AllColumnar()
        {
            var input = WideStruct2.GetTestData()
                .ToStreamable()
                .Unpivot(
                    () => new UnpivotStruct2(),
                    e => new { e.Key1, e.Key2 },
                    e => e.Attribute,
                    e => e.Value)
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            var expected = new List<UnpivotStruct2>
            {
                new UnpivotStruct2 { Key1 = "a", Key2 = "d", Attribute = "i5", Value = 5 },
                new UnpivotStruct2 { Key1 = "a", Key2 = "d", Attribute = "i9", Value = 9 },
                new UnpivotStruct2 { Key1 = "b", Key2 = "d", Attribute = "i1", Value = 11 },
                new UnpivotStruct2 { Key1 = "b", Key2 = "d", Attribute = "i14", Value = 100 },
                new UnpivotStruct2 { Key1 = "b", Key2 = "d", Attribute = "i2", Value = 9 },
                new UnpivotStruct2 { Key1 = "c", Key2 = "e", Attribute = "i15", Value = 0 },
                new UnpivotStruct2 { Key1 = "c", Key2 = "e", Attribute = "o", Value = 9 },
            };

            Assert.IsTrue(input.SequenceEqual(expected));
        }
    }

    [TestClass]
    public class PivotTestsColumnar : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public PivotTestsColumnar() : base(new ConfigModifier()
            .ForceRowBasedExecution(false)
            .DontFallBackToRowBasedExecution(true))
        { }

        [TestMethod, TestCategory("Gated")]
        public void Pivot1AllColumnar()
        {
            var input = new List<UnpivotStruct1N>
            {
                new UnpivotStruct1N { Key1 = "a", Attribute = "i5", Value = 5 },
                new UnpivotStruct1N { Key1 = "a", Attribute = "i9", Value = 9 },
                new UnpivotStruct1N { Key1 = "b", Attribute = "i1", Value = 11 },
                new UnpivotStruct1N { Key1 = "b", Attribute = "i2", Value = 9 },
                new UnpivotStruct1N { Key1 = "b", Attribute = "i14", Value = 100 },
                new UnpivotStruct1N { Key1 = "c", Attribute = "i15", Value = 0 },
                new UnpivotStruct1N { Key1 = "c", Attribute = "o", Value = 9 },
            }.ToStreamable()
            .Pivot(
                () => new WideStruct1(),
                o => o.Key1,
                o => o.Attribute,
                o => o.Value,
                o => o.SingleOrDefault())
            .ToAtemporalObservable()
            .ToEnumerable()
            .ToList();

            var expected = WideStruct1.GetTestData();

            Assert.IsTrue(input.OrderBy(o => o.Key1).SequenceEqual(expected));
        }

        [TestMethod, TestCategory("Gated")]
        public void Pivot2AllColumnar()
        {
            var input = new List<UnpivotStruct2N>
            {
                new UnpivotStruct2N { Key1 = "a", Key2 = "d", Attribute = "i5", Value = 5 },
                new UnpivotStruct2N { Key1 = "a", Key2 = "d", Attribute = "i9", Value = 9 },
                new UnpivotStruct2N { Key1 = "b", Key2 = "d", Attribute = "i1", Value = 11 },
                new UnpivotStruct2N { Key1 = "b", Key2 = "d", Attribute = "i14", Value = 100 },
                new UnpivotStruct2N { Key1 = "b", Key2 = "d", Attribute = "i2", Value = 9 },
                new UnpivotStruct2N { Key1 = "c", Key2 = "e", Attribute = "i15", Value = 0 },
                new UnpivotStruct2N { Key1 = "c", Key2 = "e", Attribute = "o", Value = 9 },
            }.ToStreamable()
            .Pivot(
                () => new WideStruct2(),
                o => new { o.Key1, o.Key2 },
                o => o.Attribute,
                o => o.Value,
                o => o.SingleOrDefault())
            .ToAtemporalObservable()
            .ToEnumerable()
            .ToList();

            var expected = WideStruct2.GetTestData();

            Assert.IsTrue(input.OrderBy(o => o.Key1).SequenceEqual(expected));
        }

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxAggregateColumnar() => PivotBoxing.AggregateToObject();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxAggregatePropertyColumnar() => PivotBoxing.AggregateToObjectProperty();

        [TestMethod, TestCategory("Gated")]
        public void PivotWrapAggregateColumnar() => PivotBoxing.AggregateToNullable();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxInterfaceKeyColumnar() => PivotBoxing.KeyToInterface();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxInterfaceInitializerKeyColumnar() => PivotBoxing.InitializerKeyToInterface();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxInterfaceAnonymousKeyColumnar() => PivotBoxing.AnonymousKeyToInterface();

        [TestMethod, TestCategory("Gated")]
        public void PivotNullableKeyToIntThrowsColumnar() => PivotBoxing.NullableKeyToIntThrows();
    }

    [TestClass]
    public class UnpivotTestsColumnarSmallBatch : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public UnpivotTestsColumnarSmallBatch() : base(new ConfigModifier()
            .DataBatchSize(100)
            .ForceRowBasedExecution(false)
            .DontFallBackToRowBasedExecution(true))
        { }

        [TestMethod, TestCategory("Gated")]
        public void Unpivot1AllColumnarSmallBatch()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Unpivot(
                    () => new UnpivotStruct1(),
                    e => e.Key1,
                    e => e.Attribute,
                    e => e.Value)
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            var expected = new List<UnpivotStruct1>
            {
                new UnpivotStruct1 { Key1 = "a", Attribute = "i5", Value = 5 },
                new UnpivotStruct1 { Key1 = "a", Attribute = "i9", Value = 9 },
                new UnpivotStruct1 { Key1 = "b", Attribute = "i1", Value = 11 },
                new UnpivotStruct1 { Key1 = "b", Attribute = "i14", Value = 100 },
                new UnpivotStruct1 { Key1 = "b", Attribute = "i2", Value = 9 },
                new UnpivotStruct1 { Key1 = "c", Attribute = "i15", Value = 0 },
                new UnpivotStruct1 { Key1 = "c", Attribute = "o", Value = 9 },
            };

            Assert.IsTrue(input.SequenceEqual(expected));
        }

        [TestMethod, TestCategory("Gated")]
        public void Unpivot2AllColumnarSmallBatch()
        {
            var input = WideStruct2.GetTestData()
                .ToStreamable()
                .Unpivot(
                    () => new UnpivotStruct2(),
                    e => new { e.Key1, e.Key2 },
                    e => e.Attribute,
                    e => e.Value)
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            var expected = new List<UnpivotStruct2>
            {
                new UnpivotStruct2 { Key1 = "a", Key2 = "d", Attribute = "i5", Value = 5 },
                new UnpivotStruct2 { Key1 = "a", Key2 = "d", Attribute = "i9", Value = 9 },
                new UnpivotStruct2 { Key1 = "b", Key2 = "d", Attribute = "i1", Value = 11 },
                new UnpivotStruct2 { Key1 = "b", Key2 = "d", Attribute = "i14", Value = 100 },
                new UnpivotStruct2 { Key1 = "b", Key2 = "d", Attribute = "i2", Value = 9 },
                new UnpivotStruct2 { Key1 = "c", Key2 = "e", Attribute = "i15", Value = 0 },
                new UnpivotStruct2 { Key1 = "c", Key2 = "e", Attribute = "o", Value = 9 },
            };

            Assert.IsTrue(input.SequenceEqual(expected));
        }
    }

    [TestClass]
    public class PivotTestsColumnarSmallBatch : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public PivotTestsColumnarSmallBatch() : base(new ConfigModifier()
            .DataBatchSize(100)
            .ForceRowBasedExecution(false)
            .DontFallBackToRowBasedExecution(true))
        { }

        [TestMethod, TestCategory("Gated")]
        public void Pivot1AllColumnarSmallBatch()
        {
            var input = new List<UnpivotStruct1N>
            {
                new UnpivotStruct1N { Key1 = "a", Attribute = "i5", Value = 5 },
                new UnpivotStruct1N { Key1 = "a", Attribute = "i9", Value = 9 },
                new UnpivotStruct1N { Key1 = "b", Attribute = "i1", Value = 11 },
                new UnpivotStruct1N { Key1 = "b", Attribute = "i2", Value = 9 },
                new UnpivotStruct1N { Key1 = "b", Attribute = "i14", Value = 100 },
                new UnpivotStruct1N { Key1 = "c", Attribute = "i15", Value = 0 },
                new UnpivotStruct1N { Key1 = "c", Attribute = "o", Value = 9 },
            }.ToStreamable()
            .Pivot(
                () => new WideStruct1(),
                o => o.Key1,
                o => o.Attribute,
                o => o.Value,
                o => o.SingleOrDefault())
            .ToAtemporalObservable()
            .ToEnumerable()
            .ToList();

            var expected = WideStruct1.GetTestData();

            Assert.IsTrue(input.OrderBy(o => o.Key1).SequenceEqual(expected));
        }

        [TestMethod, TestCategory("Gated")]
        public void Pivot2AllColumnarSmallBatch()
        {
            var input = new List<UnpivotStruct2N>
            {
                new UnpivotStruct2N { Key1 = "a", Key2 = "d", Attribute = "i5", Value = 5 },
                new UnpivotStruct2N { Key1 = "a", Key2 = "d", Attribute = "i9", Value = 9 },
                new UnpivotStruct2N { Key1 = "b", Key2 = "d", Attribute = "i1", Value = 11 },
                new UnpivotStruct2N { Key1 = "b", Key2 = "d", Attribute = "i14", Value = 100 },
                new UnpivotStruct2N { Key1 = "b", Key2 = "d", Attribute = "i2", Value = 9 },
                new UnpivotStruct2N { Key1 = "c", Key2 = "e", Attribute = "i15", Value = 0 },
                new UnpivotStruct2N { Key1 = "c", Key2 = "e", Attribute = "o", Value = 9 },
            }.ToStreamable()
            .Pivot(
                () => new WideStruct2(),
                o => new { o.Key1, o.Key2 },
                o => o.Attribute,
                o => o.Value,
                o => o.SingleOrDefault())
            .ToAtemporalObservable()
            .ToEnumerable()
            .ToList();

            var expected = WideStruct2.GetTestData();

            Assert.IsTrue(input.OrderBy(o => o.Key1).SequenceEqual(expected));
        }

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxAggregateColumnarSmallBatch() => PivotBoxing.AggregateToObject();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxAggregatePropertyColumnarSmallBatch() => PivotBoxing.AggregateToObjectProperty();

        [TestMethod, TestCategory("Gated")]
        public void PivotWrapAggregateColumnarSmallBatch() => PivotBoxing.AggregateToNullable();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxInterfaceKeyColumnarSmallBatch() => PivotBoxing.KeyToInterface();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxInterfaceInitializerKeyColumnarSmallBatch() => PivotBoxing.InitializerKeyToInterface();

        [TestMethod, TestCategory("Gated")]
        public void PivotBoxInterfaceAnonymousKeyColumnarSmallBatch() => PivotBoxing.AnonymousKeyToInterface();

        [TestMethod, TestCategory("Gated")]
        public void PivotNullableKeyToIntThrowsColumnarSmallBatch() => PivotBoxing.NullableKeyToIntThrows();
    }
}
