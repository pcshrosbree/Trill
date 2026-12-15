// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reactive.Linq;
using System.Reflection;
using Microsoft.FSharp.Core;
using Microsoft.StreamProcessing;
using Microsoft.StreamProcessing.Sharding;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // op_Equality looks like F#'s Operators.op_Equality but is not FSharp.Core's, and means the opposite. AddPlusOne
    // is the method of an int addition node whose answer differs from C#'s +.
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleCop.CSharp.NamingRules", "SA1300:ElementMustBeginWithUpperCaseLetter", Justification = "The test needs a method named like F#'s operator.")]
    public static class FakeOperators
    {
        public static bool op_Equality<T>(T a, T b) => !Equals(a, b);

        public static int AddPlusOne(int a, int b) => a + b + 1;

        public static bool Apply(Func<Func<int, int>, bool> g) => g(x => x * 100);

        public static int IdInt(int? x) => x ?? -1;

        public static int Pick(object o) => 1;

        public static int Pick(string s) => 2;
    }

    // For GPick<string> both methods take a string; C# picks the one declared with string.
    public static class GPick<T>
    {
        public static int M(T t) => 1;

        public static int M(string s) => 2;
    }

    // For a string argument C# picks the generic M<string> over M(object).
    public static class GenPick
    {
        public static int M(object o) => 1;

        public static int M<T>(T t) => 2;
    }

    // For a string argument C# picks the overload with an optional parameter, or the params one in its expanded form,
    // over the one taking object.
    public static class OptPick
    {
        public static int M(object o) => 1;

        public static int M(string s, int n = 0) => 2;
    }

    public static class ParamsPick
    {
        public static int M(object o) => 1;

        public static int M(params string[] s) => 2;
    }

    // For a string argument C# picks M(Wrapped), through the implicit conversion, over M(object); for a constant zero it
    // picks Z(DayOfWeek) over Z(object).
    public static class ConvPick
    {
        public static int M(object o) => 1;

        public static int M(Wrapped w) => 2;

        public static int Z(object o) => 1;

        public static int Z(DayOfWeek d) => 2;
    }

    // For an int[] argument C# picks M<int>(IEnumerable<int>), through the array's interface, over M(object).
    public static class IfacePick
    {
        public static int M(object o) => 1;

        public static int M<T>(IEnumerable<T> s) => 2;
    }

    // For a GDerived argument C# picks M<int>(GBase<int>), through the base type, over M(object).
    public static class BasePick
    {
        public static int M(object o) => 1;

        public static int M<T>(GBase<T> b) => 2;
    }

    // C# records M(string, out int) for M(s, out x); written with ref, it binds M(object, ref int).
    public static class OutPick
    {
        public static int M(string s, out int x)
        {
            x = 7;
            return 1;
        }

        public static int M(object o, ref int x) => 2;
    }

    // C# binds RefOnly.M(ref x) to M(ref int): M(int) cannot take a ref argument.
    public static class RefOnly
    {
        public static int M(ref int x) => x;

        public static int M(int x) => -1;
    }

    // F# writes RefPick.M(s :> obj, &x) as a call to M(object, ref int) with no cast; C# would bind M(string, ref int).
    public static class RefPick
    {
        public static int M(object o, ref int x) => 1;

        public static int M(string s, ref int x) => 2;
    }

    // For a ToInt argument C# picks M(long), converting to int and then to long, over M(object).
    public static class NumPick
    {
        public static int M(object o) => 1;

        public static int M(long l) => 2;
    }

    // For a ToDer argument C# picks M(DerBase), converting to DerLeaf and then to DerBase, over M(object).
    public static class DerPick
    {
        public static int M(object o) => 1;

        public static int M(DerBase b) => 2;
    }

    // For an XM argument C# picks M(Meter?), converting to Meter and then to Meter?, over M(object).
    public static class NullPick
    {
        public static int M(object o) => 1;

        public static int M(Meter? m) => 2;
    }

    // For a string argument C# picks M(object): a string is no List<T>, so M<T> cannot be applied.
    public static class ShapePick
    {
        public static int M(object o) => 1;

        public static int M<T>(List<T> x) => 2;
    }

    // Closed over string, GOp<string>'s two + operators take the same types; C# picks the one declared with string.
    public sealed class GOp<T>
    {
        public int C;

        public GOp(int c) => this.C = c;

        public static GOp<T> operator +(GOp<T> a, T b) => new GOp<T>(a.C + 1);

        public static GOp<T> operator +(GOp<T> a, string b) => new GOp<T>(a.C + 2);
    }

    public class GBase<T>
    {
    }

    public sealed class GDerived : GBase<int>
    {
    }

    public class PBase
    {
    }

    public sealed class PDerived : PBase
    {
    }

    // For a PDerived right operand C# picks + (PX, PBase) over + (PX, object).
    public sealed class PX
    {
        public int C;

        public PX(int c) => this.C = c;

        public static PX operator +(PX a, object b) => new PX(a.C + 1);

        public static PX operator +(PX a, PBase b) => new PX(a.C + 2);
    }

    // A class whose conversion to string is declared on its base class; C# still finds it for the derived class.
    public class TextyBase
    {
        public static implicit operator string(TextyBase t) => "t";

        public override string ToString() => "x";
    }

    public sealed class TextyDerived : TextyBase
    {
    }

    // For a lambda written without its parameter's type C# picks LBox(Func<object, bool>), the better conversion target,
    // over LBox(Func<string, bool>).
    public sealed class LBox
    {
        public int Tag;

        public LBox(Func<string, bool> f) => this.Tag = 1;

        public LBox(Func<object, bool> f) => this.Tag = 2;
    }

    // An implicit conversion to int, and an explicit one from SV? to int?, which C# binds for the cast (int?)x.
    public struct SV
    {
        public int V;

        public static implicit operator int(SV s) => s.V;

        public static explicit operator int?(SV? s) => 2;
    }

    // A parameterless static method named like a conversion operator, returning a type a rival parameter takes, so the
    // guard reaches the method's parameters.
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleCop.CSharp.NamingRules", "SA1300:ElementMustBeginWithUpperCaseLetter", Justification = "The test needs a method named like a conversion operator.")]
    public sealed class Weird
    {
        public static string op_Implicit() => "w";
    }

    // A wrapper C# converts a string to implicitly.
    public sealed class Wrapped
    {
        public string Text;

        public static implicit operator Wrapped(string s) => new Wrapped { Text = s };
    }

    public sealed class OptBox
    {
        public int Tag;

        public OptBox(object o) => this.Tag = 1;

        public OptBox(string s, int n = 0) => this.Tag = 2;
    }

    public sealed class ParamsBox
    {
        public int Tag;

        public ParamsBox(object o) => this.Tag = 1;

        public ParamsBox(params string[] s) => this.Tag = 2;
    }

    // A class with its own Equals and no ==, as an F# record or union is: C#'s == on it compares references.
    public sealed class EqualsOnlyPair
    {
        public int K;
        public int V;

        public EqualsOnlyPair() { }

        public EqualsOnlyPair(int k, int v)
        {
            this.K = k;
            this.V = v;
        }

        public override bool Equals(object obj) => obj is EqualsOnlyPair p && p.K == this.K && p.V == this.V;

        public override int GetHashCode() => (this.K * 31) + this.V;
    }

    public struct Money
    {
        public int C;

        public Money(int c) => this.C = c;

        public static Money operator +(Money a, Money b) => new Money(a.C + b.C);

        public static Money operator -(Money a, Money b) => new Money(a.C - b.C);

        public static Money operator -(Money a) => new Money(-a.C);

        public static Money operator +(Money a) => new Money(a.C + 1000);

        public static explicit operator int(Money m) => m.C;
    }

    // A type with two operators + of which C# picks (Doubler, Doubler) for two Doublers.
    public sealed class Doubler
    {
        public int C;

        public Doubler(int c) => this.C = c;

        public static Doubler operator +(Doubler a, Doubler b) => new Doubler(a.C + b.C);

        public static Doubler operator +(Doubler a, object b) => new Doubler(2 * a.C);
    }

    // Methods named as operators that are not operators: C# has no + , - or cast for these types.
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleCop.CSharp.NamingRules", "SA1300:ElementMustBeginWithUpperCaseLetter", Justification = "The test needs methods named like operator methods.")]
    public struct PlainAdd
    {
        public int C;

        public PlainAdd(int c) => this.C = c;

        public static PlainAdd op_Addition(PlainAdd a, PlainAdd b) => new PlainAdd(a.C + b.C);

        public static PlainAdd op_UnaryNegation(PlainAdd a) => new PlainAdd(-a.C);

        public static int op_Explicit(PlainAdd a) => a.C;
    }

    // A conversion on a base type that C# does not pick when the operand's own type declares one too.
    public class CastBase
    {
        public static explicit operator int(CastBase b) => 1;
    }

    public sealed class CastDerived : CastBase
    {
        public static explicit operator int(CastDerived d) => 2;
    }

    // A unary minus on a base type that C# does not pick when the operand's own type declares one too.
    public class NegateBase
    {
        public int C;

        public NegateBase(int c) => this.C = c;

        public static NegateBase operator -(NegateBase b) => new NegateBase(-b.C);
    }

    public sealed class NegateDerived : NegateBase
    {
        public NegateDerived(int c) : base(c) { }

        public static NegateDerived operator -(NegateDerived d) => new NegateDerived(100);
    }

    // Two constructors that C#'s new CtorBox(s) on a string chooses between: it picks the string one.
    public sealed class CtorBox
    {
        public int Tag;

        public CtorBox(object o) => this.Tag = 7;

        public CtorBox(string s) => this.Tag = 9;
    }

    // A literal 5 passed to NumBox: C# picks the long constructor over the object one.
    public sealed class NumBox
    {
        public int Tag;

        public NumBox(object o) => this.Tag = 1;

        public NumBox(long l) => this.Tag = 2;
    }

    // For GBox<string> both constructors take a string; C# picks the one declared with string.
    public sealed class GBox<T>
    {
        public int Tag;

        public GBox(T t) => this.Tag = 1;

        public GBox(string s) => this.Tag = 2;
    }

    // A truth type with &, |, true and false, which C#'s && and || on it use.
    public struct Truth
    {
        public bool B;

        public Truth(bool b) => this.B = b;

        public static Truth operator &(Truth a, Truth b) => new Truth(a.B && b.B);

        public static Truth operator |(Truth a, Truth b) => new Truth(a.B || b.B);

        public static bool operator true(Truth t) => t.B;

        public static bool operator false(Truth t) => !t.B;
    }

    // A counter whose ++ adds one; AddTen adds ten.
    public struct Counter
    {
        public int C;

        public Counter(int c) => this.C = c;

        public static Counter operator ++(Counter c) => new Counter(c.C + 1);

        public static Counter AddTen(Counter c) => new Counter(c.C + 10);
    }

    // A class with its own + on a string: C# binds s + x to it, where String.Concat(object, object) gives s + "x".
    public sealed class Suffixer
    {
        public static string operator +(string s, Suffixer x) => s + "!";

        public override string ToString() => "x";
    }

    // A class C# converts to string implicitly: C# binds s + t to string + string through the conversion, which gives
    // "t", where String.Concat(object, object) calls ToString, which gives "x".
    public sealed class Texty
    {
        public static implicit operator string(Texty t) => "t";

        public override string ToString() => "x";
    }

    // A conversion from CastBase and another from CastDerived: C# picks the second for a CastDerived.
    public sealed class ConvTarget
    {
        public int Tag;

        public ConvTarget(int tag) => this.Tag = tag;

        public static explicit operator ConvTarget(CastBase b) => new ConvTarget(1);

        public static explicit operator ConvTarget(CastDerived d) => new ConvTarget(2);
    }

    public sealed class DeclinedOperatorPayload
    {
        public int V;
        public string Name;
        public decimal D;
        public decimal? ND;
        public DateTime At;
        public FSharpOption<int> O;
        public EqualsOnlyPair R;
        public Tuple<int, int> T;
        public Money M;
        public Doubler B;
        public PlainAdd A;
        public CastDerived X;
        public NegateDerived Y;
        public object Obj;
        public object Copy;
        public int[] Arr;
        public double Dbl;
        public float Flt;
        public DayOfWeek Day;
        public Truth TA;
        public Truth TB;
        public Counter Cnt;
        public Suffixer Sfx;
        public short S;
        public short? NS;
        public ushort US;
        public byte By;
        public sbyte SB;
        public GOp<string> G;
        public Texty Tx;
        public TextyDerived TxD;
        public PX Px;
        public PDerived PD;
        public GDerived GD;
        public SV? NSV;
        public Weird W;
        public ExplicitKey EK;
        public ExplicitKey EK2;
        public ImplicitKey IK;
        public ImplicitKey IK2;
        public SaltKey SK;
        public LevelDerived LD;
        public OverDerived OD;
        public int Out;
        public RefKey RK;
        public ToInt TI;
        public ToDer TD;
        public InDerived ID;
        public XM XM;
        public IILeaf IL;
        public IOverPick OP;
    }

    public sealed class MoneyResult
    {
        public int C;
    }

    // Implements IEquatable<T> explicitly, with no public Equals of its own: C#'s x.Equals(y) binds object.Equals.
    public sealed class ExplicitKey : IEquatable<ExplicitKey>
    {
        public ExplicitKey(int id) => this.Id = id;

        public int Id { get; }

        bool IEquatable<ExplicitKey>.Equals(ExplicitKey other) => other != null && other.Id == this.Id;

        public override int GetHashCode() => this.Id;
    }

    // Implements IEquatable<T> with a public Equals, beside an overload of its own with an optional parameter: C#'s
    // x.Equals(y) binds the implementing method, whose arguments are exact.
    public sealed class ImplicitKey : IEquatable<ImplicitKey>
    {
        public ImplicitKey(int id) => this.Id = id;

        public int Id { get; }

        public bool Equals(ImplicitKey other) => other != null && other.Id == this.Id;

        public bool Equals(ImplicitKey other, int salt = 0) => false;

        public override bool Equals(object obj) => this.Equals(obj as ImplicitKey);

        public override int GetHashCode() => this.Id;
    }

    // Declares GetHashCode(int salt = 0) beside its override of GetHashCode(): C#'s x.GetHashCode() binds the salted
    // one, since an override counts as declared in object.
    public sealed class SaltKey
    {
        public SaltKey(int id) => this.Id = id;

        public int Id { get; }

        public int GetHashCode(int salt = 0) => this.Id ^ 1 ^ salt;

        public override int GetHashCode() => this.Id;
    }

    public class LevelBase
    {
        public int M(object o) => 1;
    }

    // C#'s x.M(s) on a LevelDerived binds M(string): the base type's M(object) is not considered.
    public sealed class LevelDerived : LevelBase
    {
        public int M(string s) => 2;
    }

    public class OverBase
    {
        public virtual int M(object o) => 1;

        public int M(string s) => 2;
    }

    // C#'s x.M(s) on an OverDerived binds OverBase.M(string): an override counts as declared where its method was.
    public sealed class OverDerived : OverBase
    {
        public override int M(object o) => 3;
    }

    public interface IRefM
    {
        int M(ref int x);
    }

    // Implements IRefM.M explicitly, beside a public M(ref int) of its own.
    public sealed class RefKey : IRefM
    {
        int IRefM.M(ref int x) => 1;

        public int M(ref int x) => 2;
    }

    // Two Add overloads that a lambda written without its parameter's type both fit; C# prefers Func<object, bool>.
    public sealed class Bag : System.Collections.IEnumerable
    {
        public int Tag;

        public void Add(Func<string, bool> f) => this.Tag = 1;

        public void Add(Func<object, bool> f) => this.Tag = 2;

        public System.Collections.IEnumerator GetEnumerator() => Enumerable.Empty<object>().GetEnumerator();
    }

    // Converts implicitly to int, which C# then converts to long.
    public sealed class ToInt
    {
        public static implicit operator int(ToInt t) => 5;
    }

    public class DerBase
    {
    }

    public sealed class DerLeaf : DerBase
    {
    }

    // Converts implicitly to DerLeaf, which C# then converts to DerBase.
    public sealed class ToDer
    {
        public static implicit operator DerLeaf(ToDer t) => new DerLeaf();
    }

    public class InBase
    {
        public int M(int x) => 1;
    }

    // C#'s d.M(i) with an int i binds InDerived.M(in long), through a temporary: the base type's M(int) is not considered.
    public sealed class InDerived : InBase
    {
        public int M(in long x) => 2;
    }

    public sealed class XM
    {
    }

    // Declares the conversion from XM, which C# can follow with a conversion to Meter?.
    public struct Meter
    {
        public int Units;

        public static implicit operator Meter(XM x) => new Meter { Units = 1 };
    }

    // C# writes new RefBox(ref x); written with no modifier, it binds RefBox(in long).
    public sealed class RefBox
    {
        public int Tag;

        public RefBox(ref int x) => this.Tag = 1;

        public RefBox(in long x) => this.Tag = 2;
    }

    public interface IIBase
    {
        int M(string s);
    }

    // Hides IIBase.M: C#'s x.M(s) on an IILeaf binds IIMid.M.
    public interface IIMid : IIBase
    {
        new int M(string s);
    }

    public interface IILeaf : IIMid
    {
    }

    // Implements the two slots apart.
    public sealed class Both : IILeaf
    {
        int IIBase.M(string s) => 1;

        int IIMid.M(string s) => 2;
    }

    // C#'s x.M(s) on an IOverPick, with a string s, binds M(string), in the same interface as M(object).
    public interface IOverPick
    {
        int M(object o);

        int M(string s);
    }

    public sealed class OverPickImpl : IOverPick
    {
        public int M(object o) => 1;

        public int M(string s) => 2;
    }

    // Its only constructor takes ref: C# rejects an argument written with no modifier.
    public sealed class RefOnlyBox
    {
        public int Tag;

        public RefOnlyBox(ref int x) => this.Tag = 1;
    }

    // Fork issue #155: columnar code writes an operator node as its C# token, and C# picks the operator method itself.
    // A node whose method C# would not pick, such as F#'s generic op_Equality, is declined, so the query falls back to
    // row mode and reports it; C#'s own operator methods stay columnar.
    public abstract class ColumnarDeclinedOperatorTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        private static readonly MethodInfo FSharpEquality = typeof(Operators).GetMethod("op_Equality");
        private static readonly MethodInfo FSharpInequality = typeof(Operators).GetMethod("op_Inequality");
        private static readonly DateTime Origin = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly string[] Names = { "a", "b", "c" };
        private static readonly ParameterExpression P = Expression.Parameter(typeof(DeclinedOperatorPayload), "p");

        private ConcurrentQueue<RowModeReport> reports;

        internal ColumnarDeclinedOperatorTestsBase(ConfigModifier modifier) : base(modifier) { }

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

        private static DeclinedOperatorPayload Make(int v) => new DeclinedOperatorPayload
        {
            V = v,
            Name = Names[v - 1],
            D = v + 0.5m,
            ND = v == 2 ? (decimal?)null : v,
            At = Origin.AddDays(v),
            O = FSharpOption<int>.Some(v),
            R = new EqualsOnlyPair(1, v),
            T = Tuple.Create(1, v),
            M = new Money(v),
            B = new Doubler(v),
            A = new PlainAdd(v),
            X = new CastDerived(),
            Y = new NegateDerived(v),
            Obj = v == 1 ? "a" : v == 2 ? (object)42 : null,
            Copy = new string(Names[v - 1][0], 1),
            Arr = v == 2 ? new[] { 0 } : new[] { v, v, v },
            Dbl = v == 2 ? 2.0 : double.NaN,
            Flt = v == 2 ? 2.0f : float.NaN,
            Day = (DayOfWeek)v,
            TA = new Truth(true),
            TB = new Truth(false),
            Cnt = new Counter(v),
            Sfx = new Suffixer(),
            S = v == 2 ? (short)20000 : v == 3 ? short.MinValue : (short)1,
            NS = v == 2 ? (short?)20000 : null,
            US = v == 2 ? (ushort)1 : (ushort)100,
            By = v == 2 ? (byte)200 : (byte)1,
            SB = v == 2 ? (sbyte)100 : (sbyte)1,
            G = new GOp<string>(v),
            Tx = new Texty(),
            TxD = new TextyDerived(),
            Px = new PX(v),
            PD = new PDerived(),
            GD = new GDerived(),
            NSV = new SV { V = v },
            W = new Weird(),
            EK = new ExplicitKey(v),
            EK2 = new ExplicitKey(2),
            IK = new ImplicitKey(v),
            IK2 = new ImplicitKey(2),
            SK = new SaltKey(v),
            LD = new LevelDerived(),
            OD = new OverDerived(),
            RK = new RefKey(),
            TI = new ToInt(),
            TD = new ToDer(),
            ID = new InDerived(),
            XM = new XM(),
            IL = new Both(),
            OP = new OverPickImpl(),
        };

        private static IStreamable<Empty, DeclinedOperatorPayload> Input()
            => Enumerable.Range(1, 3).Select(v => StreamEvent.CreateInterval(v, v + 10, Make(v))).ToObservable().ToStreamable();

        private static Expression Field(string name) => Expression.Field(P, name);

        private static Expression FSharpEqual(Expression left, Expression right, bool equal = true)
        {
            var method = (equal ? FSharpEquality : FSharpInequality).MakeGenericMethod(left.Type);
            return Expression.MakeBinary(equal ? ExpressionType.Equal : ExpressionType.NotEqual, left, right, false, method);
        }

        private static Expression Some(int value) => Expression.Call(typeof(FSharpOption<int>).GetMethod("Some"), Expression.Constant(value));

        private static Expression NewOfTwoInts(Type type, int a, int b)
            => Expression.New(type.GetConstructor(new[] { typeof(int), typeof(int) }), Expression.Constant(a), Expression.Constant(b));

        private static Expression<Func<DeclinedOperatorPayload, bool>> Predicate(Expression body)
            => Expression.Lambda<Func<DeclinedOperatorPayload, bool>>(body, P);

        private static string DeclinedName(MethodInfo method) => DeclinedName(method.DeclaringType.FullName + "." + method.Name);

        private static string DeclinedName(string text)
            => "__trill_declined_operator__" + new string(text.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());

        private int[] WhereValues(Expression<Func<DeclinedOperatorPayload, bool>> predicate, bool unfused = false)
        {
            var input = Input();
            if (unfused) input = input.Union(Input().Where(p => false));
            return input.Where(predicate).ToStreamEventObservable().Where(e => e.IsData).Select(e => e.Payload.V)
                .ToEnumerable().OrderBy(v => v).ToArray();
        }

        // A declined query: row mode's answer in every mode that runs it, and, in columnar mode, one report naming the
        // declined method; with fallback disabled, an exception naming it instead.
        private void AssertDeclined(MethodInfo method, Func<int[]> run, int[] expected) => AssertDeclined(DeclinedName(method), run, expected);

        private void AssertDeclined(string name, Func<int[]> run, int[] expected)
        {
            if (this.Strict)
            {
                var e = Assert.ThrowsException<InvalidOperationException>(() => run());
                StringAssert.Contains(e.ToString(), name);
                return;
            }

            CollectionAssert.AreEqual(expected, run());
            var all = this.reports.ToArray();
            if (!this.Columnar)
            {
                Assert.AreEqual(0, all.Length);
                return;
            }

            var named = all.Where(r => (r.Diagnostics ?? string.Empty).Contains(name)).ToArray();
            Assert.AreEqual(1, named.Length, string.Join("; ", all.Select(r => r + " | " + r.Diagnostics)));
            Assert.AreEqual(RowModeReason.CodeGenerationFailed, named[0].Reason);
        }

        // An admitted query: the same answer in every mode, and no report.
        private void AssertAdmitted(Func<int[]> run, int[] expected)
        {
            CollectionAssert.AreEqual(expected, run());
            Assert.AreEqual(0, this.reports.Count, string.Join("; ", this.reports.Select(r => r + " | " + r.Diagnostics)));
        }

        [TestMethod, TestCategory("Gated")]
        public void FSharpEqualityOnAnOptionIsDeclined()
        {
            var predicate = Predicate(FSharpEqual(Field("O"), Some(3)));
            AssertDeclined(FSharpEquality, () => WhereValues(predicate), new[] { 3 });
        }

        [TestMethod, TestCategory("Gated")]
        public void FSharpInequalityOnAnOptionIsDeclined()
        {
            var predicate = Predicate(FSharpEqual(Field("O"), Some(3), equal: false));
            AssertDeclined(FSharpInequality, () => WhereValues(predicate), new[] { 1, 2 });
        }

        [TestMethod, TestCategory("Gated")]
        public void FSharpEqualityOnAnOptionUnfusedIsDeclined()
        {
            var predicate = Predicate(FSharpEqual(Field("O"), Some(3)));
            AssertDeclined(FSharpEquality, () => WhereValues(predicate, unfused: true), new[] { 3 });
        }

        [TestMethod, TestCategory("Gated")]
        public void FSharpEqualityOnAClassWithItsOwnEqualsIsDeclined()
        {
            var predicate = Predicate(FSharpEqual(Field("R"), NewOfTwoInts(typeof(EqualsOnlyPair), 1, 3)));
            AssertDeclined(FSharpEquality, () => WhereValues(predicate), new[] { 3 });
        }

        [TestMethod, TestCategory("Gated")]
        public void FSharpEqualityOnATupleIsDeclined()
        {
            var predicate = Predicate(FSharpEqual(Field("T"), NewOfTwoInts(typeof(Tuple<int, int>), 1, 3)));
            AssertDeclined(FSharpEquality, () => WhereValues(predicate), new[] { 3 });
        }

        // #155's hand-built case: an Add node carrying op_Subtraction. C# would write (a + b) and add.
        [TestMethod, TestCategory("Gated")]
        public void AnOperatorMethodOfAnotherOperatorIsDeclined()
        {
            var subtract = typeof(Money).GetMethod("op_Subtraction", new[] { typeof(Money), typeof(Money) });
            var body = Expression.Field(Expression.Add(Field("M"), Expression.Constant(new Money(1)), subtract), "C");
            AssertDeclined(subtract, () => WhereValues(Predicate(Expression.Equal(body, Expression.Constant(1)))), new[] { 2 });
        }

        // A unary node carrying the operator method of another unary operator: C# would write (-m) and negate.
        [TestMethod, TestCategory("Gated")]
        public void AUnaryOperatorMethodOfAnotherOperatorIsDeclined()
        {
            var plus = typeof(Money).GetMethod("op_UnaryPlus", new[] { typeof(Money) });
            var body = Expression.Field(Expression.Negate(Field("M"), plus), "C");
            AssertDeclined(plus, () => WhereValues(Predicate(Expression.Equal(body, Expression.Constant(1002)))), new[] { 2 });
        }

        // The right name on the right type, but not the overload C# picks for the operand types.
        [TestMethod, TestCategory("Gated")]
        public void AnOverloadCSharpWouldNotPickIsDeclined()
        {
            var plusObject = typeof(Doubler).GetMethod("op_Addition", new[] { typeof(Doubler), typeof(object) });
            var sum = Expression.Add(Field("B"), Expression.New(typeof(Doubler).GetConstructor(new[] { typeof(int) }), Expression.Constant(100)), plusObject);
            var body = Expression.Field(sum, "C");
            AssertDeclined(plusObject, () => WhereValues(Predicate(Expression.Equal(body, Expression.Constant(4)))), new[] { 2 });
        }

        // A static method named op_Addition that is not an operator: C# has no + for the type.
        [TestMethod, TestCategory("Gated")]
        public void AMethodNamedAsABinaryOperatorIsDeclined()
        {
            var add = typeof(PlainAdd).GetMethod("op_Addition");
            var body = Expression.Field(Expression.Add(Field("A"), Expression.Constant(new PlainAdd(1)), add), "C");
            AssertDeclined(add, () => WhereValues(Predicate(Expression.Equal(body, Expression.Constant(3)))), new[] { 2 });
        }

        [TestMethod, TestCategory("Gated")]
        public void AMethodNamedAsAUnaryOperatorIsDeclined()
        {
            var negate = typeof(PlainAdd).GetMethod("op_UnaryNegation");
            var body = Expression.Field(Expression.Negate(Field("A"), negate), "C");
            AssertDeclined(negate, () => WhereValues(Predicate(Expression.Equal(body, Expression.Constant(-2)))), new[] { 2 });
        }

        [TestMethod, TestCategory("Gated")]
        public void AMethodNamedAsAConversionIsDeclined()
        {
            var cast = typeof(PlainAdd).GetMethod("op_Explicit");
            var body = Expression.Convert(Field("A"), typeof(int), cast);
            AssertDeclined(cast, () => WhereValues(Predicate(Expression.Equal(body, Expression.Constant(2)))), new[] { 2 });
        }

        // The base type's unary minus, where C#'s (-y) on the derived type picks the derived type's own.
        [TestMethod, TestCategory("Gated")]
        public void ABaseTypeUnaryOperatorIsDeclined()
        {
            var negate = typeof(NegateBase).GetMethod("op_UnaryNegation");
            var body = Expression.Field(Expression.Negate(Field("Y"), negate), "C");
            AssertDeclined(negate, () => WhereValues(Predicate(Expression.Equal(body, Expression.Constant(-2)))), new[] { 2 });
        }

        // A cast carrying an operator method that is not a conversion: C# would write ((Money)m) and convert nothing.
        [TestMethod, TestCategory("Gated")]
        public void ACastCarryingAnOperatorIsDeclined()
        {
            var negate = typeof(Money).GetMethod("op_UnaryNegation", new[] { typeof(Money) });
            var body = Expression.Field(Expression.Convert(Field("M"), typeof(Money), negate), "C");
            AssertDeclined(negate, () => WhereValues(Predicate(Expression.Equal(body, Expression.Constant(-2)))), new[] { 2 });
        }

        // The base type's conversion, where C#'s ((int)x) on the derived type picks the derived type's own.
        [TestMethod, TestCategory("Gated")]
        public void ABaseTypeConversionIsDeclined()
        {
            var cast = typeof(CastBase).GetMethod("op_Explicit");
            var body = Expression.Convert(Field("X"), typeof(int), cast);
            var all = new[] { 1, 2, 3 };
            AssertDeclined(cast, () => WhereValues(Predicate(Expression.Equal(body, Expression.Constant(1)))), all);
        }

        // Checked forms, which columnar code would write unchecked.
        [TestMethod, TestCategory("Gated")]
        public void CheckedAdditionIsDeclined() => AssertDeclined(DeclinedName("AddChecked"), () => WhereValues(p => checked(p.V + 10) == 12), new[] { 2 });

        [TestMethod, TestCategory("Gated")]
        public void CheckedSubtractionIsDeclined() => AssertDeclined(DeclinedName("SubtractChecked"), () => WhereValues(p => checked(p.V - 10) == -8), new[] { 2 });

        [TestMethod, TestCategory("Gated")]
        public void CheckedMultiplicationIsDeclined() => AssertDeclined(DeclinedName("MultiplyChecked"), () => WhereValues(p => checked(p.V * 10) == 20), new[] { 2 });

        [TestMethod, TestCategory("Gated")]
        public void CheckedNegationIsDeclined() => AssertDeclined(DeclinedName("NegateChecked"), () => WhereValues(p => checked(-p.V) == -2), new[] { 2 });

        [TestMethod, TestCategory("Gated")]
        public void CheckedCastIsDeclined() => AssertDeclined(DeclinedName("ConvertChecked"), () => WhereValues(p => checked((short)p.V) == 2), new[] { 2 });

        // x as T and an array's Length, which columnar code would write as their bare operand.
        [TestMethod, TestCategory("Gated")]
        public void ASafeCastIsDeclined() => AssertDeclined(DeclinedName("TypeAs"), () => WhereValues(p => (p.Obj as string) != null), new[] { 1 });

        [TestMethod, TestCategory("Gated")]
        public void AnArrayLengthIsDeclined() => AssertDeclined(DeclinedName("ArrayLength"), () => WhereValues(p => p.Arr.Length.Equals(3)), new[] { 1, 3 });

        // #157's constructor case: CtorBox(object) given a string with no conversion; C# would pick CtorBox(string).
        [TestMethod, TestCategory("Gated")]
        public void AConstructorCSharpWouldNotPickIsDeclined()
        {
            var box = Expression.New(typeof(CtorBox).GetConstructor(new[] { typeof(object) }), Field("Name"));
            var body = Expression.Equal(Expression.Field(box, "Tag"), Expression.Constant(7));
            AssertDeclined(DeclinedName(typeof(CtorBox).FullName + ".ctor"), () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // F#'s = and <> on one string, enum or primitive type stay columnar: C#'s == and != mean the same.
        [TestMethod, TestCategory("Gated")]
        public void FSharpEqualityOnAStringStaysColumnar()
            => AssertAdmitted(() => WhereValues(Predicate(FSharpEqual(Field("Name"), Expression.Constant("c")))), new[] { 3 });

        [TestMethod, TestCategory("Gated")]
        public void FSharpInequalityOnAStringStaysColumnar()
            => AssertAdmitted(() => WhereValues(Predicate(FSharpEqual(Field("Name"), Expression.Constant("c"), equal: false))), new[] { 1, 2 });

        [TestMethod, TestCategory("Gated")]
        public void FSharpEqualityOnAnEnumStaysColumnar()
            => AssertAdmitted(() => WhereValues(Predicate(FSharpEqual(Field("Day"), Expression.Constant(DayOfWeek.Tuesday)))), new[] { 2 });

        [TestMethod, TestCategory("Gated")]
        public void FSharpEqualityOnAnIntStaysColumnar()
            => AssertAdmitted(() => WhereValues(Predicate(FSharpEqual(Field("V"), Expression.Constant(3)))), new[] { 3 });

        // NaN: F#'s = is false and <> true for NaN, as C#'s == and != are.
        [TestMethod, TestCategory("Gated")]
        public void FSharpEqualityOnADoubleNaNStaysColumnar()
        {
            AssertAdmitted(() => WhereValues(Predicate(FSharpEqual(Field("Dbl"), Expression.Constant(double.NaN)))), new int[0]);
            AssertAdmitted(() => WhereValues(Predicate(FSharpEqual(Field("Dbl"), Expression.Constant(double.NaN), equal: false))), new[] { 1, 2, 3 });
            AssertAdmitted(() => WhereValues(Predicate(FSharpEqual(Field("Dbl"), Field("Dbl")))), new[] { 2 });
        }

        [TestMethod, TestCategory("Gated")]
        public void FSharpEqualityOnAFloatNaNStaysColumnar()
        {
            AssertAdmitted(() => WhereValues(Predicate(FSharpEqual(Field("Flt"), Expression.Constant(float.NaN)))), new int[0]);
            AssertAdmitted(() => WhereValues(Predicate(FSharpEqual(Field("Flt"), Expression.Constant(float.NaN), equal: false))), new[] { 1, 2, 3 });
            AssertAdmitted(() => WhereValues(Predicate(FSharpEqual(Field("Flt"), Field("Flt")))), new[] { 2 });
        }

        // F#'s operator on a string and an object: C#'s == would compare references.
        [TestMethod, TestCategory("Gated")]
        public void FSharpEqualityOnTwoTypesIsDeclined()
        {
            var method = FSharpEquality.MakeGenericMethod(typeof(object));
            var body = Expression.Equal(Field("Name"), Field("Copy"), false, method);
            AssertDeclined(method, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // A method like F#'s from outside FSharp.Core is not F#'s: here it means "not equal".
        [TestMethod, TestCategory("Gated")]
        public void ALookalikeOfFSharpEqualityIsDeclined()
        {
            var method = typeof(FakeOperators).GetMethod("op_Equality").MakeGenericMethod(typeof(string));
            var body = Expression.Equal(Field("Name"), Expression.Constant("c"), false, method);
            AssertDeclined(method, () => WhereValues(Predicate(body)), new[] { 1, 2 });
        }

        // F#'s <> on an Equal node: C# would write == and mean the opposite.
        [TestMethod, TestCategory("Gated")]
        public void FSharpInequalityOnAnEqualNodeIsDeclined()
        {
            var method = FSharpInequality.MakeGenericMethod(typeof(string));
            var body = Expression.Equal(Field("Name"), Expression.Constant("c"), false, method);
            AssertDeclined(method, () => WhereValues(Predicate(body)), new[] { 1, 2 });
        }

        // C#'s own operator methods stay columnar.
        [TestMethod, TestCategory("Gated")]
        public void CSharpConstructorCallStaysColumnar()
            => AssertAdmitted(() => WhereValues(p => new CtorBox((object)p.Name).Tag == 7 && new CtorBox(p.Name).Tag == 9), new[] { 1, 2, 3 });

        [TestMethod, TestCategory("Gated")]
        public void CSharpOperatorsOnDecimalStayColumnar()
            => AssertAdmitted(() => WhereValues(p => p.D + 1m < 3.6m), new[] { 1, 2 });

        [TestMethod, TestCategory("Gated")]
        public void CSharpLiftedDecimalOperatorStaysColumnar()
            => AssertAdmitted(() => WhereValues(p => p.ND + 1m == 4m), new[] { 3 });

        [TestMethod, TestCategory("Gated")]
        public void CSharpOperatorsOnDateTimeStayColumnar()
            => AssertAdmitted(() => WhereValues(p => p.At - TimeSpan.FromDays(1) == Origin.AddDays(1)), new[] { 2 });

        [TestMethod, TestCategory("Gated")]
        public void CSharpTimeSpanTimesDoubleStaysColumnar()
            => AssertAdmitted(() => WhereValues(p => (p.At - Origin) * 2.0 == TimeSpan.FromDays(4)), new[] { 2 });

        [TestMethod, TestCategory("Gated")]
        public void CSharpConversionOperatorsStayColumnar()
            => AssertAdmitted(() => WhereValues(p => (decimal)p.V == 3m && (int)p.D == 3 && (int)p.M == 3), new[] { 3 });

        [TestMethod, TestCategory("Gated")]
        public void CSharpUserOperatorsStayColumnar()
            => AssertAdmitted(() => WhereValues(p => (p.M + new Money(1)).C == 3 || (-p.M).C == -1), new[] { 1, 2 });

        [TestMethod, TestCategory("Gated")]
        public void CSharpStringOperatorsStayColumnar()
            => AssertAdmitted(() => WhereValues(p => p.Name + "x" == "cx" || p.Name + p.V == "a1"), new[] { 1, 3 });

        [TestMethod, TestCategory("Gated")]
        public void CSharpIntAndStringComparisonsStayColumnar()
            => AssertAdmitted(() => WhereValues(p => p.V == 3 || p.Name == "a" || p.R.V == 2), new[] { 1, 2, 3 });

        // A declined node in a selector whose operator builds its pipe-cache key from the rendered text outside code
        // generation (SelectMany): the key is built, generation fails, and the query falls back instead of failing. A
        // generated pipe for an admitted selector is not reused for the declined one, and two declined selectors do not
        // share a key.
        [TestMethod, TestCategory("Gated")]
        public void ADeclinedSelectorDoesNotShareACachedPipe()
        {
            int[] SelectMany(Expression body)
            {
                var selector = Expression.Lambda<Func<DeclinedOperatorPayload, IEnumerable<int>>>(
                    Expression.Condition(body, Expression.Field(P, "V").ToArrayOfOne(), Expression.NewArrayInit(typeof(int))), P);
                return Input().SelectMany(selector).ToStreamEventObservable().Where(e => e.IsData).Select(e => e.Payload)
                    .ToEnumerable().OrderBy(v => v).ToArray();
            }

            var some3 = Some(3);
            var some2 = Some(2);
            if (!this.Strict)
            {
                CollectionAssert.AreEqual(new[] { 3 }, SelectMany(Expression.Equal(Field("V"), Expression.Constant(3))));
                Assert.AreEqual(0, this.reports.Count, "the admitted selector generates");
            }

            AssertDeclined(FSharpEquality, () => SelectMany(FSharpEqual(Field("O"), some3)), new[] { 3 });
            if (this.Strict) return;
            var before = this.reports.Count;
            CollectionAssert.AreEqual(new[] { 2 }, SelectMany(FSharpEqual(Field("O"), some2)));
            Assert.AreEqual(this.Columnar ? before + 1 : 0, this.reports.Count, "the second declined selector reports too");
        }

        // #155's join: both inputs share a key comparer whose hash is an addition with a method. The left input is
        // built in row mode, so it hashes with the method; if columnar code for the right input hashed with C#'s +, no
        // key would meet its equal.
        [TestMethod, TestCategory("Gated")]
        public void AnOperatorMethodInAJoinKeyHashIsDeclined()
        {
            var addPlusOne = typeof(FakeOperators).GetMethod(nameof(FakeOperators.AddPlusOne));
            var k = Expression.Parameter(typeof(int), "k");
            var hash = Expression.Lambda<Func<int, int>>(Expression.Add(k, Expression.Constant(0), addPlusOne), k);
            var comparer = new EqualityComparerExpression<int>((a, b) => a == b, hash);

            IShardedStreamable<int, DeclinedOperatorPayload> Keyed()
                => Input().SetProperty().EqualityComparer(p => p.V, comparer).Shard(1).ReKey(p => p.V);

            int[] JoinMatches()
            {
                IShardedStreamable<int, DeclinedOperatorPayload> left;
                using (new ConfigModifier().ForceRowBasedExecution(true).Modify())
                {
                    left = Keyed();
                }

                var right = Keyed();
                return left.Query(right, (l, r) => l.Join(r, (a, b) => (a.V * 10) + b.V)).Unshuffle().Unshard()
                    .ToStreamEventObservable().Where(e => e.IsData).Select(e => e.Payload).ToEnumerable().OrderBy(v => v).ToArray();
            }

            AssertDeclined(addPlusOne, JoinMatches, new[] { 11, 22, 33 });
        }

        // Node types columnar code would write as something else: Increment and Decrement as unary + and -, the checked
        // compound assignments unchecked, and the postfix assignments as prefix ones. An assignment writes the payload's
        // field, so the rows kept show the value written.
        [TestMethod, TestCategory("Gated")]
        public void IncrementIsDeclined()
            => AssertDeclined(DeclinedName("Increment"), () => WhereValues(Predicate(Expression.Equal(Expression.Increment(Field("V")), Expression.Constant(3)))), new[] { 2 });

        [TestMethod, TestCategory("Gated")]
        public void DecrementIsDeclined()
            => AssertDeclined(DeclinedName("Decrement"), () => WhereValues(Predicate(Expression.Equal(Expression.Decrement(Field("V")), Expression.Constant(1)))), new[] { 2 });

        [TestMethod, TestCategory("Gated")]
        public void CheckedAddAssignmentIsDeclined()
        {
            var body = Expression.Equal(Expression.AddAssignChecked(Field("V"), Expression.Constant(10)), Expression.Constant(12));
            AssertDeclined(DeclinedName("AddAssignChecked"), () => WhereValues(Predicate(body)), new[] { 12 });
        }

        [TestMethod, TestCategory("Gated")]
        public void CheckedSubtractAssignmentIsDeclined()
        {
            var body = Expression.Equal(Expression.SubtractAssignChecked(Field("V"), Expression.Constant(10)), Expression.Constant(-8));
            AssertDeclined(DeclinedName("SubtractAssignChecked"), () => WhereValues(Predicate(body)), new[] { -8 });
        }

        [TestMethod, TestCategory("Gated")]
        public void CheckedMultiplyAssignmentIsDeclined()
        {
            var body = Expression.Equal(Expression.MultiplyAssignChecked(Field("V"), Expression.Constant(10)), Expression.Constant(20));
            AssertDeclined(DeclinedName("MultiplyAssignChecked"), () => WhereValues(Predicate(body)), new[] { 20 });
        }

        [TestMethod, TestCategory("Gated")]
        public void PostfixIncrementIsDeclined()
        {
            var body = Expression.Equal(Expression.PostIncrementAssign(Field("V")), Expression.Constant(1));
            AssertDeclined(DeclinedName("PostIncrementAssign"), () => WhereValues(Predicate(body)), new[] { 2 });
        }

        [TestMethod, TestCategory("Gated")]
        public void PostfixDecrementIsDeclined()
        {
            var body = Expression.Equal(Expression.PostDecrementAssign(Field("V")), Expression.Constant(1));
            AssertDeclined(DeclinedName("PostDecrementAssign"), () => WhereValues(Predicate(body)), new[] { 0 });
        }

        // A method on a node whose operator has no method of that name: && carrying |, and ++ carrying AddTen.
        [TestMethod, TestCategory("Gated")]
        public void AConditionalAndCarryingOrIsDeclined()
        {
            var or = typeof(Truth).GetMethod("op_BitwiseOr");
            var body = Expression.Equal(Expression.Field(Expression.AndAlso(Field("TA"), Field("TB"), or), "B"), Expression.Constant(true));
            AssertDeclined(or, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        [TestMethod, TestCategory("Gated")]
        public void APrefixIncrementCarryingAnotherMethodIsDeclined()
        {
            var addTen = typeof(Counter).GetMethod(nameof(Counter.AddTen));
            var body = Expression.Equal(Expression.Field(Expression.PreIncrementAssign(Field("Cnt"), addTen), "C"), Expression.Constant(11));
            AssertDeclined(addTen, () => WhereValues(Predicate(body)), new[] { 1 });
        }

        // A method on a node kind with no C# operator at all: Power carries Math.Pow.
        [TestMethod, TestCategory("Gated")]
        public void APowerIsDeclined()
        {
            var power = Expression.Power(Expression.Convert(Field("V"), typeof(double)), Expression.Constant(2.0));
            AssertDeclined(power.Method, () => WhereValues(Predicate(Expression.Equal(power, Expression.Constant(4.0)))), new[] { 2 });
        }

        // C#'s && and || on a type with &, |, true and false stay columnar.
        [TestMethod, TestCategory("Gated")]
        public void CSharpConditionalOperatorsOnAUserTypeStayColumnar()
        {
            var and = Expression.Equal(Expression.Field(Expression.AndAlso(Field("TA"), Field("TB")), "B"), Expression.Constant(false));
            var or = Expression.Equal(Expression.Field(Expression.OrElse(Field("TA"), Field("TB")), "B"), Expression.Constant(true));
            AssertAdmitted(() => WhereValues(Predicate(Expression.AndAlso(and, or))), new[] { 1, 2, 3 });
        }

        // A node with no method compares references; C# binds == on strings to string equality. Copy holds equal strings
        // that are other objects than Name's. Against null they agree.
        [TestMethod, TestCategory("Gated")]
        public void AReferenceEqualityOnStringsIsDeclined()
        {
            var body = Expression.ReferenceEqual(Field("Name"), Expression.Convert(Field("Copy"), typeof(string)));
            AssertDeclined(DeclinedName("Equal"), () => WhereValues(Predicate(body)), new int[0]);
        }

        [TestMethod, TestCategory("Gated")]
        public void AReferenceComparisonWithNullStaysColumnar()
        {
            var body = Expression.ReferenceNotEqual(Field("Name"), Expression.Constant(null, typeof(string)));
            AssertAdmitted(() => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // A comparison lifted to null gives null when an operand is null; C# writes a bool.
        [TestMethod, TestCategory("Gated")]
        public void AComparisonLiftedToNullIsDeclined()
        {
            var equal = Expression.Equal(Field("ND"), Expression.Constant(null, typeof(decimal?)), true, null);
            var body = Expression.Coalesce(Expression.Convert(equal, typeof(bool?)), Expression.Constant(false));
            AssertDeclined(equal.Method, () => WhereValues(Predicate(body)), new int[0]);
        }

        // A conversion whose parameter is not the operand's type: C# picks the target's conversion from CastDerived.
        [TestMethod, TestCategory("Gated")]
        public void AConversionFromAnotherTypeIsDeclined()
        {
            var fromBase = typeof(ConvTarget).GetMethods().Single(m => m.Name == "op_Explicit" && m.GetParameters()[0].ParameterType == typeof(CastBase));
            var body = Expression.Equal(Expression.Field(Expression.Convert(Field("X"), typeof(ConvTarget), fromBase), "Tag"), Expression.Constant(1));
            AssertDeclined(fromBase, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // Constant arguments are written as literals: a null fits CtorBox(string), a 5 fits NumBox(long).
        [TestMethod, TestCategory("Gated")]
        public void AConstructorGivenANullConstantIsDeclined()
        {
            var box = Expression.New(typeof(CtorBox).GetConstructor(new[] { typeof(object) }), Expression.Constant(null, typeof(object)));
            var body = Expression.Equal(Expression.Field(box, "Tag"), Expression.Constant(7));
            AssertDeclined(DeclinedName(typeof(CtorBox).FullName + ".ctor"), () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        [TestMethod, TestCategory("Gated")]
        public void AConstructorGivenANumberConstantIsDeclined()
        {
            var box = Expression.New(typeof(NumBox).GetConstructor(new[] { typeof(object) }), Expression.Constant(5, typeof(object)));
            var body = Expression.Equal(Expression.Field(box, "Tag"), Expression.Constant(1));
            AssertDeclined(DeclinedName(typeof(NumBox).FullName + ".ctor"), () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // GBox<string>'s two constructors both take a string; C# picks GBox(string).
        [TestMethod, TestCategory("Gated")]
        public void AConstructorTiedWithAnotherIsDeclined()
        {
            var open = typeof(GBox<>).GetConstructors().Single(c => c.GetParameters()[0].ParameterType.IsGenericParameter);
            var ctor = typeof(GBox<string>).GetConstructors().Single(c => c.MetadataToken == open.MetadataToken);
            var body = Expression.Equal(Expression.Field(Expression.New(ctor, Field("Name")), "Tag"), Expression.Constant(1));
            AssertDeclined(DeclinedName("SimpleTesting.GBox`1.ctor"), () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // An anonymous type's member types come from the arguments C# sees: a string for an object member makes another type.
        [TestMethod, TestCategory("Gated")]
        public void AnAnonymousTypeGivenAnotherMemberTypeIsDeclined()
        {
            var type = new { A = (object)null }.GetType();
            var anonymous = Expression.New(type.GetConstructors().Single(), new[] { Field("Name") }, type.GetProperty("A"));
            var body = Expression.Equal(Expression.Convert(Expression.Property(anonymous, "A"), typeof(string)), Expression.Constant("a"));
            AssertDeclined(DeclinedName(type.Name + ".ctor"), () => WhereValues(Predicate(body)), new[] { 1 });
        }

        // A constant is written as a literal: a null typed object is written as null, and C# then binds Doubler + Doubler.
        [TestMethod, TestCategory("Gated")]
        public void AnOperatorOnATypedNullConstantIsDeclined()
        {
            var plusObject = typeof(Doubler).GetMethod("op_Addition", new[] { typeof(Doubler), typeof(object) });
            var sum = Expression.Add(Field("B"), Expression.Constant(null, typeof(object)), plusObject);
            AssertDeclined(plusObject, () => WhereValues(Predicate(Expression.Equal(Expression.Field(sum, "C"), Expression.Constant(4)))), new[] { 2 });
        }

        [TestMethod, TestCategory("Gated")]
        public void ACastOfATypedNullConstantIsDeclined()
        {
            var fromDerived = typeof(ConvTarget).GetMethods().Single(m => m.Name == "op_Explicit" && m.GetParameters()[0].ParameterType == typeof(CastDerived));
            var cast = Expression.Convert(Expression.Constant(null, typeof(CastDerived)), typeof(ConvTarget), fromDerived);
            AssertDeclined(fromDerived, () => WhereValues(Predicate(Expression.Equal(Expression.Field(cast, "Tag"), Expression.Constant(2)))), new[] { 1, 2, 3 });
        }

        // A nested lambda whose parameter has the declined node's name: the call written for the node would bind to it,
        // so the marker also divides a constant by zero, which never compiles. The name is then bound, so the compiler's
        // errors need not name it; the query still falls back.
        [TestMethod, TestCategory("Gated")]
        public void ADeclinedNodeFallsBackEvenWhenItsNameIsBound()
        {
            var g = Expression.Parameter(typeof(Func<int, int>), DeclinedName("Increment"));
            var inner = Expression.Lambda<Func<Func<int, int>, bool>>(Expression.Equal(Expression.Increment(Field("V")), Expression.Constant(3)), g);
            var body = Expression.Call(typeof(FakeOperators).GetMethod(nameof(FakeOperators.Apply)), inner);
            if (this.Strict)
            {
                Assert.ThrowsException<InvalidOperationException>(() => WhereValues(Predicate(body)));
                return;
            }

            CollectionAssert.AreEqual(new[] { 2 }, WhereValues(Predicate(body)));
            Assert.AreEqual(this.Columnar ? 1 : 0, this.reports.Count(r => r.Reason == RowModeReason.CodeGenerationFailed));
        }

        // Arithmetic on a short, as F# writes int16 + int16: the node wraps at 16 bits, where C# computes in int.
        [TestMethod, TestCategory("Gated")]
        public void ANarrowAdditionIsDeclined()
        {
            var sum = Expression.Convert(Expression.Add(Field("S"), Field("S")), typeof(int));
            AssertDeclined(DeclinedName("Add"), () => WhereValues(Predicate(Expression.Equal(sum, Expression.Constant(-25536)))), new[] { 2 });
        }

        // Each of the other node kinds and narrow types that can wrap: 1 - 2 on a ushort, 20000 * 2 on a short,
        // short.MinValue / -1, 200 << 1 on a byte, 100 << 1 on an sbyte, and a lifted short? addition.
        [TestMethod, TestCategory("Gated")]
        public void ANarrowSubtractionIsDeclined()
        {
            var difference = Expression.Convert(Expression.Subtract(Field("US"), Expression.Constant((ushort)2)), typeof(int));
            AssertDeclined(DeclinedName("Subtract"), () => WhereValues(Predicate(Expression.Equal(difference, Expression.Constant(65535)))), new[] { 2 });
        }

        [TestMethod, TestCategory("Gated")]
        public void ANarrowMultiplicationIsDeclined()
        {
            var product = Expression.Convert(Expression.Multiply(Field("S"), Expression.Constant((short)2)), typeof(int));
            AssertDeclined(DeclinedName("Multiply"), () => WhereValues(Predicate(Expression.Equal(product, Expression.Constant(-25536)))), new[] { 2 });
        }

        [TestMethod, TestCategory("Gated")]
        public void ANarrowDivisionIsDeclined()
        {
            var quotient = Expression.Convert(Expression.Divide(Field("S"), Expression.Constant((short)-1)), typeof(int));
            AssertDeclined(DeclinedName("Divide"), () => WhereValues(Predicate(Expression.Equal(quotient, Expression.Constant(-32768)))), new[] { 3 });
        }

        [TestMethod, TestCategory("Gated")]
        public void ANarrowLeftShiftIsDeclined()
        {
            var shifted = Expression.Convert(Expression.LeftShift(Field("By"), Expression.Constant(1)), typeof(int));
            AssertDeclined(DeclinedName("LeftShift"), () => WhereValues(Predicate(Expression.Equal(shifted, Expression.Constant(144)))), new[] { 2 });
        }

        [TestMethod, TestCategory("Gated")]
        public void ASignedByteLeftShiftIsDeclined()
        {
            var shifted = Expression.Convert(Expression.LeftShift(Field("SB"), Expression.Constant(1)), typeof(int));
            AssertDeclined(DeclinedName("LeftShift"), () => WhereValues(Predicate(Expression.Equal(shifted, Expression.Constant(-56)))), new[] { 2 });
        }

        [TestMethod, TestCategory("Gated")]
        public void ALiftedNarrowAdditionIsDeclined()
        {
            var sum = Expression.Convert(Expression.Add(Field("NS"), Field("NS")), typeof(int?));
            AssertDeclined(DeclinedName("Add"), () => WhereValues(Predicate(Expression.Equal(sum, Expression.Constant(-25536, typeof(int?))))), new[] { 2 });
        }

        // F# writes `r.V <- 7; r.V = 7` as a Block holding an Assign. Columnar code writes a block as statements, which do
        // not compile where an expression is needed, so the query falls back with the same answer.
        [TestMethod, TestCategory("Gated")]
        public void AnFSharpAssignmentBlockFallsBack()
        {
            var body = Expression.Block(Expression.Assign(Field("V"), Expression.Constant(7)), Expression.Equal(Field("V"), Expression.Constant(7)));
            if (this.Strict)
            {
                Assert.ThrowsException<InvalidOperationException>(() => WhereValues(Predicate(body)));
                return;
            }

            CollectionAssert.AreEqual(new[] { 7, 7, 7 }, WhereValues(Predicate(body)));
            Assert.AreEqual(this.Columnar ? 1 : 0, this.reports.Count(r => r.Reason == RowModeReason.CodeGenerationFailed));
        }

        // A method call: F# writes Pick(s :> obj) as a call to Pick(object) with a string argument and no cast, and C#
        // would bind Pick(string).
        [TestMethod, TestCategory("Gated")]
        public void AMethodCallCSharpWouldNotPickIsDeclined()
        {
            var pick = typeof(FakeOperators).GetMethod(nameof(FakeOperators.Pick), new[] { typeof(object) });
            var body = Expression.Equal(Expression.Call(pick, Field("Name")), Expression.Constant(1));
            AssertDeclined(pick, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // GPick<string>'s two methods tie on their parameter types; C# picks the one declared with string.
        [TestMethod, TestCategory("Gated")]
        public void AMethodCallTiedWithAnotherIsDeclined()
        {
            var open = typeof(GPick<>).GetMethods().Single(m => m.Name == "M" && m.GetParameters()[0].ParameterType.IsGenericParameter);
            var method = typeof(GPick<string>).GetMethods().Single(m => m.MetadataToken == open.MetadataToken);
            var body = Expression.Equal(Expression.Call(method, Field("Name")), Expression.Constant(1));
            AssertDeclined(DeclinedName("SimpleTesting.GPick`1.M"), () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // C#'s own method calls stay columnar.
        [TestMethod, TestCategory("Gated")]
        public void CSharpMethodCallsStayColumnar()
            => AssertAdmitted(() => WhereValues(p => p.Name.Contains("a") || Math.Max(p.V, 2) == 3 || FakeOperators.Pick(p.Name) == 1), new[] { 1, 3 });

        // F# writes GenPick.M(s :> obj) as a call to M(object) with a string argument; C# would bind M<string>.
        [TestMethod, TestCategory("Gated")]
        public void AMethodCallWithAGenericRivalIsDeclined()
        {
            var pick = typeof(GenPick).GetMethods().Single(m => m.Name == nameof(GenPick.M) && !m.IsGenericMethodDefinition);
            var body = Expression.Equal(Expression.Call(pick, Field("Name")), Expression.Constant(1));
            AssertDeclined(pick, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // A generic rival reached through the argument's interface: C# binds IfacePick.M(p.Arr) to M<int>(IEnumerable<int>).
        [TestMethod, TestCategory("Gated")]
        public void AGenericRivalThroughAnInterfaceIsDeclined()
        {
            var pick = typeof(IfacePick).GetMethods().Single(m => m.Name == nameof(IfacePick.M) && !m.IsGenericMethodDefinition);
            var body = Expression.Equal(Expression.Call(pick, Field("Arr")), Expression.Constant(1));
            AssertDeclined(pick, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // A generic rival reached through the argument's base type: C# binds BasePick.M(p.GD) to M<int>(GBase<int>).
        [TestMethod, TestCategory("Gated")]
        public void AGenericRivalThroughABaseTypeIsDeclined()
        {
            var pick = typeof(BasePick).GetMethods().Single(m => m.Name == nameof(BasePick.M) && !m.IsGenericMethodDefinition);
            var body = Expression.Equal(Expression.Call(pick, Field("GD")), Expression.Constant(1));
            AssertDeclined(pick, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // An interface method called on its implementer, as Trill calls IEquatable<T>.Equals on a key: C# binds the
        // implementing method, so the call stays columnar.
        [TestMethod, TestCategory("Gated")]
        public void AnInterfaceMethodCallOnItsImplementerStaysColumnar()
        {
            var equals = typeof(IEquatable<string>).GetMethod(nameof(IEquatable<string>.Equals));
            var body = Expression.Call(Field("Name"), equals, Expression.Constant("b"));
            AssertAdmitted(() => WhereValues(Predicate(body)), new[] { 2 });
        }

        // object.Equals called on a string: C# binds string's override of it, so the call stays columnar.
        [TestMethod, TestCategory("Gated")]
        public void AnOverriddenMethodCallStaysColumnar()
        {
            var equals = typeof(object).GetMethod(nameof(object.Equals), new[] { typeof(object) });
            var body = Expression.Call(Field("Name"), equals, Expression.Convert(Expression.Constant("b"), typeof(object)));
            AssertAdmitted(() => WhereValues(Predicate(body)), new[] { 2 });
        }

        // new int[n] is written as an array holding n, so the node kind is declined.
        [TestMethod, TestCategory("Gated")]
        public void ABoundedNewArrayIsDeclined()
            => AssertDeclined(DeclinedName("NewArrayBounds"), () => WhereValues(p => Enumerable.Count(new int[p.V]) == 2), new[] { 2 });

        // A user's generic lambda p => p.A.Equals(p.B) with T : IEquatable<T> records IEquatable<T>.Equals. Implemented
        // explicitly, it cannot be called by name, and C#'s x.Equals(y) binds object.Equals, a reference comparison.
        [TestMethod, TestCategory("Gated")]
        public void AnExplicitInterfaceImplementationIsDeclined()
        {
            var equals = typeof(IEquatable<ExplicitKey>).GetMethod(nameof(IEquatable<ExplicitKey>.Equals));
            var body = Expression.Call(Field("EK"), equals, Field("EK2"));
            AssertDeclined(DeclinedName("System.IEquatable`1.Equals"), () => WhereValues(Predicate(body)), new[] { 2 });
        }

        // object.GetHashCode() on a SaltKey: the arguments are exact, but C# binds SaltKey's GetHashCode(int salt = 0),
        // a method C# could apply that is declared in a derived type.
        [TestMethod, TestCategory("Gated")]
        public void ADerivedOverloadBesideAnExactCallIsDeclined()
        {
            var hash = typeof(object).GetMethod(nameof(object.GetHashCode), Type.EmptyTypes);
            var body = Expression.Equal(Expression.Call(Field("SK"), hash), Expression.Constant(2));
            AssertDeclined(hash, () => WhereValues(Predicate(body)), new[] { 2 });
        }

        // A base type's applicable overload beside an exact call is not considered by C#, so the call stays columnar.
        [TestMethod, TestCategory("Gated")]
        public void ABaseOverloadBesideAnExactCallStaysColumnar()
            => AssertAdmitted(() => WhereValues(p => p.LD.M(p.Name) == 2), new[] { 1, 2, 3 });

        // A derived type's override of another overload counts where that overload was declared, so it does not hide
        // the exact call, and the call stays columnar.
        [TestMethod, TestCategory("Gated")]
        public void ACallBesideAnOverrideInADerivedTypeStaysColumnar()
            => AssertAdmitted(() => WhereValues(p => p.OD.M(p.Name) == 2), new[] { 1, 2, 3 });

        // C# records OutPick.M(string, out int); the writer writes out as ref, and C# would bind M(object, ref int).
        [TestMethod, TestCategory("Gated")]
        public void AnOutArgumentIsDeclined()
            => AssertDeclined(DeclinedName("SimpleTesting.OutPick.M"), () => WhereValues(p => OutPick.M(p.Name, out p.Out) == 1), new[] { 1, 2, 3 });

        // A user's generic lambda (k, p) => k.M(ref p.Out) with T : IRefM records IRefM.M. RefKey implements it
        // explicitly, and C#'s k.M(ref x) binds RefKey's public M.
        [TestMethod, TestCategory("Gated")]
        public void ARefCallToAnExplicitImplementationIsDeclined()
        {
            var m = typeof(IRefM).GetMethod(nameof(IRefM.M));
            var body = Expression.Equal(Expression.Call(Field("RK"), m, Field("Out")), Expression.Constant(1));
            AssertDeclined(DeclinedName("SimpleTesting.IRefM.M"), () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // A ref call beside an overload without ref, which C# cannot apply to a ref argument, stays columnar.
        [TestMethod, TestCategory("Gated")]
        public void ARefCallBesideAnOverloadWithoutRefStaysColumnar()
            => AssertAdmitted(() => WhereValues(p => RefOnly.M(ref p.Out) == 0), new[] { 1, 2, 3 });

        // A ref call C# would bind to another overload with ref: M(object, ref int) given a string argument.
        [TestMethod, TestCategory("Gated")]
        public void ARefCallCSharpWouldNotPickIsDeclined()
        {
            var pick = typeof(RefPick).GetMethod(nameof(RefPick.M), new[] { typeof(object), typeof(int).MakeByRefType() });
            var body = Expression.Equal(Expression.Call(pick, Field("Name"), Field("Out")), Expression.Constant(1));
            AssertDeclined(pick, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // new Bag { (string s) => true } records Add(Func<string, bool>); written s => true, C# would bind
        // Add(Func<object, bool>).
        [TestMethod, TestCategory("Gated")]
        public void ACollectionInitializerCSharpWouldBindToAnotherAddIsDeclined()
            => AssertDeclined(DeclinedName("ListInit"), () => WhereValues(p => new Bag { (string s) => true }.Tag == 1), new[] { 1, 2, 3 });

        [TestMethod, TestCategory("Gated")]
        public void ACollectionInitializerStaysColumnar()
            => AssertAdmitted(() => WhereValues(p => new List<int> { p.V }.Count == 1), new[] { 1, 2, 3 });

        // F# writes NumPick.M(x :> obj) as a call to M(object) with no cast; C# would convert a ToInt to int, then to
        // long, and bind M(long).
        [TestMethod, TestCategory("Gated")]
        public void AMethodCallWithARivalByAConversionThenANumericConversionIsDeclined()
        {
            var pick = typeof(NumPick).GetMethod(nameof(NumPick.M), new[] { typeof(object) });
            var body = Expression.Equal(Expression.Call(pick, Field("TI")), Expression.Constant(1));
            AssertDeclined(pick, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // The same with a conversion to DerLeaf, which C# would then convert to DerBase, binding M(DerBase).
        [TestMethod, TestCategory("Gated")]
        public void AMethodCallWithARivalByAConversionToADerivedTypeIsDeclined()
        {
            var pick = typeof(DerPick).GetMethod(nameof(DerPick.M), new[] { typeof(object) });
            var body = Expression.Equal(Expression.Call(pick, Field("TD")), Expression.Constant(1));
            AssertDeclined(pick, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // The other narrow binary kinds, one each on a short: %, &, |, ^ and >>.
        [TestMethod, TestCategory("Gated")]
        public void ANarrowModuloIsDeclined()
            => AssertDeclined(DeclinedName("Modulo"), () => WhereValues(Predicate(Expression.Equal(
                Expression.Convert(Expression.Modulo(Field("S"), Expression.Constant((short)7)), typeof(int)), Expression.Constant(1)))), new[] { 1, 2 });

        [TestMethod, TestCategory("Gated")]
        public void ANarrowAndIsDeclined()
            => AssertDeclined(DeclinedName("And"), () => WhereValues(Predicate(Expression.Equal(
                Expression.Convert(Expression.And(Field("S"), Expression.Constant((short)15)), typeof(int)), Expression.Constant(1)))), new[] { 1 });

        [TestMethod, TestCategory("Gated")]
        public void ANarrowOrIsDeclined()
            => AssertDeclined(DeclinedName("Or"), () => WhereValues(Predicate(Expression.Equal(
                Expression.Convert(Expression.Or(Field("S"), Expression.Constant((short)2)), typeof(int)), Expression.Constant(3)))), new[] { 1 });

        [TestMethod, TestCategory("Gated")]
        public void ANarrowExclusiveOrIsDeclined()
            => AssertDeclined(DeclinedName("ExclusiveOr"), () => WhereValues(Predicate(Expression.Equal(
                Expression.Convert(Expression.ExclusiveOr(Field("S"), Expression.Constant((short)1)), typeof(int)), Expression.Constant(0)))), new[] { 1 });

        [TestMethod, TestCategory("Gated")]
        public void ANarrowRightShiftIsDeclined()
            => AssertDeclined(DeclinedName("RightShift"), () => WhereValues(Predicate(Expression.Equal(
                Expression.Convert(Expression.RightShift(Field("S"), Expression.Constant(1)), typeof(int)), Expression.Constant(10000)))), new[] { 2 });

        // A user's generic lambda (T : InBase) records InBase.M(int) on an InDerived; C# would bind InDerived.M(in long),
        // whose in parameter takes the int through a temporary.
        [TestMethod, TestCategory("Gated")]
        public void ADerivedInOverloadBesideAnExactCallIsDeclined()
        {
            var m = typeof(InBase).GetMethod(nameof(InBase.M));
            var body = Expression.Equal(Expression.Call(Field("ID"), m, Field("V")), Expression.Constant(1));
            AssertDeclined(m, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // F# writes NullPick.M(x :> obj) as a call to M(object) with no cast; C# would convert an XM to Meter, then to
        // Meter?, and bind M(Meter?).
        [TestMethod, TestCategory("Gated")]
        public void AMethodCallWithARivalByAConversionToANullableTypeIsDeclined()
        {
            var pick = typeof(NullPick).GetMethod(nameof(NullPick.M), new[] { typeof(object) });
            var body = Expression.Equal(Expression.Call(pick, Field("XM")), Expression.Constant(1));
            AssertDeclined(pick, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // C# records new RefBox(ref p.Out); written with no modifier, C# would bind RefBox(in long).
        [TestMethod, TestCategory("Gated")]
        public void AByReferenceConstructorIsDeclined()
        {
            var box = Expression.New(typeof(RefBox).GetConstructor(new[] { typeof(int).MakeByRefType() }), Field("Out"));
            var body = Expression.Equal(Expression.Field(box, nameof(RefBox.Tag)), Expression.Constant(1));
            AssertDeclined(DeclinedName(typeof(RefBox).FullName + ".ctor"), () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // A user's generic lambda (T : IIBase) records IIBase.M on an IILeaf; C#'s x.M(s) on an IILeaf binds IIMid.M,
        // which hides it.
        [TestMethod, TestCategory("Gated")]
        public void AnInterfaceMethodHiddenInAnInheritedInterfaceIsDeclined()
        {
            var m = typeof(IIBase).GetMethod(nameof(IIBase.M));
            var body = Expression.Equal(Expression.Call(Field("IL"), m, Field("Name")), Expression.Constant(1));
            AssertDeclined(DeclinedName("SimpleTesting.IIBase.M"), () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // IIMid.M called on an IILeaf: C#'s x.M(s) binds IIMid.M, which hides IIBase.M of the same parameter types, so the
        // less derived interface's method is no rival and the call stays columnar.
        [TestMethod, TestCategory("Gated")]
        public void AnInterfaceMethodHidingAnInheritedOneStaysColumnar()
        {
            var m = typeof(IIMid).GetMethod(nameof(IIMid.M));
            var body = Expression.Equal(Expression.Call(Field("IL"), m, Field("Name")), Expression.Constant(2));
            AssertAdmitted(() => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // F# writes x.M(s :> obj) on an IOverPick as a call to M(object) with no cast; C# would bind M(string), an
        // overload in the called method's own interface.
        [TestMethod, TestCategory("Gated")]
        public void AnInterfaceOverloadCSharpWouldPickIsDeclined()
        {
            var m = typeof(IOverPick).GetMethod(nameof(IOverPick.M), new[] { typeof(object) });
            var body = Expression.Equal(Expression.Call(Field("OP"), m, Field("Name")), Expression.Constant(1));
            AssertDeclined(DeclinedName("SimpleTesting.IOverPick.M"), () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // C# records new RefOnlyBox(ref p.Out), with no rival constructor: the by-reference parameter alone declines it,
        // since the writer writes the argument with no modifier.
        [TestMethod, TestCategory("Gated")]
        public void AByReferenceConstructorWithoutARivalIsDeclined()
        {
            var box = Expression.New(typeof(RefOnlyBox).GetConstructor(new[] { typeof(int).MakeByRefType() }), Field("Out"));
            var body = Expression.Equal(Expression.Field(box, nameof(RefOnlyBox.Tag)), Expression.Constant(1));
            AssertDeclined(DeclinedName(typeof(RefOnlyBox).FullName + ".ctor"), () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // An interface method implemented by a public method of its name, beside an overload of the same type that C#
        // could apply: exact arguments pick the implementing method, so the call stays columnar.
        [TestMethod, TestCategory("Gated")]
        public void AnImplicitInterfaceImplementationBesideASameLevelOverloadStaysColumnar()
        {
            var equals = typeof(IEquatable<ImplicitKey>).GetMethod(nameof(IEquatable<ImplicitKey>.Equals));
            var body = Expression.Call(Field("IK"), equals, Field("IK2"));
            AssertAdmitted(() => WhereValues(Predicate(body)), new[] { 2 });
        }

        // F# writes OptPick.M(s :> obj) as a call to M(object) with a string argument and no cast; C# would bind
        // M(string, int) with its optional parameter. ParamsPick's params overload, in its expanded form, and the two
        // constructors alike.
        [TestMethod, TestCategory("Gated")]
        public void AMethodCallWithAnOptionalRivalIsDeclined()
        {
            var pick = typeof(OptPick).GetMethod(nameof(OptPick.M), new[] { typeof(object) });
            var body = Expression.Equal(Expression.Call(pick, Field("Name")), Expression.Constant(1));
            AssertDeclined(pick, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        [TestMethod, TestCategory("Gated")]
        public void AMethodCallWithAParamsRivalIsDeclined()
        {
            var pick = typeof(ParamsPick).GetMethod(nameof(ParamsPick.M), new[] { typeof(object) });
            var body = Expression.Equal(Expression.Call(pick, Field("Name")), Expression.Constant(1));
            AssertDeclined(pick, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        [TestMethod, TestCategory("Gated")]
        public void AConstructorWithAnOptionalRivalIsDeclined()
        {
            var box = Expression.New(typeof(OptBox).GetConstructor(new[] { typeof(object) }), Field("Name"));
            var body = Expression.Equal(Expression.Field(box, "Tag"), Expression.Constant(1));
            AssertDeclined(DeclinedName(typeof(OptBox).FullName + ".ctor"), () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        [TestMethod, TestCategory("Gated")]
        public void AConstructorWithAParamsRivalIsDeclined()
        {
            var box = Expression.New(typeof(ParamsBox).GetConstructor(new[] { typeof(object) }), Field("Name"));
            var body = Expression.Equal(Expression.Field(box, "Tag"), Expression.Constant(1));
            AssertDeclined(DeclinedName(typeof(ParamsBox).FullName + ".ctor"), () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // GOp<string>'s + taking T, written a + b, which C# binds to the + taking string.
        [TestMethod, TestCategory("Gated")]
        public void AnOperatorTiedWithAnotherIsDeclined()
        {
            var open = typeof(GOp<>).GetMethods().Single(m => m.Name == "op_Addition" && m.GetParameters()[1].ParameterType.IsGenericParameter);
            var plus = typeof(GOp<string>).GetMethods().Single(m => m.MetadataToken == open.MetadataToken);
            var sum = Expression.Add(Field("G"), Expression.Constant("x"), plus);
            var body = Expression.Equal(Expression.Field(sum, "C"), Expression.Constant(3));
            AssertDeclined(DeclinedName("SimpleTesting.GOp`1.op_Addition"), () => WhereValues(Predicate(body)), new[] { 2 });
        }

        // F# writes ConvPick.M(s :> obj) as a call to M(object) with a string argument; C# would bind M(Wrapped) through
        // Wrapped's implicit conversion from string.
        [TestMethod, TestCategory("Gated")]
        public void AMethodCallWithARivalByAnImplicitConversionIsDeclined()
        {
            var pick = typeof(ConvPick).GetMethod(nameof(ConvPick.M), new[] { typeof(object) });
            var body = Expression.Equal(Expression.Call(pick, Field("Name")), Expression.Constant(1));
            AssertDeclined(pick, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // A constant zero typed object is written as the literal 0, which C# converts to any enum: it would bind
        // Z(DayOfWeek).
        [TestMethod, TestCategory("Gated")]
        public void AMethodCallGivenAZeroWithAnEnumRivalIsDeclined()
        {
            var pick = typeof(ConvPick).GetMethod(nameof(ConvPick.Z), new[] { typeof(object) });
            var body = Expression.Equal(Expression.Call(pick, Expression.Constant(0, typeof(object))), Expression.Constant(1));
            AssertDeclined(pick, () => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // C# passes an int[] to Select's IEnumerable<int> with no conversion; Select's other overload takes a Func<T, int, R>,
        // which a lambda of one parameter does not fit, so the call stays columnar.
        [TestMethod, TestCategory("Gated")]
        public void ALinqCallBesideAGenericRivalStaysColumnar()
            => AssertAdmitted(() => WhereValues(p => p.Arr.Select(x => x + 1).Sum() > 3), new[] { 1, 3 });

        // A call with an argument of another type (string to object) beside a generic rival of a shape the argument
        // cannot fill: a string is no List<T>, even through its interfaces (IEnumerable<char>), so the call stays
        // columnar.
        [TestMethod, TestCategory("Gated")]
        public void AGenericRivalOfAnotherShapeStaysColumnar()
        {
            var pick = typeof(ShapePick).GetMethods().Single(m => m.Name == nameof(ShapePick.M) && !m.IsGenericMethodDefinition);
            var body = Expression.Equal(Expression.Call(pick, Field("Name")), Expression.Constant(1));
            AssertAdmitted(() => WhereValues(Predicate(body)), new[] { 1, 2, 3 });
        }

        // A lambda argument is written without its parameter's type: C# would bind new LBox(s => true) to
        // LBox(Func<object, bool>).
        [TestMethod, TestCategory("Gated")]
        public void AnUntypedLambdaArgumentIsDeclined()
            => AssertDeclined(DeclinedName(typeof(LBox).FullName + ".ctor"), () => WhereValues(p => new LBox((string s) => true).Tag == 1), new[] { 1, 2, 3 });

        // A lifted implicit conversion of an SV? to int? is written as the cast (int?)x, which C# binds to SV's explicit
        // conversion from SV? to int?.
        [TestMethod, TestCategory("Gated")]
        public void ALiftedUserConversionIsDeclined()
            => AssertDeclined(DeclinedName("SimpleTesting.SV.op_Implicit"), () => WhereValues(p => FakeOperators.IdInt(p.NSV) == p.V), new[] { 1, 2, 3 });

        // A parameterless static method named op_Implicit is not a conversion: the call stays columnar.
        [TestMethod, TestCategory("Gated")]
        public void AMethodNamedOpImplicitWithNoParametersIsNotAConversion()
            => AssertAdmitted(() => WhereValues(p => FakeOperators.Pick(p.W) == 1), new[] { 1, 2, 3 });

        // C# calls that give every argument stay columnar beside such rivals.
        [TestMethod, TestCategory("Gated")]
        public void CSharpCallsBesideOptionalRivalsStayColumnar()
            => AssertAdmitted(() => WhereValues(p => OptPick.M(p.Name, 0) == 2 && new OptBox(p.Name, 0).Tag == 2 && OptPick.M((object)p.Name) == 1), new[] { 1, 2, 3 });

        // C#'s own comparisons with null, on string and on decimal?, stay columnar: each type has one such operator.
        [TestMethod, TestCategory("Gated")]
        public void CSharpComparisonsWithNullStayColumnar()
            => AssertAdmitted(() => WhereValues(p => p.Name != null && p.ND != null), new[] { 1, 3 });

        // A conversion lambda on ??, which columnar code does not write.
        [TestMethod, TestCategory("Gated")]
        public void ACoalesceWithAConversionIsDeclined()
        {
            var x = Expression.Parameter(typeof(string), "x");
            var bang = Expression.Lambda(Expression.Call(typeof(string).GetMethod(nameof(string.Concat), new[] { typeof(string), typeof(string) }), x, Expression.Constant("!")), x);
            var body = Expression.Equal(Expression.Coalesce(Field("Name"), Expression.Constant("z"), bang), Expression.Constant("a!"));
            AssertDeclined(DeclinedName("Coalesce"), () => WhereValues(Predicate(body)), new[] { 1 });
        }

        // String.Concat(object, object) on a string and a class with its own +: C# binds s + x to that +.
        [TestMethod, TestCategory("Gated")]
        public void AConcatenationWithAUserPlusIsDeclined()
        {
            var concat = typeof(string).GetMethod(nameof(string.Concat), new[] { typeof(object), typeof(object) });
            var body = Expression.Equal(Expression.Add(Field("Name"), Field("Sfx"), concat), Expression.Constant("ax"));
            AssertDeclined(concat, () => WhereValues(Predicate(body)), new[] { 1 });
        }

        // String.Concat(object, object) on a string and a class that converts to string implicitly: C# binds s + t to
        // string + string through the conversion.
        [TestMethod, TestCategory("Gated")]
        public void AConcatenationWithAnImplicitConversionIsDeclined()
        {
            var concat = typeof(string).GetMethod(nameof(string.Concat), new[] { typeof(object), typeof(object) });
            var body = Expression.Equal(Expression.Add(Field("Name"), Field("Tx"), concat), Expression.Constant("ax"));
            AssertDeclined(concat, () => WhereValues(Predicate(body)), new[] { 1 });
        }

        // The same with the conversion declared on the operand's base class, which C# also finds.
        [TestMethod, TestCategory("Gated")]
        public void AConcatenationWithAnInheritedImplicitConversionIsDeclined()
        {
            var concat = typeof(string).GetMethod(nameof(string.Concat), new[] { typeof(object), typeof(object) });
            var body = Expression.Equal(Expression.Add(Field("Name"), Field("TxD"), concat), Expression.Constant("ax"));
            AssertDeclined(concat, () => WhereValues(Predicate(body)), new[] { 1 });
        }

        // PX's + (PX, object) given a PDerived: C# binds p.Px + p.PD to + (PX, PBase).
        [TestMethod, TestCategory("Gated")]
        public void ABinaryOperatorCSharpWouldNotPickForADerivedOperandIsDeclined()
        {
            var plusObject = typeof(PX).GetMethod("op_Addition", new[] { typeof(PX), typeof(object) });
            var sum = Expression.Add(Field("Px"), Field("PD"), plusObject);
            AssertDeclined(plusObject, () => WhereValues(Predicate(Expression.Equal(Expression.Field(sum, "C"), Expression.Constant(3)))), new[] { 2 });
        }
    }

    internal static class DeclinedOperatorTestExtensions
    {
        internal static Expression ToArrayOfOne(this Expression e) => Expression.NewArrayInit(e.Type, e);
    }

    [TestClass]
    public class ColumnarDeclinedOperatorTestsRow : ColumnarDeclinedOperatorTestsBase
    {
        public ColumnarDeclinedOperatorTestsRow()
            : base(new ConfigModifier().ForceRowBasedExecution(true).DontFallBackToRowBasedExecution(false)) { }

        internal override bool Columnar => false;

        internal override bool Strict => false;
    }

    [TestClass]
    public class ColumnarDeclinedOperatorTestsColumnar : ColumnarDeclinedOperatorTestsBase
    {
        public ColumnarDeclinedOperatorTestsColumnar()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(false)) { }

        internal override bool Columnar => true;

        internal override bool Strict => false;
    }

    [TestClass]
    public class ColumnarDeclinedOperatorTestsColumnarStrict : ColumnarDeclinedOperatorTestsBase
    {
        public ColumnarDeclinedOperatorTestsColumnarStrict()
            : base(new ConfigModifier().ForceRowBasedExecution(false).DontFallBackToRowBasedExecution(true)) { }

        internal override bool Columnar => true;

        internal override bool Strict => true;
    }
}
