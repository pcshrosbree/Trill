// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // A class that is its own payload comparer, which compares references.
    public sealed class PayloadComparerSelfReference : IEqualityComparerExpression<PayloadComparerSelfReference>
    {
        public string Name;
        public int Value;

        public Expression<Func<PayloadComparerSelfReference, PayloadComparerSelfReference, bool>> GetEqualsExpr() => (x, y) => ReferenceEquals(x, y);

        public Expression<Func<PayloadComparerSelfReference, int>> GetGetHashCodeExpr() => x => RuntimeHelpers.GetHashCode(x);
    }

    // A class that is its own IEqualityComparer<T>, which compares references: Trill's default calls it.
    public sealed class PayloadComparerSelfReferenceEquality : IEqualityComparer<PayloadComparerSelfReferenceEquality>
    {
        public string Name;
        public int Value;

        public bool Equals(PayloadComparerSelfReferenceEquality x, PayloadComparerSelfReferenceEquality y) => ReferenceEquals(x, y);

        public int GetHashCode(PayloadComparerSelfReferenceEquality obj) => RuntimeHelpers.GetHashCode(obj);
    }

    // A class Trill compares by its members, one of which is compared by its type's own IEqualityComparer<T>.
    public sealed class PayloadComparerMemberHolder
    {
        public PayloadComparerSelfReferenceEquality Member;
        public int Value;
    }

    // A class Trill compares by its members, with a struct of 65 ints among them: its comparison holds more than 64
    // member comparisons, so its comparer calls MemberEquality for the struct.
    public sealed class PayloadComparerWideMemberHolder
    {
        public string Name;
        public int Value;
        public ClassByMembersFirstUseInner<PayloadComparerWideTag> Wide;
    }

    // Only makes ClassByMembersFirstUseInner a type of its own here. The holder cannot be the tag: a member whose type
    // names the class can hold the class again, and Trill then does not compare the class by its members.
    public struct PayloadComparerWideTag
    {
    }

    // A class Trill compares by its members, with a struct of more than 1,024 bytes as a property: its comparer compares
    // the struct in PropertyEquality, which it passes the payload itself.
    public sealed class PayloadComparerLargePropertyHolder
    {
        public string Name { get; set; }

        public int Value { get; set; }

        public ClassByMembersPad1025 Pad { get; set; }
    }

    // A payload comparer that Trill did not build and whose expressions use the payload itself, set on the input or
    // given by the type: on rows converted from columnar batches, Join, WhereNotExists and ClipEventDuration throw where
    // their rows would depend on an end edge that missed its start edge, if the comparer compares references. Row mode
    // gives the rows; strict columnar mode refuses Join's and WhereNotExists's comparer when the query is built, and runs
    // Clip on converted rows. A comparer that compares values gives row mode's rows. The query may stop in the middle of
    // a batch, so these tests do not check the memory pools.
    public abstract class PayloadComparerIdentityTestsBase : TestWithConfigSettingsWithoutMemoryLeakDetection
    {
        private static readonly IEqualityComparerExpression<JoinPayload> ByReference
            = new EqualityComparerExpression<JoinPayload>((x, y) => ReferenceEquals(x, y), x => RuntimeHelpers.GetHashCode(x));

        private static readonly IEqualityComparerExpression<JoinPayload> ByValue
            = new EqualityComparerExpression<JoinPayload>((x, y) => SameValues(x, y), x => ValueHash(x));

        private readonly bool columnar;
        private readonly bool strict;

        internal PayloadComparerIdentityTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
        {
            this.columnar = columnar;
            this.strict = strict;
        }

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesWithAReferenceComparerSetOnTheInput()
            => this.RowsOrCannotTell(
                "Join", "SimpleTesting.JoinPayload", JoinClassPayloadHelpers.JoinedEdges,
                () => Plain(ByReference).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.IntText, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesWithAReferenceComparerSetOnTheInput()
            => this.RowsOrCannotTell(
                "WhereNotExists", "SimpleTesting.JoinPayload", JoinClassPayloadHelpers.UnmatchedEdges,
                () => Plain(ByReference).WhereNotExists(JoinClassPayloadHelpers.PointAtFive()), JoinClassPayloadHelpers.PlainText, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void ClipOnConvertedEdgesWithAReferenceComparerSetOnTheInput()
            => this.RowsOrCannotTell(
                "ClipEventDuration", "SimpleTesting.JoinPayload", ClipIdentityHelpers.ClippedEdges,
                () => Plain(ByReference).ColumnToRow().ClipEventDuration(ClipIdentityHelpers.PointAt(8)), JoinClassPayloadHelpers.PlainText, refusedWhenStrict: false);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfATypeThatComparesItsReferences()
            => this.RowsOrCannotTell(
                "Join", "SimpleTesting.PayloadComparerSelfReference", JoinClassPayloadHelpers.JoinedEdges,
                () => SelfReference().Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.IntText, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesOfATypeThatComparesItsReferences()
            => this.RowsOrCannotTell(
                "WhereNotExists", "SimpleTesting.PayloadComparerSelfReference", JoinClassPayloadHelpers.UnmatchedEdges,
                () => SelfReference().WhereNotExists(JoinClassPayloadHelpers.PointAtFive()), SelfReferenceText, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void ClipOnConvertedEdgesOfATypeThatComparesItsReferences()
            => this.RowsOrCannotTell(
                "ClipEventDuration", "SimpleTesting.PayloadComparerSelfReference", ClipIdentityHelpers.ClippedEdges,
                () => SelfReference().ColumnToRow().ClipEventDuration(ClipIdentityHelpers.PointAt(8)), SelfReferenceText, refusedWhenStrict: false);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfATypeWhoseEqualityComparerComparesReferences()
            => this.RowsOrCannotTell(
                "Join", "SimpleTesting.PayloadComparerSelfReferenceEquality", JoinClassPayloadHelpers.JoinedEdges,
                () => SelfReferenceEquality().Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.IntText, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesOfATypeWhoseEqualityComparerComparesReferences()
            => this.RowsOrCannotTell(
                "WhereNotExists", "SimpleTesting.PayloadComparerSelfReferenceEquality", JoinClassPayloadHelpers.UnmatchedEdges,
                () => SelfReferenceEquality().WhereNotExists(JoinClassPayloadHelpers.PointAtFive()), SelfReferenceEqualityText, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void ClipOnConvertedEdgesOfATypeWhoseEqualityComparerComparesReferences()
            => this.RowsOrCannotTell(
                "ClipEventDuration", "SimpleTesting.PayloadComparerSelfReferenceEquality", ClipIdentityHelpers.ClippedEdges,
                () => SelfReferenceEquality().ColumnToRow().ClipEventDuration(ClipIdentityHelpers.PointAt(8)), SelfReferenceEqualityText, refusedWhenStrict: false);

        // The control: a comparer that uses the payload itself but compares values matches each converted end edge.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesWithAValueComparerSetOnTheInput()
            => this.Gives(JoinClassPayloadHelpers.JoinedEdges, () => Plain(ByValue).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.IntText, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesWithAValueComparerSetOnTheInput()
            => this.Gives(JoinClassPayloadHelpers.UnmatchedEdges, () => Plain(ByValue).WhereNotExists(JoinClassPayloadHelpers.PointAtFive()), JoinClassPayloadHelpers.PlainText, refusedWhenStrict: true);

        // a1 stays open, and an end edge of b2 from 1 to 7 has no start edge, so the input is malformed: an operator
        // that checks it would throw. A comparer that reads only the fields, and Trill's comparer for a type that
        // implements IEquatable<T>, compare values, so Clip does not check, and every mode gives row mode's rows.
        [TestMethod, TestCategory("Gated")]
        public void ClipOnConvertedRowsWithAFieldComparerDoesNotCheck()
            => this.Gives(
                "1+:a1, end 1-8:a1",
                () => ClipIdentityHelpers.Converted(ClipIdentityHelpers.OpenStartAndEnd(JoinClassPayloadHelpers.Plain("a", 1), 1, JoinClassPayloadHelpers.Plain("b", 2)))
                    .SetProperty().PayloadEqualityComparer(ClipIdentityHelpers.Fields).ClipEventDuration(ClipIdentityHelpers.PointAt(8)),
                JoinClassPayloadHelpers.PlainText,
                refusedWhenStrict: false);

        // A class Trill compares by its members: its comparer uses the payload itself to test for null, but Trill built it
        // and it compares values. Join converts its input in columnar mode; Clip reads converted rows.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnMalformedEdgesOfAClassComparedByItsMembersDoesNotCheck()
            => this.Gives(
                "1+:7, end 1-7:7, end 1-20:7",
                () => JoinClassPayloadHelpers.Ingress(false, ClipIdentityHelpers.OpenStartAndEnd(JoinClassPayloadHelpers.Plain("a", 1), 1, JoinClassPayloadHelpers.Plain("b", 2)))
                    .Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.IntText,
                refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void ClipOnConvertedRowsOfAClassComparedByItsMembersDoesNotCheck()
            => this.Gives(
                "1+:a1, end 1-8:a1",
                () => ClipIdentityHelpers.Converted(ClipIdentityHelpers.OpenStartAndEnd(JoinClassPayloadHelpers.Plain("a", 1), 1, JoinClassPayloadHelpers.Plain("b", 2)))
                    .ClipEventDuration(ClipIdentityHelpers.PointAt(8)),
                JoinClassPayloadHelpers.PlainText,
                refusedWhenStrict: false);

        // As the two tests above, for a class whose comparer calls MemberEquality for a member, and for one whose comparer
        // passes the payload itself to PropertyEquality. Trill built both comparers and they compare values, so neither
        // is checked. Each first asserts that its comparer makes that call.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnMalformedEdgesOfAClassThatCallsMemberEqualityDoesNotCheck()
            => this.Gives(
                "1+:7, end 1-7:7, end 1-20:7",
                () => MalformedEdges(WideHolder, typeof(Microsoft.StreamProcessing.Internal.MemberEquality<>)).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.IntText,
                refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void ClipOnConvertedRowsOfAClassThatCallsMemberEqualityDoesNotCheck()
            => this.Gives(
                "1+:a1, end 1-8:a1",
                () => MalformedEdges(WideHolder, typeof(Microsoft.StreamProcessing.Internal.MemberEquality<>)).ColumnToRow().ClipEventDuration(ClipIdentityHelpers.PointAt(8)),
                p => p.Name + p.Value,
                refusedWhenStrict: false);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnMalformedEdgesOfAClassThatCallsPropertyEqualityDoesNotCheck()
            => this.Gives(
                "1+:7, end 1-7:7, end 1-20:7",
                () => MalformedEdges(LargePropertyHolder, typeof(Microsoft.StreamProcessing.Internal.PropertyEquality<>)).Join(JoinClassPayloadHelpers.Seven(), (l, r) => r),
                JoinClassPayloadHelpers.IntText,
                refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void ClipOnConvertedRowsOfAClassThatCallsPropertyEqualityDoesNotCheck()
            => this.Gives(
                "1+:a1, end 1-8:a1",
                () => MalformedEdges(LargePropertyHolder, typeof(Microsoft.StreamProcessing.Internal.PropertyEquality<>)).ColumnToRow().ClipEventDuration(ClipIdentityHelpers.PointAt(8)),
                p => p.Name + p.Value,
                refusedWhenStrict: false);

        // A class compared by its members, whose member's type compares references with its own IEqualityComparer<T>: a
        // converted row keeps the member's object, so each end edge still finds its start edge, and the malformed end edge
        // is not checked.
        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfAClassWhoseMemberComparesReferences()
            => this.Gives(JoinClassPayloadHelpers.JoinedEdges, () => MemberHolders().Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.IntText, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void ClipOnConvertedEdgesOfAClassWhoseMemberComparesReferences()
            => this.Gives(ClipIdentityHelpers.ClippedEdges, () => MemberHolders().ColumnToRow().ClipEventDuration(ClipIdentityHelpers.PointAt(8)), MemberHolderText, refusedWhenStrict: false);

        [TestMethod, TestCategory("Gated")]
        public void ClipOnConvertedRowsOfAClassWhoseMemberComparesReferencesDoesNotCheck()
            => this.Gives(
                "1+:a1, end 1-8:a1",
                () => JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(1, MemberHolder("a", 1)), StreamEvent.CreateEnd(7, 1, MemberHolder("b", 2)))
                    .ColumnToRow().ClipEventDuration(ClipIdentityHelpers.PointAt(8)),
                MemberHolderText,
                refusedWhenStrict: false);

        [TestMethod, TestCategory("Gated")]
        public void ClipOnConvertedRowsOfAnEquatableTypeDoesNotCheck()
            => this.Gives(
                "1+:a1, end 1-8:a1",
                () => JoinClassPayloadHelpers.Ingress(
                        false,
                        StreamEvent.CreateStart(1, new JoinEquatablePayload { Name = "a", Value = 1 }),
                        StreamEvent.CreateEnd(7, 1, new JoinEquatablePayload { Name = "b", Value = 2 }))
                    .ColumnToRow().ClipEventDuration(ClipIdentityHelpers.PointAt(8)),
                p => p.Name + p.Value,
                refusedWhenStrict: false);

        internal static bool SameValues(JoinPayload x, JoinPayload y) => x is null ? y is null : y is not null && x.Name == y.Name && x.Value == y.Value;

        internal static int ValueHash(JoinPayload x) => x is null ? 0 : x.Value;

        // a1 over [1,7) and b2 over [4,9) as start and end edges, with the comparer set on the input.
        private static IStreamable<Empty, JoinPayload> Plain(IEqualityComparerExpression<JoinPayload> comparer)
            => JoinClassPayloadHelpers.Edges(JoinClassPayloadHelpers.Plain).SetProperty().PayloadEqualityComparer(comparer);

        private static IStreamable<Empty, PayloadComparerSelfReference> SelfReference()
            => JoinClassPayloadHelpers.Edges((n, v) => new PayloadComparerSelfReference { Name = n, Value = v });

        private static string SelfReferenceText(PayloadComparerSelfReference p) => p.Name + p.Value;

        private static IStreamable<Empty, PayloadComparerSelfReferenceEquality> SelfReferenceEquality()
            => JoinClassPayloadHelpers.Edges((n, v) => new PayloadComparerSelfReferenceEquality { Name = n, Value = v });

        private static string SelfReferenceEqualityText(PayloadComparerSelfReferenceEquality p) => p.Name + p.Value;

        private static IStreamable<Empty, PayloadComparerMemberHolder> MemberHolders() => JoinClassPayloadHelpers.Edges(MemberHolder);

        private static PayloadComparerMemberHolder MemberHolder(string name, int value)
            => new PayloadComparerMemberHolder { Member = new PayloadComparerSelfReferenceEquality { Name = name, Value = value }, Value = value };

        private static string MemberHolderText(PayloadComparerMemberHolder p) => p.Member.Name + p.Value;

        private static PayloadComparerWideMemberHolder WideHolder(string name, int value) => new PayloadComparerWideMemberHolder { Name = name, Value = value };

        private static PayloadComparerLargePropertyHolder LargePropertyHolder(string name, int value) => new PayloadComparerLargePropertyHolder { Name = name, Value = value };

        // a1 starts at 1 and stays open; then an end edge to 7 from 1 with payload b2, which matches no start edge. First
        // asserts that T's default comparer calls the given helper.
        private static IStreamable<Empty, T> MalformedEdges<T>(Func<string, int, T> make, Type helper)
        {
            Assert.AreNotEqual(0, HelperCalls.In(EqualityComparerExpression<T>.Default.GetEqualsExpr(), helper), typeof(T).Name + "'s comparer does not call " + helper.Name);
            return JoinClassPayloadHelpers.Ingress(false, StreamEvent.CreateStart(1, make("a", 1)), StreamEvent.CreateEnd(7, 1, make("b", 2)));
        }

        // Strict columnar mode refuses the comparer when the query is built, if the operator reads columnar batches.
        private bool Refused<T>(Func<IStreamable<Empty, T>> build, bool refusedWhenStrict)
        {
            if (!this.strict || !refusedWhenStrict) return false;
            Assert.ThrowsException<StreamProcessingException>(() => build());
            return true;
        }

        private void Gives<T>(string rowModeRows, Func<IStreamable<Empty, T>> build, Func<T, string> text, bool refusedWhenStrict)
        {
            if (this.Refused(build, refusedWhenStrict)) return;
            Assert.AreEqual(rowModeRows, JoinClassPayloadHelpers.Rows(build(), text));
        }

        // Row mode gives the rows; otherwise, unless strict columnar mode refuses the query, the operator throws for lost
        // payload identity.
        private void RowsOrCannotTell<T>(string operatorName, string payloadType, string rowModeRows, Func<IStreamable<Empty, T>> build, Func<T, string> text, bool refusedWhenStrict)
        {
            if (this.Refused(build, refusedWhenStrict)) return;
            if (!this.columnar)
            {
                Assert.AreEqual(rowModeRows, JoinClassPayloadHelpers.Rows(build(), text));
                return;
            }

            Exception thrown = null;
            try
            {
                JoinClassPayloadHelpers.Rows(build(), text);
            }
            catch (Exception e)
            {
                thrown = e;
                while (thrown is AggregateException && thrown.InnerException != null)
                {
                    thrown = thrown.InnerException;
                }
            }

            Assert.IsInstanceOfType(thrown, typeof(InvalidOperationException), thrown?.ToString() ?? "no exception");
            StringAssert.StartsWith(thrown.Message, operatorName + " cannot tell whether an end edge of payload type '" + payloadType + "' ended a start edge", thrown.ToString());
        }

        // Counts the calls to methods of a generic helper type, such as MemberEquality<>, in an expression.
        private sealed class HelperCalls : ExpressionVisitor
        {
            private readonly Type helper;
            private int count;

            private HelperCalls(Type helper) => this.helper = helper;

            public static int In(Expression e, Type helper)
            {
                var v = new HelperCalls(helper);
                v.Visit(e);
                return v.count;
            }

            protected override Expression VisitMethodCall(MethodCallExpression node)
            {
                var t = node.Method.DeclaringType;
                if (t.IsGenericType && t.GetGenericTypeDefinition() == this.helper) this.count++;
                return base.VisitMethodCall(node);
            }
        }
    }

    [TestClass]
    public class PayloadComparerIdentityTestsRow : PayloadComparerIdentityTestsBase
    {
        public PayloadComparerIdentityTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class PayloadComparerIdentityTestsColumnar : PayloadComparerIdentityTestsBase
    {
        public PayloadComparerIdentityTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class PayloadComparerIdentityTestsColumnarStrict : PayloadComparerIdentityTestsBase
    {
        public PayloadComparerIdentityTestsColumnarStrict() : base(true, true) { }
    }
}
