// *********************************************************************
// Copyright (c) 2026 Peter Shrosbree.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Numerics;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    public struct PrintedValuePayload
    {
        public int V;
        public short S;
    }

    // Overloads with distinct results, so that another choice shows in the rows.
    public static class PrintedPick
    {
        public static readonly Func<int> Number = () => 9;
        public static readonly Func<string, int> NumberOfText = x => 9;
        public static readonly Func<string, int> NoNumberOfText = null;

        public static bool MakesAnObject(Delegate made) => made.GetType() == typeof(Func<object>);

        public static bool MakesAnInt(Delegate made) => made.GetType() == typeof(Func<int>);

        public static int OfA(Func<string, int> number) => number("a");

        public static int Obj(object o) => 1;

        public static int Obj(string s) => 2;

        public static int Small(short s) => 1;

        public static int Small(int i) => 2;

        public static int Native(nint n) => 1;

        public static int Native(int i) => 2;

        public static bool IsShort(object o) => o is short;

        public static bool IsBig(object o) => o is BigInteger;

        public static bool IsInt(object o) => o is int;

        public static bool IsSomething(object o) => o != null;

        public static int Nullable(int? n) => 1;

        public static int Nullable(int n) => 2;

        public static int Wide(long? n) => 1;

        public static int Wide(int? n) => 2;

        public static bool IsShortBox<T>(T value) => (object)value is short;

        public static bool IsType<T>(T value) => typeof(T) == typeof(Type);

        public static bool IsShortType(Type t) => t == typeof(short);

        public static int OfType(Type t) => 1;

        public static int OfType(System.Reflection.MemberInfo m) => 2;

        public static int First(HasText t) => t.First;

        public static bool HasFirst((int?, int) pair) => pair.Item1.HasValue;

        public static bool IsUtc(DateTime d) => d.Kind == DateTimeKind.Utc;

        public static int NoteOf(LooselyEqual l) => l.Note;

        public static bool IsNegativeZero(HoldsDouble h) => double.IsNegative(h.D);

        public static int Run(Func<object> f) => f() is string ? 1 : 2;
    }

    // Its + is no lifted operator, though it returns a nullable.
    public struct MaybeSum
    {
        public static readonly MaybeSum Only = default;

        public static int? operator +(MaybeSum a, MaybeSum b) => 1;
    }

    // Its Equals ignores Note, so a value that is not the default can equal the default.
    public struct LooselyEqual
    {
        public int Note;

        public override bool Equals(object obj) => obj is LooselyEqual;

        public override int GetHashCode() => 0;
    }

    public struct HoldsDouble
    {
        public double D;
    }

    // Its text closes the call it is written in and comments out the rest of the line.
    public struct HasText
    {
        public int First;

        public override string ToString() => "1)); //";
    }

    public struct HoldsStruct
    {
        public HoldsDouble Inner;
        public float F;

        public override bool Equals(object obj) => obj is HoldsStruct;

        public override int GetHashCode() => 0;
    }

    public struct HoldsNullable
    {
        public int? N;

        public override bool Equals(object obj) => obj is HoldsNullable;

        public override int GetHashCode() => 0;
    }

    // C# picks the second conversion for an operand written as an int.
    public struct Converted
    {
        public int Tag;

        public static explicit operator Converted(short s) => new Converted { Tag = 1 };

        public static explicit operator Converted(int i) => new Converted { Tag = 2 };
    }

    // For x + s with a string s, C# picks the second.
    public sealed class Added
    {
        public static readonly Added Only = new Added();

        public static int operator +(Added a, object o) => 1;

        public static int operator +(Added a, string s) => 2;
    }

    // Reflection sees one field: the first element.
    [System.Runtime.CompilerServices.InlineArray(2)]
    public struct TwoInline
    {
        public int First;

        public override bool Equals(object obj) => obj is TwoInline;

        public override int GetHashCode() => 0;
    }

    public struct HoldsReference
    {
        public object O;
    }

    public interface ISource<out T>
    {
        T Value { get; }

        T Get();
    }

    public sealed class TextSource : ISource<string>
    {
        public static readonly TextSource Only = new TextSource();
        public static readonly object[] Objects = { "a" };
        public static readonly ISource<string> Text = Only;
        public static readonly ISource<object> Any = Only;
        public static readonly string[] Texts = { "a" };
        public static readonly IReadOnlyList<string> TextList = Texts;
        public static readonly IReadOnlyList<object> ObjectList = Objects;

        public string Value => "a";

        public string Get() => "a";
    }

    public interface IShown
    {
        object Value { get; }
    }

    public interface IHiding : IShown
    {
        new string Value { get; }
    }

    public class Shown : IHiding
    {
        public static readonly IShown AsShown = new Hiding();
        public static readonly IHiding AsHiding = new Hiding();

        object IShown.Value => "a";

        string IHiding.Value => "a";

        public object Value => "a";

        public object Other => "a";

        public virtual int Same => 0;
    }

    // C# finds this class's Value, a string, where the tree uses its base's.
    public sealed class Hiding : Shown
    {
        public static readonly Hiding Only = new Hiding();

        public new string Value => "a";

        public new string Other => "a";

        public override int Same => 1;
    }

    public class OneIndexer
    {
        public int this[object o] => 1;
    }

    // C# picks this class's indexer for a string, though its accessor has another name.
    public sealed class RenamedIndexer : OneIndexer
    {
        public static readonly RenamedIndexer Only = new RenamedIndexer();

        [System.Runtime.CompilerServices.IndexerName("Renamed")]
        public int this[string s] => 2;
    }

    // C# picks the second for a lambda that returns a string.
    public sealed class LambdaIndexer
    {
        public static readonly LambdaIndexer Only = new LambdaIndexer();
        public static readonly Func<string> Text = () => "b";

        public int this[Func<object> f] => 1;

        public int this[Func<string> f] => 2;
    }

    // C# picks the setter for a string when it writes to index null.
    public sealed class SetterRival
    {
        public static readonly SetterRival Only = new SetterRival();

        public int this[object o]
        {
            get => 1;
            set { }
        }

        public int this[string s]
        {
            set { }
        }
    }

    public interface INamed
    {
        int Name { get; }

        int this[object o] { get; }
    }

    // C# finds this class's own Name and string indexer where the tree uses INamed's.
    public class Named : INamed
    {
        public static readonly Named Only = new Named();

        public static readonly INamed Typed = Only;

        int INamed.Name => 1;

        public int Name => 2;

        int INamed.this[object o] => 1;

        public int this[object o] => 2;

        public int this[string s] => 2;
    }

    public sealed class NamedChild : Named
    {
        public static readonly NamedChild Child = new NamedChild();
    }

    // C# picks the second getter for an index written as a string or a null.
    public sealed class Indexed
    {
        public static readonly Indexed Only = new Indexed();

        public int this[object o, int n]
        {
            set { }
        }

        public int this[string s, int n]
        {
            set { }
        }

        public int this[object o] => 1;

        public int this[string s] => 2;
    }

    public sealed class PrintedBox
    {
        public int Tag;

        public PrintedBox(object o) => this.Tag = 1;

        public PrintedBox(string s) => this.Tag = 2;
    }

    public sealed class SmallBox
    {
        public int Tag;

        public SmallBox(short s) => this.Tag = 1;

        public SmallBox(int i) => this.Tag = 2;
    }

    public sealed class SmallList : IEnumerable
    {
        public int Tag;

        public void Add(short s) => this.Tag = 1;

        public void Add(int i) => this.Tag = 2;

        public IEnumerator GetEnumerator() => Enumerable.Empty<object>().GetEnumerator();
    }

    public sealed class CountingLeaf : Expression
    {
        public int Visits, TypeReads;

        public override ExpressionType NodeType => ExpressionType.Extension;

        public override Type Type
        {
            get
            {
                this.TypeReads++;
                return typeof(int);
            }
        }

        protected override Expression VisitChildren(ExpressionVisitor visitor)
        {
            this.Visits++;
            return this;
        }
    }

    // Compares each query's rows with its compiled lambda's, and checks whether the printer declined it.
    public abstract class PrintedValueTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        private const string Declined = "__trill_declined_operator__";

        private static readonly ParameterExpression P = Expression.Parameter(typeof(PrintedValuePayload), "p");
        private static readonly Expression V = Expression.Field(P, "V");
        private static readonly Expression Test = Expression.GreaterThan(V, Expression.Constant(1));
        private static readonly Expression Negated = Expression.Negate(Expression.Field(P, "S"));

        private ConcurrentQueue<RowModeReport> reports;

        internal PrintedValueTestsBase(ConfigModifier modifier) : base(modifier) { }

        internal abstract bool Columnar { get; }

        internal abstract bool Strict { get; }

        [TestInitialize]
        public void StartCollecting()
        {
            var queue = new ConcurrentQueue<RowModeReport>();
            this.reports = queue;
            Config.RowModeReporter = queue.Enqueue;
        }

        [TestCleanup]
        public void StopCollecting() => Config.RowModeReporter = null;

        private static PrintedValuePayload Make(int v) => new PrintedValuePayload { V = v, S = v == 3 ? short.MinValue : (short)v };

        private static Expression Obj(object value) => Expression.Constant(value, typeof(object));

        private static Expression Call(string name, Type parameter, Expression argument)
            => Expression.Call(typeof(PrintedPick).GetMethod(name, new[] { parameter }), argument);

        private static Expression IsOne(Expression e) => Expression.Equal(e, Expression.Constant(1));

        private static int[] Run(Expression<Func<PrintedValuePayload, bool>> predicate)
            => Enumerable.Range(1, 3).Select(v => StreamEvent.CreateInterval(v, v + 10, Make(v))).ToObservable().ToStreamable()
                .Where(predicate).ToStreamEventObservable().Where(e => e.IsData).Select(e => e.Payload.V).ToEnumerable().OrderBy(v => v).ToArray();

        private void Check(Expression body, bool admitted)
        {
            this.reports.Clear();
            var predicate = Expression.Lambda<Func<PrintedValuePayload, bool>>(body, P);
            var compiled = predicate.Compile();
            var expected = Enumerable.Range(1, 3).Where(v => compiled(Make(v))).ToArray();
            if (!admitted && this.Strict)
            {
                var e = Assert.ThrowsExactly<InvalidOperationException>(() => Run(predicate), body.ToString());
                StringAssert.Contains(e.ToString(), Declined, body.ToString());
                return;
            }

            CollectionAssert.AreEqual(expected, Run(predicate), body.ToString());
            if (admitted) Assert.AreEqual(0, this.reports.Count, body.ToString());
            var failed = this.reports.Where(r => r.Reason == RowModeReason.CodeGenerationFailed).ToArray();
            Assert.AreEqual(admitted || !this.Columnar ? 0 : 1, failed.Length, body.ToString());
            Assert.IsTrue(failed.All(r => (r.Diagnostics ?? string.Empty).Contains(Declined)), body.ToString());
        }

        private void AssertColumnar(Expression body) => Check(body, admitted: true);

        private void AssertRowMode(Expression body) => Check(body, admitted: false);

        [TestMethod, TestCategory("Gated")]
        public void AConditionalOverObjectConstantsGivenToAnOverloadFallsBack()
        {
            var one = Expression.Condition(Test, Obj("a"), Obj("b"));
            AssertRowMode(IsOne(Call("Obj", typeof(object), one)));
            AssertRowMode(IsOne(Call("Obj", typeof(object), Expression.Condition(Test, one, Obj("c")))));
            AssertRowMode(IsOne(Expression.Field(Expression.New(typeof(PrintedBox).GetConstructor(new[] { typeof(object) }), one), "Tag")));
            var wider = Expression.Condition(Test, Expression.Constant("a"), Expression.Constant("b"), typeof(object));
            AssertRowMode(IsOne(Call("Obj", typeof(object), wider)));
        }

        [TestMethod, TestCategory("Gated")]
        public void AnObjectConstantWithNoOverloadToMistakeRunsColumnar()
        {
            AssertColumnar(Call("IsSomething", typeof(object), Obj("a")));
            AssertColumnar(Call("IsSomething", typeof(object), Expression.Condition(Test, Obj("a"), Obj("b"))));
            AssertColumnar(Call("IsSomething", typeof(object), Expression.Coalesce(Obj("a"), Obj("b"))));
            AssertColumnar(Expression.Equal(Expression.Call(Obj(5), typeof(object).GetMethod("ToString")), Expression.Constant("5")));
            AssertColumnar(IsOne(Expression.Call(typeof(PrintedPick).GetMethod("Run"), Expression.Lambda<Func<object>>(Obj("a")))));
        }

        [TestMethod, TestCategory("Gated")]
        public void ACoalesceOverObjectConstantsGivenToAnOverloadFallsBack()
        {
            AssertRowMode(IsOne(Call("Obj", typeof(object), Expression.Coalesce(Obj("a"), Obj("b")))));
            AssertRowMode(IsOne(Call("Obj", typeof(object), Expression.Coalesce(Obj(null), Expression.Constant("s")))));
        }

        [TestMethod, TestCategory("Gated")]
        public void AnObjectConstantAsAReceiverWithARivalOverloadFallsBack()
            => AssertRowMode(Expression.Not(Expression.Call(Obj(1L), typeof(object).GetMethod("Equals", new[] { typeof(object) }), Obj(1))));

        [TestMethod, TestCategory("Gated")]
        public void ALambdaWrittenInPlaceIsCheckedByItsBody()
        {
            // The printer writes an invoked lambda's body in place of the call, so the branch is written as a string.
            var a = Expression.Invoke(Expression.Lambda<Func<object>>(Obj("a")));
            AssertRowMode(IsOne(Call("Obj", typeof(object), Expression.Condition(Test, a, Obj("b")))));
        }

        [TestMethod, TestCategory("Gated")]
        public void ArithmeticOnNullableConstantsGivenToAnOverloadFallsBack()
        {
            var sum = Expression.Add(Expression.Constant(1, typeof(int?)), Expression.Constant(2, typeof(int?)));
            AssertRowMode(IsOne(Call("Nullable", typeof(int?), sum)));
        }

        [TestMethod, TestCategory("Gated")]
        public void ANegatedShortKeptAsAShortFallsBack()
        {
            var isShort = Call("IsShort", typeof(object), Expression.Convert(Negated, typeof(object)));
            AssertRowMode(isShort);
            AssertRowMode(Call("IsShort", typeof(object), Expression.Convert(Expression.Condition(Test, Negated, Expression.Field(P, "S")), typeof(object))));
            AssertColumnar(Call("IsShort", typeof(object), Expression.Convert(Expression.Field(P, "S"), typeof(object))));
        }

        [TestMethod, TestCategory("Gated")]
        public void ANegatedShortGivenToAGenericMethodFallsBack()
        {
            var isShortBox = typeof(PrintedPick).GetMethod("IsShortBox").MakeGenericMethod(typeof(short));
            AssertRowMode(Expression.Call(isShortBox, Negated));
            AssertColumnar(Expression.Call(isShortBox, Expression.Field(P, "S")));
        }

        [TestMethod, TestCategory("Gated")]
        public void ANegatedShortAsAReceiverOrAnArgumentFallsBack()
        {
            AssertRowMode(Expression.NotEqual(Expression.Call(Negated, typeof(short).GetMethod("ToString", Type.EmptyTypes)), Expression.Constant("32768")));
            AssertRowMode(IsOne(Call("Small", typeof(short), Negated)));
            AssertColumnar(IsOne(Call("Small", typeof(short), Expression.Field(P, "S"))));
        }

        [TestMethod, TestCategory("Gated")]
        public void ANegatedShortGivenToAConstructorOrAnInitializerFallsBack()
        {
            AssertRowMode(IsOne(Expression.Field(Expression.New(typeof(SmallBox).GetConstructor(new[] { typeof(short) }), Negated), "Tag")));
            var list = Expression.ListInit(Expression.New(typeof(SmallList)), typeof(SmallList).GetMethod("Add", new[] { typeof(short) }), Negated);
            AssertRowMode(IsOne(Expression.Field(list, "Tag")));
            var anonymous = new { S = (short)0 }.GetType();
            var held = Expression.Property(Expression.New(anonymous.GetConstructors()[0], new[] { Negated }, anonymous.GetProperty("S")), "S");
            AssertRowMode(Expression.Equal(held, Expression.Field(P, "S")));
        }

        [TestMethod, TestCategory("Gated")]
        public void ANegatedShortConvertedToAWiderNumberRunsColumnar()
        {
            // The compiled lambda computes the negation in int too, so for short.MinValue both give 32768.
            AssertColumnar(Expression.Equal(Expression.Convert(Negated, typeof(int)), Expression.Constant(32768)));
            AssertColumnar(Expression.Equal(Expression.Convert(Negated, typeof(int?)), Expression.Constant(32768, typeof(int?))));
            var either = Expression.Condition(Test, Negated, Expression.Field(P, "S"));
            AssertColumnar(Expression.Equal(Expression.Convert(either, typeof(int)), Expression.Constant(-2)));
            AssertColumnar(Expression.Equal(Expression.Convert(either, typeof(int)), Expression.Constant(32768)));
            AssertColumnar(Expression.Equal(Negated, Expression.Field(P, "S")));
            AssertRowMode(Expression.Equal(Expression.Convert(Expression.Convert(Negated, typeof(short)), typeof(int)), Expression.Constant(32768)));
        }

        [TestMethod, TestCategory("Gated")]
        public void ANativeIntConstantFallsBack()
            => AssertRowMode(IsOne(Call("Native", typeof(nint), Expression.Constant((nint)5))));

        [TestMethod, TestCategory("Gated")]
        public void AStructConstantThatOnlyEqualsItsDefaultFallsBack()
        {
            AssertRowMode(Call("IsUtc", typeof(DateTime), Expression.Constant(new DateTime(0L, DateTimeKind.Utc))));
            AssertRowMode(Expression.Equal(Call("NoteOf", typeof(LooselyEqual), Expression.Constant(new LooselyEqual { Note = 7 })), Expression.Constant(7)));
            AssertRowMode(Call("IsNegativeZero", typeof(HoldsDouble), Expression.Constant(new HoldsDouble { D = -0.0 })));
        }

        [TestMethod, TestCategory("Gated")]
        public void ADefaultStructConstantRunsColumnar()
        {
            AssertColumnar(Expression.Not(Call("IsUtc", typeof(DateTime), Expression.Constant(default(DateTime)))));
            AssertColumnar(Expression.Equal(Call("NoteOf", typeof(LooselyEqual), Expression.Constant(default(LooselyEqual))), Expression.Constant(0)));
            AssertColumnar(Expression.Not(Call("HasFirst", typeof((int?, int)), Expression.Constant(((int?)null, 0)))));
        }

        [TestMethod, TestCategory("Gated")]
        public void AConstantWhoseTextReadsAsAnotherValueFallsBack()
            => AssertRowMode(Call("IsBig", typeof(object), Expression.Convert(Expression.Constant(new BigInteger(17)), typeof(object))));

        [TestMethod, TestCategory("Gated")]
        public void ATupleConstantHoldingANullableZeroFallsBack()
            => AssertRowMode(Call("HasFirst", typeof((int?, int)), Expression.Constant(((int?)0, 0))));

        [TestMethod, TestCategory("Gated")]
        public void ATypeConstantRunsColumnar()
        {
            AssertColumnar(Expression.Call(typeof(PrintedPick).GetMethod("IsType").MakeGenericMethod(typeof(Type)), Expression.Constant(typeof(int), typeof(Type))));
            var either = Expression.Condition(Test, Expression.Constant(typeof(int), typeof(Type)), Expression.Constant(typeof(long), typeof(Type)));
            AssertColumnar(IsOne(Call("OfType", typeof(Type), either)));
        }

        [TestMethod, TestCategory("Gated")]
        public void ANullOnTheLeftOfACoalesceRunsColumnarWithNoOverloadToMistake()
            => AssertColumnar(Call("IsSomething", typeof(object), Expression.Coalesce(Obj(null), Expression.Constant("s"))));

        [TestMethod, TestCategory("Gated")]
        public void ANullWrittenInPlaceOfACallGivenToAnOverloadFallsBack()
        {
            var none = Expression.Invoke(Expression.Lambda<Func<object>>(Obj(null)));
            AssertRowMode(IsOne(Call("Obj", typeof(object), none)));
            AssertRowMode(IsOne(Call("Obj", typeof(object), Expression.Condition(Test, Obj("a"), none))));
            AssertRowMode(IsOne(Call("Obj", typeof(object), Expression.Condition(Test, none, Obj("a")))));
            AssertRowMode(IsOne(Call("Obj", typeof(object), Expression.Condition(Test, Obj(null), Obj("a")))));
            AssertRowMode(IsOne(Call("Obj", typeof(object), Expression.Condition(Test, Obj("a"), Obj(null)))));
            AssertRowMode(IsOne(Call("Obj", typeof(object), Expression.Coalesce(Obj("a"), Obj(null)))));
        }

        [TestMethod, TestCategory("Gated")]
        public void ANegatedNullableConstantGivenToAnOverloadFallsBack()
        {
            var negated = Expression.Negate(Expression.Constant(1, typeof(int?)));
            AssertRowMode(IsOne(Call("Nullable", typeof(int?), negated)));
            AssertRowMode(IsOne(Call("Nullable", typeof(int?), Expression.Add(negated, Expression.Constant(2, typeof(int?))))));
        }

        [TestMethod, TestCategory("Gated")]
        public void ANegatedShortsMembersFallBack()
        {
            var invoked = Expression.Invoke(Expression.Lambda<Func<short>>(Negated));
            var getType = typeof(object).GetMethod("GetType");
            AssertRowMode(Call("IsShortType", typeof(Type), Expression.Call(Negated, getType)));
            AssertRowMode(Call("IsShortType", typeof(Type), Expression.Call(invoked, getType)));
            AssertColumnar(Call("IsShortType", typeof(Type), Expression.Call(Expression.Field(P, "S"), getType)));
        }

        [TestMethod, TestCategory("Gated")]
        public void AConditionalWhoseBranchesCSharpWouldConvertFallsBack()
        {
            // C# would make both branches a long.
            AssertRowMode(Expression.Equal(Call("IsInt", typeof(object), Expression.Condition(Test, Obj(1), Obj(2L))), Test));
        }

        [TestMethod, TestCategory("Gated")]
        public void ACoalesceThatUnwrapsItsLeftSideRunsColumnar()
        {
            var left = Expression.Convert(V, typeof(int?));
            AssertColumnar(Expression.Equal(Call("Nullable", typeof(int), Expression.Coalesce(left, Expression.Constant(1))), Expression.Constant(2)));
        }

        [TestMethod, TestCategory("Gated")]
        public void AnOperatorWithARivalFallsBack()
        {
            var add = typeof(Added).GetMethod("op_Addition", new[] { typeof(Added), typeof(object) });
            var only = Expression.Field(null, typeof(Added), "Only");
            AssertRowMode(IsOne(Expression.Add(only, Expression.Condition(Test, Obj("a"), Obj("b")), add)));
        }

        [TestMethod, TestCategory("Gated")]
        public void AnInlineArrayHoldingAValueAfterItsFirstElementIsDeclinedByThePrinter()
        {
            var inline = default(TwoInline);
            inline[1] = 1;
            StringAssert.Contains(Expression.Constant(inline).ExpressionToCSharp(), Declined);
        }

        [TestMethod, TestCategory("Gated")]
        public void AConversionWithARivalFallsBack()
        {
            var fromShort = typeof(Converted).GetMethods().Single(m => m.Name == "op_Explicit" && m.GetParameters()[0].ParameterType == typeof(short));
            AssertRowMode(IsOne(Expression.Field(Expression.Convert(Negated, typeof(Converted), fromShort), "Tag")));
            AssertColumnar(IsOne(Expression.Field(Expression.Convert(Expression.Field(P, "S"), typeof(Converted), fromShort), "Tag")));
        }

        [TestMethod, TestCategory("Gated")]
        public void AnIndexerWithARivalFallsBack()
        {
            var only = Expression.Field(null, typeof(Indexed), "Only");
            var indexer = typeof(Indexed).GetProperty("Item", new[] { typeof(object) });
            AssertRowMode(IsOne(Expression.MakeIndex(only, indexer, new[] { Obj("a") })));
            AssertRowMode(IsOne(Expression.MakeIndex(only, indexer, new[] { Expression.Constant("a") })));
            AssertRowMode(IsOne(Expression.MakeIndex(only, indexer, new[] { Expression.Coalesce(Obj(null), Obj("a")) })));
            AssertRowMode(IsOne(Expression.MakeIndex(only, indexer, new[] { Obj(null) })));
            AssertRowMode(IsOne(Expression.MakeIndex(only, indexer, new[] { Expression.Invoke(Expression.Lambda<Func<object>>(Obj(null))) })));
            AssertColumnar(IsOne(Expression.MakeIndex(only, indexer, new[] { Expression.Convert(V, typeof(object)) })));

            // Written as only[...], which has no name to tell the two indexers apart.
            var renamed = Expression.Field(null, typeof(RenamedIndexer), "Only");
            var one = typeof(OneIndexer).GetProperty("Item");
            AssertRowMode(IsOne(Expression.Call(renamed, one.GetMethod, Obj("a"))));
            AssertRowMode(IsOne(Expression.MakeIndex(Expression.Condition(Test, renamed, renamed, typeof(OneIndexer)), one, new[] { Expression.Convert(V, typeof(object)) })));
            AssertColumnar(IsOne(Expression.Call(renamed, one.GetMethod, Expression.Convert(V, typeof(object)))));
        }

        [TestMethod, TestCategory("Gated")]
        public void ALambdaGivenToAnIndexerWithARivalFallsBack()
        {
            var item = typeof(LambdaIndexer).GetProperty("Item", new[] { typeof(Func<object>) });
            var only = Expression.Field(null, typeof(LambdaIndexer), "Only");
            AssertRowMode(IsOne(Expression.MakeIndex(only, item, new[] { Expression.Lambda<Func<object>>(Obj("a")) })));
        }

        [TestMethod, TestCategory("Gated")]
        public void ALambdaBesideADelegateOfAnotherTypeFallsBack()
        {
            var only = Expression.Field(null, typeof(LambdaIndexer), "Only");
            var text = Expression.Field(null, typeof(LambdaIndexer), "Text");
            Expression At(Type index, Expression argument) => Expression.MakeIndex(only, typeof(LambdaIndexer).GetProperty("Item", new[] { index }), new[] { argument });

            // C# gives the lambda the other branch's type, Func<string>.
            var lambda = Expression.Lambda<Func<object>>(Obj("a"));
            AssertRowMode(IsOne(At(typeof(Func<object>), Expression.Condition(Test, lambda, text, typeof(Func<object>)))));
            AssertRowMode(IsOne(At(typeof(Func<object>), Expression.Condition(Test, text, lambda, typeof(Func<object>)))));
            AssertRowMode(IsOne(At(typeof(Func<object>), Expression.Coalesce(text, lambda))));

            var same = Expression.Lambda<Func<string>>(Expression.Constant("a"));
            AssertColumnar(Expression.Equal(At(typeof(Func<string>), Expression.Condition(Test, same, text)), Expression.Constant(2)));
            AssertColumnar(Expression.Equal(At(typeof(Func<string>), Expression.Coalesce(text, same)), Expression.Constant(2)));

            // A parameter that takes any delegate does not show the change of type.
            Expression Pick(string method, params Expression[] arguments) => Expression.Call(typeof(PrintedPick), method, null, arguments);
            var number = Expression.Field(null, typeof(PrintedPick), "Number");
            AssertRowMode(Pick("MakesAnObject", Expression.Condition(Test, lambda, number, typeof(Delegate))));
            AssertRowMode(Pick("MakesAnObject", Expression.Condition(Test, number, lambda, typeof(Delegate))));
            AssertRowMode(Pick("MakesAnObject", Expression.Condition(Test, lambda, text, typeof(Delegate))));
            AssertColumnar(Pick("MakesAnInt", Expression.Condition(Test, Expression.Lambda<Func<int>>(Expression.Constant(1)), number, typeof(Delegate))));

            // C# gives the lambda's parameter the other branch's type too, a string, and calls Obj(string).
            var o = Expression.Parameter(typeof(object), "o");
            var x = Expression.Parameter(typeof(string), "x");
            var ofObject = Expression.Lambda<Func<object, int>>(Expression.Call(typeof(PrintedPick).GetMethod("Obj", new[] { typeof(object) }), o), o);
            var ofText = Expression.Lambda<Func<string, int>>(Expression.Call(typeof(PrintedPick).GetMethod("Obj", new[] { typeof(string) }), x), x);
            var given = Expression.Field(null, typeof(PrintedPick), "NumberOfText");
            var none = Expression.Field(null, typeof(PrintedPick), "NoNumberOfText");
            var expected = Expression.Constant(PrintedPick.Obj((object)"a"));
            AssertRowMode(Expression.Equal(Pick("OfA", Expression.Condition(Test, ofObject, given, typeof(Func<string, int>))), expected));
            AssertRowMode(Expression.Equal(Pick("OfA", Expression.Coalesce(none, ofObject)), expected));
            AssertColumnar(Expression.Equal(Pick("OfA", Expression.Condition(Test, ofText, given)), Expression.Constant(PrintedPick.Obj("a"))));
            AssertColumnar(Expression.Equal(Pick("OfA", Expression.Coalesce(none, ofText)), Expression.Constant(PrintedPick.Obj("a"))));
        }

        [TestMethod, TestCategory("Gated")]
        public void ARethrowOfANullableTypeHasNoOperandToPrint()
        {
            var caught = Expression.Condition(Test, Expression.Constant(1, typeof(int?)), Expression.Rethrow(typeof(int?)));
            _ = caught.ExpressionToCSharp();
        }

        [TestMethod, TestCategory("Gated")]
        public void AnAssignmentToAnIndexerWithARivalIsDeclinedByThePrinter()
        {
            var only = Expression.Field(null, typeof(Indexed), "Only");
            var writeOnly = typeof(Indexed).GetProperty("Item", new[] { typeof(object), typeof(int) });
            var assign = Expression.Assign(Expression.MakeIndex(only, writeOnly, new[] { Obj("a"), Expression.Constant(0) }), Expression.Constant(1));
            StringAssert.Contains(assign.ExpressionToCSharp(), Declined);

            var item = typeof(SetterRival).GetProperty("Item", new[] { typeof(object) });
            var toNull = Expression.MakeIndex(Expression.Field(null, typeof(SetterRival), "Only"), item, new[] { Obj(null) });
            StringAssert.Contains(Expression.Assign(toNull, Expression.Constant(1)).ExpressionToCSharp(), Declined);
        }

        [TestMethod, TestCategory("Gated")]
        public void AMemberOfAVariantInterfaceGivenToAnOverloadFallsBack()
        {
            // C# gives the conditional its branches' type, whose Value and Get() are strings; the tree's are objects.
            var value = typeof(ISource<object>).GetProperty("Value");
            var get = typeof(ISource<object>).GetMethod("Get");
            foreach (var name in new[] { "Text", "Only" })
            {
                var field = Expression.Field(null, typeof(TextSource), name);
                var either = Expression.Condition(Test, field, field, typeof(ISource<object>));
                AssertRowMode(IsOne(Call("Obj", typeof(object), Expression.Property(either, value))));
                AssertRowMode(IsOne(Call("Obj", typeof(object), Expression.Call(either, get))));
            }

            var any = Expression.Field(null, typeof(TextSource), "Any");
            var same = Expression.Condition(Test, any, any);
            AssertColumnar(IsOne(Call("Obj", typeof(object), Expression.Property(same, value))));
            AssertColumnar(IsOne(Call("Obj", typeof(object), Expression.Call(same, get))));
        }

        [TestMethod, TestCategory("Gated")]
        public void AHiddenMemberGivenToAnOverloadFallsBack()
        {
            // C# gives each conditional its branches' type, which has or inherits a member of its own.
            Expression Either(Type type, string name, Type to)
            {
                var field = Expression.Field(null, type, name);
                return Expression.Condition(Test, field, field, to);
            }

            var child = Either(typeof(NamedChild), "Child", typeof(INamed));
            AssertRowMode(IsOne(Expression.Property(child, typeof(INamed).GetProperty("Name"))));
            AssertRowMode(IsOne(Expression.MakeIndex(child, typeof(INamed).GetProperty("Item"), new[] { Expression.Convert(V, typeof(object)) })));

            var value = typeof(IShown).GetProperty("Value");
            AssertRowMode(IsOne(Call("Obj", typeof(object), Expression.Property(Either(typeof(Shown), "AsHiding", typeof(IShown)), value))));
            AssertColumnar(IsOne(Call("Obj", typeof(object), Expression.Property(Either(typeof(Shown), "AsShown", typeof(IShown)), value))));

            var hiding = Either(typeof(Hiding), "Only", typeof(Shown));
            AssertRowMode(IsOne(Call("Obj", typeof(object), Expression.Property(hiding, typeof(Shown).GetProperty("Value")))));
            AssertColumnar(IsOne(Expression.Property(hiding, typeof(Shown).GetProperty("Same"))));
        }

        [TestMethod, TestCategory("Gated")]
        public void AnElementOfAVariantListGivenToAnOverloadFallsBack()
        {
            var item = typeof(IReadOnlyList<object>).GetProperty("Item");
            Expression First(string list) => Expression.MakeIndex(Expression.Field(null, typeof(TextSource), list), item, new[] { Expression.Constant(0) });
            AssertRowMode(IsOne(Call("Obj", typeof(object), First("TextList"))));
            AssertColumnar(IsOne(Call("Obj", typeof(object), First("ObjectList"))));
        }

        [TestMethod, TestCategory("Gated")]
        public void AnElementOfAnArrayOfAnotherTypeGivenToAnOverloadFallsBack()
        {
            // C# gives the conditional its branches' type, string[], and the element's type with it.
            var texts = Expression.Field(null, typeof(TextSource), "Texts");
            var either = Expression.Condition(Test, texts, texts, typeof(object[]));
            AssertRowMode(IsOne(Call("Obj", typeof(object), Expression.ArrayAccess(either, Expression.Constant(0)))));
            var objects = Expression.Field(null, typeof(TextSource), "Objects");
            AssertColumnar(IsOne(Call("Obj", typeof(object), Expression.ArrayAccess(objects, Expression.Constant(0)))));
        }

        [TestMethod, TestCategory("Gated")]
        public void ANullStringJoinedToAnObjectHoldingANumberFallsBack()
        {
            var concat = typeof(string).GetMethod("Concat", new[] { typeof(object), typeof(object) });
            var none = Expression.Constant(null, typeof(string));
            AssertRowMode(Call("IsSomething", typeof(object), Expression.Add(none, Obj(2), concat)));
            AssertRowMode(Call("IsSomething", typeof(object), Expression.Add(Obj(2), none, concat)));
            AssertColumnar(Call("IsSomething", typeof(object), Expression.Add(Expression.Constant(string.Empty), Obj(2), concat)));
            AssertColumnar(Call("IsSomething", typeof(object), Expression.Add(none, Expression.Convert(V, typeof(object)), concat)));
        }

        [TestMethod, TestCategory("Gated")]
        public void AComplementOfAnUnsignedSmallIntegerFallsBack()
        {
            // F#'s ~~~ on a byte builds this node; C# converts the byte to an int first.
            Expression Not(Type type) => Expression.Convert(Expression.OnesComplement(Expression.Convert(V, type)), typeof(int));
            AssertRowMode(Expression.Equal(Not(typeof(byte)), Expression.Constant(254)));
            AssertRowMode(Expression.Equal(Not(typeof(ushort)), Expression.Constant(65534)));
            AssertColumnar(Expression.Equal(Not(typeof(short)), Expression.Constant(-2)));

            // Neither narrows -short.MinValue, 32768, nor its complement.
            AssertColumnar(Expression.Equal(Expression.Convert(Expression.OnesComplement(Negated), typeof(int)), Expression.Constant(-32769)));
        }

        [TestMethod, TestCategory("Gated")]
        public void ACoalesceThatConvertsASideFallsBack()
        {
            // C# gives null ?? (int?)1 the type int?, so its half is 0; the tree divides doubles.
            var none = Expression.Constant(null, typeof(double?));
            Expression Half(Type type, Func<Expression, Expression> or) => Expression.Equal(
                Expression.Divide(or(Expression.Convert(V, type)), or(Expression.Convert(Expression.Constant(2), type))), Expression.Constant(0.5, typeof(double?)));
            AssertRowMode(Half(typeof(int?), e => Expression.Coalesce(none, e)));
            AssertRowMode(Half(typeof(int?), e => Expression.Coalesce(e, none)));
            AssertColumnar(Half(typeof(double?), e => Expression.Coalesce(none, e)));
            AssertColumnar(Half(typeof(double?), e => Expression.Coalesce(e, none)));
        }

        [TestMethod, TestCategory("Gated")]
        public void ArithmeticOnTwoNullsFallsBack()
        {
            var none = Expression.Constant(null, typeof(long?));
            AssertRowMode(IsOne(Call("Wide", typeof(long?), Expression.Multiply(none, none))));
            AssertRowMode(IsOne(Call("Wide", typeof(long?), Expression.LeftShift(none, Expression.Constant(1)))));
            AssertColumnar(IsOne(Call("Wide", typeof(long?), Expression.Multiply(none, Expression.Convert(V, typeof(long?))))));
        }

        [TestMethod, TestCategory("Gated")]
        public void AnOperatorThatReturnsANullableRunsColumnar()
        {
            var only = Expression.Field(null, typeof(MaybeSum), "Only");
            AssertColumnar(IsOne(Call("Nullable", typeof(int?), Expression.Add(only, only))));
        }

        [TestMethod, TestCategory("Gated")]
        public void ANullableConstantInABoxRunsColumnar()
            => AssertColumnar(Call("IsInt", typeof(object), Expression.Convert(Expression.Constant(5, typeof(int?)), typeof(object))));

        [TestMethod, TestCategory("Gated")]
        public void AMemberLookedUpOnAnotherTypeFallsBack()
        {
            // C# gives the conditional the class's type; the tree has the interface's.
            var only = Expression.Field(null, typeof(Named), "Only");
            var named = Expression.Condition(Test, only, only, typeof(INamed));
            AssertRowMode(IsOne(Expression.Property(named, typeof(INamed).GetProperty("Name"))));
            var v = Expression.Convert(V, typeof(object));
            var item = typeof(INamed).GetProperty("Item");
            AssertRowMode(IsOne(Expression.MakeIndex(named, item, new[] { v })));
            AssertColumnar(IsOne(Expression.MakeIndex(Expression.Field(null, typeof(Named), "Typed"), item, new[] { v })));

            var held = Expression.Condition(Test, Expression.Constant("a"), Expression.Constant("bc"));
            AssertColumnar(Expression.Equal(Expression.Property(held, "Length"), Expression.Condition(Test, Expression.Constant(1), Expression.Constant(2))));
        }

        [TestMethod, TestCategory("Gated")]
        public void ANegatedNullableShortFallsBack()
        {
            // For short.MinValue the tree gives -32768, stored as a short?, and C# 32768, kept as an int?.
            var s = Expression.Convert(Expression.Field(P, "S"), typeof(short?));
            var negated = Expression.Negate(s);
            AssertRowMode(Expression.LessThan(Expression.Convert(negated, typeof(int?)), Expression.Constant(0, typeof(int?))));
            AssertRowMode(Expression.Equal(negated, s));
        }

        [TestMethod, TestCategory("Gated")]
        public void ADeclinedConstantsTextCannotMakeItCompile()
        {
            AssertRowMode(IsOne(Call("First", typeof(HasText), Expression.Constant(new HasText { First = 1 }))));

            // The text stays inside a string, where it can neither close the call nor comment out the division by zero.
            var name = "__trill_declined_operator__Constant";
            var text = Expression.Constant(new HasText { First = 1 }).ExpressionToCSharp();
            Assert.AreEqual("(" + name + "(\"1)); //\"), 1 / 0)", text);
        }

        [TestMethod, TestCategory("Gated")]
        public void AStructHoldingAValueAnywhereIsDeclinedByThePrinter()
        {
            foreach (var held in new[]
            {
                new HoldsStruct { Inner = new HoldsDouble { D = 1 } }, new HoldsStruct { F = -0.0f },
            })
            {
                StringAssert.Contains(Expression.Constant(held).ExpressionToCSharp(), Declined);
            }

            StringAssert.Contains(Expression.Constant(new HoldsNullable { N = 0 }).ExpressionToCSharp(), Declined);

            Assert.AreEqual("default(SimpleTesting.HoldsStruct)", Expression.Constant(default(HoldsStruct)).ExpressionToCSharp());
            Assert.AreEqual("default(SimpleTesting.HoldsNullable)", Expression.Constant(default(HoldsNullable)).ExpressionToCSharp());

            // Not looked into, so declined whatever it holds.
            StringAssert.Contains(Expression.Constant(default(HoldsReference)).ExpressionToCSharp(), Declined);
        }

        [TestMethod, TestCategory("Gated")]
        public void PrintingNestedConditionalsAsksForNoTypeTwice()
        {
            int TypeReads(int depth)
            {
                var leaf = new CountingLeaf();
                Expression nested = leaf;

                // In the second branch, because .NET reads the type of the first.
                for (int i = 0; i < depth; i++) nested = Expression.Condition(Test, Expression.Constant(2), nested);
                leaf.TypeReads = 0;
                _ = nested.ExpressionToCSharp();
                return leaf.TypeReads;
            }

            Assert.IsTrue(TypeReads(20) <= 1);
        }

        [TestMethod, TestCategory("Gated")]
        public void AConditionalInsideADeclinedOneIsWrittenAsUsual()
        {
            // The printer cannot tell the type of a conditional with an int and a long branch. Declining at every level would use up the stack sooner.
            var inner = Expression.Condition(Test, Obj(1), Obj(2L));
            var text = Expression.Condition(Test, Obj(1), inner).ExpressionToCSharp();
            Assert.AreEqual("(__trill_declined_operator__Conditional(\"System.Object\", (p.V > 1), 1, ((p.V > 1) ? 1 : 2L)), 1 / 0)", text);
            StringAssert.Contains(inner.ExpressionToCSharp(), Declined);

            // The next node is checked again.
            var both = Expression.NewArrayInit(typeof(object), inner, inner).ExpressionToCSharp();
            Assert.AreEqual(3, both.Split(Declined).Length, both);
        }

        [TestMethod, TestCategory("Gated")]
        public void PrintingNestedInvokedLambdasInlinesEachOnce()
        {
            // The innermost part uses all the parameters, so putting an argument in place of one rebuilds every level below.
            int Visits(int depth)
            {
                var leaf = new CountingLeaf();
                var parameters = Enumerable.Range(0, depth).Select(i => Expression.Parameter(typeof(int))).ToArray();
                Expression nested = Expression.Condition(IsOne(parameters.Aggregate(V, Expression.Add)), Expression.Constant(2), leaf);
                foreach (var parameter in parameters)
                {
                    nested = Expression.Condition(Test, Expression.Constant(2), Expression.Invoke(Expression.Lambda(nested, parameter), V));
                }

                _ = nested.ExpressionToCSharp();
                return leaf.Visits;
            }

            var ten = Visits(10);
            Assert.IsTrue(ten >= 10, "inlining a lambda visits all of its body");
            Assert.AreEqual(ten + 10, Visits(20), "one more visit for each level");
        }

        [TestMethod, TestCategory("Gated")]
        public void DifferentDeclinedNodesHaveDifferentCacheKeys()
        {
            // Generated code is cached by a lambda's text, so the text must tell the two apart though neither compiles.
            Expression Is17(int n) => Expression.Equal(Expression.Constant(new BigInteger(n)), Expression.Constant(new BigInteger(17)));
            Assert.AreNotEqual(Is17(17).CacheKeyText(), Is17(18).CacheKeyText());
            AssertRowMode(Is17(17));
            AssertRowMode(Is17(18));

            var hiding = Expression.Field(null, typeof(Hiding), "Only");
            Expression Read(string name) => Expression.Property(Expression.Condition(Test, hiding, hiding, typeof(Shown)), typeof(Shown).GetProperty(name));
            StringAssert.Contains(Read("Value").CacheKeyText(), Declined);
            Assert.AreNotEqual(Read("Value").CacheKeyText(), Read("Other").CacheKeyText());

            Expression Cast(Type type) => Expression.Convert(Obj(1), type);
            StringAssert.Contains(Cast(typeof(long)).CacheKeyText(), Declined);
            Assert.AreNotEqual(Cast(typeof(long)).CacheKeyText(), Cast(typeof(short)).CacheKeyText());
            Assert.AreNotEqual(Cast(typeof(long?)).CacheKeyText(), Cast(typeof(short?)).CacheKeyText());
        }

        [TestMethod, TestCategory("Gated")]
        public void AReferenceComparisonOfObjectConstantsFallsBack()
        {
            var a = new string('a', 2);
            var b = new string('a', 2);
            AssertRowMode(Expression.Not(Expression.ReferenceEqual(Obj(a), Obj(b))));
            AssertRowMode(Expression.ReferenceNotEqual(Obj(a), Obj(b)));
            AssertColumnar(Expression.ReferenceNotEqual(Obj(a), Obj(null)));
        }

        [TestMethod, TestCategory("Gated")]
        public void ACastOfABoxedIntToLongFallsBack()
        {
            // A boxed int is not a long, so the cast throws; C#'s cast of the literal gives 1. No event here reaches the cast,
            // because a query that throws keeps its batches, which this class's leak check reports.
            Assert.ThrowsExactly<InvalidCastException>(() => Expression.Lambda<Func<long>>(Expression.Convert(Obj(1), typeof(long))).Compile()());
            var cast = Expression.Equal(Expression.Convert(Obj(1), typeof(long)), Expression.Constant(1L));
            AssertRowMode(Expression.AndAlso(Expression.LessThan(V, Expression.Constant(0)), cast));
        }
    }

    [TestClass]
    public class PrintedValueTestsRow : PrintedValueTestsBase
    {
        public PrintedValueTestsRow()
            : base(new ConfigModifier().ForceRowBasedExecution(true).DontFallBackToRowBasedExecution(false)) { }

        internal override bool Columnar => false;

        internal override bool Strict => false;
    }

    [TestClass]
    public class PrintedValueTestsColumnar : PrintedValueTestsBase
    {
        public PrintedValueTestsColumnar()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(false)) { }

        internal override bool Columnar => true;

        internal override bool Strict => false;
    }

    [TestClass]
    public class PrintedValueTestsColumnarStrict : PrintedValueTestsBase
    {
        public PrintedValueTestsColumnarStrict()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(true)) { }

        internal override bool Columnar => true;

        internal override bool Strict => true;
    }
}
