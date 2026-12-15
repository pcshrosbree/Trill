using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Runtime.Serialization;
using Microsoft.StreamProcessing;
using Microsoft.StreamProcessing.Serializer;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting.Serializer
{
    /// <summary>
    /// Compiler-generated storage in the state serializer, checkpoints and binary streams.
    /// </summary>
    [TestClass]
    public class CompilerGeneratedFieldTests : TestWithConfigSettingsWithoutMemoryLeakDetection
    {
        public class GetSet
        {
            public int K { get; set; }
        }

        public class PrivateSet
        {
            public PrivateSet() { }

            public PrivateSet(int k) => this.K = k;

            public int K { get; private set; }
        }

        public class InitOnly
        {
            public int K { get; init; }
        }

        /// <summary>The getter is compiler-generated and the setter is not, so the property alone is not written.</summary>
        public class CustomSetter
        {
            public int K { get; set => field = value; }
        }

        public class DerivedGetSet : GetSet
        {
            public int J { get; set; }
        }

        public class WithEvent
        {
            public event EventHandler Changed;

            public int K { get; set; }

            public void Raise() => this.Changed?.Invoke(this, EventArgs.Empty);
        }

        public class GetOnly
        {
            public GetOnly() { }

            public GetOnly(int k) => this.K = k;

            public int K { get; }
        }

        /// <summary>The parameterless constructor would restore this value; the type is refused all the same.</summary>
        public class GetOnlyInitialized
        {
            public int Version { get; } = 1;
        }

        public class DerivedFromGetOnly : GetOnly
        {
            public int J { get; set; }
        }

        /// <summary>The base type's written K does not cover this type's own read-only K.</summary>
        public class HidingGetOnly : GetSet
        {
            public HidingGetOnly() { }

            public HidingGetOnly(int k) => this.K = k;

            public new int K { get; }
        }

        public readonly struct ReadonlyGetOnly
        {
            public ReadonlyGetOnly(int k) => this.K = k;

            public int K { get; }
        }

        /// <summary>The remedy the refusal names, for a readonly struct: an init accessor.</summary>
        public readonly struct ReadonlyInit
        {
            public int K { get; init; }
        }

        /// <summary>Two backing fields whose names differ only in case.</summary>
        public class CaseClash
        {
            public int K { get; set => field = value; }

#pragma warning disable SA1300 // the lower-case name is the point of the test
            public int k { get; set => field = value; }
#pragma warning restore SA1300
        }

        /// <summary>A written auto-property's backing field clashes, by case, with an uncovered one.</summary>
        public class MixedClash
        {
            public int K { get; set; }

#pragma warning disable SA1300 // the lower-case name is the point of the test
            public int k { get; set => field = value; }
#pragma warning restore SA1300
        }

        public class CustomBase
        {
            public int K { get; set => field = value; }
        }

        /// <summary>Same-named backing fields in two declaring types: each lookup finds its own.</summary>
        public class CustomDerived : CustomBase
        {
            public new int K { get; set => field = value; }
        }

        /// <summary>A data contract keeps its own rule: only its data members are written.</summary>
        [DataContract]
        public class ContractWithGetOnly
        {
            public ContractWithGetOnly() { }

            public ContractWithGetOnly(int k, int skipped)
            {
                this.K = k;
                this.Skipped = skipped;
            }

            [DataMember]
            public int K { get; set; }

            public int Skipped { get; }
        }

        [TestMethod, TestCategory("Gated")]
        public void OtherRulesKeepTheirMembers()
        {
            CollectionAssert.AreEqual(new[] { "K" }, MemberNames(typeof(ContractWithGetOnly)));
            var contract = RoundTrip(new ContractWithGetOnly(5, 6));
            Assert.AreEqual(5, contract.K);
            Assert.AreEqual(0, contract.Skipped);
            CollectionAssert.AreEqual(new[] { "Item1", "Item2" }, MemberNames(typeof(Tuple<int, int>)));
            Assert.AreEqual(Tuple.Create(1, 2), RoundTrip(Tuple.Create(1, 2)));
        }

        [TestMethod, TestCategory("Gated")]
        public void ReadonlyStructWithInitRoundTrips()
        {
            CollectionAssert.AreEqual(new[] { "K" }, MemberNames(typeof(ReadonlyInit)));
            Assert.AreEqual(5, RoundTrip(new ReadonlyInit { K = 5 }).K);
        }

        [TestMethod, TestCategory("Gated")]
        public void BackingFieldsDifferingOnlyInCaseAreRefused()
        {
            AssertRefused<CaseClash>("CaseClash.<K>k__BackingField");
            AssertRefused<MixedClash>("MixedClash.<k>k__BackingField");
        }

        [TestMethod, TestCategory("Gated")]
        public void SameNamedBackingFieldsInTwoDeclaringTypesRoundTrip()
        {
            var value = new CustomDerived { K = 5 };
            ((CustomBase)value).K = 7;
            var back = RoundTrip(value);
            Assert.AreEqual(5, back.K);
            Assert.AreEqual(7, ((CustomBase)back).K);
        }

        [TestMethod, TestCategory("Gated")]
        public void WrittenAutoPropertiesKeepTheirMembers()
        {
            // A covered backing field is not written a second time, so these formats are unchanged.
            AssertSameMembersAsColumnar(typeof(GetSet));
            AssertSameMembersAsColumnar(typeof(PrivateSet));
            AssertSameMembersAsColumnar(typeof(InitOnly));
            AssertSameMembersAsColumnar(typeof(DerivedGetSet));
            AssertSameMembersAsColumnar(typeof(WithEvent));

            Assert.AreEqual(5, RoundTrip(new GetSet { K = 5 }).K);
            Assert.AreEqual(5, RoundTrip(new PrivateSet(5)).K);
            Assert.AreEqual(5, RoundTrip(new InitOnly { K = 5 }).K);
            var derived = RoundTrip(new DerivedGetSet { K = 5, J = 6 });
            Assert.AreEqual(5, derived.K);
            Assert.AreEqual(6, derived.J);
            Assert.AreEqual(5, RoundTrip(new WithEvent { K = 5 }).K);
        }

        [TestMethod, TestCategory("Gated")]
        public void UncoveredWritableBackingFieldIsWritten()
        {
            CollectionAssert.AreEqual(
                new[] { "<K>k__BackingField" },
                typeof(CustomSetter).ResolveSerializerMembers().Select(m => m.OriginalName).ToArray());
            Assert.AreEqual(5, RoundTrip(new CustomSetter { K = 5 }).K);
        }

        [TestMethod, TestCategory("Gated")]
        public void ColumnarMembersAreUnchanged()
        {
            // Columnar mode takes its columns from GetAnnotatedFields, which still finds no members here and so
            // keeps the whole payload as one column.
            foreach (var type in new[] { typeof(CustomSetter), typeof(GetOnly), typeof(ReadonlyGetOnly) })
            {
                var annotated = type.GetAnnotatedFields();
                Assert.IsTrue(annotated.Item2, type.Name);
                CollectionAssert.AreEqual(new[] { "payload" }, annotated.Item1.Select(f => f.OriginalName).ToArray(), type.Name);
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void ReadOnlyBackingFieldIsRefused()
        {
            AssertRefused<GetOnly>("GetOnly.<K>k__BackingField");
            AssertRefused<GetOnlyInitialized>("GetOnlyInitialized.<Version>k__BackingField");
            AssertRefused<DerivedFromGetOnly>("GetOnly.<K>k__BackingField");
            AssertRefused<HidingGetOnly>("HidingGetOnly.<K>k__BackingField");
            AssertRefused<ReadonlyGetOnly>("ReadonlyGetOnly.<K>k__BackingField");
        }

        [TestMethod, TestCategory("Gated")]
        public void CheckpointKeepsAnUncoveredWritableBackingField()
        {
            foreach (var row in new[] { true, false })
            {
                Config.ForceRowBasedExecution = row;
                CollectionAssert.AreEqual(new[] { 5 }, CheckpointJoin(new GetSet { K = 5 }).Select(v => v.K).ToArray());
                CollectionAssert.AreEqual(new[] { 5 }, CheckpointJoin(new InitOnly { K = 5 }).Select(v => v.K).ToArray());
                CollectionAssert.AreEqual(new[] { 5 }, CheckpointJoin(new CustomSetter { K = 5 }).Select(v => v.K).ToArray());
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void CheckpointRefusesAReadOnlyBackingField()
        {
            foreach (var row in new[] { true, false })
            {
                Config.ForceRowBasedExecution = row;
                AssertChainHasSerializationException(() => CheckpointJoin(new GetOnly(5)), "GetOnly.<K>k__BackingField");
                AssertChainHasSerializationException(() => CheckpointJoin(new ReadonlyGetOnly(5)), "ReadonlyGetOnly.<K>k__BackingField");
            }
        }

        [TestMethod, TestCategory("Gated")]
        public void BinaryStreamKeepsAnUncoveredWritableBackingField()
        {
            foreach (var row in new[] { true, false })
            {
                Config.ForceRowBasedExecution = row;
                var input = new[] { StreamEvent.CreatePoint(1, new CustomSetter { K = 5 }) };
                using var stream = new MemoryStream();
                input.ToObservable().ToStreamable().ToBinaryStream(stream);
                stream.Position = 0;
                var output = stream.ToStreamable<CustomSetter>().ToStreamEventObservable()
                    .Where(e => e.IsData).Select(e => e.Payload.K).ToEnumerable().ToArray();
                CollectionAssert.AreEqual(new[] { 5 }, output);
            }
        }

        private static string[] MemberNames(Type type)
            => type.ResolveSerializerMembers().Select(m => m.OriginalName).ToArray();

        private static void AssertSameMembersAsColumnar(Type type)
            => CollectionAssert.AreEqual(
                type.ResolveMembers().Select(m => m.DeclaringType.Name + "." + m.OriginalName).ToArray(),
                type.ResolveSerializerMembers().Select(m => m.DeclaringType.Name + "." + m.OriginalName).ToArray(),
                type.Name);

        private static void AssertRefused<T>(string fieldName)
        {
            var e = Assert.ThrowsException<SerializationException>(() => StreamSerializer.Create<T>());
            StringAssert.Contains(e.Message, fieldName);
        }

        private static void AssertChainHasSerializationException(Action action, string fieldName)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                for (var inner = e; inner != null; inner = inner.InnerException)
                {
                    if (inner is SerializationException && inner.Message.Contains(fieldName, StringComparison.Ordinal)) return;
                }

                throw;
            }

            Assert.Fail("Expected a SerializationException.");
        }

        private static T RoundTrip<T>(T value)
        {
            var serializer = StreamSerializer.Create<T>();
            using var stream = new MemoryStream();
            serializer.Serialize(stream, value);
            stream.Position = 0;
            return serializer.Deserialize(stream);
        }

        /// <summary>
        /// A Join holds a left start edge across a checkpoint; after the restore, a right edge joins with it and the
        /// result is the left payload as restored.
        /// </summary>
        private static List<T> CheckpointJoin<T>(T value)
        {
            using var state = new MemoryStream();
            var container1 = new QueryContainer();
            var left1 = new Subject<StreamEvent<T>>();
            var right1 = new Subject<StreamEvent<int>>();
            var query1 = container1.RegisterInput(left1).Join(container1.RegisterInput(right1), a => 0, b => 0, (a, b) => a);
            container1.RegisterOutput(query1).Where(e => e.IsData).ForEachAsync(e => { });
            var process1 = container1.Restore(null);
            left1.OnNext(StreamEvent.CreateStart(1, value));
            process1.Checkpoint(state);
            state.Position = 0;

            var container2 = new QueryContainer();
            var left2 = new Subject<StreamEvent<T>>();
            var right2 = new Subject<StreamEvent<int>>();
            var query2 = container2.RegisterInput(left2).Join(container2.RegisterInput(right2), a => 0, b => 0, (a, b) => a);
            var output = new List<T>();
            var done = container2.RegisterOutput(query2).Where(e => e.IsData).ForEachAsync(e => output.Add(e.Payload));
            container2.Restore(state);
            right2.OnNext(StreamEvent.CreateStart(2, 0));
            left2.OnCompleted();
            right2.OnCompleted();
            done.Wait();
            return output;
        }
    }
}
