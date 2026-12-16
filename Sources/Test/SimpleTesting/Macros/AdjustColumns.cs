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
    [TestClass]
    public class AdjustColumnsTestsRow : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public AdjustColumnsTestsRow() : base(
            new ConfigModifier()
            .ForceRowBasedExecution(true)
            .DontFallBackToRowBasedExecution(true))
        { }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsTrivialRow()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Select(() => new WideStruct1())
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct1.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsDropRow()
        {
            var input = WideStruct2.GetTestData()
                .ToStreamable()
                .Select(() => new WideStruct1())
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct1.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsAddViaFormulaRow()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Select(
                    () => new WideStruct2(),
                    o => o.Key2,
                    o => o.Key1 == "c" ? "e" : "d")
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct2.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsAddViaDictionaryRow()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Select(() => new WideStruct2(), new Dictionary<string, Expression<Func<WideStruct1, object>>>
                    {
                        { "Key2", o => (o.Key1 == "c" ? "e" : "d") }
                    })
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct2.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxViaDictionaryRow() => AdjustColumnsBoxing.ViaDictionary();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxViaFormulaRow() => AdjustColumnsBoxing.ViaFormula();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxCommonFieldRow() => AdjustColumnsBoxing.CommonField();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsNullableViaDictionaryRow() => AdjustColumnsBoxing.NullableViaDictionary();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxPropertyViaDictionaryRow() => AdjustColumnsBoxing.ViaDictionaryToProperty();
    }

    [TestClass]
    public class AdjustColumnsTestsRowSmallBatch : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public AdjustColumnsTestsRowSmallBatch() : base(
            new ConfigModifier()
            .DataBatchSize(100)
            .ForceRowBasedExecution(true)
            .DontFallBackToRowBasedExecution(true))
        { }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsTrivialRowSmallBatch()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Select(() => new WideStruct1())
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct1.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsDropRowSmallBatch()
        {
            var input = WideStruct2.GetTestData()
                .ToStreamable()
                .Select(() => new WideStruct1())
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct1.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsAddViaFormulaRowSmallBatch()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Select(
                    () => new WideStruct2(),
                    o => o.Key2,
                    o => o.Key1 == "c" ? "e" : "d")
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct2.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsAddViaDictionaryRowSmallBatch()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Select(() => new WideStruct2(), new Dictionary<string, Expression<Func<WideStruct1, object>>>
                    {
                        { "Key2", o => (o.Key1 == "c" ? "e" : "d") }
                    })
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct2.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxViaDictionaryRowSmallBatch() => AdjustColumnsBoxing.ViaDictionary();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxViaFormulaRowSmallBatch() => AdjustColumnsBoxing.ViaFormula();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxCommonFieldRowSmallBatch() => AdjustColumnsBoxing.CommonField();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsNullableViaDictionaryRowSmallBatch() => AdjustColumnsBoxing.NullableViaDictionary();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxPropertyViaDictionaryRowSmallBatch() => AdjustColumnsBoxing.ViaDictionaryToProperty();
    }

    [TestClass]
    public class AdjustColumnsTestsColumnar : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public AdjustColumnsTestsColumnar() : base(
            new ConfigModifier()
            .ForceRowBasedExecution(false)
            .DontFallBackToRowBasedExecution(true))
        { }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsTrivialColumnar()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Select(() => new WideStruct1())
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct1.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsDropColumnar()
        {
            var input = WideStruct2.GetTestData()
                .ToStreamable()
                .Select(() => new WideStruct1())
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct1.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsAddViaFormulaColumnar()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Select(
                    () => new WideStruct2(),
                    o => o.Key2,
                    o => o.Key1 == "c" ? "e" : "d")
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct2.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsAddViaDictionaryColumnar()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Select(() => new WideStruct2(), new Dictionary<string, Expression<Func<WideStruct1, object>>>
                    {
                        { "Key2", o => (o.Key1 == "c" ? "e" : "d") }
                    })
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct2.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxViaDictionaryColumnar() => AdjustColumnsBoxing.ViaDictionary();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxViaFormulaColumnar() => AdjustColumnsBoxing.ViaFormula();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxCommonFieldColumnar() => AdjustColumnsBoxing.CommonField();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsNullableViaDictionaryColumnar() => AdjustColumnsBoxing.NullableViaDictionary();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxPropertyViaDictionaryColumnar() => AdjustColumnsBoxing.ViaDictionaryToProperty();
    }

    [TestClass]
    public class AdjustColumnsTestsColumnarSmallBatch : TestWithConfigSettingsAndMemoryLeakDetection
    {
        public AdjustColumnsTestsColumnarSmallBatch() : base(
            new ConfigModifier()
            .DataBatchSize(100)
            .ForceRowBasedExecution(false)
            .DontFallBackToRowBasedExecution(true))
        { }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsTrivialColumnarSmallBatch()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Select(() => new WideStruct1())
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct1.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsDropColumnarSmallBatch()
        {
            var input = WideStruct2.GetTestData()
                .ToStreamable()
                .Select(() => new WideStruct1())
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct1.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsAddViaFormulaColumnarSmallBatch()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Select(
                    () => new WideStruct2(),
                    o => o.Key2,
                    o => o.Key1 == "c" ? "e" : "d")
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct2.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsAddViaDictionaryColumnarSmallBatch()
        {
            var input = WideStruct1.GetTestData()
                .ToStreamable()
                .Select(() => new WideStruct2(), new Dictionary<string, Expression<Func<WideStruct1, object>>>
                    {
                        { "Key2", o => (o.Key1 == "c" ? "e" : "d") }
                    })
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.IsTrue(input.SequenceEqual(WideStruct2.GetTestData()));
        }

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxViaDictionaryColumnarSmallBatch() => AdjustColumnsBoxing.ViaDictionary();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxViaFormulaColumnarSmallBatch() => AdjustColumnsBoxing.ViaFormula();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxCommonFieldColumnarSmallBatch() => AdjustColumnsBoxing.CommonField();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsNullableViaDictionaryColumnarSmallBatch() => AdjustColumnsBoxing.NullableViaDictionary();

        [TestMethod, TestCategory("Gated")]
        public void AdjustColumnsBoxPropertyViaDictionaryColumnarSmallBatch() => AdjustColumnsBoxing.ViaDictionaryToProperty();
    }

    public sealed class BoxingSource
    {
        public string Key;
        public int Value;
    }

    public sealed class BoxingTarget
    {
        public string Key;
        public int Value;
        public object Boxed;
    }

    public sealed class BoxingCommonTarget
    {
        public string Key;
        public object Value;
    }

    public sealed class NullableTarget
    {
        public string Key;
        public int Value;
        public int? Wrapped;
    }

    public sealed class BoxingPropertyTarget
    {
        public string Key { get; set; }

        public int Value { get; set; }

        public object Boxed { get; set; }
    }

    /// <summary>
    /// An int formula or an int field bound to an object member of the new type, a field or a property, must
    /// arrive boxed, and an int formula bound to an int? member must arrive wrapped.
    /// </summary>
    internal static class AdjustColumnsBoxing
    {
        private static IStreamable<Empty, BoxingSource> Input()
            => new[]
            {
                new BoxingSource { Key = "a", Value = 1 },
                new BoxingSource { Key = "b", Value = 2 },
                new BoxingSource { Key = "c", Value = 3 },
            }.ToStreamable();

        private static void AssertBoxedInt(object actual, int expected)
        {
            Assert.IsInstanceOfType(actual, typeof(int));
            Assert.AreEqual(expected, (int)actual);
        }

        public static void ViaDictionary()
        {
            var output = Input()
                .Select(() => new BoxingTarget(), new Dictionary<string, Expression<Func<BoxingSource, object>>>
                    {
                        { "Boxed", o => (object)o.Value }
                    })
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.AreEqual(3, output.Count);
            for (int i = 0; i < output.Count; i++)
            {
                Assert.AreEqual(i + 1, output[i].Value);
                AssertBoxedInt(output[i].Boxed, i + 1);
            }
        }

        public static void ViaFormula()
        {
            var output = Input()
                .Select(
                    () => new BoxingTarget(),
                    o => o.Boxed,
                    o => (object)o.Value)
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.AreEqual(3, output.Count);
            for (int i = 0; i < output.Count; i++)
            {
                Assert.AreEqual(i + 1, output[i].Value);
                AssertBoxedInt(output[i].Boxed, i + 1);
            }
        }

        public static void CommonField()
        {
            var output = Input()
                .Select(() => new BoxingCommonTarget())
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.AreEqual(3, output.Count);
            for (int i = 0; i < output.Count; i++)
            {
                Assert.AreEqual(((char)('a' + i)).ToString(), output[i].Key);
                AssertBoxedInt(output[i].Value, i + 1);
            }
        }

        public static void NullableViaDictionary()
        {
            var output = Input()
                .Select(() => new NullableTarget(), new Dictionary<string, Expression<Func<BoxingSource, object>>>
                    {
                        { "Wrapped", o => (object)o.Value }
                    })
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.AreEqual(3, output.Count);
            for (int i = 0; i < output.Count; i++)
            {
                Assert.AreEqual(i + 1, output[i].Value);
                Assert.AreEqual((int?)(i + 1), output[i].Wrapped);
            }
        }

        public static void ViaDictionaryToProperty()
        {
            var output = Input()
                .Select(() => new BoxingPropertyTarget(), new Dictionary<string, Expression<Func<BoxingSource, object>>>
                    {
                        { "Boxed", o => (object)o.Value }
                    })
                .ToAtemporalObservable()
                .ToEnumerable()
                .ToList();

            Assert.AreEqual(3, output.Count);
            for (int i = 0; i < output.Count; i++)
            {
                Assert.AreEqual(i + 1, output[i].Value);
                AssertBoxedInt(output[i].Boxed, i + 1);
            }
        }
    }
}
