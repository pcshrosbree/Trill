// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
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

    public sealed class PivotWrappingKey
    {
        public long? KeyNumber;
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

    public sealed class UnpivotBoxingInput
    {
        public long KeyNumber;
        public int A;
        public int B;
    }

    public struct UnpivotBoxingKey
    {
        public long KeyNumber;
    }

    public sealed class UnpivotBoxingResult
    {
        public object KeyNumber;
        public string Attribute;
        public int Value;
    }

    public sealed class UnpivotBoxingPropertyResult
    {
        public object KeyNumber { get; set; }

        public string Attribute { get; set; }

        public int Value { get; set; }
    }

    public sealed class UnpivotNullableKeyInput
    {
        public long? KeyNumber;
        public int A;
    }

    public sealed class UnpivotUnwrapResult
    {
        public long KeyNumber;
        public string Attribute;
        public int Value;
    }

    public sealed class UnpivotWrappingResult
    {
        public long? KeyNumber;
        public string Attribute;
        public int Value;
    }

    public sealed class UnpivotWrappingDateResult
    {
        public DateTime? KeyNumber;
        public string Attribute;
        public int Value;
    }

    /// <summary>
    /// A value-type key bound to an object member of Unpivot's result type must arrive boxed, for each shape of key
    /// selector, and for a member key when the object member is a property.
    /// A long? key bound to a long member still throws when the query is built.
    /// </summary>
    internal static class UnpivotBoxing
    {
        // Two input rows, with keys 1 and 0. Each gives two result rows, for A and for B.
        internal static readonly long[] InputKeys = { 1, 1, 0, 0 };

        internal static IStreamable<Empty, UnpivotBoxingInput> Input()
            => new[]
            {
                new UnpivotBoxingInput { KeyNumber = 1, A = 5, B = 7 },
                new UnpivotBoxingInput { KeyNumber = 0, A = 6, B = 8 },
            }.ToStreamable();

        internal static void CheckRows(IEnumerable<string> attributes, IEnumerable<int> values)
        {
            Assert.AreEqual("A, B, A, B", string.Join(", ", attributes));
            Assert.AreEqual("5, 7, 6, 8", string.Join(", ", values));
        }

        private static void Check<TPivotKey>(Expression<Func<UnpivotBoxingInput, TPivotKey>> keySelector, Func<long, object> expectedKey)
        {
            var output = Input()
                .Unpivot(() => new UnpivotBoxingResult(), keySelector, e => e.Attribute, e => e.Value)
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            CheckRows(output.Select(o => o.Attribute), output.Select(o => o.Value));
            for (int i = 0; i < output.Count; i++)
            {
                var expected = expectedKey(InputKeys[i]);
                Assert.IsInstanceOfType(output[i].KeyNumber, expected.GetType());
                Assert.AreEqual(expected, output[i].KeyNumber);
            }
        }

        public static void MemberKeyToProperty()
        {
            var output = Input()
                .Unpivot(() => new UnpivotBoxingPropertyResult(), e => e.KeyNumber, e => e.Attribute, e => e.Value)
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            CheckRows(output.Select(o => o.Attribute), output.Select(o => o.Value));
            for (int i = 0; i < output.Count; i++)
            {
                Assert.IsInstanceOfType(output[i].KeyNumber, typeof(long));
                Assert.AreEqual(InputKeys[i], (long)output[i].KeyNumber);
            }
        }

        public static void MemberKey() => Check(e => e.KeyNumber, k => k);

        public static void InitializerMemberKey() => Check(e => new UnpivotBoxingKey { KeyNumber = e.KeyNumber }, k => k);

        public static void InitializerComputedKey() => Check(e => new UnpivotBoxingKey { KeyNumber = e.KeyNumber + 1 }, k => k + 1);

        public static void AnonymousMemberKey() => Check(e => new { e.KeyNumber }, k => k);

        public static void AnonymousComputedKey() => Check(e => new { KeyNumber = e.KeyNumber + 1 }, k => k + 1);

        public static void ConstructedKey() => Check(e => new DateTime(e.KeyNumber), k => new DateTime(k));

        public static void ComputedKey() => Check(e => e.KeyNumber + 1, k => k + 1);

        /// <summary>
        /// A long? key bound to a long member is not a conversion Unpivot makes: building the query throws.
        /// </summary>
        public static void NullableKeyToLongThrows()
        {
            var input = new[] { new UnpivotNullableKeyInput { KeyNumber = 1, A = 5 } }.ToStreamable();
            var ex = Assert.ThrowsException<ArgumentException>(
                () => input.Unpivot(() => new UnpivotUnwrapResult(), e => e.KeyNumber, e => e.Attribute, e => e.Value));
            Assert.AreEqual("Argument types do not match", ex.Message);
        }
    }

    /// <summary>
    /// A value-type key bound to a nullable member of Unpivot's result type must arrive wrapped, for each shape of key
    /// selector.
    /// </summary>
    internal static class UnpivotWrapping
    {
        private static string Show(long? key) => key.HasValue ? key.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "null";

        private static void Check<TPivotKey>(Expression<Func<UnpivotBoxingInput, TPivotKey>> keySelector, Func<long, long> expectedKey)
        {
            var output = UnpivotBoxing.Input()
                .Unpivot(() => new UnpivotWrappingResult(), keySelector, e => e.Attribute, e => e.Value)
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            UnpivotBoxing.CheckRows(output.Select(o => o.Attribute), output.Select(o => o.Value));
            Assert.AreEqual(
                string.Join(", ", UnpivotBoxing.InputKeys.Select(k => Show(expectedKey(k)))),
                string.Join(", ", output.Select(o => Show(o.KeyNumber))));
        }

        private static void CheckDate<TPivotKey>(Expression<Func<UnpivotBoxingInput, TPivotKey>> keySelector, Func<long, DateTime> expectedKey)
        {
            var output = UnpivotBoxing.Input()
                .Unpivot(() => new UnpivotWrappingDateResult(), keySelector, e => e.Attribute, e => e.Value)
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            UnpivotBoxing.CheckRows(output.Select(o => o.Attribute), output.Select(o => o.Value));
            Assert.AreEqual(
                string.Join(", ", UnpivotBoxing.InputKeys.Select(k => Show(expectedKey(k).Ticks))),
                string.Join(", ", output.Select(o => Show(o.KeyNumber?.Ticks))));
        }

        public static void MemberKey() => Check(e => e.KeyNumber, k => k);

        public static void InitializerMemberKey() => Check(e => new UnpivotBoxingKey { KeyNumber = e.KeyNumber }, k => k);

        public static void InitializerComputedKey() => Check(e => new UnpivotBoxingKey { KeyNumber = e.KeyNumber + 1 }, k => k + 1);

        public static void AnonymousMemberKey() => Check(e => new { e.KeyNumber }, k => k);

        public static void AnonymousComputedKey() => Check(e => new { KeyNumber = e.KeyNumber + 1 }, k => k + 1);

        public static void ConstructedKey() => CheckDate(e => new DateTime(e.KeyNumber), k => new DateTime(k));

        public static void ComputedKey() => Check(e => e.KeyNumber + 1, k => k + 1);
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
        /// A long key bound to a long? member, which cannot also hold the int Sum, must arrive wrapped: for keys 1 and
        /// 0, on the start edge and on the end edge, each row has a value and it is its group's key.
        /// </summary>
        public static void KeyToNullable()
        {
            var input = new[]
            {
                StreamEvent.CreateInterval(1, 10, new PivotBoxingInput { Key = "a", KeyNumber = 1, Attribute = "Total", Value = 5 }),
                StreamEvent.CreateInterval(1, 10, new PivotBoxingInput { Key = "a", KeyNumber = 1, Attribute = "Total", Value = 7 }),
                StreamEvent.CreateInterval(1, 10, new PivotBoxingInput { Key = "a", KeyNumber = 0, Attribute = "Total", Value = 2 }),
                StreamEvent.CreateInterval(1, 10, new PivotBoxingInput { Key = "a", KeyNumber = 0, Attribute = "Total", Value = 3 }),
            }.ToObservable().ToStreamable();

            var rows = input
                .Pivot(() => new PivotWrappingKey(), e => e.KeyNumber, e => e.Attribute, e => e.Value, w => w.Sum(v => v))
                .ToStreamEventObservable()
                .Where(e => e.IsData)
                .ToEnumerable()
                .Select(e => (e.IsStart ? "start" : e.IsEnd ? "end" : "interval") + " key "
                    + (e.Payload.KeyNumber.HasValue ? e.Payload.KeyNumber.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "null")
                    + " total " + e.Payload.Total.ToString(System.Globalization.CultureInfo.InvariantCulture))
                .OrderBy(s => s, StringComparer.Ordinal)
                .ToList();

            Assert.AreEqual(
                "end key 0 total 5; end key 1 total 12; start key 0 total 5; start key 1 total 12",
                string.Join("; ", rows));
        }

        /// <summary>
        /// An int? key bound to an int member is not a conversion Pivot makes: building the query throws.
        /// </summary>
        public static void NullableKeyToIntThrows()
        {
            var input = Input();
            var ex = Assert.ThrowsException<ArgumentException>(
                () => input.Pivot(() => new PivotUnwrapKey(), e => e.GroupNumber, e => e.Attribute, e => e.Value, w => w.Sum(v => v)));
            Assert.AreEqual("Argument types do not match", ex.Message);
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

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxMemberKeyRow() => UnpivotBoxing.MemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxPropertyMemberKeyRow() => UnpivotBoxing.MemberKeyToProperty();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotNullableKeyToLongThrowsRow() => UnpivotBoxing.NullableKeyToLongThrows();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxInitializerMemberKeyRow() => UnpivotBoxing.InitializerMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxInitializerComputedKeyRow() => UnpivotBoxing.InitializerComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxAnonymousMemberKeyRow() => UnpivotBoxing.AnonymousMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxAnonymousComputedKeyRow() => UnpivotBoxing.AnonymousComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxConstructedKeyRow() => UnpivotBoxing.ConstructedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxComputedKeyRow() => UnpivotBoxing.ComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapMemberKeyRow() => UnpivotWrapping.MemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapInitializerMemberKeyRow() => UnpivotWrapping.InitializerMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapInitializerComputedKeyRow() => UnpivotWrapping.InitializerComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapAnonymousMemberKeyRow() => UnpivotWrapping.AnonymousMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapAnonymousComputedKeyRow() => UnpivotWrapping.AnonymousComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapConstructedKeyRow() => UnpivotWrapping.ConstructedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapComputedKeyRow() => UnpivotWrapping.ComputedKey();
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
        public void PivotWrapNullableKeyRow() => PivotBoxing.KeyToNullable();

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

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxMemberKeyRowSmallBatch() => UnpivotBoxing.MemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxPropertyMemberKeyRowSmallBatch() => UnpivotBoxing.MemberKeyToProperty();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotNullableKeyToLongThrowsRowSmallBatch() => UnpivotBoxing.NullableKeyToLongThrows();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxInitializerMemberKeyRowSmallBatch() => UnpivotBoxing.InitializerMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxInitializerComputedKeyRowSmallBatch() => UnpivotBoxing.InitializerComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxAnonymousMemberKeyRowSmallBatch() => UnpivotBoxing.AnonymousMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxAnonymousComputedKeyRowSmallBatch() => UnpivotBoxing.AnonymousComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxConstructedKeyRowSmallBatch() => UnpivotBoxing.ConstructedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxComputedKeyRowSmallBatch() => UnpivotBoxing.ComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapMemberKeyRowSmallBatch() => UnpivotWrapping.MemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapInitializerMemberKeyRowSmallBatch() => UnpivotWrapping.InitializerMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapInitializerComputedKeyRowSmallBatch() => UnpivotWrapping.InitializerComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapAnonymousMemberKeyRowSmallBatch() => UnpivotWrapping.AnonymousMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapAnonymousComputedKeyRowSmallBatch() => UnpivotWrapping.AnonymousComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapConstructedKeyRowSmallBatch() => UnpivotWrapping.ConstructedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapComputedKeyRowSmallBatch() => UnpivotWrapping.ComputedKey();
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
        public void PivotWrapNullableKeyRowSmallBatch() => PivotBoxing.KeyToNullable();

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

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxMemberKeyColumnar() => UnpivotBoxing.MemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxPropertyMemberKeyColumnar() => UnpivotBoxing.MemberKeyToProperty();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotNullableKeyToLongThrowsColumnar() => UnpivotBoxing.NullableKeyToLongThrows();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxInitializerMemberKeyColumnar() => UnpivotBoxing.InitializerMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxInitializerComputedKeyColumnar() => UnpivotBoxing.InitializerComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxAnonymousMemberKeyColumnar() => UnpivotBoxing.AnonymousMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxAnonymousComputedKeyColumnar() => UnpivotBoxing.AnonymousComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxConstructedKeyColumnar() => UnpivotBoxing.ConstructedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxComputedKeyColumnar() => UnpivotBoxing.ComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapMemberKeyColumnar() => UnpivotWrapping.MemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapInitializerMemberKeyColumnar() => UnpivotWrapping.InitializerMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapInitializerComputedKeyColumnar() => UnpivotWrapping.InitializerComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapAnonymousMemberKeyColumnar() => UnpivotWrapping.AnonymousMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapAnonymousComputedKeyColumnar() => UnpivotWrapping.AnonymousComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapConstructedKeyColumnar() => UnpivotWrapping.ConstructedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapComputedKeyColumnar() => UnpivotWrapping.ComputedKey();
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
        public void PivotWrapNullableKeyColumnar() => PivotBoxing.KeyToNullable();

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

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxMemberKeyColumnarSmallBatch() => UnpivotBoxing.MemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxPropertyMemberKeyColumnarSmallBatch() => UnpivotBoxing.MemberKeyToProperty();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotNullableKeyToLongThrowsColumnarSmallBatch() => UnpivotBoxing.NullableKeyToLongThrows();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxInitializerMemberKeyColumnarSmallBatch() => UnpivotBoxing.InitializerMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxInitializerComputedKeyColumnarSmallBatch() => UnpivotBoxing.InitializerComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxAnonymousMemberKeyColumnarSmallBatch() => UnpivotBoxing.AnonymousMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxAnonymousComputedKeyColumnarSmallBatch() => UnpivotBoxing.AnonymousComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxConstructedKeyColumnarSmallBatch() => UnpivotBoxing.ConstructedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotBoxComputedKeyColumnarSmallBatch() => UnpivotBoxing.ComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapMemberKeyColumnarSmallBatch() => UnpivotWrapping.MemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapInitializerMemberKeyColumnarSmallBatch() => UnpivotWrapping.InitializerMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapInitializerComputedKeyColumnarSmallBatch() => UnpivotWrapping.InitializerComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapAnonymousMemberKeyColumnarSmallBatch() => UnpivotWrapping.AnonymousMemberKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapAnonymousComputedKeyColumnarSmallBatch() => UnpivotWrapping.AnonymousComputedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapConstructedKeyColumnarSmallBatch() => UnpivotWrapping.ConstructedKey();

        [TestMethod, TestCategory("Gated")]
        public void UnpivotWrapComputedKeyColumnarSmallBatch() => UnpivotWrapping.ComputedKey();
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
        public void PivotWrapNullableKeyColumnarSmallBatch() => PivotBoxing.KeyToNullable();

        [TestMethod, TestCategory("Gated")]
        public void PivotNullableKeyToIntThrowsColumnarSmallBatch() => PivotBoxing.NullableKeyToIntThrows();
    }
}
