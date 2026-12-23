using System.Linq.Expressions;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using TrillDocs;

namespace TrillDocs.Tests;

/// <summary>The new type in select.md's overloads: Key and Value are copied from <see cref="Ev"/>, Twice is computed.</summary>
public sealed class EvTwice
{
    public string Key;
    public int Value;
    public int Twice;
}

/// <summary>top-k.md: a payload with no comparison whose last member has no comparison either.</summary>
public sealed class EvWithTag
{
    public string Key;
    public int Value;
    public object Tag;
}

/// <summary>top-k.md: a payload with no comparison and a member whose type cannot be compared at all.</summary>
public sealed class EvWithSpan
{
    public string Key;
    public int Value;

    public ReadOnlySpan<char> Text => Key.AsSpan();
}

/// <summary>Pivot with Average: the fields hold the aggregate's double result.</summary>
public sealed class AverageTotals
{
    public string Key;
    public double Odd;
    public double Even;
}

/// <summary>pivot.md: an int key that the int Sum overwrites.</summary>
public sealed class IntKeyed
{
    public int Key;
    public int Value;
}

/// <summary>pivot.md: the output for <see cref="IntKeyed"/>.</summary>
public sealed class IntTotals
{
    public int Key;
    public int Odd;
}

/// <summary>pivot.md: an input whose key and value are properties.</summary>
public sealed class PropEv
{
    public string Key { get; set; }
    public int Value { get; set; }
}

/// <summary>pivot.md: an output whose key and attribute are properties.</summary>
public sealed class PropTotals
{
    public string Key { get; set; }
    public int Odd { get; set; }
}

/// <summary>pivot.md: an object key, which can hold an int Sum although its type differs.</summary>
public sealed class ObjectKeyed
{
    public object Key;
    public int Value;
}

/// <summary>pivot.md: the output for <see cref="ObjectKeyed"/>.</summary>
public sealed class ObjectKeyTotals
{
    public object Key;
    public int Odd;
}

/// <summary>unpivot.md: a value field of type object, into which int and int? members are boxed.</summary>
public sealed class ObjectTriple
{
    public string Key;
    public string Attribute;
    public object Value;
}

/// <summary>unpivot.md: int fields, which an int value field unpivots.</summary>
public sealed class IntPair
{
    public string Key;
    public int Low;
    public int High;
}

/// <summary>unpivot.md: int? properties, each unpivoted unless it is null.</summary>
public sealed class PropPair
{
    public string Key { get; set; }
    public int? Low { get; set; }
    public int? High { get; set; }
}

/// <summary>unpivot.md: a string field does not fit an int value field and is not unpivoted.</summary>
public sealed class PairWithNote
{
    public string Key;
    public int? Low;
    public string Note;
}

/// <summary>row-mode.md's property-order claim: First breaks the init-only rule, Second the no-setter rule.</summary>
public sealed class InitThenGetOnly
{
    public int First { get; init; }
    public int Second { get; }
}

/// <summary>row-mode.md's hidden-member rule: a base class whose field and auto-property get hidden.</summary>
public class HiddenBase
{
    public string Field;
    public string Property { get; set; }
}

/// <summary>Hides the base field with <c>new</c>: reflection returns both fields.</summary>
public sealed class HidesField : HiddenBase
{
    public new long Field;
}

/// <summary>Hides the base auto-property with one of the same type: reflection returns only this one.</summary>
public sealed class HidesPropertyOfSameType : HiddenBase
{
    public new string Property { get; set; }
}

/// <summary>row-mode.md's base-class rule: a base class that keeps state in a private field.</summary>
public class KeepsPrivateState
{
    private int secret;

    public int Secret => this.secret;

    public void SetSecret(int value) => this.secret = value;
}

/// <summary>Inherits the private field: reflection on this class does not return it.</summary>
public sealed class InheritsPrivateState : KeepsPrivateState
{
    public string Key;
}

/// <summary>row-mode.md's base-class order: a nearer base class whose auto-property gets hidden.</summary>
public class AddsNameProperty : KeepsPrivateState
{
    public string Name { get; set; }
}

/// <summary>Hides Name with one of the same type; the private field is one class further up.</summary>
public sealed class HidesNameOfSameType : AddsNameProperty
{
    public new string Name { get; set; }
}

/// <summary>row-mode.md's "Fallback or refusal": a struct payload, which passes columnar mode's equality check.</summary>
public struct PointPayload
{
    public int X;
    public int Y;
}

/// <summary>row-mode.md's inline-array rule: two ints stored inline, of which reflection returns only the first.</summary>
[System.Runtime.CompilerServices.InlineArray(2)]
public struct TwoInts
{
    public int First;
}

/// <summary>
/// The join and clip pages' first remedy: Ev's fields, with an Equals(object) and GetHashCode that compare values.
/// ToString makes Show render the same text as for Ev.
/// </summary>
public sealed class ValueEv
{
    public string Key;
    public int Value;

    public override bool Equals(object obj) => obj is ValueEv v && v.Key == Key && v.Value == Value;

    public override int GetHashCode() => HashCode.Combine(Key, Value);

    public override string ToString() => Key + ":" + Value;
}

/// <summary>
/// equality.md (#261): a payload class that is its own payload comparer, whose expressions use the payload itself and
/// compare references.
/// </summary>
public sealed class SelfComparedEv : IEqualityComparerExpression<SelfComparedEv>
{
    public string Key;
    public int Value;

    public Expression<Func<SelfComparedEv, SelfComparedEv, bool>> GetEqualsExpr() => (x, y) => ReferenceEquals(x, y);

    public Expression<Func<SelfComparedEv, int>> GetGetHashCodeExpr() => x => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(x);

    public override string ToString() => Key + ":" + Value;
}

/// <summary>
/// equality.md (#261): a payload class that is its own IEqualityComparer&lt;T&gt;, which compares references; Trill's
/// default comparer calls it.
/// </summary>
public sealed class SelfEqualityEv : IEqualityComparer<SelfEqualityEv>
{
    public string Key;
    public int Value;

    public bool Equals(SelfEqualityEv x, SelfEqualityEv y) => ReferenceEquals(x, y);

    public int GetHashCode(SelfEqualityEv obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);

    public override string ToString() => Key + ":" + Value;
}

/// <summary>
/// equality.md (#261): a payload class that is its own payload comparer and compares values, through expressions that use
/// the payload itself.
/// </summary>
public sealed class SelfValueComparedEv : IEqualityComparerExpression<SelfValueComparedEv>
{
    public string Key;
    public int Value;

    public Expression<Func<SelfValueComparedEv, SelfValueComparedEv, bool>> GetEqualsExpr() => (x, y) => Same(x, y);

    public Expression<Func<SelfValueComparedEv, int>> GetGetHashCodeExpr() => x => Hash(x);

    static bool Same(SelfValueComparedEv x, SelfValueComparedEv y) => x is null ? y is null : y is not null && x.Key == y.Key && x.Value == y.Value;

    static int Hash(SelfValueComparedEv x) => x is null ? 0 : HashCode.Combine(x.Key, x.Value);

    public override string ToString() => Key + ":" + Value;
}

/// <summary>equality.md (#261): a payload class that is its own IEqualityComparer&lt;T&gt; and compares values.</summary>
public sealed class SelfValueEqualityEv : IEqualityComparer<SelfValueEqualityEv>
{
    public string Key;
    public int Value;

    public bool Equals(SelfValueEqualityEv x, SelfValueEqualityEv y) => x is null ? y is null : y is not null && x.Key == y.Key && x.Value == y.Value;

    public int GetHashCode(SelfValueEqualityEv obj) => obj is null ? 0 : HashCode.Combine(obj.Key, obj.Value);

    public override string ToString() => Key + ":" + Value;
}

/// <summary>
/// Ev's fields and a member that can hold the class again, so Trill compares it by reference (equality.md).
/// </summary>
public sealed class LinkedEv
{
    public string Key;
    public int Value;
    public LinkedEv Next;

    public override string ToString() => Key + ":" + Value;
}

/// <summary>
/// row-mode.md and cache.md: Ev's fields, with an Equals(object) override that compares references. Trill expects an
/// Equals override to compare values.
/// </summary>
public sealed class ReferenceEv
{
    public string Key;
    public int Value;

    public override bool Equals(object obj) => ReferenceEquals(this, obj);

    public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);

    public override string ToString() => Key + ":" + Value;
}

/// <summary>
/// The join and clip pages' second remedy: IEquatable&lt;T&gt; with a matching GetHashCode, and no Equals(object)
/// override. Trill's comparer for it calls GetHashCode, so that must compare values too.
/// </summary>
public sealed class EquatableEv : IEquatable<EquatableEv>
{
    public string Key;
    public int Value;

    public bool Equals(EquatableEv other) => other != null && other.Key == Key && other.Value == Value;

    public override int GetHashCode() => HashCode.Combine(Key, Value);

    public override string ToString() => Key + ":" + Value;
}

/// <summary>row-mode.md's example payload: its read-only field keeps it out of columnar mode.</summary>
public sealed class Reading
{
    public readonly string Sensor;
    public int Value;
}

/// <summary>
/// select.md's and where.md's notes: a generic method and a non-generic overload with the same name. H&lt;int&gt;(0)
/// is 1 and H(0) is 0, so a lambda that calls H&lt;int&gt; gives other values if the overload is called instead. Public,
/// so that columnar code generation can name it.
/// </summary>
public static class Overloads
{
    public static int H<T>(T x) => x.GetHashCode() + 1;

    public static int H(int x) => x;
}

/// <summary>
/// select.md's note on #241: a class that hides its base class's public field X with a private one. C# code outside
/// the class reads the base field, 1; the hiding field holds 2.
/// </summary>
public class PublicX { public int X = 1; }

/// <inheritdoc cref="PublicX"/>
public class PrivateX : PublicX
{
    private new int X = 2;

    public int OwnX() => this.X;
}

/// <summary>Values that select.md's selectors read: public, so that columnar code generation can name them.</summary>
public static class Fixed
{
    public static readonly PrivateX Hiding = new();

    // #240: an anonymous object made by this assembly.
    public static readonly object AnonymousOne = new { A = 1 };
}

/// <summary>A row with a string field, for lambdas.md's claims on captured strings.</summary>
public sealed class NamedRow
{
    public int Id;
    public string Name;
}

/// <summary>lambdas.md: comparisons by reference inside a method that a lambda calls.</summary>
public static class ByReference
{
    public static bool SameString(string x, string y) => ReferenceEquals(x, y);
}

/// <summary>
/// Pages say things beyond their own diagram: what a drag will do, how other
/// parameters behave, what a substitute does. Each such claim is pinned here,
/// comparing the complete output events (kind, lifetime, key and label).
/// </summary>
[TestClass]
public sealed class PageClaimTests
{
    static EventDto I(long s, long e, string k = "a", int v = 1) => new("Interval", s, e, k, v.ToString());

    static string Show(List<EventDto> events) =>
        string.Join(" ", events.Select(e => $"{e.Kind}[{e.Start},{e.End?.ToString() ?? "inf"}){(e.Key is null ? "" : e.Key + ":")}{e.Label}"));

    static List<EventDto> Run(Func<IStreamable<Empty, Ev>, IStreamable<Empty, Ev>> query, params EventDto[] input)
    {
        Config.ForceRowBasedExecution = true;
        return Operators.Collect(query(Operators.Ingress(input)));
    }

    static List<EventDto> RunEntry(string id, Func<EventDto, EventDto> moveInput)
    {
        var entry = Operators.All.Single(e => e.Id == id);
        return Operators.Run(entry, entry.DefaultInputs.Select(lane => lane.Select(moveInput).ToArray()).ToArray());
    }

    // select.md: "Move an input event and its output moves with it."
    [TestMethod]
    public void SelectOutputMovesWithItsInput() =>
        Assert.AreEqual("Interval[1,5)a:10 Interval[5,11)b:20 Interval[6,8)a:30",
            Show(RunEntry("select", e => e.Label == "2" ? e with { Start = 5, End = 11 } : e)));

    // join.md: "Drag a:30 left until it overlaps a:3 to see a third pair appear."
    [TestMethod]
    public void JoinDragForAThirdPair() =>
        Assert.AreEqual("Interval[2,4)a:1+10 Interval[4,7)b:2+20 Interval[6,8)a:3+30",
            Show(RunEntry("join", e => e.Label == "30" ? e with { Start = 6, End = 8 } : e)));

    // detect.md: "Drag the b at 7 to 9 and the second match disappears ... Drag it to
    // 10, 11 or 12 and a new match forms instead, with the a at 9. From 13 on, that
    // match has expired too, and only the first match remains."
    [TestMethod]
    [DataRow(9, "Interval[2,5)match")]
    [DataRow(10, "Interval[2,5)match Interval[10,13)match")]
    [DataRow(12, "Interval[2,5)match Interval[12,13)match")]
    [DataRow(13, "Interval[2,5)match")]
    public void DetectDragOfTheBAtSeven(int to, string expected) =>
        Assert.AreEqual(expected, Show(RunEntry("detect", e => e.Label == "4" ? e with { Start = to, End = to + 1 } : e)));

    // hopping-window.md: with size a multiple of period, start snaps up and the lifetime is size.
    [TestMethod]
    public void HoppingDivisibleSizeKeepsTheSize() =>
        Assert.AreEqual("Interval[2,6)a:1 Interval[2,6)a:1 Interval[4,8)a:1",
            Show(Run(s => s.HoppingWindowLifetime(4, 2), I(1, 2), I(2, 3), I(4, 5))));

    // hopping-window.md: size larger than period but not a multiple: start and start + size snap separately.
    [TestMethod]
    public void HoppingNonDivisibleSizeSnapsBothEnds() =>
        Assert.AreEqual("Interval[2,6)a:1 Interval[2,8)a:1",
            Show(Run(s => s.HoppingWindowLifetime(5, 2), I(1, 2), I(2, 3))));

    // hopping-window.md: period larger than size: gap events are dropped, kept events last size.
    [TestMethod]
    public void HoppingPeriodLargerThanSizeDropsGapEvents() =>
        Assert.AreEqual("Interval[4,6)a:1",
            Show(Run(s => s.HoppingWindowLifetime(2, 4), I(1, 2), I(3, 4))));

    // shift-event-lifetime.md: "ShiftEventLifetime(start => ...) takes a function of each event's start time, so each
    // event can move by its own amount." With start => start, an event at 1 moves by 1 and one at 3 by 3.
    [TestMethod]
    public void ShiftEventLifetimeFunctionMovesEachEventByItsOwnAmount() =>
        Assert.AreEqual("Interval[2,3)a:1 Interval[6,8)b:2",
            Show(Run(s => s.ShiftEventLifetime(start => start), I(1, 2), I(3, 5, "b", 2))));

    // alter-event-lifetime.md: "Two other overloads take a duration function of the original start and end times,
    // (start, end) => ..., or a fixed duration."
    [TestMethod]
    public void AlterEventLifetimeOtherOverloads()
    {
        Assert.AreEqual("Interval[0,6)a:1 Interval[2,10)b:2 Interval[5,9)a:3",
            Show(Run(s => s.AlterEventLifetime(start => start - 1, (start, end) => end - start + 2),
                I(1, 5), I(3, 9, "b", 2), I(6, 8, "a", 3))));
        Assert.AreEqual("Interval[2,4)a:1", Show(Run(s => s.AlterEventLifetime(start => start + 1, 2), I(1, 5))));
    }

    // extend-lifetime.md: "with an amount of -3, [1,5) becomes [1,2), while [3,6) and [6,8) disappear."
    [TestMethod]
    public void ExtendLifetimeNegativeShortensAndDrops() =>
        Assert.AreEqual("Interval[1,2)a:1",
            Show(Run(s => s.ExtendLifetime(-3), I(1, 5), I(3, 6, "b", 2), I(6, 8, "a", 3))));

    static IEnumerable<(long Start, long End)> Lifetimes() =>
        from start in Enumerable.Range(0, 13) from length in Enumerable.Range(1, 9) select ((long)start, (long)(start + length));

    static (long Start, long End) One(Func<IStreamable<Empty, Ev>, IStreamable<Empty, Ev>> query, (long Start, long End) lifetime)
    {
        var events = Run(query, I(lifetime.Start, lifetime.End));
        Assert.AreEqual(1, events.Count, $"{lifetime}: {Show(events)}");
        return (events[0].Start, events[0].End ?? long.MaxValue);
    }

    // quantize-lifetime.md: "QuantizeLifetime(size, period) never makes an event shorter: no start moves later and
    // no end moves earlier." Checked over every lifetime of length 1 to 9 starting at 0 to 12, for three shapes.
    [TestMethod]
    [DataRow(4, 4)]
    [DataRow(6, 2)]
    [DataRow(3, 2)]
    public void QuantizeNeverShortens(int size, int period)
    {
        foreach (var lifetime in Lifetimes())
        {
            var (start, end) = One(s => s.QuantizeLifetime(size, period), lifetime);
            Assert.IsTrue(start <= lifetime.Start && end >= lifetime.End, $"{lifetime} became [{start},{end})");
        }
    }

    // quantize-lifetime.md: with size equal to period, the start moves back to the nearest multiple of period at or
    // before it, and the end forward to the nearest multiple at or after it.
    [TestMethod]
    public void QuantizeEqualSizeSnapsToThePeriod()
    {
        foreach (var lifetime in Lifetimes())
        {
            var expected = (lifetime.Start / 4 * 4, (lifetime.End + 3) / 4 * 4);
            Assert.AreEqual(expected, One(s => s.QuantizeLifetime(4, 4), lifetime), lifetime.ToString());
        }
    }

    // progressive-quantize-lifetime.md: each start moves back to the nearest multiple of progress at or before it,
    // and each end moves forward as QuantizeLifetime does.
    [TestMethod]
    public void ProgressiveStartsSnapToProgressAndEndsAsQuantize()
    {
        foreach (var lifetime in Lifetimes())
        {
            var (start, end) = One(s => s.ProgressiveQuantizeLifetime(4, 4, 2), lifetime);
            Assert.AreEqual(lifetime.Start / 2 * 2, start, lifetime.ToString());
            Assert.AreEqual(One(s => s.QuantizeLifetime(4, 4), lifetime).End, end, lifetime.ToString());
        }
    }

    // progressive-quantize-lifetime.md: "progress must divide period exactly and be smaller than it. Otherwise the
    // call throws ArgumentException."
    [TestMethod]
    [DataRow(4)]
    [DataRow(3)]
    public void ProgressiveRejectsAProgressThatIsNotASmallerDivisor(int progress) =>
        Assert.ThrowsExactly<ArgumentException>(() => Run(s => s.ProgressiveQuantizeLifetime(4, 4, progress), I(1, 2)));

    // repetitive-hopping-window.md: it is HoppingWindowLifetime with the same arguments, followed by Chop at every
    // multiple of period.
    [TestMethod]
    public void RepetitiveHoppingIsHoppingThenChop()
    {
        var ticks = new[] { I(1, 2), I(2, 3, "b", 2), I(4, 5, "a", 3), I(7, 8, "b", 4), I(9, 10, "a", 5) };
        Assert.AreEqual(Show(Run(s => s.HoppingWindowLifetime(4, 2).Chop(0, 2), ticks)),
            Show(Run(s => s.RepetitiveHoppingWindowLifetime(4, 2), ticks)));
    }

    // repetitive-hopping-window.md: "After HoppingWindowLifetime, an aggregate reports only when its result changes.
    // After this operator, it reports at every hop, even when the result is the same." A result is reported when it
    // starts (an interval or a start edge), so this compares the times at which the Count results start.
    [TestMethod]
    public void RepetitiveHoppingReportsAtEveryHop()
    {
        static string Starts(Func<IStreamable<Empty, Ev>, IStreamable<Empty, Ev>> window)
        {
            Config.ForceRowBasedExecution = true;
            var events = Operators.Collect(window(Operators.Ingress([I(1, 2)])).Count().Select(c => new Out(null, c.ToString())));
            return string.Join(" ", events.Where(e => e.Kind != "End").Select(e => $"{e.Start}:{e.Label}"));
        }

        Assert.AreEqual("2:1", Starts(s => s.HoppingWindowLifetime(4, 2)));
        Assert.AreEqual("2:1 4:1", Starts(s => s.RepetitiveHoppingWindowLifetime(4, 2)));
    }

    // chop.md: "With offset 1 and the same period, the boundaries are 1, 4 and 7, so b:2 [3,9) becomes [3,4),
    // [4,7) and [7,9)."
    [TestMethod]
    public void ChopOffsetMovesTheBoundaries() =>
        Assert.AreEqual("Interval[3,4)b:2 Interval[4,7)b:2 Interval[7,9)b:2",
            Show(Run(s => s.Chop(1, 3), I(3, 9, "b", 2))));

    // chop.md: "a period of 0 or less throws ArgumentException when Chop is called (#166)." The query is built and
    // never subscribed, so the test cannot hang on an engine without the check.
    [TestMethod]
    [DataRow(0L)]
    [DataRow(-3L)]
    public void ChopRefusesANonPositivePeriodAtTheCall(long period)
    {
        var e = Assert.ThrowsExactly<ArgumentException>(() => Operators.Ingress([I(1, 2)]).Chop(0, period));
        Assert.AreEqual("period", e.ParamName);
    }

    // repetitive-hopping-window.md: "The size and the period must be positive: a value of 0 or less throws
    // ArgumentException when the operator is called (#166)."
    [TestMethod]
    [DataRow(0L, 2L, "windowSize")]
    [DataRow(4L, 0L, "period")]
    [DataRow(4L, -2L, "period")]
    public void RepetitiveHoppingRefusesANonPositiveSizeOrPeriodAtTheCall(long size, long period, string parameter)
    {
        var e = Assert.ThrowsExactly<ArgumentException>(() => Operators.Ingress([I(1, 2)]).RepetitiveHoppingWindowLifetime(size, period));
        Assert.AreEqual(parameter, e.ParamName);
    }

    // stitch.md's note: on Ev, a class that Trill compares by its members, Stitch on its own, with row mode not forced,
    // builds, runs in row mode, reports NotSupported, and joins the two pieces, which are different objects with equal
    // values, as row mode does.
    [TestMethod]
    [DoNotParallelize]
    public void StitchAloneFallsBackOnEv()
    {
        Func<List<EventDto>> stitch = () => Operators.Collect(Operators.Ingress([I(1, 3), I(3, 5)]).Stitch());
        Assert.AreEqual("built", BuiltInColumnarMode(() => Operators.Ingress([I(1, 3), I(3, 5)]).Stitch()));
        Assert.AreEqual("row: Start[1,inf)a:1 End[1,5)a:1 | columnar: Start[1,inf)a:1 End[1,5)a:1", ByMode(stitch));
        Assert.AreEqual(FallsBack("StitchStreamable`2", "Stitch"), ReportsInColumnarMode(stitch));
    }

    // multicast.md: "Every branch the function builds from s shares one subscription to the source."
    // The same two branches without Multicast subscribe twice, which shows the count can tell them apart.
    [TestMethod]
    public void MulticastBranchesShareOneSourceSubscription()
    {
        Config.ForceRowBasedExecution = true;
        int subscriptions = 0;
        var source = Observable.Defer(() =>
        {
            subscriptions++;
            return new[] { StreamEvent.CreateInterval(1, 5, new Ev { Key = "a", Value = 3 }) }.ToObservable();
        }).ToStreamable();

        Operators.Collect(source.Multicast(s => s.Where(e => e.Key == "a").Union(s.Where(e => e.Value > 2))));
        Assert.AreEqual(1, subscriptions, "with Multicast");

        subscriptions = 0;
        Operators.Collect(source.Where(e => e.Key == "a").Union(source.Where(e => e.Value > 2)));
        Assert.AreEqual(2, subscriptions, "without Multicast");
    }

    // select-start-time.md: "Drag an input event and its label follows its new start time."
    [TestMethod]
    public void SelectStartTimeLabelFollowsADrag() =>
        Assert.AreEqual("Interval[1,5)a:1 at 1 Interval[5,11)b:2 at 5 Interval[6,8)a:3 at 6",
            Show(RunEntry("select-start-time", e => e.Label == "2" ? e with { Start = 5, End = 11 } : e)));

    // select-many.md: "An empty sequence drops the event." The a:0 event yields no payloads.
    [TestMethod]
    public void SelectManyEmptySequenceDropsTheEvent()
    {
        Config.ForceRowBasedExecution = true;
        var input = Operators.Ingress([I(1, 5, "a", 0), I(2, 6, "b", 2)]);
        Assert.AreEqual("Interval[2,6)b:2.1 Interval[2,6)b:2.2",
            Show(Operators.Collect(input.SelectMany(e => Enumerable.Range(1, e.Value).Select(i => new Out(e.Key, e.Value + "." + i))))));
    }

    // select-start-time.md, select-many.md and select-by-key.md: the start-time and by-key forms
    // "(start, payload)", "(start, key, payload)" and SelectManyByKey's "(key, payload)".
    [TestMethod]
    public void StartTimeAndByKeyForms()
    {
        Config.ForceRowBasedExecution = true;
        var input = Operators.Ingress([I(1, 5, "a", 1), I(3, 9, "b", 2)]);
        Assert.AreEqual("Interval[1,5)a:1@1 Interval[3,9)b:2@3",
            Show(Operators.Collect(input.SelectMany((start, e) => new[] { new Out(e.Key, e.Value + "@" + start) }))));
        Assert.AreEqual("Interval[1,5)a:1@1 in a Interval[3,9)b:2@3 in b",
            Show(Operators.Collect(input.GroupApply(e => e.Key,
                g => g.SelectByKey((start, k, e) => new Out(k.InnerGroup, e.Value + "@" + start + " in " + k.InnerGroup)),
                (g, r) => r))));
        Assert.AreEqual("Interval[1,5)a:1 in a Interval[3,9)b:2 in b",
            Show(Operators.Collect(input.GroupApply(e => e.Key,
                g => g.SelectManyByKey((k, e) => new[] { new Out(k.InnerGroup, e.Value + " in " + k.InnerGroup) }),
                (g, r) => r))));
    }

    // select-by-key.md: "On a stream from ToStreamable() the key type is Empty, so the key says nothing."
    [TestMethod]
    public void SelectByKeyOnAnUngroupedStreamGetsEmpty()
    {
        Config.ForceRowBasedExecution = true;
        var input = Operators.Ingress([I(1, 5, "a", 1)]);
        Assert.AreEqual("Interval[1,5)a:Empty",
            Show(Operators.Collect(input.SelectByKey((Empty k, Ev e) => new Out(e.Key, k.GetType().Name)))));
    }

    // distinct.md: "Without a selector, Distinct compares whole payloads." On string payloads it
    // gives the same output as the diagram's Distinct(e => e.Key).
    [TestMethod]
    public void DistinctWithoutASelectorComparesWholePayloads()
    {
        var entry = Operators.All.Single(e => e.Id == "distinct");
        Config.ForceRowBasedExecution = true;
        Assert.AreEqual(Show(Operators.Run(entry, entry.DefaultInputs)),
            Show(Operators.Collect(Operators.Ingress(entry.DefaultInputs[0]).Select(e => e.Key).Distinct())));
    }

    // select.md: the overloads that build a new type copy the fields the two types share by
    // name and compute the named ones, from a field pair or from a dictionary.
    [TestMethod]
    public void SelectIntoANewTypeCopiesSharedFields()
    {
        Config.ForceRowBasedExecution = true;
        var input = Operators.Ingress([I(1, 5, "a", 3)]);
        Assert.AreEqual("Interval[1,5)a:3/6",
            Show(Operators.Collect(input.Select(() => new EvTwice(), n => n.Twice, o => o.Value * 2)
                .Select(t => new Out(t.Key, t.Value + "/" + t.Twice)))));
        var formulas = new Dictionary<string, System.Linq.Expressions.Expression<Func<Ev, object>>> { ["Twice"] = o => o.Value * 2 };
        Assert.AreEqual("Interval[1,5)a:3/6",
            Show(Operators.Collect(input.Select(() => new EvTwice(), formulas)
                .Select(t => new Out(t.Key, t.Value + "/" + t.Twice)))));
    }

    // row-mode.md: a payload type with a read-only field reports TypeNotColumnar once, from the
    // ingress, with "field Sensor is read-only"; operators after it add no report, except a
    // Where, Select, SelectByKey, SelectMany or SelectManyByKey (with an IEnumerable selector) or
    // constant AlterEventDuration fused into the ingress, which reports again: the original reason
    // for an int result, NotSupported for new { r.Value } (the function overloads are not
    // fused); property rules apply per property; ToString
    // reads "Row mode: <operator> (TypeNotColumnar): field Sensor is read-only"; and with
    // ForceRowBasedExecution there are no reports.
    [TestMethod]
    [DoNotParallelize]
    public void RowModeReporterPageExample()
    {
        var reports = new List<RowModeReport>();
        var source = new[] { StreamEvent.CreateInterval(1, 5, new Reading()) }.ToObservable();
        try
        {
            Config.RowModeReporter = reports.Add;
            Config.ForceRowBasedExecution = false;
            var ingress = source.ToStreamable();
            Assert.AreEqual(1, reports.Count, string.Join("\n", reports));
            Assert.AreSame(ingress, reports[0].Operator);
            Assert.AreEqual(RowModeReason.TypeNotColumnar, reports[0].Reason);
            Assert.AreEqual(typeof(Reading), reports[0].NonColumnarType);
            Assert.AreEqual("field Sensor is read-only", reports[0].Detail);
            StringAssert.StartsWith(reports[0].ToString(), "Row mode: ");
            StringAssert.EndsWith(reports[0].ToString(), " (TypeNotColumnar): field Sensor is read-only");

            // An operator after it that is not fused into it adds no report of its own.
            reports.Clear();
            ingress.ShiftEventLifetime(1).Count();
            Assert.AreEqual(0, reports.Count, string.Join("\n", reports));

            // A Where, Select, SelectByKey, SelectMany, SelectManyByKey or AlterEventDuration directly
            // after it is fused into a new ingress. The new ingress checks its result type first; here that
            // is Reading itself or a type columnar mode supports, so it reports the original reason again.
            foreach (var fused in new Func<IStreamable<Empty, Reading>, object>[]
                {
                    s => s.Where(r => r.Value > 0), s => s.Select(r => r.Value), s => s.SelectByKey((k, r) => r.Value),
                    s => s.SelectMany(r => new[] { r.Value }), s => s.SelectManyByKey((k, r) => new[] { r.Value }),
                    s => s.AlterEventDuration(2),
                })
            {
                reports.Clear();
                fused(ingress);
                Assert.AreEqual(1, reports.Count, string.Join("\n", reports));
                Assert.AreNotSame(ingress, reports[0].Operator);
                Assert.AreEqual(RowModeReason.TypeNotColumnar, reports[0].Reason);
                Assert.AreEqual("field Sensor is read-only", reports[0].Detail);
            }

            // The new ingress checks the result type first, so an anonymous result type is reported
            // in place of the original reason.
            reports.Clear();
            ingress.Select(r => new { r.Value });
            Assert.AreEqual(1, reports.Count, string.Join("\n", reports));
            Assert.AreNotSame(ingress, reports[0].Operator);
            Assert.AreEqual(RowModeReason.NotSupported, reports[0].Reason);
            Assert.AreEqual("the ingress result type is an anonymous type", reports[0].Detail);

            // The AlterEventDuration overloads that take a function are not fused.
            reports.Clear();
            ingress.AlterEventDuration(start => 2);
            ingress.AlterEventDuration((start, end) => end - start);
            Assert.AreEqual(0, reports.Count, string.Join("\n", reports));

            // The three property rules are checked per property: the first property, init-only,
            // is reported, although "has no setter" (the second property) is earlier in the table.
            reports.Clear();
            new[] { StreamEvent.CreateInterval(1, 5, new InitThenGetOnly()) }.ToObservable().ToStreamable();
            Assert.AreEqual(1, reports.Count, string.Join("\n", reports));
            Assert.AreEqual("property First has an init-only setter", reports[0].Detail);

            reports.Clear();
            Config.ForceRowBasedExecution = true;
            source.ToStreamable().AlterEventDuration(2);
            Assert.AreEqual(0, reports.Count, string.Join("\n", reports));
        }
        finally
        {
            Config.RowModeReporter = null;
            Config.ForceRowBasedExecution = true;
        }
    }

    // row-mode.md: a class that hides an inherited field with new reports "more than one member
    // is named Field"; an auto-property that hides one of the same type does not break that rule,
    // and the hidden base auto-property is reported by the base-class rule instead.
    [TestMethod]
    [DoNotParallelize]
    public void RowModeHiddenMemberRule()
    {
        var reports = new List<RowModeReport>();
        try
        {
            Config.RowModeReporter = reports.Add;
            Config.ForceRowBasedExecution = false;
            new[] { StreamEvent.CreateInterval(1, 5, new HidesField()) }.ToObservable().ToStreamable();
            Assert.AreEqual(1, reports.Count, string.Join("\n", reports));
            Assert.AreEqual(RowModeReason.TypeNotColumnar, reports[0].Reason);
            Assert.AreEqual("more than one member is named Field", reports[0].Detail);

            reports.Clear();
            new[] { StreamEvent.CreateInterval(1, 5, new HidesPropertyOfSameType()) }.ToObservable().ToStreamable();
            Assert.AreEqual(1, reports.Count, string.Join("\n", reports));
            Assert.AreEqual(RowModeReason.TypeNotColumnar, reports[0].Reason);
            Assert.AreEqual("property Property of base class HiddenBase has no column", reports[0].Detail);
        }
        finally
        {
            Config.RowModeReporter = null;
            Config.ForceRowBasedExecution = true;
        }
    }

    // row-mode.md: a private field that a base class declares reports "field secret of base class
    // KeepsPrivateState has no column"; as the page's opening says, row mode gives the same results
    // as the default mode for it; and the nearest base class is checked first.
    [TestMethod]
    [DoNotParallelize]
    public void RowModeBaseClassStateRule()
    {
        var reports = new List<RowModeReport>();
        string RoundTrip(bool forceRowMode)
        {
            Config.ForceRowBasedExecution = forceRowMode;
            var payload = new InheritsPrivateState { Key = "k" };
            payload.SetSecret(42);
            return string.Join(",", new[] { StreamEvent.CreateInterval(1, 5, payload) }.ToObservable().ToStreamable()
                .ToStreamEventObservable().Where(e => e.IsData).Select(e => e.Payload.Key + "/" + e.Payload.Secret).ToEnumerable());
        }

        try
        {
            Config.RowModeReporter = reports.Add;
            Assert.AreEqual("k/42", RoundTrip(forceRowMode: true));
            Assert.AreEqual(0, reports.Count, string.Join("\n", reports));

            Assert.AreEqual("k/42", RoundTrip(forceRowMode: false));
            Assert.AreEqual(1, reports.Count, string.Join("\n", reports));
            Assert.AreEqual(RowModeReason.TypeNotColumnar, reports[0].Reason);
            Assert.AreEqual(typeof(InheritsPrivateState), reports[0].NonColumnarType);
            Assert.AreEqual("field secret of base class KeepsPrivateState has no column", reports[0].Detail);

            // The nearest base class is checked first: its hidden auto-property is reported, not the
            // private field one class further up.
            reports.Clear();
            new[] { StreamEvent.CreateInterval(1, 5, new HidesNameOfSameType()) }.ToObservable().ToStreamable();
            Assert.AreEqual(1, reports.Count, string.Join("\n", reports));
            Assert.AreEqual("property Name of base class AddsNameProperty has no column", reports[0].Detail);
        }
        finally
        {
            Config.RowModeReporter = null;
            Config.ForceRowBasedExecution = true;
        }
    }

    // row-mode.md: an inline array reports "the type is an inline array", and row mode keeps both
    // of its elements.
    [TestMethod]
    [DoNotParallelize]
    public void RowModeInlineArrayRule()
    {
        var reports = new List<RowModeReport>();
        try
        {
            Config.RowModeReporter = reports.Add;
            Config.ForceRowBasedExecution = false;
            var pair = default(TwoInts);
            pair[0] = 3;
            pair[1] = 4;
            var output = new[] { StreamEvent.CreateInterval(1, 5, pair) }.ToObservable().ToStreamable()
                .ToStreamEventObservable().Where(e => e.IsData).Select(e => e.Payload[0] + "/" + e.Payload[1]).ToEnumerable();
            Assert.AreEqual("3/4", string.Join(",", output));
            Assert.AreEqual(1, reports.Count, string.Join("\n", reports));
            Assert.AreEqual(RowModeReason.TypeNotColumnar, reports[0].Reason);
            Assert.AreEqual(typeof(TwoInts), reports[0].NonColumnarType);
            Assert.AreEqual("the type is an inline array", reports[0].Detail);
        }
        finally
        {
            Config.RowModeReporter = null;
            Config.ForceRowBasedExecution = true;
        }
    }

    // select-many-by-key.md: the "(start, key, payload)" overload.
    [TestMethod]
    public void SelectManyByKeyStartTimeForm()
    {
        Config.ForceRowBasedExecution = true;
        var input = Operators.Ingress([I(1, 5, "a", 1), I(3, 9, "b", 2)]);
        Assert.AreEqual("Interval[1,5)a:1@1 in a Interval[3,9)b:2@3 in b",
            Show(Operators.Collect(input.GroupApply(e => e.Key,
                g => g.SelectManyByKey((start, k, e) => new[] { new Out(k.InnerGroup, e.Value + "@" + start + " in " + k.InnerGroup) }),
                (g, r) => r))));
    }

    static IStreamable<Empty, Totals> PivotParity(IStreamable<Empty, Ev> s) =>
        s.Pivot(() => new Totals(), e => e.Key, e => e.Value % 2 == 0 ? "Even" : "Odd", e => e.Value, w => w.Sum(v => v));

    static string ShowEdges(List<EventDto> events) =>
        string.Join(" ", events.Select(e => $"{e.Kind[0]}[{e.Start},{e.End?.ToString() ?? "inf"}){e.Key}:{e.Label}"));

    // pivot.md: "the output changes whenever the set of live events in a group changes". When a:1 [1,6)
    // ends while a:3 [3,8) is alive, the group's sum drops to 3, as GroupApply with a Where per
    // attribute also reports. Until fork #19 was fixed, Pivot reported odd 0 here.
    [TestMethod]
    public void PivotUpdatesAGroupWhenOneEventEnds()
    {
        Config.ForceRowBasedExecution = true;
        var input = Operators.Ingress([I(1, 6, "a", 1), I(3, 8, "a", 3)]);
        Assert.AreEqual("S[1,inf)a:odd 1, even 0 E[1,3)a:odd 1, even 0 S[3,inf)a:odd 4, even 0 E[3,6)a:odd 4, even 0 S[6,inf)a:odd 3, even 0 E[6,8)a:odd 3, even 0",
            ShowEdges(Operators.Collect(PivotParity(input))));
        Assert.AreEqual("S[1,inf)a:odd 1 E[1,3)a:odd 1 S[3,inf)a:odd 4 E[3,6)a:odd 4 S[6,inf)a:odd 3 E[6,8)a:odd 3",
            ShowEdges(Operators.Collect(input.GroupApply(e => e.Key,
                g => g.Where(e => e.Value % 2 == 1).Sum(e => e.Value), (g, s) => new Out(g.Key, "odd " + s)))));
    }

    // pivot.md: the same holds when the events arrive as separate start and end edges (the engine takes
    // a different path for an end edge than for an interval's expiry), and for Average, which
    // reported NaN before the fix.
    [TestMethod]
    public void PivotUpdatesAGroupForEdgesAndForAverage()
    {
        Config.ForceRowBasedExecution = true;
        var edges = new[]
        {
            StreamEvent.CreateStart(1, new Ev { Key = "a", Value = 1 }),
            StreamEvent.CreateStart(3, new Ev { Key = "a", Value = 3 }),
            StreamEvent.CreateEnd(6, 1, new Ev { Key = "a", Value = 1 }),
            StreamEvent.CreateEnd(8, 3, new Ev { Key = "a", Value = 3 }),
        }.ToObservable().ToStreamable();
        StringAssert.Contains(ShowEdges(Operators.Collect(PivotParity(edges))), "S[6,inf)a:odd 3, even 0");

        var intervals = Operators.Ingress([I(1, 6, "a", 1), I(3, 8, "a", 3)]);
        var averages = new List<StreamEvent<AverageTotals>>();
        intervals.Pivot(() => new AverageTotals(), e => e.Key, e => e.Value % 2 == 0 ? "Even" : "Odd", e => e.Value,
                w => w.Average(v => v))
            .ToStreamEventObservable().Where(e => e.IsData).Subscribe(averages.Add);
        Assert.AreEqual(2.0, averages.First(e => e.StartTime == 3 && e.IsStart).Payload.Odd);
        Assert.AreEqual(3.0, averages.First(e => e.StartTime == 6 && e.IsStart).Payload.Odd);
    }

    // pivot.md: when a:5 starts at 6, the moment a:1 ends, one output covers both changes: odd 3 + 5 = 8
    // (before the fix, 5). With a:0 alive instead, the value is even, so odd drops to 0.
    [TestMethod]
    public void PivotUpdatesAGroupWhenOneEventEndsAsAnotherStarts()
    {
        Config.ForceRowBasedExecution = true;
        var input = Operators.Ingress([I(1, 6, "a", 1), I(3, 8, "a", 3), I(6, 8, "a", 5)]);
        StringAssert.Contains(ShowEdges(Operators.Collect(PivotParity(input))), "S[6,inf)a:odd 8, even 0");

        var zero = Operators.Ingress([I(1, 6, "a", 1), I(3, 8, "a", 0)]);
        StringAssert.Contains(ShowEdges(Operators.Collect(PivotParity(zero))), "S[6,inf)a:odd 0, even 0");
    }

    // pivot.md: "If the key's type can also hold the aggregate's result, Pivot fills the key as an
    // attribute field too, which overwrites it: an int key with Sum comes out as 0 when no event's
    // attribute is the key's name."
    [TestMethod]
    public void PivotOverwritesAKeyOfTheAggregateType()
    {
        Config.ForceRowBasedExecution = true;
        var input = Operators.Ingress([I(1, 6, "a", 3)]).Select(e => new IntKeyed { Key = 7, Value = e.Value });
        var output = new List<IntTotals>();
        input.Pivot(() => new IntTotals(), e => e.Key, e => "Odd", e => e.Value, w => w.Sum(v => v))
            .ToStreamEventObservable().Where(e => e.IsData).Subscribe(e => output.Add(e.Payload));
        Assert.AreEqual(0, output[0].Key);
        Assert.AreEqual(3, output[0].Odd);
    }

    // pivot.md: "Give the key a type that cannot hold the aggregate's result". A different type is not
    // enough: an object key can hold an int Sum, so Pivot overwrites it too and the group's key is lost.
    [TestMethod]
    public void PivotOverwritesAnObjectKey()
    {
        Config.ForceRowBasedExecution = true;
        var input = Operators.Ingress([I(1, 6, "a", 3)]).Select(e => new ObjectKeyed { Key = e.Key, Value = e.Value });
        var output = new List<ObjectKeyTotals>();
        input.Pivot(() => new ObjectKeyTotals(), e => e.Key, e => "Odd", e => e.Value, w => w.Sum(v => v))
            .ToStreamEventObservable().Where(e => e.IsData).Subscribe(e => output.Add(e.Payload));
        Assert.AreNotEqual("a", output[0].Key);
        Assert.AreEqual(3, output[0].Odd);
    }

    // pivot.md: "The key selector must name fields or properties of the input, ... and the output type
    // needs fields or properties with the same names."
    [TestMethod]
    public void PivotAcceptsPropertyKeys()
    {
        Config.ForceRowBasedExecution = true;
        var input = Operators.Ingress([I(1, 6, "a", 1), I(3, 8, "a", 3)]).Select(e => new PropEv { Key = e.Key, Value = e.Value });
        var output = new List<string>();
        input.Pivot(() => new PropTotals(), e => e.Key, e => "Odd", e => e.Value, w => w.Sum(v => v))
            .ToStreamEventObservable().Where(e => e.IsStart).Subscribe(e => output.Add(e.StartTime + ":" + e.Payload.Key + ":" + e.Payload.Odd));
        CollectionAssert.AreEqual(new[] { "1:a:1", "3:a:4", "6:a:3" }, output);
    }

    // unpivot.md: with an object value field, "an int or int? member is boxed into the value field, and
    // a nullable member that is null is skipped".
    [TestMethod]
    public void UnpivotIntAndNullableIntToObjectValueAreBoxed()
    {
        Config.ForceRowBasedExecution = true;
        var input = Operators.Ingress([I(1, 5, "a", 1)]);
        Assert.AreEqual("High=Int32 10 Low=Int32 1",
            ShowObjects(input.Select(e => new IntPair { Key = e.Key, Low = e.Value, High = e.Value * 10 })
                .Unpivot(() => new ObjectTriple(), p => p.Key, t => t.Attribute, t => t.Value)));
        Assert.AreEqual("High=Int32 10",
            ShowObjects(input.Select(e => new Pair { Key = e.Key, Low = null, High = e.Value * 10 })
                .Unpivot(() => new ObjectTriple(), p => p.Key, t => t.Attribute, t => t.Value)));
    }

    // unpivot.md: "Unpivot can run in columnar mode. When row mode is not forced, the diagram's query using Pair and
    // Triple runs in columnar mode." So no operator of that query reports falling back to row mode, as row-mode.md
    // describes. (The diagrams themselves are drawn in row mode.)
    [TestMethod]
    [DoNotParallelize]
    public void UnpivotRunsColumnar()
    {
        var reports = new List<RowModeReport>();
        try
        {
            Config.RowModeReporter = reports.Add;
            Config.ForceRowBasedExecution = false;
            var result = Operators.Ingress([I(1, 5, "a", 1)])
                .Select(e => new Pair { Key = e.Key, Low = e.Value, High = e.Value * 10 })
                .Unpivot(() => new Triple(), p => p.Key, t => t.Attribute, t => t.Value);
            Assert.AreEqual("Interval[1,5)a:High 10 Interval[1,5)a:Low 1", Show(Operators.Collect(result)));
            Assert.AreEqual(0, reports.Count, string.Join("\n", reports));
        }
        finally
        {
            Config.RowModeReporter = null;
            Config.ForceRowBasedExecution = true;
        }
    }

    // Each output's attribute, then its value's runtime type and value, so an unboxed value fails here.
    static string ShowObjects(IStreamable<Empty, ObjectTriple> query)
    {
        var output = new List<string>();
        query.ToStreamEventObservable().Where(e => e.IsData)
            .Subscribe(e => output.Add(e.Payload.Attribute + "=" + (e.Payload.Value is null ? "null" : e.Payload.Value.GetType().Name + " " + e.Payload.Value)));
        return string.Join(" ", output.OrderBy(s => s, StringComparer.Ordinal));
    }

    // pivot.md: "The key selector must name fields or properties of the input". A computed key is refused.
    [TestMethod]
    public void PivotRefusesAComputedKey()
    {
        var input = Operators.Ingress([I(1, 5, "a", 1)]);
        Assert.ThrowsExactly<NotImplementedException>(() =>
            input.Pivot(() => new Totals(), e => e.Key + "x", e => "Odd", e => e.Value, w => w.Sum(v => v)));
    }

    // unpivot.md: with an int value field, an int? field "becomes one output event", "a nullable member
    // that is null is skipped", and "a member of another type, such as string, is ignored".
    [TestMethod]
    public void UnpivotSkipsNullAndNonFittingFields()
    {
        Config.ForceRowBasedExecution = true;
        var input = Operators.Ingress([I(1, 5, "a", 1)]);
        Assert.AreEqual("Interval[1,5)a:High 10",
            Show(Operators.Collect(input.Select(e => new Pair { Key = e.Key, Low = null, High = e.Value * 10 })
                .Unpivot(() => new Triple(), p => p.Key, t => t.Attribute, t => t.Value))));
        Assert.AreEqual("Interval[1,5)a:Low 1",
            Show(Operators.Collect(input.Select(e => new PairWithNote { Key = e.Key, Low = e.Value, Note = "n" })
                .Unpivot(() => new Triple(), p => p.Key, t => t.Attribute, t => t.Value))));
    }

    // unpivot.md: with an int value field, "each other input field or property of that type (int) or of
    // its nullable type (int?) becomes one output event", and "a nullable member that is null is skipped".
    [TestMethod]
    public void UnpivotIntFieldsAndNullableProperties()
    {
        Config.ForceRowBasedExecution = true;
        var input = Operators.Ingress([I(1, 5, "a", 1)]);
        Assert.AreEqual("Interval[1,5)a:High 10 Interval[1,5)a:Low 1",
            Show(Operators.Collect(input.Select(e => new IntPair { Key = e.Key, Low = e.Value, High = e.Value * 10 })
                .Unpivot(() => new Triple(), p => p.Key, t => t.Attribute, t => t.Value))));
        Assert.AreEqual("Interval[1,5)a:High 10 Interval[1,5)a:Low 1",
            Show(Operators.Collect(input.Select(e => new PropPair { Key = e.Key, Low = e.Value, High = e.Value * 10 })
                .Unpivot(() => new Triple(), p => p.Key, t => t.Attribute, t => t.Value))));
        Assert.AreEqual("Interval[1,5)a:High 10",
            Show(Operators.Collect(input.Select(e => new PropPair { Key = e.Key, Low = null, High = e.Value * 10 })
                .Unpivot(() => new Triple(), p => p.Key, t => t.Attribute, t => t.Value))));
        Assert.AreEqual("",
            Show(Operators.Collect(input.Select(e => new PropPair { Key = e.Key, Low = null, High = null })
                .Unpivot(() => new Triple(), p => p.Key, t => t.Attribute, t => t.Value))));
    }

    // reduce.md: "GroupApply(keySelector, apply, resultSelector) is ... Map(keySelector) followed by
    // Reduce(apply, resultSelector), with a mapper that passes the input through".
    [TestMethod]
    public void GroupApplyIsMapThenReduce()
    {
        var entry = Operators.All.Single(e => e.Id == "reduce");
        Config.ForceRowBasedExecution = true;
        var input = Operators.Ingress(entry.DefaultInputs[0]);
        Assert.AreEqual(Show(Operators.Run(entry, entry.DefaultInputs)),
            Show(Operators.Collect(input.GroupApply(e => e.Key, g => g.Count(), (k, c) => new Out(k.Key, "count " + c)))));
    }

    // reduce.md: "Reduce() with no arguments passes the mapper's output through and merges it back into one
    // stream", and "after a Map with a key selector it does the same".
    [TestMethod]
    public void ReduceWithNoArgumentsPassesAKeyedMapThrough()
    {
        Config.ForceRowBasedExecution = true;
        var input = Operators.Ingress([I(1, 5, "a", 1), I(3, 8, "b", 2)]);
        Assert.AreEqual("Interval[1,5)a:1 Interval[3,8)b:2", Show(Operators.Collect(input.Map(s => s, e => e.Key).Reduce())));
    }

    // where-not-exists.md: a Join that projects the left payload emits one copy per overlapping right match.
    [TestMethod]
    public void JoinProjectingLeftDuplicatesPerMatch()
    {
        Config.ForceRowBasedExecution = true;
        var left = Operators.Ingress([I(1, 5)]);
        var right = Operators.Ingress([I(2, 4, v: 10), I(2, 4, v: 20)]);
        Assert.AreEqual("Interval[2,4)a:1 Interval[2,4)a:1", Show(Operators.Collect(left.Join(right, l => l.Key, r => r.Key, (l, r) => l))));
    }

    static EventDto Tick(long t, string k, int v) => I(t, t + 1, k, v);

    /// <summary>A row-mode stream of <paramref name="events"/>.</summary>
    static IStreamable<Empty, Ev> In(params EventDto[] events)
    {
        Config.ForceRowBasedExecution = true;
        return Operators.Ingress(events);
    }

    static IStreamable<Empty, Ev> Ticks() => In(Operators.All.Single(e => e.Id == "average").DefaultInputs[0]);

    /// <summary>The distinct numbers of window aggregates that the public overloads of <paramref name="name"/> take.</summary>
    static string AggregateArities(string name) => string.Join(",", typeof(Streamable)
        .GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
        .Where(m => m.Name == name)
        .Select(m => m.GetParameters().Count(p => p.ParameterType.IsGenericType
            && p.ParameterType.GetGenericTypeDefinition() == typeof(Func<,>)
            && p.ParameterType.GetGenericArguments()[0].IsGenericType
            && p.ParameterType.GetGenericArguments()[0].GetGenericTypeDefinition() == typeof(Window<,>)))
        .Where(n => n > 0).Distinct().OrderBy(n => n));

    static string ShowRanks<T>(IStreamable<Empty, List<RankedEvent<T>>> query)
    {
        var output = new List<string>();
        query.ToStreamEventObservable().Where(e => e.IsData).Subscribe(e =>
            output.Add($"[{e.StartTime},{e.EndTime})" + string.Join(",", e.Payload.Select(r => r.Rank + ":" + r.Payload))));
        return string.Join(" ", output);
    }

    // group-aggregate.md: GroupAggregate gives the same output as GroupApply running Aggregate on each group.
    [TestMethod]
    public void GroupAggregateIsGroupApplyWithAggregate()
    {
        var entry = Operators.All.Single(e => e.Id == "group-aggregate");
        Assert.AreEqual(Show(Operators.Run(entry, entry.DefaultInputs)),
            Show(Operators.Collect(In(entry.DefaultInputs[0]).TumblingWindowLifetime(5).GroupApply(e => e.Key,
                g => g.Aggregate(w => w.Count(), w => w.Sum(e => e.Value), (count, sum) => new Out(null, "count " + count + ", sum " + sum)),
                (g, r) => new Out(g.Key, r.Label)))));
    }

    // group-aggregate.md: "from one to fifteen aggregates"; aggregate.md: "up to fifteen aggregates".
    [TestMethod]
    public void GroupAggregateAndAggregateTakeOneToFifteenAggregates()
    {
        var oneToFifteen = string.Join(",", Enumerable.Range(1, 15));
        Assert.AreEqual(oneToFifteen, AggregateArities("GroupAggregate"));
        Assert.AreEqual(oneToFifteen, AggregateArities("Aggregate"));
    }

    // group-aggregate.md no longer lists this as a known issue: on a stream whose events never end, a merger that
    // returns a string gives the same events in columnar mode as in row mode.
    [TestMethod]
    [DoNotParallelize]
    public void GroupAggregateStringResultOnStartEdgesInBothModes()
    {
        const string expected = "Start[1,inf)a 1: Start[2,inf)b 1: End[1,4)a 1: Start[4,inf)a 2: End[2,7)b 1: Start[7,inf)b 2: End[4,9)a 2: Start[9,inf)a 3:";
        var input = Operators.All.Single(e => e.Id == "average").DefaultInputs[0];
        try
        {
            foreach (var rowMode in new[] { true, false })
            {
                Config.ForceRowBasedExecution = rowMode;
                Assert.AreEqual(expected,
                    Show(Operators.Collect(Operators.Ingress(input).AlterEventDuration(StreamEvent.InfinitySyncTime)
                        .GroupAggregate(e => e.Key, w => w.Count(), (g, n) => g.Key + " " + n))),
                    rowMode ? "row mode" : "columnar mode");
            }
        }
        finally
        {
            Config.ForceRowBasedExecution = true;
        }
    }

    // group-aggregate.md: "The output is the same as GroupApply with Aggregate on each group", also in columnar
    // mode on a stream whose events never end, where later results of a group start when they change (4, 7 and 9).
    // (The GroupApply form used to repeat the group's first start time there; that known issue is fixed.)
    [TestMethod]
    [DoNotParallelize]
    public void GroupAggregateAndGroupApplyAgreeOnStartTimesInColumnarMode()
    {
        const string expected = "Start[1,inf)a:1 Start[2,inf)b:1 End[1,4)a:1 Start[4,inf)a:2 End[2,7)b:1 Start[7,inf)b:2 End[4,9)a:2 Start[9,inf)a:3";
        var input = Operators.All.Single(e => e.Id == "average").DefaultInputs[0];
        try
        {
            Config.ForceRowBasedExecution = false;
            var columnar = Operators.Ingress(input).AlterEventDuration(StreamEvent.InfinitySyncTime);
            Assert.AreEqual(expected,
                Show(Operators.Collect(columnar.GroupAggregate(e => e.Key, w => w.Count(), (g, n) => new Ev { Key = g.Key, Value = (int)n }))));
            Assert.AreEqual(expected,
                Show(Operators.Collect(columnar.GroupApply(e => e.Key, g => g.Aggregate(w => w.Count()), (g, n) => new Ev { Key = g.Key, Value = (int)n }))));
        }
        finally
        {
            Config.ForceRowBasedExecution = true;
        }
    }

    // aggregate.md: "Average(e => e.Value) is Aggregate(w => w.Average(e => e.Value))", and the same for Sum.
    [TestMethod]
    public void SingleAggregatesAreAggregateWithOneWindowAggregate()
    {
        var input = Ticks().TumblingWindowLifetime(5);
        Assert.AreEqual("Interval[5,10)2 Interval[10,15)4.5", Show(Operators.Collect(input.Aggregate(w => w.Average(e => e.Value)))));
        Assert.AreEqual(Show(Operators.Collect(input.Average(e => e.Value))), Show(Operators.Collect(input.Aggregate(w => w.Average(e => e.Value)))));
        Assert.AreEqual(Show(Operators.Collect(input.Sum(e => e.Value))), Show(Operators.Collect(input.Aggregate(w => w.Sum(e => e.Value)))));
    }

    // average.md: with a nullable selector, nulls are left out, and a window whose values are all null gives null.
    [TestMethod]
    public void AverageLeavesOutNulls()
    {
        var input = In(Tick(1, "a", 1), Tick(2, "b", 2), Tick(3, "a", 4), Tick(6, "b", 5)).TumblingWindowLifetime(5);
        Assert.AreEqual("Interval[5,10)2.5 Interval[10,15)null",
            Show(Operators.Collect(input.Average(e => e.Key == "b" ? (int?)null : e.Value)
                .Select(a => new Out(null, a == null ? "null" : a.Value.ToString())))));
    }

    // average.md: "A window with no events in it gives no output."
    [TestMethod]
    public void AverageGivesNoOutputForAnEmptyWindow() =>
        Assert.AreEqual("Interval[2,4)1 Interval[8,10)3",
            Show(Operators.Collect(In(Tick(1, "a", 1), Tick(7, "a", 3)).TumblingWindowLifetime(2).Average(e => e.Value))));

    // min.md: a comparison reverses the order, so Min with (x, y) => y.CompareTo(x) gives the largest value;
    // nulls are left out, and a window whose values are all null gives null.
    [TestMethod]
    public void MinWithAComparisonAndWithNulls()
    {
        var hopping = Ticks().HoppingWindowLifetime(4, 2);
        Assert.AreEqual("Start[2,inf)2 End[2,4)2 Start[4,inf)3 End[4,6)3 Start[6,inf)3 End[6,8)3 Start[8,inf)4 End[8,10)4 Start[10,inf)5 End[10,12)5 Start[12,inf)5 End[12,14)5",
            Show(Operators.Collect(hopping.Min(e => e.Value, (x, y) => y.CompareTo(x)))));
        var tumbling = In(Tick(1, "a", 1), Tick(2, "b", 2), Tick(6, "a", 5)).TumblingWindowLifetime(5);
        Assert.AreEqual("Interval[5,10)2 Interval[10,15)null",
            Show(Operators.Collect(tumbling.Min(e => e.Key == "a" ? (int?)null : e.Value)
                .Select(m => new Out(null, m == null ? "null" : m.Value.ToString())))));
    }

    // max.md: after TumblingWindowLifetime(4), one maximum per window; a comparison reverses the order;
    // nulls are left out, and a window whose values are all null gives null.
    [TestMethod]
    public void MaxPerWindowWithAComparisonAndWithNulls()
    {
        Assert.AreEqual("Interval[4,8)3 Interval[8,12)4 Interval[12,16)5",
            Show(Operators.Collect(Ticks().TumblingWindowLifetime(4).Max(e => e.Value))));
        var entry = Operators.All.Single(e => e.Id == "max");
        Assert.AreEqual("Start[1,inf)1 End[1,3)1 Start[3,inf)1 End[3,4)1 Start[4,inf)1 End[4,6)1 Start[6,inf)2 End[6,7)2 Start[7,inf)2 End[7,8)2",
            Show(Operators.Collect(In(entry.DefaultInputs[0]).Max(e => e.Value, (x, y) => y.CompareTo(x)))));
        var tumbling = In(Tick(1, "a", 1), Tick(2, "b", 2), Tick(6, "a", 5)).TumblingWindowLifetime(5);
        Assert.AreEqual("Interval[5,10)2 Interval[10,15)null",
            Show(Operators.Collect(tumbling.Max(e => e.Key == "a" ? (int?)null : e.Value)
                .Select(m => new Out(null, m == null ? "null" : m.Value.ToString())))));
    }

    // top-k.md: with fewer than k events alive the list is shorter; a comparison reverses the order.
    [TestMethod]
    public void TopKShortListAndComparison()
    {
        var input = Ticks().TumblingWindowLifetime(5);
        Assert.AreEqual("Interval[5,10)1. a:3, 2. b:2, 3. a:1 Interval[10,15)1. a:5, 2. b:4",
            Show(Operators.Collect(input.TopK(e => e.Value, 3))));
        Assert.AreEqual("Interval[5,10)1. a:1, 2. b:2 Interval[10,15)1. b:4, 2. a:5",
            Show(Operators.Collect(input.TopK(e => e.Value, (x, y) => y.CompareTo(x), 2))));
    }

    // top-k.md: on a payload that can be compared, such as int, tied values share a rank, the next rank
    // skips, and all the values tied for the last place are kept, so the list can be longer than k.
    [TestMethod]
    public void TopKTiesShareARank()
    {
        var values = In(Tick(1, "a", 5), Tick(2, "a", 3), Tick(3, "a", 3), Tick(4, "a", 1)).Select(e => e.Value).TumblingWindowLifetime(5);
        Assert.AreEqual("[5,10)1:5,2:3,2:3", ShowRanks(values.TopK(2)));
        Assert.AreEqual("[5,10)1:5,2:3,2:3,4:1", ShowRanks(values.TopK(4)));
    }

    // top-k.md: when two live events tie on the ordering value and the payload type has no comparison, as for Ev,
    // the tied payloads are ordered by their public fields and then their public properties (for Ev, Key and then
    // Value), and payloads equal in all of them are copies; in row and in columnar mode. int (TopKTiesShareARank),
    // string, anonymous-type and Tuple payloads keep their own comparison. TopKTieLimits pins the page's limits.
    [TestMethod]
    [DoNotParallelize]
    public void TopKTiesOnAPayloadWithoutAComparison()
    {
        static string Ranks(IStreamable<Empty, List<RankedEvent<Ev>>> query) => Show(Operators.Collect(
            query.Select(l => new Out(null, string.Join(",", l.Select(r => r.Rank + ":" + r.Payload.Key + r.Payload.Value))))));
        EventDto[] events = [Tick(1, "b", 5), Tick(2, "a", 5), Tick(3, "c", 4), Tick(4, "a", 5)];
        Assert.AreEqual("Interval[5,10)1:a5,1:a5,1:b5", Ranks(In(events).TumblingWindowLifetime(5).TopK(e => e.Value, 2)));
        try
        {
            Config.ForceRowBasedExecution = false;
            Assert.AreEqual("Interval[5,10)1:a5,1:a5,1:b5", Ranks(Operators.Ingress(events).TumblingWindowLifetime(5).TopK(e => e.Value, 2)));
        }
        finally
        {
            Config.ForceRowBasedExecution = true;
        }

        var tie = In(Tick(1, "a", 5), Tick(2, "b", 5)).TumblingWindowLifetime(5);
        Assert.AreEqual("[5,10)1:a5,1:b5", ShowRanks(tie.Select(e => e.Key + e.Value).TopK(s => s.Length, 2)));
        Assert.AreEqual("[5,10)1:{ Key = a, Value = 5 },1:{ Key = b, Value = 5 }",
            ShowRanks(tie.Select(e => new { e.Key, e.Value }).TopK(p => p.Value, 2)));
        Assert.AreEqual("[5,10)1:(a, 5),1:(b, 5)", ShowRanks(tie.Select(e => Tuple.Create(e.Key, e.Value)).TopK(p => p.Item2, 2)));
        var noTie = In(Tick(1, "a", 5), Tick(2, "b", 4)).TumblingWindowLifetime(5);
        Assert.AreEqual("Interval[5,10)1. a:5, 2. b:4", Show(Operators.Collect(noTie.TopK(e => e.Value, 2))));
    }

    // top-k.md: some ties still throw. Tied payloads equal up to a member holding two different objects of a type
    // with no comparison; a payload type with no public fields or properties (object holding plain objects); a payload
    // with a ReadOnlySpan property. A boxed int in a stream of object keeps the default order.
    [TestMethod]
    public void TopKTieLimits()
    {
        var objects = In(Tick(1, "a", 5), Tick(2, "b", 5)).TumblingWindowLifetime(5);
        var plain = Assert.ThrowsExactly<ArgumentException>(() => Operators.Collect(
            objects.Select(e => new object()).TopK(e => 5, 2)));
        StringAssert.Contains(plain.Message, "At least one object must implement IComparable");
        Assert.AreEqual("[5,10)1:1,1:2", ShowRanks(In(Tick(1, "a", 2), Tick(2, "b", 1)).TumblingWindowLifetime(5)
            .Select(e => (object)e.Value).TopK(e => 5, 2)));

        var sameKey = In(Tick(1, "a", 5), Tick(2, "a", 5)).TumblingWindowLifetime(5);
        var tagged = Assert.ThrowsExactly<ArgumentException>(() => Operators.Collect(
            sameKey.Select(e => new EvWithTag { Key = e.Key, Value = e.Value, Tag = new object() }).TopK(e => e.Value, 2)));
        StringAssert.Contains(tagged.Message, "At least one object must implement IComparable");
        var tie = In(Tick(1, "a", 5), Tick(2, "b", 5)).TumblingWindowLifetime(5);
        var spanned = Assert.ThrowsExactly<ArgumentException>(() => Operators.Collect(
            tie.Select(e => new EvWithSpan { Key = e.Key, Value = e.Value }).TopK(e => e.Value, 2)));
        StringAssert.Contains(spanned.Message, "At least one object must implement IComparable");
    }

    // percentile-continuous.md: the two definitions at p = 0.25 over 1, 2, 3 and over 4, 5.
    [TestMethod]
    public void PercentileDefinitions() =>
        Assert.AreEqual("Interval[5,10)1.5 1 Interval[10,15)4.25 4",
            Show(Operators.Collect(Ticks().TumblingWindowLifetime(5).Aggregate(
                w => w.PercentileContinuous(0.25, e => e.Value), w => w.PercentileDiscrete(0.25, e => e.Value),
                (c, d) => new Out(null, c + " " + d)))));

    // percentile-continuous.md: on the stream, PercentileContinuous and PercentileDiscrete are shorthands for
    // Aggregate with the window aggregate.
    [TestMethod]
    public void PercentileShorthandsOnTheStream()
    {
        var input = Ticks().TumblingWindowLifetime(5);
        static string Values(IStreamable<Empty, double> query) => Show(Operators.Collect(query.Select(v => new Out(null, v.ToString(System.Globalization.CultureInfo.InvariantCulture)))));
        Assert.AreEqual("Interval[5,10)2 Interval[10,15)4.5", Values(input.PercentileContinuous(0.5, e => e.Value)));
        Assert.AreEqual(Values(input.Aggregate(w => w.PercentileContinuous(0.5, e => e.Value))), Values(input.PercentileContinuous(0.5, e => e.Value)));
        Assert.AreEqual("Interval[5,10)2 Interval[10,15)4", Values(input.PercentileDiscrete(0.5, e => e.Value)));
        Assert.AreEqual(Values(input.Aggregate(w => w.PercentileDiscrete(0.5, e => e.Value))), Values(input.PercentileDiscrete(0.5, e => e.Value)));
    }

    // percentile-continuous.md: a comparison that reverses the order makes the percentile count from the
    // largest value, so 0.25 under it is 0.75 without it; a percentile outside 0 to 1 throws when the query is built.
    [TestMethod]
    public void PercentileComparisonAndRange()
    {
        var input = Ticks().TumblingWindowLifetime(5);
        var reversed = Show(Operators.Collect(input.Aggregate(w => w.PercentileContinuous((x, y) => y.CompareTo(x), 0.25, e => e.Value))));
        Assert.AreEqual("Interval[5,10)2.5 Interval[10,15)4.75", reversed);
        Assert.AreEqual(reversed, Show(Operators.Collect(input.Aggregate(w => w.PercentileContinuous(0.75, e => e.Value)))));
        Assert.ThrowsExactly<ArgumentException>(() => input.Aggregate(w => w.PercentileContinuous(1.5, e => e.Value)));
        Assert.ThrowsExactly<ArgumentException>(() => input.Aggregate(w => w.PercentileDiscrete(-0.1, e => e.Value)));
    }

    // percentile-continuous.md: when p × n would be a whole number without rounding, rounding error does not move
    // PercentileDiscrete's position, for any position up to 2^50; 0.07 × 100 is 7.000000000000001 in double
    // arithmetic, and 0.07 over the values 1 to 100 still gives 7. The tolerance also takes 0.5 + 2^-52 over two
    // values, whose product is exactly 1 + 2^-51, as 1, so it gives the 1st value. The test does not cover the
    // limit at 2^50, which is impractical for this end-to-end test.
    [TestMethod]
    public void PercentileDiscreteIgnoresRoundingError()
    {
        Assert.AreEqual(7.000000000000001, 0.07 * 100);
        var hundred = In(Enumerable.Range(1, 100).Select(v => I(1, 5, "a", v)).ToArray());
        Assert.AreEqual("Start[1,inf)7 End[1,5)7", Show(Operators.Collect(
            hundred.Aggregate(w => w.PercentileDiscrete(0.07, e => e.Value)).Select(p => new Out(null, p.ToString())))));
        var onPurpose = 0.5 + Math.Pow(2, -52);
        Assert.AreEqual(1 + Math.Pow(2, -51), onPurpose * 2);
        var two = In(I(1, 5, "a", 1), I(1, 5, "b", 2));
        Assert.AreEqual("Start[1,inf)1 End[1,5)1", Show(Operators.Collect(
            two.Aggregate(w => w.PercentileDiscrete(onPurpose, e => e.Value)).Select(p => new Out(null, p.ToString())))));
    }

    // percentile-continuous.md: at 0, PercentileDiscrete and PercentileContinuous both give the smallest value, as Min does.
    [TestMethod]
    public void PercentileAtZeroIsTheSmallestValue()
    {
        var input = Ticks().TumblingWindowLifetime(5);
        Assert.AreEqual("Interval[5,10)1 1 1 Interval[10,15)4 4 4",
            Show(Operators.Collect(input.Aggregate(
                w => w.PercentileDiscrete(0.0, e => e.Value), w => w.PercentileContinuous(0.0, e => e.Value), w => w.Min(e => e.Value),
                (d, c, m) => new Out(null, d + " " + c + " " + m)))));
    }

    // session-timeout-window.md: an event's own end is ignored: the long a:1 is cut, the short b:2 extended.
    [TestMethod]
    public void SessionIgnoresTheEventsOwnEnd() =>
        Assert.AreEqual("Interval[1,5)a:1 Interval[2,5)b:2",
            Show(Operators.Collect(In(I(1, 10, "a", 1), I(2, 3, "b", 2)).SessionTimeoutWindow(3))));

    // session-timeout-window.md: inside GroupApply, each key has its own sessions.
    [TestMethod]
    public void SessionPerKeyInsideGroupApply() =>
        Assert.AreEqual("Start[1,inf)a:1 Start[2,inf)b:2 End[1,4)a:1 Start[4,inf)a:3 End[2,5)b:2 End[4,7)a:3 Start[7,inf)b:4 Start[9,inf)a:5 End[7,10)b:4 End[9,12)a:5",
            Show(Operators.Collect(Ticks().GroupApply(e => e.Key, g => g.SessionTimeoutWindow(3), (g, e) => e))));

    // session-timeout-window.md: every mode gives the same lifetimes, but on a stream with no grouping key row mode
    // emits interval events, while columnar mode emits a start edge and a later end edge for each event.
    [TestMethod]
    [DoNotParallelize]
    public void SessionOutputEventsByMode()
    {
        Assert.AreEqual("Interval[1,7)a:1 Interval[2,7)b:2 Interval[4,7)a:3 Interval[7,12)b:4 Interval[9,12)a:5",
            Show(Operators.Collect(Ticks().SessionTimeoutWindow(3))));
        var input = Operators.All.Single(e => e.Id == "session-timeout-window").DefaultInputs[0];
        try
        {
            Config.ForceRowBasedExecution = false;
            Assert.AreEqual("Start[1,inf)a:1 Start[2,inf)b:2 Start[4,inf)a:3 End[1,7)a:1 End[2,7)b:2 End[4,7)a:3 Start[7,inf)b:4 Start[9,inf)a:5 End[7,12)b:4 End[9,12)a:5",
                Show(Operators.Collect(Operators.Ingress(input).SessionTimeoutWindow(3))));
        }
        finally
        {
            Config.ForceRowBasedExecution = true;
        }
    }

    // session-timeout-window.md: the first session's cut point is the first multiple of maxDuration at least
    // maxDuration after its first event; a session that continues a cut one takes the first multiple of
    // maxDuration after its first event; a session with one event ends at its timeout.
    [TestMethod]
    public void SessionMaxDurationCutsAtAMultiple()
    {
        var continued = In(new long[] { 1, 2, 3, 4, 5, 6, 7, 9, 10, 11 }.Select(t => Tick(t, "a", (int)t)).ToArray());
        Assert.AreEqual("Interval[1,8)a:1 Interval[2,8)a:2 Interval[3,8)a:3 Interval[4,8)a:4 Interval[5,8)a:5 Interval[6,8)a:6 Interval[7,8)a:7 Interval[9,12)a:9 Interval[10,12)a:10 Interval[11,12)a:11",
            Show(Operators.Collect(continued.SessionTimeoutWindow(3, 4))));
        var fromOne = In(Enumerable.Range(1, 9).Select(t => Tick(t, "a", t)).ToArray());
        Assert.AreEqual("Interval[1,8)a:1 Interval[2,8)a:2 Interval[3,8)a:3 Interval[4,8)a:4 Interval[5,8)a:5 Interval[6,8)a:6 Interval[7,8)a:7 Interval[8,12)a:8 Interval[9,12)a:9",
            Show(Operators.Collect(fromOne.SessionTimeoutWindow(3, 4))));
        var fromZero = In(Enumerable.Range(0, 9).Select(t => Tick(t, "a", t)).ToArray());
        Assert.AreEqual("Interval[0,4)a:0 Interval[1,4)a:1 Interval[2,4)a:2 Interval[3,4)a:3 Interval[4,8)a:4 Interval[5,8)a:5 Interval[6,8)a:6 Interval[7,8)a:7 Interval[8,11)a:8",
            Show(Operators.Collect(fromZero.SessionTimeoutWindow(3, 4))));
    }

    // session-timeout-window.md: a session takes its cut point from its first event, even when that event ends
    // the previous session at its timeout: the session that starts at 7 is cut at 12, and the event at 12
    // continues it in a new one, cut at 16.
    [TestMethod]
    public void SessionCutPointFromTheFirstEvent()
    {
        var input = In(new long[] { 1, 2, 4, 7, 9, 10, 11, 12, 13, 14, 15 }.Select(t => Tick(t, "a", (int)t)).ToArray());
        Assert.AreEqual("Interval[1,7)a:1 Interval[2,7)a:2 Interval[4,7)a:4 Interval[7,12)a:7 Interval[9,12)a:9 Interval[10,12)a:10 Interval[11,12)a:11 Interval[12,16)a:12 Interval[13,16)a:13 Interval[14,16)a:14 Interval[15,16)a:15",
            Show(Operators.Collect(input.SessionTimeoutWindow(3, 4))));
    }

    /// <summary>One-tick events at 1, 2, 4, 7 and 9 to 15, with a punctuation at 7 just before the event at 7 if asked.</summary>
    static IStreamable<Empty, Ev> SessionInput(bool punctuationAtSeven)
    {
        var events = new List<StreamEvent<Ev>>();
        foreach (var t in new long[] { 1, 2, 4, 7, 9, 10, 11, 12, 13, 14, 15 })
        {
            if (t == 7 && punctuationAtSeven) events.Add(StreamEvent.CreatePunctuation<Ev>(7));
            events.Add(StreamEvent.CreateInterval(t, t + 1, new Ev { Key = "a", Value = (int)t }));
        }
        return events.ToObservable().ToStreamable();
    }

    /// <summary>One-tick events at 1, 5, 9, 11, 20 and 24, with a punctuation at 12 just before the event at 20 if asked.</summary>
    static IStreamable<Empty, Ev> SessionInputAfterACut(bool punctuationAtTwelve)
    {
        var events = new List<StreamEvent<Ev>>();
        foreach (var t in new long[] { 1, 5, 9, 11, 20, 24 })
        {
            if (t == 20 && punctuationAtTwelve) events.Add(StreamEvent.CreatePunctuation<Ev>(12));
            events.Add(StreamEvent.CreateInterval(t, t + 1, new Ev { Key = "a", Value = (int)t }));
        }
        return events.ToObservable().ToStreamable();
    }

    /// <summary>Each event's start and end as "start-end", from intervals and end edges.</summary>
    static string Lifetimes(List<EventDto> events) =>
        string.Join(" ", events.Where(e => e.Kind != "Start").Select(e => e.Start + "-" + e.End));

    // session-timeout-window.md: punctuations do not change where a session is cut. With or without a
    // punctuation at 7 before the event at 7, the session that starts at 7 is cut at 12. With a timeout of 5
    // and a maxDuration of 6, a punctuation at 12 closes the first session at its cut point; the event at 20
    // still starts a new session after the timeout, which ends at its timeout, 29, as it does with no
    // punctuation. Both hold in row and columnar mode, with and without GroupApply.
    [TestMethod]
    [DoNotParallelize]
    public void SessionCutPointIgnoresPunctuations()
    {
        const string fromFirst = "1-7 2-7 4-7 7-12 9-12 10-12 11-12 12-16 13-16 14-16 15-16";
        const string afterTheTimeout = "1-12 5-12 9-12 11-12 20-29 24-29";
        try
        {
            foreach (var rowMode in new[] { true, false })
            {
                Config.ForceRowBasedExecution = rowMode;
                foreach (var punctuation in new[] { true, false })
                {
                    var label = (rowMode ? "row" : "columnar") + (punctuation ? ", punctuation at 7" : "");
                    Assert.AreEqual(fromFirst, Lifetimes(Operators.Collect(
                        SessionInput(punctuation).GroupApply(e => 0, g => g.SessionTimeoutWindow(3, 4), (g, e) => e))), "GroupApply, " + label);
                    Assert.AreEqual(fromFirst, Lifetimes(Operators.Collect(SessionInput(punctuation).SessionTimeoutWindow(3, 4))), label);
                    var afterCutLabel = (rowMode ? "row" : "columnar") + (punctuation ? ", punctuation at 12" : "");
                    Assert.AreEqual(afterTheTimeout, Lifetimes(Operators.Collect(
                        SessionInputAfterACut(punctuation).GroupApply(e => 0, g => g.SessionTimeoutWindow(5, 6), (g, e) => e))), "GroupApply, " + afterCutLabel);
                    Assert.AreEqual(afterTheTimeout, Lifetimes(Operators.Collect(SessionInputAfterACut(punctuation).SessionTimeoutWindow(5, 6))), afterCutLabel);
                }
            }
        }
        finally
        {
            Config.ForceRowBasedExecution = true;
        }
    }

    // session-timeout-window.md: the timeout must be positive, and maxDuration must be greater than the timeout;
    // other values throw an ArgumentException naming the parameter when SessionTimeoutWindow is called, before
    // the query runs. A maxDuration of 0 or less sets no limit and stands for StreamEvent.InfinitySyncTime.
    [TestMethod]
    public void SessionRefusesATimeoutOfZero()
    {
        Assert.AreEqual("timeout", Assert.ThrowsExactly<ArgumentException>(() => Ticks().SessionTimeoutWindow(0)).ParamName);
        Assert.AreEqual("timeout", Assert.ThrowsExactly<ArgumentException>(() => Ticks().SessionTimeoutWindow(-1)).ParamName);
        Assert.AreEqual("maxDuration", Assert.ThrowsExactly<ArgumentException>(() => Ticks().SessionTimeoutWindow(3, 3)).ParamName);
        Assert.AreEqual("maxDuration", Assert.ThrowsExactly<ArgumentException>(() => Ticks().SessionTimeoutWindow(3, 2)).ParamName);
        Assert.AreEqual("maxDuration", Assert.ThrowsExactly<ArgumentException>(() => Ticks().SessionTimeoutWindow(StreamEvent.InfinitySyncTime)).ParamName);

        // Events at every tick from 1 to 9: with no limit they all end at 12, while a maxDuration of 4 would cut
        // the first seven at 8.
        var fromOne = In(Enumerable.Range(1, 9).Select(t => Tick(t, "a", t)).ToArray());
        var unlimited = Show(Operators.Collect(fromOne.SessionTimeoutWindow(3)));
        Assert.AreEqual("Interval[1,12)a:1 Interval[2,12)a:2 Interval[3,12)a:3 Interval[4,12)a:4 Interval[5,12)a:5 Interval[6,12)a:6 Interval[7,12)a:7 Interval[8,12)a:8 Interval[9,12)a:9", unlimited);
        Assert.AreEqual(unlimited, Show(Operators.Collect(fromOne.SessionTimeoutWindow(3, 0))));
        Assert.AreEqual(unlimited, Show(Operators.Collect(fromOne.SessionTimeoutWindow(3, -5))));
    }

    // point-at-end.md: an event that never ends gives nothing; one sent as a start edge and an end edge gives
    // its point when the end edge arrives.
    [TestMethod]
    public void PointAtEndNeedsAnEnd()
    {
        Assert.AreEqual("", Show(Operators.Collect(Ticks().AlterEventDuration(StreamEvent.InfinitySyncTime).PointAtEnd())));
        Config.ForceRowBasedExecution = true;
        var edges = new[]
        {
            StreamEvent.CreateStart(1, new Ev { Key = "a", Value = 1 }),
            StreamEvent.CreateEnd(5, 1, new Ev { Key = "a", Value = 1 }),
        }.ToObservable().ToStreamable();
        Assert.AreEqual("Interval[5,6)a:1", Show(Operators.Collect(edges.PointAtEnd())));
    }

    // point-at-end.md: after a tumbling window and an aggregate, one point per window, at the window's end.
    [TestMethod]
    public void PointAtEndAfterAWindowedAggregate() =>
        Assert.AreEqual("Interval[8,9)3 Interval[12,13)1 Interval[16,17)1",
            Show(Operators.Collect(Ticks().TumblingWindowLifetime(4).Count().PointAtEnd())));

    static IStreamable<Empty, Out> Pairs(IStreamable<Empty, Ev> s) =>
        s.ConsecutivePairs((first, second) => new Out(second.Key, first.Value + "," + second.Value));

    // consecutive-pairs.md: only start times count; the events' ends are ignored.
    [TestMethod]
    public void ConsecutivePairsUseStartTimesOnly() =>
        Assert.AreEqual("Start[3,inf)b:1,2 End[3,4)b:1,2 Start[6,inf)a:2,3 End[6,7)a:2,3",
            Show(Operators.Collect(Pairs(In(I(1, 5, "a", 1), I(3, 9, "b", 2), I(6, 8, "a", 3))))));

    // consecutive-pairs.md: events that start together are not paired with each other; each of them is paired
    // with each event of the previous start time.
    [TestMethod]
    public void ConsecutivePairsAtTheSameStartTime() =>
        Assert.AreEqual("Start[3,inf)a:2,3 Start[3,inf)a:1,3 Start[3,inf)b:2,4 Start[3,inf)b:1,4 End[3,4)a:2,3 End[3,4)a:1,3 End[3,4)b:2,4 End[3,4)b:1,4 Start[5,inf)a:4,5 Start[5,inf)a:3,5 End[5,6)a:4,5 End[5,6)a:3,5",
            Show(Operators.Collect(Pairs(In(Tick(1, "a", 1), Tick(1, "b", 2), Tick(3, "a", 3), Tick(3, "b", 4), Tick(5, "a", 5))))));

    // consecutive-pairs.md: inside GroupApply, pairs are formed within each key.
    [TestMethod]
    public void ConsecutivePairsPerKeyInsideGroupApply() =>
        Assert.AreEqual("Start[4,inf)a:1,3 End[4,5)a:1,3 Start[7,inf)b:2,4 End[7,8)b:2,4 Start[9,inf)a:3,5 End[9,10)a:3,5",
            Show(Operators.Collect(Ticks().GroupApply(e => e.Key,
                g => g.ConsecutivePairs((first, second) => new Out(second.Key, first.Value + "," + second.Value)),
                (g, r) => r))));

    // consecutive-pairs.md: "In columnar mode, when Trill's columnar code cannot use the payload type's equality,
    // as for the diagram's Ev, that clip runs in row mode, and the pairs are the same as in row mode." The pairs are the diagram's,
    // and the row-mode report names the clip.
    [TestMethod]
    [DoNotParallelize]
    public void ConsecutivePairsInColumnarModeOnAClassPayload()
    {
        var input = Operators.All.Single(e => e.Id == "consecutive-pairs").DefaultInputs[0];
        var reports = new System.Collections.Concurrent.ConcurrentQueue<RowModeReport>();
        try
        {
            Config.ForceRowBasedExecution = false;
            Config.RowModeReporter = reports.Enqueue;
            Assert.AreEqual("Start[2,inf)b:1,2 End[2,3)b:1,2 Start[4,inf)a:2,3 End[4,5)a:2,3 Start[7,inf)b:3,4 End[7,8)b:3,4 Start[9,inf)a:4,5 End[9,10)a:4,5",
                Show(Operators.Collect(Pairs(Operators.Ingress(input)))));
        }
        finally
        {
            Config.RowModeReporter = null;
            Config.ForceRowBasedExecution = true;
        }

        var clips = reports.Where(r => r.Operator.GetType().Name.StartsWith("ClipJoinStreamable", StringComparison.Ordinal)).ToList();
        Assert.IsTrue(clips.Count > 0, string.Join("; ", reports));
        Assert.IsTrue(clips.All(r => r.Reason == RowModeReason.NotSupported), string.Join("; ", clips));
    }

    // FollowedByImmediate's join emits a result either as a start edge and an end edge or as an interval, and the
    // pages claim only each result's lifetime. These tests compare "[start,end)key:label" in start order. Each end
    // edge must close an earlier start edge with the same start, key and label, and every start edge must be closed.
    static string ResultLifetimes(List<EventDto> events)
    {
        var open = new List<EventDto>();
        var results = new List<EventDto>();
        foreach (var e in events)
        {
            if (e.Kind == "Start")
            {
                open.Add(e);
                continue;
            }
            if (e.Kind == "End")
            {
                var i = open.FindIndex(s => s.Start == e.Start && s.Key == e.Key && s.Label == e.Label);
                Assert.IsTrue(i >= 0, "an end edge without its start edge: " + Show(events));
                open.RemoveAt(i);
            }
            results.Add(e);
        }
        Assert.AreEqual(0, open.Count, "a start edge without its end edge: " + Show(events));
        return string.Join(" ", results.OrderBy(e => e.Start).ThenBy(e => e.End)
            .Select(e => $"[{e.Start},{e.End}){(e.Key is null ? "" : e.Key + ":")}{e.Label}"));
    }

    // The pairing in ResultLifetimes must be able to fail: each case breaks one rule, and the last is a control.
    [TestMethod]
    [DataRow("no end", "a start edge without its end edge")]
    [DataRow("no start", "an end edge without its start edge")]
    [DataRow("other label", "an end edge without its start edge")]
    [DataRow("other start", "an end edge without its start edge")]
    [DataRow("paired", null)]
    public void ResultLifetimesRefusesAnUnpairedEdge(string change, string expected)
    {
        var start = new EventDto("Start", 2, null, "b", "1,2");
        var end = new EventDto("End", 2, 3, "b", "1,2");
        var events = change switch
        {
            "no end" => new List<EventDto> { start },
            "no start" => new List<EventDto> { end },
            "other label" => new List<EventDto> { start with { Label = "1,3" }, end },
            "other start" => new List<EventDto> { start with { Start = 1 }, end },
            _ => new List<EventDto> { start, end },
        };
        if (expected is null)
        {
            Assert.AreEqual("[2,3)b:1,2", ResultLifetimes(events));
            return;
        }
        var e = Assert.ThrowsExactly<AssertFailedException>(() => ResultLifetimes(events));
        StringAssert.Contains(e.Message, expected);
    }

    // followed-by-immediate.md and followed-by-immediate-two-streams.md: on Ev, each page's query, with row mode not
    // forced, builds, its clip runs in row mode and reports NotSupported, and it finds the matches the diagram shows.
    [TestMethod]
    [DoNotParallelize]
    public void FollowedByImmediateFallsBackAtTheClipOnEv()
    {
        Assert.AreEqual("built", BuiltInColumnarMode(() => AThenB(Operators.Ingress([I(1, 2)]), 4)));
        Assert.AreEqual("built", BuiltInColumnarMode(() => LeftAThenRightA(Operators.Ingress([I(1, 2)]), Operators.Ingress([I(2, 3)]), 4)));
        const string one = "Start[2,inf)b:1,2 End[2,3)b:1,2 Start[7,inf)b:3,4 End[7,8)b:3,4";
        Assert.AreEqual($"row: {one} | columnar: {one}", ByMode(Diagram("followed-by-immediate")));
        Assert.AreEqual(ClipFallsBack(), ReportsInColumnarMode(Diagram("followed-by-immediate")));
        const string two = "Start[2,inf)a:1+10 End[2,3)a:1+10";
        Assert.AreEqual($"row: {two} | columnar: {two}", ByMode(Diagram("followed-by-immediate-two-streams")));
        Assert.AreEqual(ClipFallsBack(), ReportsInColumnarMode(Diagram("followed-by-immediate-two-streams")));
    }

    // A diagram's query on its own inputs, in the mode the caller sets.
    static Func<List<EventDto>> Diagram(string id)
    {
        var entry = Operators.All.Single(e => e.Id == id);
        return () => entry.Query(entry.DefaultInputs.Select(Operators.Ingress).ToArray());
    }

    static IStreamable<Empty, Out> AThenB(IStreamable<Empty, Ev> s, long within) =>
        s.FollowedByImmediate(e => e.Key == "a", e => e.Key == "b",
            (first, second) => new Out(second.Key, first.Value + "," + second.Value), within);

    // followed-by-immediate.md: "Drag b:4 from 7 to 8 and its match disappears ... Drag a:5 from 9 to 5 or 6 instead
    // and the match moves to it".
    [TestMethod]
    [DataRow("4", 8L, "[2,3)b:1,2")]
    [DataRow("5", 5L, "[2,3)b:1,2 [7,8)b:5,4")]
    [DataRow("5", 6L, "[2,3)b:1,2 [7,8)b:5,4")]
    public void FollowedByImmediateDrags(string label, long to, string expected) =>
        Assert.AreEqual(expected, ResultLifetimes(RunEntry("followed-by-immediate", e => e.Label == label ? e with { Start = to, End = to + 1 } : e)));

    // followed-by-immediate.md: "an event of any kind that starts between the two prevents the match. With a time limit,
    // only start times count: the events' own ends play no part."
    [TestMethod]
    public void FollowedByImmediateCountsEveryEventAndOnlyStartTimes()
    {
        Assert.AreEqual("", ResultLifetimes(Operators.Collect(AThenB(In(Tick(1, "a", 1), Tick(2, "c", 2), Tick(3, "b", 3)), 5))));
        Assert.AreEqual("[3,4)b:1,3", ResultLifetimes(Operators.Collect(AThenB(In(Tick(1, "a", 1), Tick(3, "b", 3)), 4))));
        Assert.AreEqual("[3,4)b:1,3", ResultLifetimes(Operators.Collect(AThenB(In(I(1, 20, "a", 1), I(3, 30, "b", 3)), 4))));
    }

    // followed-by-immediate.md and followed-by-immediate-two-streams.md: "withinDuration must be at least 2: the call
    // refuses 0 and 1 with an ArgumentException."
    [TestMethod]
    [DataRow(0L)]
    [DataRow(1L)]
    public void FollowedByImmediateRefusesAWithinDurationBelowTwo(long within)
    {
        Assert.ThrowsExactly<ArgumentException>(() => AThenB(Operators.Ingress([I(1, 2)]), within));
        Assert.ThrowsExactly<ArgumentException>(() => Operators.Ingress([I(1, 2)])
            .FollowedByImmediate(Operators.Ingress([I(1, 2)]), l => true, r => true, (l, r) => l, within));
    }

    // followed-by-immediate.md: 2 is the smallest withinDuration, and it allows a gap of 1.
    [TestMethod]
    public void FollowedByImmediateAcceptsAWithinDurationOfTwo() =>
        Assert.AreEqual("[2,3)b:1,2", ResultLifetimes(Operators.Collect(AThenB(In(Tick(1, "a", 1), Tick(2, "b", 2)), 2))));

    // followed-by-immediate.md: "A negative withinDuration sets no time limit. The first event's own lifetime limits the
    // match instead: the second event must start no later than the moment the first ends."
    [TestMethod]
    public void FollowedByImmediateWithANegativeDurationUsesTheFirstEventsLifetime()
    {
        Assert.AreEqual("[15,16)b:1,2", ResultLifetimes(Operators.Collect(AThenB(In(I(1, 20, "a", 1), Tick(15, "b", 2)), -1))));
        Assert.AreEqual("[3,4)b:1,2", ResultLifetimes(Operators.Collect(AThenB(In(I(1, 3, "a", 1), Tick(3, "b", 2)), -1))));
        Assert.AreEqual("", ResultLifetimes(Operators.Collect(AThenB(In(I(1, 3, "a", 1), Tick(4, "b", 2)), -1))));
    }

    static IStreamable<Empty, Out> LeftAThenRightA(IStreamable<Empty, Ev> left, IStreamable<Empty, Ev> right, long within) =>
        left.FollowedByImmediate(right, l => l.Key == "a", r => r.Key == "a", (l, r) => new Out(l.Key, l.Value + "+" + r.Value), within);

    // followed-by-immediate-two-streams.md: "Drag a:30 to 9 and 3+30 appears at 9."
    [TestMethod]
    public void FollowedByImmediateTwoStreamsDragOfA30() =>
        Assert.AreEqual("[2,3)a:1+10 [9,10)a:3+30",
            ResultLifetimes(RunEntry("followed-by-immediate-two-streams", e => e.Label == "30" ? e with { Start = 9, End = 11 } : e)));

    // followed-by-immediate-two-streams.md: "an event on the right that starts between the two prevents the match, but
    // an event on the left does not."
    [TestMethod]
    public void FollowedByImmediateTwoStreamsCountsOnlyTheRightStream()
    {
        Assert.AreEqual("[3,4)a:1+3", ResultLifetimes(Operators.Collect(LeftAThenRightA(In(Tick(1, "a", 1), Tick(2, "c", 2)), In(Tick(3, "a", 3)), 5))));
        Assert.AreEqual("", ResultLifetimes(Operators.Collect(LeftAThenRightA(In(Tick(1, "a", 1)), In(Tick(2, "c", 2), Tick(3, "a", 3)), 5))));
    }

    // followed-by-immediate-two-streams.md: "a negative value sets no time limit."
    [TestMethod]
    public void FollowedByImmediateTwoStreamsWithANegativeDuration() =>
        Assert.AreEqual("[15,16)a:1+2", ResultLifetimes(Operators.Collect(LeftAThenRightA(In(I(1, 20, "a", 1)), In(Tick(15, "a", 2)), -1))));

    static IPattern<Empty, Ev, int, bool> AThenBAdding(IAbstractPatternRoot<Empty, Ev, int, bool> p) => p
        .SingleElement(e => e.Key == "a", (e, r) => r + e.Value)
        .SingleElement(e => e.Key == "b", (e, r) => r + e.Value);

    // define-pattern.md: "source.Detect(100, p => ..., maxDuration: 4) gives the same result, and so does
    // DefinePattern(100).Detect(p => ..., maxDuration: 4)."
    [TestMethod]
    public void DefinePatternOtherForms()
    {
        Assert.AreEqual("Interval[2,5)103 Interval[7,8)107", Show(Operators.Collect(Ticks().Detect(100, p => AThenBAdding(p), maxDuration: 4))));
        Assert.AreEqual("Interval[2,5)103 Interval[7,8)107", Show(Operators.Collect(Ticks().DefinePattern(100).Detect(p => AThenBAdding(p), maxDuration: 4))));
    }

    // define-pattern.md: "a step without one leaves the register unchanged" and "With no argument, DefinePattern() has
    // no register, and each match is reported as Empty".
    [TestMethod]
    public void DefinePatternWithoutAnAggregatorOrADefault()
    {
        Assert.AreEqual("Interval[2,5)102 Interval[7,8)104", Show(Operators.Collect(Ticks().DefinePattern(100)
            .SingleElement(e => e.Key == "a").SingleElement(e => e.Key == "b", (e, r) => r + e.Value).Detect(maxDuration: 4))));
        Assert.AreEqual("Interval[2,5)match Interval[7,8)match", Show(Operators.Collect(Ticks().DefinePattern()
            .SingleElement(e => e.Key == "a").SingleElement(e => e.Key == "b").Detect(maxDuration: 4))));
    }

    // define-pattern.md: "DefinePattern(defaultRegister, defaultAccumulator) also sets the accumulator with which each
    // multi-element step starts." The step adds each event's value to an accumulator that starts at 10, and copies it
    // to the register.
    [TestMethod]
    public void DefinePatternSetsTheDefaultAccumulator() =>
        Assert.AreEqual("Interval[1,11)11 Interval[2,12)12 Interval[4,14)13 Interval[7,17)14 Interval[9,19)15",
            Show(Operators.Collect(Ticks().DefinePattern(0, 10)
                .MultiElement(null, (t, p, r, a) => a + p.Value, null, (t, a, r) => true, (t, a, r) => a, null).Detect(maxDuration: 10))));

    // define-pattern.md: "Without maxDuration, Detect takes the duration from a stream that Trill knows has a constant
    // event duration, such as the result of AlterEventDuration(4). On any other stream it throws
    // InvalidOperationException, even when its events happen to have the same length". Ticks' events all last one tick.
    [TestMethod]
    public void DefinePatternDetectWithoutAMaxDuration()
    {
        Assert.AreEqual("Interval[2,5)103 Interval[7,8)107",
            Show(Operators.Collect(Ticks().AlterEventDuration(4).DefinePattern(100).Detect(p => AThenBAdding(p)))));
        Assert.ThrowsExactly<InvalidOperationException>(() => Ticks().DefinePattern(100).Detect(p => AThenBAdding(p)));
    }

    // The output events, or "throws" with the exception's type and the first sentence of its message.
    static string Outcome(Func<List<EventDto>> run)
    {
        try
        {
            return Show(run());
        }
        catch (Exception e)
        {
            while (e.InnerException != null && (e is System.Reflection.TargetInvocationException || e is AggregateException)) e = e.InnerException;
            var end = e.Message.IndexOf(". ", StringComparison.Ordinal);
            return $"throws {e.GetType().Name}: {(end < 0 ? e.Message : e.Message[..(end + 1)])}";
        }
    }

    // Runs each query in row mode, then in columnar mode, and returns both outcomes.
    static string ByMode(Func<List<EventDto>> run)
    {
        var forced = Config.ForceRowBasedExecution;
        try
        {
            Config.ForceRowBasedExecution = true;
            var row = Outcome(run);
            Config.ForceRowBasedExecution = false;
            return $"row: {row} | columnar: {Outcome(run)}";
        }
        finally
        {
            Config.ForceRowBasedExecution = forced;
        }
    }

    // a:1 at 1, a null payload at 2 and b:2 at 3, as points. The Union keeps the next operator out of the ingress.
    static IStreamable<Empty, Ev> WithANullPayload() =>
        new[] { new Ev { Key = "a", Value = 1 }, null, new Ev { Key = "b", Value = 2 } }
            .Select((p, i) => StreamEvent.CreatePoint(i + 1, p)).ToObservable().ToStreamable()
            .Union(Array.Empty<StreamEvent<Ev>>().ToObservable().ToStreamable());

    // where.md: in columnar mode, a predicate that reads a member of a null payload doesn't throw as in row mode; it
    // reads the column and may keep the event (#179). Checking for null first gives the same events in both modes.
    [TestMethod]
    [DoNotParallelize]
    public void WhereMemberReadOnANullPayloadByMode()
    {
        Assert.AreEqual($"row: {NullThrows} | columnar: Interval[1,2)a:1 Interval[2,3)",
            ByMode(() => Operators.Collect(WithANullPayload().Where(e => e.Value < 2))));
        Assert.AreEqual("row: Interval[1,2)a:1 | columnar: Interval[1,2)a:1",
            ByMode(() => Operators.Collect(WithANullPayload().Where(e => e != null && e.Value < 2))));
    }

    const string NullThrows = "throws NullReferenceException: Object reference not set to an instance of an object.";

    // where.md: a predicate that calls a method on a null payload throws in both modes.
    [TestMethod]
    [DoNotParallelize]
    public void WhereMethodCallOnANullPayloadThrowsInBothModes() =>
        Assert.AreEqual($"row: {NullThrows} | columnar: {NullThrows}",
            ByMode(() => Operators.Collect(WithANullPayload().Where(e => e.ToString().Length > 0))));

    // select-many.md: the same member read in a SelectMany selector reads the column in columnar mode (#179); a null
    // check gives the same events in both modes, and a method call throws in both.
    [TestMethod]
    [DoNotParallelize]
    public void SelectManyMemberReadOnANullPayloadByMode()
    {
        Assert.AreEqual($"row: {NullThrows} | columnar: Interval[1,2)1 Interval[2,3)0 Interval[3,4)2",
            ByMode(() => Operators.Collect(WithANullPayload().SelectMany(e => Enumerable.Repeat(e.Value, 1)))));
        Assert.AreEqual("row: Interval[1,2)1 Interval[3,4)2 | columnar: Interval[1,2)1 Interval[3,4)2",
            ByMode(() => Operators.Collect(WithANullPayload().SelectMany(e => e == null ? Enumerable.Empty<int>() : Enumerable.Repeat(e.Value, 1)))));
        Assert.AreEqual($"row: {NullThrows} | columnar: {NullThrows}",
            ByMode(() => Operators.Collect(WithANullPayload().SelectMany(e => Enumerable.Repeat(e.ToString().Length, 1)))));
    }

    static IStreamable<Empty, T> One<T>(StreamEvent<T> e) => new[] { e }.ToObservable().ToStreamable();

    // alter-event-duration.md (#267): with a very large d, fused (directly after ToStreamable()) and unfused (after a
    // Union) can differ; when start + d overflows long, both emit a punctuation or an end edge.
    [TestMethod]
    [DoNotParallelize]
    public void AlterEventDurationVeryLargeDurationsByPath()
    {
        var inf = StreamEvent.InfinitySyncTime;
        static IStreamable<Empty, Ev> Input() => new[]
        {
            StreamEvent.CreateInterval(100, 200, new Ev { Key = "a", Value = 7 }), StreamEvent.CreatePunctuation<Ev>(1000),
        }.ToObservable().ToStreamable();
        static string Run(long d, bool fused) => ByMode(() => AllEvents((fused
            ? Input()
            : Input().Union(new[] { StreamEvent.CreatePunctuation<Ev>(1000) }.ToObservable().ToStreamable())).AlterEventDuration(d)));
        Assert.AreEqual("row: Start[100,inf)a:7 Punctuation[1000,inf) Punctuation[3155378975999999999,inf) | columnar: Start[100,inf)a:7 Punctuation[1000,inf) Punctuation[3155378975999999999,inf)", Run(inf, fused: true), "fused, d = inf");
        Assert.AreEqual("row: Start[100,inf)a:7 Punctuation[1000,inf) Punctuation[3155378975999999999,inf) | columnar: Start[100,inf)a:7 Punctuation[1000,inf) Punctuation[3155378975999999999,inf)", Run(inf, fused: false), "unfused, d = inf");
        Assert.AreEqual("row: Start[100,inf)a:7 Punctuation[1000,inf) Punctuation[3155378975999999999,inf) | columnar: Start[100,inf)a:7 Punctuation[1000,inf) Punctuation[3155378975999999999,inf)", Run(inf - 100, fused: true), "fused, d = inf - 100");
        Assert.AreEqual("row: throws ArgumentOutOfRangeException: Specified argument was out of the range of valid values. | columnar: throws ArgumentOutOfRangeException: Specified argument was out of the range of valid values.", Run(inf - 100, fused: false), "unfused, d = inf - 100");
        Assert.AreEqual("row: Interval[100,3155378976000000000)a:7 Punctuation[1000,inf) Punctuation[3155378975999999999,inf) | columnar: Interval[100,3155378976000000000)a:7 Punctuation[1000,inf) Punctuation[3155378975999999999,inf)", Run(inf - 99, fused: true), "fused, d = inf - 99");
        Assert.AreEqual("row: throws ArgumentOutOfRangeException: Specified argument was out of the range of valid values. | columnar: throws ArgumentOutOfRangeException: Specified argument was out of the range of valid values.", Run(inf - 99, fused: false), "unfused, d = inf - 99");
        Assert.AreEqual("row: Punctuation[100,inf) Punctuation[1000,inf) Punctuation[3155378975999999999,inf) | columnar: Punctuation[100,inf) Punctuation[1000,inf) Punctuation[3155378975999999999,inf)", Run(long.MaxValue - 99, fused: true), "fused, d = long.MaxValue - 99");
        Assert.AreEqual("row: Punctuation[100,inf) Punctuation[1000,inf) Punctuation[3155378975999999999,inf) | columnar: Punctuation[100,inf) Punctuation[1000,inf) Punctuation[3155378975999999999,inf)", Run(long.MaxValue - 99, fused: false), "unfused, d = long.MaxValue - 99");
        Assert.AreEqual("row: End[100,-9223372036854775709)null (not data) Punctuation[1000,inf) Punctuation[3155378975999999999,inf) | columnar: End[100,-9223372036854775709)null (not data) Punctuation[1000,inf) Punctuation[3155378975999999999,inf)", Run(long.MaxValue, fused: true), "fused, d = long.MaxValue");
        Assert.AreEqual("row: End[100,-9223372036854775709)null (not data) Punctuation[1000,inf) Punctuation[3155378975999999999,inf) | columnar: End[100,-9223372036854775709)null (not data) Punctuation[1000,inf) Punctuation[3155378975999999999,inf)", Run(long.MaxValue, fused: false), "unfused, d = long.MaxValue");
    }

    // Every event, punctuations and events that are not data (IsData false) included.
    static List<EventDto> AllEvents(IStreamable<Empty, Ev> query)
    {
        var list = new List<EventDto>();
        query.ToStreamEventObservable().ForEachAsync(e => list.Add(e.Kind == StreamEventKind.Punctuation
            ? new EventDto("Punctuation", e.StartTime, null, null, "")
            : new EventDto(e.Kind.ToString(), e.StartTime, e.EndTime == StreamEvent.InfinitySyncTime ? null : e.EndTime,
                e.Payload?.Key, (e.Payload?.Value.ToString() ?? "null") + (e.IsData ? "" : " (not data)")))).Wait();
        return list;
    }

    // a:1 over [1,7) and b:2 over [4,9), as start and end edges; each end edge carries its start edge's object.
    static IStreamable<Empty, T> Edges<T>(Func<string, int, T> make)
    {
        var a = make("a", 1);
        var b = make("b", 2);
        return new[] { StreamEvent.CreateStart(1, a), StreamEvent.CreateStart(4, b), StreamEvent.CreateEnd(7, 1, a), StreamEvent.CreateEnd(9, 4, b) }
            .ToObservable().ToStreamable();
    }

    static Ev MakeEv(string key, int value) => new() { Key = key, Value = value };

    static ValueEv MakeValueEv(string key, int value) => new() { Key = key, Value = value };

    static EquatableEv MakeEquatableEv(string key, int value) => new() { Key = key, Value = value };

    // join.md: on start and end edges, Ev, a class with no Equals of its own, compares by its members, so columnar mode
    // gives row mode's rows (#196), as a payload type whose Equals compares values does.
    [TestMethod]
    [DoNotParallelize]
    public void JoinOnEdgesByPayloadEquality()
    {
        const string rows = "Start[1,inf)7 Start[4,inf)7 End[1,7)7 End[4,9)7";
        IStreamable<Empty, int> Query<T>(Func<string, int, T> make) => Edges(make).Join(One(StreamEvent.CreateInterval(0, 20, 7)), (l, r) => r);
        Assert.AreEqual($"row: {rows} | columnar: {rows}", ByMode(() => Operators.Collect(Query(MakeEv))));
        Assert.AreEqual($"row: {rows} | columnar: {rows}", ByMode(() => Operators.Collect(Query(MakeValueEv))));
        Assert.AreEqual($"row: {rows} | columnar: {rows}", ByMode(() => Operators.Collect(Query(MakeEquatableEv))));
    }

    // left-outer-join.md: the same, through the Join and the WhereNotExists that LeftOuterJoin is made of.
    [TestMethod]
    [DoNotParallelize]
    public void LeftOuterJoinOnEdgesByPayloadEquality()
    {
        const string rows = "Start[1,inf)-1 Start[4,inf)-1 End[4,5)-1 End[1,5)-1 Start[5,inf)7 Start[5,inf)7 End[5,7)7 End[5,9)7";
        IStreamable<Empty, int> Query<T>(Func<string, int, T> make) =>
            Edges(make).LeftOuterJoin(One(StreamEvent.CreateInterval(5, 20, 7)), l => 0, r => 0, l => -1, (l, r) => r);
        Assert.AreEqual($"row: {rows} | columnar: {rows}", ByMode(() => Operators.Collect(Query(MakeEv))));
        Assert.AreEqual($"row: {rows} | columnar: {rows}", ByMode(() => Operators.Collect(Query(MakeValueEv))));
        Assert.AreEqual($"row: {rows} | columnar: {rows}", ByMode(() => Operators.Collect(Query(MakeEquatableEv))));
    }

    // where-not-exists.md: the same as join.md.
    [TestMethod]
    [DoNotParallelize]
    public void WhereNotExistsOnEdgesByPayloadEquality()
    {
        const string rows = "Start[1,inf)a:1 Start[4,inf)b:2 End[4,5)b:2 End[1,5)a:1 Start[6,inf)b:2 Start[6,inf)a:1 End[6,7)a:1 End[6,9)b:2";
        IStreamable<Empty, T> Query<T>(Func<string, int, T> make) => Edges(make).WhereNotExists(One(StreamEvent.CreatePoint(5, 0)));
        Assert.AreEqual($"row: {rows} | columnar: {rows}", ByMode(() => Operators.Collect(Query(MakeEv))));
        Assert.AreEqual($"row: {rows} | columnar: {rows}", ByMode(() => Operators.Collect(Query(MakeValueEv))));
        Assert.AreEqual($"row: {rows} | columnar: {rows}", ByMode(() => Operators.Collect(Query(MakeEquatableEv))));
    }

    // full-outer-join.md: the same, through the Join and the two WhereNotExists that FullOuterJoin is made of.
    [TestMethod]
    [DoNotParallelize]
    public void FullOuterJoinOnEdgesByPayloadEquality()
    {
        const string rows = "Start[1,inf)-1 Start[4,inf)-1 End[4,5)-1 End[1,5)-1 Start[5,inf)7 Start[5,inf)7 End[5,7)7 End[5,9)7 Interval[9,20)-2";
        IStreamable<Empty, int> Query<T>(Func<string, int, T> make) =>
            Edges(make).FullOuterJoin(One(StreamEvent.CreateInterval(5, 20, 7)), l => 0, r => 0, l => -1, r => -2, (l, r) => r);
        Assert.AreEqual($"row: {rows} | columnar: {rows}", ByMode(() => Operators.Collect(Query(MakeEv))));
        Assert.AreEqual($"row: {rows} | columnar: {rows}", ByMode(() => Operators.Collect(Query(MakeValueEv))));
        Assert.AreEqual($"row: {rows} | columnar: {rows}", ByMode(() => Operators.Collect(Query(MakeEquatableEv))));
    }

    static LinkedEv MakeLinkedEv(string key, int value) => new() { Key = key, Value = value };

    // full-outer-join.md: with a payload class whose column members can hold the class again, which compares
    // references, on start and end edges, columnar mode throws InvalidOperationException where row mode gives the
    // events (#196).
    [TestMethod]
    [DoNotParallelize]
    public void FullOuterJoinOnEdgesOfAClassThatComparesReferences() =>
        Assert.AreEqual("row: Start[1,inf)-1 Start[4,inf)-1 End[4,5)-1 End[1,5)-1 Start[5,inf)7 Start[5,inf)7 End[5,7)7 End[5,9)7 Interval[9,20)-2"
            + " | columnar: throws InvalidOperationException: WhereNotExists cannot tell whether an end edge of payload type 'TrillDocs.Tests.LinkedEv'"
            + " ended a start edge with the same start time and key, and its output depends on it.",
            ByMode(() => Operators.Collect(
                Edges(MakeLinkedEv).FullOuterJoin(One(StreamEvent.CreateInterval(5, 20, 7)), l => 0, r => 0, l => -1, r => -2, (l, r) => r))));

    // full-outer-join.md: with a payload comparer that the caller sets and that compares references, on start and end
    // edges, a columnar FullOuterJoin falls back to row mode and throws where its output depends on whether an end edge
    // ended a start edge (#261). A comparer that compares values, and one that reads only fields, give row mode's events.
    [TestMethod]
    [DoNotParallelize]
    public void FullOuterJoinWithACallersReferenceComparerOnEdgesThrows()
    {
        IStreamable<Empty, int> Query(IEqualityComparerExpression<Ev> c)
        {
            var (l, r) = EdgesWith(c);
            return l.FullOuterJoin(r, a => 0, b => 0, a => a.Value * 10, b => 100 + b.Value, (a, b) => a.Value * 10 + b.Value);
        }
        const string rows = "Start[1,inf)10 Start[4,inf)20 End[4,5)20 End[1,5)10 Start[5,inf)23 Start[5,inf)13 End[5,7)13 Start[8,inf)20 End[5,8)23 End[8,9)20";
        Assert.AreEqual($"row: {rows} | columnar: throws InvalidOperationException: WhereNotExists cannot tell whether an end edge of payload type 'TrillDocs.Ev' ended a start edge with the same start time and key, and its output depends on it.",
            ByMode(() => Operators.Collect(Query(CallersByReference()))));
        Assert.AreEqual($"row: {rows} | columnar: {rows}", ByMode(() => Operators.Collect(Query(CallersByValue()))));
        Assert.AreEqual($"row: {rows} | columnar: {rows}", ByMode(() => Operators.Collect(Query(CallersByFields()))));
        Assert.IsTrue(FallbacksInColumnarMode(() => Operators.Collect(Query(CallersByReference()))) > 0, "no fallback reported");
    }

    // A payload comparer that the caller sets and that uses the payload itself: by reference, or by value.
    static IEqualityComparerExpression<Ev> CallersByReference() =>
        new EqualityComparerExpression<Ev>((x, y) => ReferenceEquals(x, y), x => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(x));

    static IEqualityComparerExpression<Ev> CallersByValue() =>
        new EqualityComparerExpression<Ev>((x, y) => SameEvValues(x, y), x => EvValueHash(x));

    // The remedy: a comparer whose expressions read only the payload's fields.
    static IEqualityComparerExpression<Ev> CallersByFields() =>
        new EqualityComparerExpression<Ev>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value);

    // Runs a query in columnar mode and returns how many fallbacks to row mode Trill reported, whatever the query does.
    static int FallbacksInColumnarMode(Func<object> run)
    {
        var reports = new List<RowModeReport>();
        var forced = Config.ForceRowBasedExecution;
        var reporter = Config.RowModeReporter;
        try
        {
            Config.RowModeReporter = reports.Add;
            Config.ForceRowBasedExecution = false;
            run();
        }
        catch (InvalidOperationException)
        {
        }
        finally
        {
            Config.RowModeReporter = reporter;
            Config.ForceRowBasedExecution = forced;
        }

        return reports.Count;
    }

    static bool SameEvValues(Ev x, Ev y) => x is null ? y is null : y is not null && x.Key == y.Key && x.Value == y.Value;

    static int EvValueHash(Ev x) => x is null ? 0 : HashCode.Combine(x.Key, x.Value);

    // a:1 over [1,7) and b:2 over [4,9) on the left, r:3 over [5,8) on the right, all as start and end edges, with the
    // caller's comparer set on both inputs.
    static (IStreamable<Empty, Ev> Left, IStreamable<Empty, Ev> Right) EdgesWith(IEqualityComparerExpression<Ev> comparer) =>
        EdgesWith(comparer, comparer);

    // The same, with one comparer on the left input and another on the right.
    static (IStreamable<Empty, Ev> Left, IStreamable<Empty, Ev> Right) EdgesWith(
        IEqualityComparerExpression<Ev> leftComparer, IEqualityComparerExpression<Ev> rightComparer)
    {
        var r = new Ev { Key = "r", Value = 3 };
        var right = new[] { StreamEvent.CreateStart(5, r), StreamEvent.CreateEnd(8, 5, r) }.ToObservable().ToStreamable();
        return (Edges(MakeEv).SetProperty().PayloadEqualityComparer(leftComparer), right.SetProperty().PayloadEqualityComparer(rightComparer));
    }

    // join.md, where-not-exists.md, left-outer-join.md and equality.md: with a payload comparer that the caller sets and
    // that compares references, on start and end edges, a columnar Join falls back to row mode and throws where its
    // output depends on whether an end edge ended a start edge (#261). A comparer that compares values gives row mode's
    // events.
    [TestMethod]
    [DoNotParallelize]
    public void JoinWithACallersReferenceComparerOnEdgesThrows()
    {
        IStreamable<Empty, int> Query(IEqualityComparerExpression<Ev> c) { var (l, r) = EdgesWith(c); return l.Join(r, a => 0, b => 0, (a, b) => a.Value * 10 + b.Value); }
        Assert.AreEqual("row: Start[5,inf)23 Start[5,inf)13 End[5,7)13 End[5,8)23 | columnar: throws InvalidOperationException: Join cannot tell whether an end edge of payload type 'TrillDocs.Ev' ended a start edge with the same start time and key, and its output depends on it.",
            ByMode(() => Operators.Collect(Query(CallersByReference()))));
        Assert.AreEqual("row: Start[5,inf)23 Start[5,inf)13 End[5,7)13 End[5,8)23 | columnar: Start[5,inf)23 Start[5,inf)13 End[5,7)13 End[5,8)23",
            ByMode(() => Operators.Collect(Query(CallersByValue()))));
        Assert.AreEqual("row: Start[5,inf)23 Start[5,inf)13 End[5,7)13 End[5,8)23 | columnar: Start[5,inf)23 Start[5,inf)13 End[5,7)13 End[5,8)23",
            ByMode(() => Operators.Collect(Query(CallersByFields()))));
        Assert.IsTrue(FallbacksInColumnarMode(() => Operators.Collect(Query(CallersByReference()))) > 0, "no fallback reported");
    }

    [TestMethod]
    [DoNotParallelize]
    public void WhereNotExistsWithACallersReferenceComparerOnEdgesThrows()
    {
        IStreamable<Empty, int> Query(IEqualityComparerExpression<Ev> c) => Query2(c, c);
        IStreamable<Empty, int> Query2(IEqualityComparerExpression<Ev> left, IEqualityComparerExpression<Ev> right)
        {
            var (l, r) = EdgesWith(left, right);
            return l.WhereNotExists(r, a => 0, b => 0).Select(a => a.Value);
        }

        // The page names the left input: the reference comparer on the left input alone, and on the right input alone.
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[8,inf)2 End[8,9)2 | columnar: throws InvalidOperationException: WhereNotExists cannot tell whether an end edge of payload type 'TrillDocs.Ev' ended a start edge with the same start time and key, and its output depends on it.",
            ByMode(() => Operators.Collect(Query2(CallersByReference(), CallersByFields()))));
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[8,inf)2 End[8,9)2 | columnar: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[8,inf)2 End[8,9)2",
            ByMode(() => Operators.Collect(Query2(CallersByFields(), CallersByReference()))));
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[8,inf)2 End[8,9)2 | columnar: throws InvalidOperationException: WhereNotExists cannot tell whether an end edge of payload type 'TrillDocs.Ev' ended a start edge with the same start time and key, and its output depends on it.",
            ByMode(() => Operators.Collect(Query(CallersByReference()))));
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[8,inf)2 End[8,9)2 | columnar: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[8,inf)2 End[8,9)2",
            ByMode(() => Operators.Collect(Query(CallersByValue()))));
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[8,inf)2 End[8,9)2 | columnar: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[8,inf)2 End[8,9)2",
            ByMode(() => Operators.Collect(Query(CallersByFields()))));
        Assert.IsTrue(FallbacksInColumnarMode(() => Operators.Collect(Query(CallersByReference()))) > 0, "no fallback reported");
    }

    [TestMethod]
    [DoNotParallelize]
    public void LeftOuterJoinWithACallersReferenceComparerOnEdgesThrows()
    {
        IStreamable<Empty, int> Query(IEqualityComparerExpression<Ev> c) { var (l, r) = EdgesWith(c); return l.LeftOuterJoin(r, a => 0, b => 0, a => a.Value * 10, (a, b) => a.Value * 10 + b.Value); }
        Assert.AreEqual("row: Start[1,inf)10 Start[4,inf)20 End[4,5)20 End[1,5)10 Start[5,inf)23 Start[5,inf)13 End[5,7)13 Start[8,inf)20 End[5,8)23 End[8,9)20 | columnar: throws InvalidOperationException: WhereNotExists cannot tell whether an end edge of payload type 'TrillDocs.Ev' ended a start edge with the same start time and key, and its output depends on it.",
            ByMode(() => Operators.Collect(Query(CallersByReference()))));
        Assert.AreEqual("row: Start[1,inf)10 Start[4,inf)20 End[4,5)20 End[1,5)10 Start[5,inf)23 Start[5,inf)13 End[5,7)13 Start[8,inf)20 End[5,8)23 End[8,9)20 | columnar: Start[1,inf)10 Start[4,inf)20 End[4,5)20 End[1,5)10 Start[5,inf)23 Start[5,inf)13 End[5,7)13 Start[8,inf)20 End[5,8)23 End[8,9)20",
            ByMode(() => Operators.Collect(Query(CallersByValue()))));
        Assert.AreEqual("row: Start[1,inf)10 Start[4,inf)20 End[4,5)20 End[1,5)10 Start[5,inf)23 Start[5,inf)13 End[5,7)13 Start[8,inf)20 End[5,8)23 End[8,9)20 | columnar: Start[1,inf)10 Start[4,inf)20 End[4,5)20 End[1,5)10 Start[5,inf)23 Start[5,inf)13 End[5,7)13 Start[8,inf)20 End[5,8)23 End[8,9)20",
            ByMode(() => Operators.Collect(Query(CallersByFields()))));
        Assert.IsTrue(FallbacksInColumnarMode(() => Operators.Collect(Query(CallersByReference()))) > 0, "no fallback reported");
    }

    // Join, WhereNotExists and ClipEventDuration of a:1 and b:2 on start and end edges (Edges) against one right event,
    // and Clip of the same two payloads on a left input that Trill knows holds only start edges.
    static IStreamable<Empty, int> JoinOnEdges<T>(Func<string, int, T> make, Func<T, int> value) =>
        Edges(make).Join(One(StreamEvent.CreateInterval(5, 20, 7)), a => 0, b => 0, (a, b) => value(a) * 10 + b);

    static IStreamable<Empty, int> WhereNotExistsOnEdges<T>(Func<string, int, T> make, Func<T, int> value) =>
        Edges(make).WhereNotExists(One(StreamEvent.CreatePoint(5, 0)), a => 0, b => 0).Select(a => value(a));

    static IStreamable<Empty, int> ClipOnEdges<T>(Func<string, int, T> make, Func<T, int> value) =>
        Edges(make).ClipEventDuration(One(StreamEvent.CreatePoint(5, 0)), a => 0, b => 0).Select(a => value(a));

    static IStreamable<Empty, int> ClipOnKnownStartEdges<T>(Func<string, int, T> make, Func<T, int> value) =>
        KnownStartEdges(make).ClipEventDuration(One(StreamEvent.CreatePoint(5, 0)), a => 0, b => 0).Select(a => value(a));

    // a:1 from 1 and b:2 from 4 as start edges, after AlterEventDuration(StreamEvent.InfinitySyncTime), so Trill knows
    // the stream holds only start edges.
    static IStreamable<Empty, T> KnownStartEdges<T>(Func<string, int, T> make) =>
        new[] { StreamEvent.CreateInterval(1, 7, make("a", 1)), StreamEvent.CreateInterval(4, 9, make("b", 2)) }
            .ToObservable().ToStreamable().AlterEventDuration(StreamEvent.InfinitySyncTime);

    // equality.md: on a left input that Trill knows holds only start edges, when fallback is allowed, a columnar
    // ClipEventDuration does not refuse a payload comparer set by the caller that uses the payload itself, whether it
    // compares values or references: it falls back to row mode and gives row mode's events (#261). On start and end
    // edges it refuses both (ClipRefusesACallersComparerThatUsesThePayload).
    [TestMethod]
    [DoNotParallelize]
    public void ClipOnALeftInputKnownToHoldOnlyStartEdgesFallsBackWithACallersComparer()
    {
        IStreamable<Empty, int> Query(IEqualityComparerExpression<Ev> c) =>
            KnownStartEdges(MakeEv).SetProperty().PayloadEqualityComparer(c).ClipEventDuration(EdgesWith(CallersByFields()).Right, a => 0, b => 0).Select(a => a.Value);
        Assert.AreEqual("built", BuiltInColumnarMode(() => Query(CallersByValue())));
        Assert.AreEqual("built", BuiltInColumnarMode(() => Query(CallersByReference())));
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 | columnar: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1", ByMode(() => Operators.Collect(Query(CallersByValue()))));
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 | columnar: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1", ByMode(() => Operators.Collect(Query(CallersByReference()))));
        Assert.IsTrue(FallbacksInColumnarMode(() => Operators.Collect(Query(CallersByValue()))) > 0, "no fallback reported");
        Assert.IsTrue(FallbacksInColumnarMode(() => Operators.Collect(Query(CallersByReference()))) > 0, "no fallback reported");
    }

    // equality.md: a payload type that is its own IEqualityComparerExpression<T> gives the payload comparer. On start and end edges, if it compares references, a columnar Join and WhereNotExists
    // fall back to row mode and throw (#261), and Clip refuses it while the query is built, as it refuses one that
    // compares values; on a left input that Trill knows holds only start edges, Clip falls back and gives row mode's
    // events. One that compares values gives row mode's events in Join and WhereNotExists, and so does a comparer set
    // on the input whose expressions read only fields.
    [TestMethod]
    [DoNotParallelize]
    public void APayloadTypeThatIsItsOwnComparerExpressionByMode()
    {
        SelfComparedEv Make(string k, int v) => new() { Key = k, Value = v };
        SelfValueComparedEv MakeValue(string k, int v) => new() { Key = k, Value = v };
        Assert.AreEqual("row: Start[5,inf)27 Start[5,inf)17 End[5,7)17 End[5,9)27 | columnar: throws InvalidOperationException: Join cannot tell whether an end edge of payload type 'TrillDocs.Tests.SelfComparedEv' ended a start edge with the same start time and key, and its output depends on it.",
            ByMode(() => Operators.Collect(JoinOnEdges(Make, a => a.Value))));
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[6,inf)2 Start[6,inf)1 End[6,7)1 End[6,9)2 | columnar: throws InvalidOperationException: WhereNotExists cannot tell whether an end edge of payload type 'TrillDocs.Tests.SelfComparedEv' ended a start edge with the same start time and key, and its output depends on it.",
            ByMode(() => Operators.Collect(WhereNotExistsOnEdges(Make, a => a.Value))));
        Assert.IsTrue(FallbacksInColumnarMode(() => Operators.Collect(JoinOnEdges(Make, a => a.Value))) > 0, "no fallback reported");
        StringAssert.StartsWith(BuiltInColumnarMode(() => ClipOnEdges(Make, a => a.Value)),
            "Type of payload, 'TrillDocs.Tests.SelfComparedEv', to Clip does not have a valid equality operator for columnar mode.");
        StringAssert.StartsWith(BuiltInColumnarMode(() => ClipOnEdges(MakeValue, a => a.Value)),
            "Type of payload, 'TrillDocs.Tests.SelfValueComparedEv', to Clip does not have a valid equality operator for columnar mode.");
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 | columnar: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1", ByMode(() => Operators.Collect(ClipOnKnownStartEdges(Make, a => a.Value))));
        Assert.AreEqual("row: Start[5,inf)27 Start[5,inf)17 End[5,7)17 End[5,9)27 | columnar: Start[5,inf)27 Start[5,inf)17 End[5,7)17 End[5,9)27", ByMode(() => Operators.Collect(JoinOnEdges(MakeValue, a => a.Value))));
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[6,inf)2 Start[6,inf)1 End[6,7)1 End[6,9)2 | columnar: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[6,inf)2 Start[6,inf)1 End[6,7)1 End[6,9)2", ByMode(() => Operators.Collect(WhereNotExistsOnEdges(MakeValue, a => a.Value))));
        var byFields = new EqualityComparerExpression<SelfComparedEv>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value);
        Assert.AreEqual("row: Start[5,inf)27 Start[5,inf)17 End[5,7)17 End[5,9)27 | columnar: Start[5,inf)27 Start[5,inf)17 End[5,7)17 End[5,9)27",
            ByMode(() => Operators.Collect(Edges(Make).SetProperty().PayloadEqualityComparer(byFields)
                .Join(One(StreamEvent.CreateInterval(5, 20, 7)), a => 0, b => 0, (a, b) => a.Value * 10 + b))));
    }

    // equality.md: for a payload type that is its own IEqualityComparer<T>, Trill's default comparer calls it. On start and end edges, if it compares references, a columnar Join and WhereNotExists
    // fall back to row mode and throw (#261), and Clip refuses it while the query is built, as it refuses one that
    // compares values; on a left input that Trill knows holds only start edges, Clip falls back and gives row mode's
    // events. One that compares values gives row mode's events in Join and WhereNotExists, and so does a comparer set
    // on the input whose expressions read only fields.
    [TestMethod]
    [DoNotParallelize]
    public void APayloadTypeThatIsItsOwnEqualityComparerByMode()
    {
        SelfEqualityEv Make(string k, int v) => new() { Key = k, Value = v };
        SelfValueEqualityEv MakeValue(string k, int v) => new() { Key = k, Value = v };
        Assert.AreEqual("row: Start[5,inf)27 Start[5,inf)17 End[5,7)17 End[5,9)27 | columnar: throws InvalidOperationException: Join cannot tell whether an end edge of payload type 'TrillDocs.Tests.SelfEqualityEv' ended a start edge with the same start time and key, and its output depends on it.",
            ByMode(() => Operators.Collect(JoinOnEdges(Make, a => a.Value))));
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[6,inf)2 Start[6,inf)1 End[6,7)1 End[6,9)2 | columnar: throws InvalidOperationException: WhereNotExists cannot tell whether an end edge of payload type 'TrillDocs.Tests.SelfEqualityEv' ended a start edge with the same start time and key, and its output depends on it.",
            ByMode(() => Operators.Collect(WhereNotExistsOnEdges(Make, a => a.Value))));
        Assert.IsTrue(FallbacksInColumnarMode(() => Operators.Collect(JoinOnEdges(Make, a => a.Value))) > 0, "no fallback reported");
        StringAssert.StartsWith(BuiltInColumnarMode(() => ClipOnEdges(Make, a => a.Value)),
            "Type of payload, 'TrillDocs.Tests.SelfEqualityEv', to Clip does not have a valid equality operator for columnar mode.");
        StringAssert.StartsWith(BuiltInColumnarMode(() => ClipOnEdges(MakeValue, a => a.Value)),
            "Type of payload, 'TrillDocs.Tests.SelfValueEqualityEv', to Clip does not have a valid equality operator for columnar mode.");
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 | columnar: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1", ByMode(() => Operators.Collect(ClipOnKnownStartEdges(Make, a => a.Value))));
        Assert.AreEqual("row: Start[5,inf)27 Start[5,inf)17 End[5,7)17 End[5,9)27 | columnar: Start[5,inf)27 Start[5,inf)17 End[5,7)17 End[5,9)27", ByMode(() => Operators.Collect(JoinOnEdges(MakeValue, a => a.Value))));
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[6,inf)2 Start[6,inf)1 End[6,7)1 End[6,9)2 | columnar: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[6,inf)2 Start[6,inf)1 End[6,7)1 End[6,9)2", ByMode(() => Operators.Collect(WhereNotExistsOnEdges(MakeValue, a => a.Value))));
        var byFields = new EqualityComparerExpression<SelfEqualityEv>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value);
        Assert.AreEqual("row: Start[5,inf)27 Start[5,inf)17 End[5,7)17 End[5,9)27 | columnar: Start[5,inf)27 Start[5,inf)17 End[5,7)17 End[5,9)27",
            ByMode(() => Operators.Collect(Edges(Make).SetProperty().PayloadEqualityComparer(byFields)
                .Join(One(StreamEvent.CreateInterval(5, 20, 7)), a => 0, b => 0, (a, b) => a.Value * 10 + b))));
    }

    [TestMethod]
    [DoNotParallelize]
    public void ClipRefusesACallersComparerThatUsesThePayload()
    {
        IStreamable<Empty, int> Query(IEqualityComparerExpression<Ev> c) { var (l, r) = EdgesWith(c); return l.ClipEventDuration(r, a => 0, b => 0).Select(a => a.Value); }
        // The refusal comes while the query is built, before anything is subscribed.
        StringAssert.StartsWith(BuiltInColumnarMode(() => Query(CallersByReference())), Refuses("Clip"));
        StringAssert.StartsWith(BuiltInColumnarMode(() => Query(CallersByValue())), Refuses("Clip"));
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 | columnar: throws InvalidOperationException: Type of payload, 'TrillDocs.Ev', to Clip does not have a valid equality operator for columnar mode.",
            ByMode(() => Operators.Collect(Query(CallersByReference()))));
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 | columnar: throws InvalidOperationException: Type of payload, 'TrillDocs.Ev', to Clip does not have a valid equality operator for columnar mode.",
            ByMode(() => Operators.Collect(Query(CallersByValue()))));
    }

    // clip-event-duration.md: after a Join that falls back to row mode, on start and end edges of Ev, which compares by
    // its members, columnar mode gives row mode's rows (#197), as a payload type whose Equals compares values does.
    // Here the Join falls back because columnar code cannot return the left payload (#133); its own comparer reads the
    // fields.
    [TestMethod]
    [DoNotParallelize]
    public void ClipAfterAFallbackOnEdgesByPayloadEquality()
    {
        IStreamable<Empty, T> Query<T>(Func<string, int, T> make, Expression<Func<T, T, bool>> same, Expression<Func<T, int>> hash) =>
            Edges(make).SetProperty().PayloadEqualityComparer(new EqualityComparerExpression<T>(same, hash))
                .Join(One(StreamEvent.CreateInterval(0, 20, 7)), (l, r) => l)
                .ClipEventDuration(One(StreamEvent.CreatePoint(8, 0)));
        const string rows = "Start[1,inf)a:1 Start[4,inf)b:2 End[1,7)a:1 End[4,8)b:2";
        Assert.AreEqual($"row: {rows} | columnar: {rows}",
            ByMode(() => Operators.Collect(Query(MakeEv, (x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value))));
        Assert.AreEqual($"row: {rows} | columnar: {rows}",
            ByMode(() => Operators.Collect(Query(MakeValueEv, (x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value))));
        Assert.AreEqual($"row: {rows} | columnar: {rows}",
            ByMode(() => Operators.Collect(Query(MakeEquatableEv, (x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value))));
    }

    // The diagrams' Left input: a:1 [1,5), b:2 [3,9), a:3 [6,8).
    static EventDto[] Left() => [I(1, 5), I(3, 9, "b", 2), I(6, 8, "a", 3)];

    // The diagrams' Right input: a:10 [2,4), b:20 [4,7), a:30 [10,12).
    static EventDto[] Right() => [I(2, 4, "a", 10), I(4, 7, "b", 20), I(10, 12, "a", 30)];

    // cache.md: Cache() runs this synchronous source at the call, stores every event by default, and replays twice
    // without subscribing to the source again.
    [TestMethod]
    [DoNotParallelize]
    public void CacheReplaysWithoutRunningTheQueryAgain()
    {
        const string all = "Interval[1,5)a:1 Interval[3,9)b:2 Interval[6,8)a:3";
        const string expected = $"at return: subscriptions 1, completed True; after: subscriptions 1; {all}; {all}";
        Assert.AreEqual($"row: {expected} | columnar: {expected}", ByMode(() =>
        {
            var subscriptions = 0;
            var completed = false;
            var source = Observable.Defer(() =>
            {
                subscriptions++;
                return Left().Select(e => StreamEvent.CreateInterval(e.Start, e.End.Value, new Ev { Key = e.Key, Value = int.Parse(e.Label) }))
                    .ToObservable().Do(_ => { }, () => completed = true);
            }).ToStreamable();
            var cache = source.Cache();
            var atReturn = $"at return: subscriptions {subscriptions}, completed {completed}";
            var first = Show(Operators.Collect(cache));
            var second = Show(Operators.Collect(cache));
            return [new EventDto("Interval", 0, 1, null, $"{atReturn}; after: subscriptions {subscriptions}; {first}; {second}")];
        }).Replace("Interval[0,1)", ""));
    }

    // cache.md: "returns only when the stream completes". The source sends its event and completes on another thread,
    // 100 ms after Cache() subscribes; Cache() must not return before that.
    [TestMethod]
    [DoNotParallelize]
    public void CacheWaitsForASourceThatCompletesLater()
    {
        const string expected = "completed True; Interval[1,2)a:1";
        Assert.AreEqual($"row: {expected} | columnar: {expected}", ByMode(() =>
        {
            var completed = false;
            var source = Observable.Create<StreamEvent<Ev>>(o =>
            {
                Task.Run(async () =>
                {
                    await Task.Delay(100);
                    o.OnNext(StreamEvent.CreateInterval(1, 2, new Ev { Key = "a", Value = 1 }));
                    completed = true;
                    o.OnCompleted();
                });
                return System.Reactive.Disposables.Disposable.Empty;
            }).ToStreamable();
            var cache = source.Cache();
            var atReturn = completed;
            return [new EventDto("Interval", 0, 1, null, $"completed {atReturn}; {Show(Operators.Collect(cache))}")];
        }).Replace("Interval[0,1)", ""));
    }

    // cache.md: "A punctuation does not count toward the limit." A punctuation after a:1 ends its batch, and Cache(2)
    // still keeps a:1 and b:2. Also "A limit at or above the number of events stores the same as `Cache()`": Cache(3)
    // and Cache(5) on the diagram's three events.
    [TestMethod]
    [DoNotParallelize]
    public void CacheLimitCountsOnlyEvents()
    {
        Assert.AreEqual("row: Interval[1,2)a:1 Interval[3,4)b:2 | columnar: Interval[1,2)a:1 Interval[3,4)b:2", ByMode(() => Operators.Collect(
            new[] { StreamEvent.CreateInterval(1, 2, new Ev { Key = "a", Value = 1 }), StreamEvent.CreatePunctuation<Ev>(2),
                    StreamEvent.CreateInterval(3, 4, new Ev { Key = "b", Value = 2 }), StreamEvent.CreateInterval(5, 6, new Ev { Key = "a", Value = 3 }) }
                .ToObservable().ToStreamable().Cache(2))));
        const string all = "Interval[1,5)a:1 Interval[3,9)b:2 Interval[6,8)a:3";
        foreach (var limit in new ulong[] { 0, 3, 5 })
            Assert.AreEqual($"row: {all} | columnar: {all}", ByMode(() => Operators.Collect(Operators.Ingress(Left()).Cache(limit))), $"Cache({limit})");
    }

    // cache.md: "coalesceEndEdges: true turns each start edge and its end edge into one interval event", and its note:
    // for Ev, with row mode not forced, the conversion runs in row mode, reports NotSupported and stores row mode's
    // intervals; with a payload comparer that reads the fields, nothing falls back.
    [TestMethod]
    [DoNotParallelize]
    public void CacheCoalescesEndEdgesIntoIntervals()
    {
        const string intervals = "Interval[1,7)a:1 Interval[4,9)b:2";
        Func<List<EventDto>> ev = () => Operators.Collect(Edges(MakeEv).Cache(coalesceEndEdges: true));
        Assert.AreEqual($"row: {intervals} | columnar: {intervals}", ByMode(ev));
        Assert.AreEqual(FallsBack("EndEdgeFreeOutputStreamable`2", "EndEdgeFreeOutputStreamable"), ReportsInColumnarMode(ev));
        Func<List<EventDto>> byFields = () => Operators.Collect(Edges(MakeEv).SetProperty().PayloadEqualityComparer(
            new EqualityComparerExpression<Ev>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value))
            .Cache(coalesceEndEdges: true));
        Assert.AreEqual($"row: {intervals} | columnar: {intervals}", ByMode(byFields));
        Assert.AreEqual("", ReportsInColumnarMode(byFields));
    }

    // The properties Cache(limit, inferProperties: true) reports, in both modes.
    static string CachedDuration<T>(Func<IStreamable<Empty, T>> input, ulong limit = 0) => ByMode(() =>
    {
        var p = input().Cache(limit, inferProperties: true).Properties;
        return [new EventDto("Interval", 0, 1, null, $"{p.IsConstantDuration} {p.ConstantDurationLength?.ToString() ?? "null"}")];
    }).Replace("Interval[0,1)", "");

    static IStreamable<Empty, Ev> OneTickEvents(OnCompletedPolicy policy) =>
        new[] { StreamEvent.CreateInterval(1, 2, new Ev { Key = "a", Value = 1 }), StreamEvent.CreateInterval(2, 3, new Ev { Key = "b", Value = 2 }) }
            .ToObservable().ToStreamable(onCompletedPolicy: policy);

    // cache.md: "If every stored event is an interval and all have the same length, the cache reports that constant
    // duration, and if every stored event is a start edge, the duration is StreamEvent.InfinitySyncTime. Otherwise, as
    // when the cache holds an end edge, intervals of different lengths or no events, the cache keeps the properties of
    // the stream it stores." The edges case is two events of length 1 written as start and end edges. The cut case is
    // one batch of one-tick intervals with a punctuation at 3, as the Union passes it on: Cache(3) stores the punctuation
    // as a punctuation (cache.md: "Everything else is stored as it arrives"), so it infers 1, as Cache() does.
    // OnCompletedPolicy.None flushes nothing, so its caches are empty: one input claims no constant duration, the other
    // claims 1 through AlterEventDuration(1).
    [TestMethod]
    [DoNotParallelize]
    public void CacheInferProperties()
    {
        Assert.AreEqual("row: True 1 | columnar: True 1", CachedDuration(() => OneTickEvents(OnCompletedPolicy.EndOfStream)));
        Assert.AreEqual("row: True 1 | columnar: True 1", CachedDuration(() => OneTickEvents(OnCompletedPolicy.Flush)));
        var infinite = $"True {StreamEvent.InfinitySyncTime}";
        Assert.AreEqual($"row: {infinite} | columnar: {infinite}", CachedDuration(() =>
            new[] { StreamEvent.CreateStart(1, new Ev { Key = "a", Value = 1 }), StreamEvent.CreateStart(2, new Ev { Key = "b", Value = 2 }) }
                .ToObservable().ToStreamable()));
        Assert.AreEqual("row: False null | columnar: False null", CachedDuration(() =>
            new[] { StreamEvent.CreateInterval(1, 2, new Ev { Key = "a", Value = 1 }), StreamEvent.CreateInterval(2, 4, new Ev { Key = "b", Value = 2 }) }
                .ToObservable().ToStreamable()));
        Assert.AreEqual("row: False null | columnar: False null", CachedDuration(() =>
            new[] { StreamEvent.CreateStart(1, new Ev { Key = "a", Value = 1 }), StreamEvent.CreateEnd(2, 1, new Ev { Key = "a", Value = 1 }),
                    StreamEvent.CreateStart(3, new Ev { Key = "b", Value = 2 }), StreamEvent.CreateEnd(4, 3, new Ev { Key = "b", Value = 2 }) }
                .ToObservable().ToStreamable()));
        Func<IStreamable<Empty, int>> punctuated = () => new[] { StreamEvent.CreateInterval(1, 2, 1), StreamEvent.CreateInterval(2, 3, 2),
                StreamEvent.CreatePunctuation<int>(3), StreamEvent.CreateInterval(3, 4, 3), StreamEvent.CreateInterval(4, 5, 4),
                StreamEvent.CreateInterval(5, 6, 5), StreamEvent.CreateInterval(6, 7, 6) }
            .ToObservable().ToStreamable(flushPolicy: FlushPolicy.None).Union(Array.Empty<StreamEvent<int>>().ToObservable().ToStreamable());
        Assert.AreEqual("row: True 1 | columnar: True 1", CachedDuration(punctuated, 3));
        Assert.AreEqual("row: True 1 | columnar: True 1", CachedDuration(punctuated));
        Assert.AreEqual("row: False null | columnar: False null", CachedDuration(() => Array.Empty<StreamEvent<Ev>>().ToObservable().ToStreamable()));
        Assert.AreEqual("row: False null | columnar: False null", CachedDuration(() => OneTickEvents(OnCompletedPolicy.None)));
        Assert.AreEqual("row: True 1 | columnar: True 1", CachedDuration(() => OneTickEvents(OnCompletedPolicy.None).AlterEventDuration(1)));
    }

    // publish.md: "A subscriber added after Connect() receives only the events still to come, so if the stream has end
    // edges, it can receive an end edge without the start edge before it." The source is fed by hand: a:1 starts at
    // 1, a punctuation at 2 sends it on, then the late subscriber joins, then a:1 ends at 5. The source is subscribed
    // once.
    [TestMethod]
    [DoNotParallelize]
    public void PublishLateSubscriberGetsOnlyLaterEvents()
    {
        const string expected = "subscriptions 1; early: Start[1,inf)a:1 End[1,5)a:1; late: End[1,5)a:1";
        Assert.AreEqual($"row: {expected} | columnar: {expected}", ByMode(() =>
        {
            var subscriptions = 0;
            var feed = new System.Reactive.Subjects.Subject<StreamEvent<Ev>>();
            var shared = Observable.Defer(() => { subscriptions++; return feed; }).ToStreamable().Publish();
            var a = new Ev { Key = "a", Value = 1 };
            List<EventDto> early = [], late = [];
            void Into(List<EventDto> list) => shared.ToStreamEventObservable().Where(e => e.IsData).Subscribe(e =>
                list.Add(new EventDto(e.Kind.ToString(), e.StartTime, e.EndTime == StreamEvent.InfinitySyncTime ? null : e.EndTime,
                    e.Payload.Key, e.Payload.Value.ToString())));
            Into(early);
            shared.Connect();
            feed.OnNext(StreamEvent.CreateStart(1, a));
            feed.OnNext(StreamEvent.CreatePunctuation<Ev>(2));
            Into(late);
            feed.OnNext(StreamEvent.CreateEnd(5, 1, a));
            feed.OnCompleted();
            return [new EventDto("Interval", 0, 1, null, $"subscriptions {subscriptions}; early: {Show(early)}; late: {Show(late)}")];
        }).Replace("Interval[0,1)", ""));
    }

    // publish.md: each subscriber made before Connect() receives the events, and a subscriber made after it receives
    // only the events still to come: none, for this input, which Connect() sends at once.
    [TestMethod]
    [DoNotParallelize]
    public void PublishSendsToSubscribersMadeBeforeConnect() =>
        Assert.AreEqual("row: Interval[1,5)a:1 Interval[6,8)a:3; Interval[6,8)a:3; late 0 | columnar: Interval[1,5)a:1 Interval[6,8)a:3; Interval[6,8)a:3; late 0",
            ByMode(() =>
            {
                var shared = Operators.Ingress(Left()).Publish();
                List<EventDto> keyA = [], above2 = [], late = [];
                void Into(List<EventDto> list, IStreamable<Empty, Ev> s) => s.ToStreamEventObservable().Where(e => e.IsData)
                    .Subscribe(e => list.Add(new EventDto("Interval", e.StartTime, e.EndTime, e.Payload.Key, e.Payload.Value.ToString())));
                Into(keyA, shared.Where(e => e.Key == "a"));
                Into(above2, shared.Where(e => e.Value > 2));
                shared.Connect();
                Into(late, shared);
                return [new EventDto("Interval", 0, 1, null, $"{Show(keyA)}; {Show(above2)}; late {late.Count}")];
            }).Replace("Interval[0,1)", ""));

    // get-properties.md: in columnar mode a lambda that reads p falls back to row mode; copying the value into a long
    // first keeps the operator columnar. Both give the same events.
    [TestMethod]
    [DoNotParallelize]
    public void GetPropertiesCapturedValueAndALocalCopy()
    {
        var reports = new List<string>();
        var saved = Config.RowModeReporter;
        try
        {
            Config.ForceRowBasedExecution = false;
            Config.RowModeReporter = r => reports.Add(r.Reason.ToString());
            var withP = Operators.Ingress(Left()).AlterEventDuration(2).GetProperties(out var p)
                .Select(e => new Ev { Key = e.Key, Value = e.Value * 10 + (int)p.ConstantDurationLength });
            Assert.AreEqual("Interval[1,3)a:12 Interval[3,5)b:22 Interval[6,8)a:32", Show(Operators.Collect(withP)));
            Assert.AreEqual("CodeGenerationFailed", string.Join(", ", reports));

            reports.Clear();
            var stream = Operators.Ingress(Left()).AlterEventDuration(2).GetProperties(out var q);
            long length = q.ConstantDurationLength ?? 0;
            var withLength = stream.Select(e => new Ev { Key = e.Key, Value = e.Value * 10 + (int)length });
            Assert.AreEqual("Interval[1,3)a:12 Interval[3,5)b:22 Interval[6,8)a:32", Show(Operators.Collect(withLength)));
            Assert.AreEqual("", string.Join(", ", reports));
        }
        finally
        {
            Config.RowModeReporter = saved;
            Config.ForceRowBasedExecution = true;
        }
    }

    // set-property.md and set-properties.md: "Without the property, ExtendLifetime adds 1 to each end."
    [TestMethod]
    public void ExtendLifetimeWithoutTheProperty() =>
        Assert.AreEqual("Interval[1,6)a:1 Interval[3,10)b:2 Interval[6,9)a:3", Show(Run(s => s.ExtendLifetime(1), Left())));

    // get-properties.md: "GetProperties(out var p) returns the same stream, and sets p to the stream's properties."
    [TestMethod]
    public void GetPropertiesReturnsTheSameStreamAndItsProperties()
    {
        var source = Operators.Ingress(Left()).AlterEventDuration(2);
        var returned = source.GetProperties(out var p);
        Assert.AreSame(source, returned);
        Assert.AreSame(source.Properties, p);
        Assert.AreEqual("True 2", $"{p.IsConstantDuration} {p.ConstantDurationLength}");
    }

    // set-property.md and set-properties.md: each setter, and SetProperties, returns a stream with the same events and
    // the property changed. The properties are read directly, with no operator after them.
    [TestMethod]
    public void SettersChangeThePropertyAndKeepTheEvents()
    {
        const string all = "Interval[1,5)a:1 Interval[3,9)b:2 Interval[6,8)a:3";
        var input = Operators.Ingress(Left());
        Assert.AreEqual("False", $"{input.Properties.IsConstantDuration}");

        var constant = input.SetProperty().IsConstantDuration(true, 4);
        Assert.AreEqual("True 4", $"{constant.Properties.IsConstantDuration} {constant.Properties.ConstantDurationLength}");
        Assert.AreEqual(all, Show(Run(s => s.SetProperty().IsConstantDuration(true, 4), Left())));

        var replaced = input.SetProperties(input.AlterEventDuration(4).Properties);
        Assert.AreEqual("True 4", $"{replaced.Properties.IsConstantDuration} {replaced.Properties.ConstantDurationLength}");
        Assert.AreEqual(all, Show(Run(s => s.SetProperties(s.AlterEventDuration(4).Properties), Left())));

        // StreamProperties keeps IsSnapshotSorted in a private field, so the test reads it by reflection.
        var sortedField = typeof(StreamProperties<Empty, Ev>).GetField("IsSnapshotSorted",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Assert.AreEqual(false, sortedField.GetValue(input.Properties));
        Assert.AreEqual(true, sortedField.GetValue(input.SetProperty().IsSnapshotSorted(true).Properties));
        Assert.AreEqual(all, Show(Run(s => s.SetProperty().IsSnapshotSorted(true), Left())));

        var comparer = new EqualityComparerExpression<Ev>((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value);
        Assert.AreNotSame(comparer, input.Properties.PayloadEqualityComparer);
        Assert.AreSame(comparer, input.SetProperty().PayloadEqualityComparer(comparer).Properties.PayloadEqualityComparer);
        Assert.AreEqual(all, Show(Run(s => s.SetProperty().PayloadEqualityComparer(comparer), Left())));
    }

    // select.md: checked arithmetic in a selector fused into the ingress. Columnar mode runs it in row mode and reports
    // CodeGenerationFailed, so both modes throw OverflowException; it falls back even when nothing overflows.
    [TestMethod]
    [DoNotParallelize]
    public void SelectCheckedArithmeticByMode()
    {
        Func<List<EventDto>> overflow = () => Operators.Collect(Operators.Ingress([I(1, 2, "a", 1)])
            .Select(e => new Ev { Key = e.Key, Value = checked(e.Value + int.MaxValue) }));
        Assert.AreEqual($"row: {Overflow} | columnar: {Overflow}", ByMode(overflow));
        Assert.AreEqual(FusedIngressFallsBack, ColumnarFallbacks(IgnoringItsThrow(overflow)));
        Func<List<EventDto>> noOverflow = () => Operators.Collect(Operators.Ingress([I(1, 2, "a", 1)])
            .Select(e => new Ev { Key = e.Key, Value = checked(e.Value + 1) }));
        Assert.AreEqual("row: Interval[1,2)a:2 | columnar: Interval[1,2)a:2", ByMode(noOverflow));
        Assert.AreEqual(FusedIngressFallsBack, ColumnarFallbacks(noOverflow));
    }

    // select.md: a checked cast in a selector fused into the ingress. 40000 does not fit a short. Columnar mode runs it
    // in row mode and reports CodeGenerationFailed, so both modes throw OverflowException.
    [TestMethod]
    [DoNotParallelize]
    public void SelectCheckedCastByMode()
    {
        Func<List<EventDto>> overflow = () => Operators.Collect(Operators.Ingress([I(1, 2, "a", 40000)])
            .Select(e => new Ev { Key = e.Key, Value = checked((short)e.Value) }));
        Assert.AreEqual($"row: {Overflow} | columnar: {Overflow}", ByMode(overflow));
        Assert.AreEqual(FusedIngressFallsBack, ColumnarFallbacks(IgnoringItsThrow(overflow)));
    }

    // where.md: a checked cast in a predicate fused into the ingress. 40000 does not fit a short. Columnar mode runs it
    // in row mode and reports CodeGenerationFailed, so both modes throw OverflowException; it falls back even when
    // nothing overflows.
    [TestMethod]
    [DoNotParallelize]
    public void WhereCheckedCastByMode()
    {
        Func<List<EventDto>> overflow = () => Operators.Collect(Operators.Ingress([I(1, 2, "a", 5), I(3, 4, "b", 40000)])
            .Where(e => checked((short)e.Value) == -25536));
        Assert.AreEqual($"row: {Overflow} | columnar: {Overflow}", ByMode(overflow));
        Assert.AreEqual(FusedIngressFallsBack, ColumnarFallbacks(IgnoringItsThrow(overflow)));
        Func<List<EventDto>> noOverflow = () => Operators.Collect(Operators.Ingress([I(1, 2, "a", 5), I(3, 4, "b", 6)])
            .Where(e => checked((short)e.Value) == 5));
        Assert.AreEqual("row: Interval[1,2)a:5 | columnar: Interval[1,2)a:5", ByMode(noOverflow));
        Assert.AreEqual(FusedIngressFallsBack, ColumnarFallbacks(noOverflow));
    }

    // where.md: checked arithmetic in a predicate fused into the ingress. Columnar mode runs it in row mode and reports
    // CodeGenerationFailed, so both modes throw OverflowException.
    [TestMethod]
    [DoNotParallelize]
    public void WhereCheckedArithmeticByMode()
    {
        Func<List<EventDto>> overflow = () => Operators.Collect(Operators.Ingress([I(1, 2, "a", 1)])
            .Where(e => checked(e.Value + int.MaxValue) < 0));
        Assert.AreEqual($"row: {Overflow} | columnar: {Overflow}", ByMode(overflow));
        Assert.AreEqual(FusedIngressFallsBack, ColumnarFallbacks(IgnoringItsThrow(overflow)));
    }

    const string Overflow = "throws OverflowException: Arithmetic operation resulted in an overflow.";

    // For ColumnarFallbacks on a query that throws while it runs: the fallback is reported while the query is built,
    // and the throw, which ByMode pins, is caught here.
    static Func<List<EventDto>> IgnoringItsThrow(Func<List<EventDto>> run) => () =>
    {
        Outcome(run);
        return null;
    };

    // What ColumnarFallbacks returns when the Select or Where fused into the ingress runs in row mode because its
    // columnar code does not compile.
    const string FusedIngressFallsBack = "CodeGenerationFailed StreamEventIngressStreamableFused`2";

    // where.md: a predicate fused into the ingress that calls a generic method with an explicit type argument, when a
    // non-generic overload has the same name. Columnar mode runs it in row mode and reports CodeGenerationFailed, so
    // both modes call H<int> and keep 0.
    [TestMethod]
    [DoNotParallelize]
    public void WhereGenericMethodWithAnOverloadByMode()
    {
        Func<List<EventDto>> generic = () => Operators.Collect(Operators.Ingress([I(1, 2, "a", 0), I(3, 4, "b", 1), I(5, 6, "a", 2)])
            .Where(e => Overloads.H<int>(e.Value) == 1));
        Assert.AreEqual("row: Interval[1,2)a:0 | columnar: Interval[1,2)a:0", ByMode(generic));
        Assert.AreEqual(FusedIngressFallsBack, ColumnarFallbacks(generic));
    }

    // select.md: the same call in a selector fused into the ingress. Columnar mode runs it in row mode and reports
    // CodeGenerationFailed, so both modes give H<int>(0) = 1.
    [TestMethod]
    [DoNotParallelize]
    public void SelectGenericMethodWithAnOverloadByMode()
    {
        Func<List<EventDto>> generic = () => Operators.Collect(Operators.Ingress([I(1, 2, "a", 0)])
            .Select(e => new Ev { Key = e.Key, Value = Overloads.H<int>(e.Value) }));
        Assert.AreEqual("row: Interval[1,2)a:1 | columnar: Interval[1,2)a:1", ByMode(generic));
        Assert.AreEqual(FusedIngressFallsBack, ColumnarFallbacks(generic));
    }

    // select.md: an array created with a size, in a selector fused into the ingress. Columnar mode runs it in row mode
    // and reports CodeGenerationFailed, so both modes give new int[3].GetLength(0) = 3.
    [TestMethod]
    [DoNotParallelize]
    public void SelectSizedArrayByMode()
    {
        Func<List<EventDto>> sized = () => Operators.Collect(Operators.Ingress([I(1, 2, "a", 3)])
            .Select(e => new Ev { Key = e.Key, Value = new int[e.Value].GetLength(0) }));
        Assert.AreEqual("row: Interval[1,2)a:3 | columnar: Interval[1,2)a:3", ByMode(sized));
        Assert.AreEqual(FusedIngressFallsBack, ColumnarFallbacks(sized));
    }

    // select.md, #240: an anonymous object made in the selector, compared with one this assembly made. Row mode finds
    // them equal and gives 1; columnar mode makes an object of another anonymous type and gives 0, with no fallback.
    [TestMethod]
    [DoNotParallelize]
    public void SelectAnonymousObjectByMode()
    {
        Func<List<EventDto>> anonymous = () => Operators.Collect(Operators.Ingress([I(1, 2, "a", 1)])
            .Select(e => new Ev { Key = e.Key, Value = Fixed.AnonymousOne.Equals(new { A = e.Value }) ? 1 : 0 }));
        Assert.AreEqual("row: Interval[1,2)a:1 | columnar: Interval[1,2)a:0", ByMode(anonymous));
        Assert.AreEqual("", ColumnarFallbacks(anonymous));
    }

    // select.md, #241: a field hidden by a private field of the same name. Row mode reads the base class's X, 1;
    // columnar mode reads the hiding field, 2, with no fallback.
    [TestMethod]
    [DoNotParallelize]
    public void SelectHiddenFieldByMode()
    {
        Func<List<EventDto>> hidden = () => Operators.Collect(Operators.Ingress([I(1, 2, "a", 0)])
            .Select(e => new Ev { Key = e.Key, Value = Fixed.Hiding.X + e.Value }));
        Assert.AreEqual("row: Interval[1,2)a:1 | columnar: Interval[1,2)a:2", ByMode(hidden));
        Assert.AreEqual("", ColumnarFallbacks(hidden));
    }

    // select.md, #242: an array of two-dimensional arrays. Row mode gives typeof(int[][,]).GetArrayRank() = 1; columnar
    // mode writes typeof(int[,][]) and gives 2, with no fallback.
    [TestMethod]
    [DoNotParallelize]
    public void SelectArrayOfMultidimensionalArraysByMode()
    {
        Func<List<EventDto>> rank = () => Operators.Collect(Operators.Ingress([I(1, 2, "a", 0)])
            .Select(e => new Ev { Key = e.Key, Value = typeof(int[][,]).GetArrayRank() + e.Value }));
        Assert.AreEqual("row: Interval[1,2)a:1 | columnar: Interval[1,2)a:2", ByMode(rank));
        Assert.AreEqual("", ColumnarFallbacks(rank));
    }

    // a:1 at [1, 2). The Union keeps the next operator out of the ingress.
    static IStreamable<Empty, Ev> OneEventApart() =>
        Operators.Ingress([I(1, 2, "a", 1)]).Union(Array.Empty<StreamEvent<Ev>>().ToObservable().ToStreamable());

    // group-aggregate.md, #111: a key selector that compares its class payload with itself. C# gives true, as row mode
    // does; columnar mode builds a new payload object at each use of e and gets false. Reading a field agrees.
    [TestMethod]
    [DoNotParallelize]
    public void GroupAggregateKeyComparingThePayloadWithItselfByMode()
    {
        Assert.AreEqual("row: Start[1,inf)1 End[1,2)1 | columnar: Start[1,inf)0 End[1,2)0", ByMode(() => Operators.Collect(OneEventApart()
            .GroupAggregate(e => ReferenceEquals(e, e) ? 1 : 0, w => w.Count(), (g, c) => g.Key))));
        Assert.AreEqual("row: Start[1,inf)1 End[1,2)1 | columnar: Start[1,inf)1 End[1,2)1", ByMode(() => Operators.Collect(OneEventApart()
            .GroupAggregate(e => e.Value, w => w.Count(), (g, c) => g.Key))));
    }

    // aggregate.md, #111: the same comparison in an aggregate's selector.
    [TestMethod]
    [DoNotParallelize]
    public void AggregateSelectorComparingThePayloadWithItselfByMode()
    {
        Assert.AreEqual("row: Start[1,inf)1 End[1,2)1 | columnar: Start[1,inf)0 End[1,2)0", ByMode(() => Operators.Collect(OneEventApart()
            .Aggregate(w => w.Sum(e => ReferenceEquals(e, e) ? 1 : 0), w => w.Count(), (s, c) => s))));
        Assert.AreEqual("row: Start[1,inf)1 End[1,2)1 | columnar: Start[1,inf)1 End[1,2)1", ByMode(() => Operators.Collect(OneEventApart()
            .Aggregate(w => w.Sum(e => e.Value), w => w.Count(), (s, c) => s))));
    }

    // A comparer for Ev whose expressions only read its members, which columnar code accepts.
    static readonly EqualityComparerExpression<Ev> EvByMembers = new((x, y) => x.Key == y.Key && x.Value == y.Value, x => x.Value);

    static IStreamable<Empty, Ev> ByMembers(IStreamable<Empty, Ev> s) => s.SetProperty().PayloadEqualityComparer(EvByMembers);

    static string Refuses(string op, string payloadType = "TrillDocs.Ev") =>
        $"Type of payload, '{payloadType}', to {op} does not have a valid equality operator for columnar mode.";

    // What RowModeReporter reports, in ReportsInColumnarMode's form, when an operator falls back because its columnar code
    // cannot use the payload comparer. Clip's report adds a remedy.
    static string FallsBack(string streamable, string op, string payloadType = "TrillDocs.Ev") =>
        $"NotSupported {streamable}: {Refuses(op, payloadType)}";

    static string ClipFallsBack(string payloadType = "TrillDocs.Ev") =>
        FallsBack("ClipJoinStreamable`3", "Clip", payloadType) + " Its equality and hash expressions may use the payload only to read its fields "
        + "or properties; set such a comparer on the left input with SetProperty().PayloadEqualityComparer.";

    // Builds and runs a query with row mode not forced and returns each distinct report that RowModeReporter made, as
    // "Reason Operator: Detail", in the order first made; empty when every operator ran in columnar mode.
    static string ReportsInColumnarMode(Func<object> run)
    {
        var reports = new List<string>();
        var saved = Config.RowModeReporter;
        var forced = Config.ForceRowBasedExecution;
        try
        {
            Config.ForceRowBasedExecution = false;
            Config.RowModeReporter = r => { lock (reports) reports.Add($"{r.Reason} {r.Operator.GetType().Name}: {r.Detail}"); };
            run();
            return string.Join("; ", reports.Distinct());
        }
        finally
        {
            Config.RowModeReporter = saved;
            Config.ForceRowBasedExecution = forced;
        }
    }

    // Builds a query with row mode not forced, without subscribing, and returns "built" or the message of the
    // InvalidOperationException that building it threw.
    static string BuiltInColumnarMode(Func<object> build)
    {
        var forced = Config.ForceRowBasedExecution;
        try
        {
            Config.ForceRowBasedExecution = false;
            build();
            return "built";
        }
        catch (InvalidOperationException e)
        {
            return e.Message;
        }
        finally
        {
            Config.ForceRowBasedExecution = forced;
        }
    }

    // Builds and runs a query with row mode not forced and returns each fallback that RowModeReporter reported, as
    // "Reason Operator"; empty when every operator ran in columnar mode.
    static string ColumnarFallbacks(Func<List<EventDto>> run)
    {
        var reports = new List<string>();
        var saved = Config.RowModeReporter;
        var forced = Config.ForceRowBasedExecution;
        try
        {
            Config.ForceRowBasedExecution = false;
            Config.RowModeReporter = r => { lock (reports) reports.Add($"{r.Reason} {r.Operator.GetType().Name}"); };
            run();
            return string.Join("; ", reports);
        }
        finally
        {
            Config.RowModeReporter = saved;
            Config.ForceRowBasedExecution = forced;
        }
    }

    // chop.md and repetitive-hopping-window.md: on Ev, a class that Trill compares by its members, each page's query, with
    // row mode not forced, builds, falls back to row mode at Beat, which Chop uses, reports NotSupported, and gives row
    // mode's events. With a comparer that only reads members, Beat still runs in row mode, because its columnar code does
    // not compile (#224).
    [TestMethod]
    [DoNotParallelize]
    public void ChopFallsBackOnEvAndAMemberComparerLeavesBeatInRowMode()
    {
        Assert.AreEqual("built", BuiltInColumnarMode(() => Operators.Ingress(Left()).Chop(0, 3)));
        const string chopped = "Interval[1,3)a:1 Interval[3,5)a:1 Interval[3,6)b:2 Interval[6,9)b:2 Interval[6,8)a:3";
        Assert.AreEqual($"row: {chopped} | columnar: {chopped}", ByMode(Diagram("chop")));
        Assert.AreEqual(FallsBack("BeatStreamable`2", "Beat"), ReportsInColumnarMode(Diagram("chop")));
        Func<List<EventDto>> chop = () => Operators.Collect(ByMembers(Operators.Ingress(Left())).Chop(0, 3));
        Assert.AreEqual($"row: {chopped} | columnar: {chopped}", ByMode(chop));
        Assert.AreEqual("CodeGenerationFailed BeatStreamable`2", ColumnarFallbacks(chop));

        var ticks = Operators.All.Single(e => e.Id == "repetitive-hopping-window").DefaultInputs[0];
        Assert.AreEqual("built", BuiltInColumnarMode(() => Operators.Ingress(ticks).RepetitiveHoppingWindowLifetime(4, 2)));
        const string hopped = "Interval[2,4)a:1 Interval[2,4)b:2 Interval[4,6)a:1 Interval[4,6)b:2 Interval[4,6)a:3 Interval[6,8)a:3 "
            + "Interval[8,10)b:4 Interval[10,12)b:4 Interval[10,12)a:5 Interval[12,14)a:5";
        Assert.AreEqual($"row: {hopped} | columnar: {hopped}", ByMode(Diagram("repetitive-hopping-window")));
        Assert.AreEqual(FallsBack("BeatStreamable`2", "Beat"), ReportsInColumnarMode(Diagram("repetitive-hopping-window")));
        Func<List<EventDto>> hop = () => Operators.Collect(ByMembers(Operators.Ingress(ticks)).RepetitiveHoppingWindowLifetime(4, 2));
        Assert.AreEqual($"row: {hopped} | columnar: {hopped}", ByMode(hop));
        Assert.AreEqual("CodeGenerationFailed BeatStreamable`2", ColumnarFallbacks(hop));
    }

    // stitch.md: on Ev, the page's query, Chop then Stitch, with row mode not forced, gives row mode's events, and the only
    // fallback reported is the Chop's, at Beat (StitchAloneFallsBackOnEv has Stitch on its own). With a comparer that
    // only reads members, Stitch on its own runs in columnar mode, with no fallback, and both modes join the two pieces,
    // which are different objects with equal values; in the page's query the Chop's Beat still runs in row mode (#224).
    [TestMethod]
    [DoNotParallelize]
    public void StitchFallsBackOnEvAndAMemberComparerRunsItInColumnarMode()
    {
        const string stitched = "Start[1,inf)a:1 Start[3,inf)b:2 End[1,5)a:1 Start[6,inf)a:3 End[6,8)a:3 End[3,9)b:2";
        Assert.AreEqual("built", BuiltInColumnarMode(() => Operators.Ingress(Left()).Chop(0, 3).Stitch()));
        Assert.AreEqual($"row: {stitched} | columnar: {stitched}", ByMode(Diagram("stitch")));
        Assert.AreEqual(FallsBack("BeatStreamable`2", "Beat"), ReportsInColumnarMode(Diagram("stitch")));
        Func<List<EventDto>> chopThenStitch = () => Operators.Collect(ByMembers(Operators.Ingress(Left())).Chop(0, 3).Stitch());
        Assert.AreEqual($"row: {stitched} | columnar: {stitched}", ByMode(chopThenStitch));
        Assert.AreEqual("CodeGenerationFailed BeatStreamable`2", ColumnarFallbacks(chopThenStitch));
        Func<List<EventDto>> stitch = () => Operators.Collect(ByMembers(Operators.Ingress([I(1, 3), I(3, 5)])).Stitch());
        Assert.AreEqual("row: Start[1,inf)a:1 End[1,5)a:1 | columnar: Start[1,inf)a:1 End[1,5)a:1", ByMode(stitch));
        Assert.AreEqual("", ColumnarFallbacks(stitch));
    }

    // clip-event-duration.md, followed-by-immediate.md and followed-by-immediate-two-streams.md: on Ev, the clip page's
    // query, with row mode not forced, builds, its Clip runs in row mode and reports NotSupported, and it gives row mode's
    // events; so does a left input that holds only start edges. With a comparer that only reads members on the left
    // input, ClipEventDuration runs in columnar mode, with no fallback. FollowedByImmediate, with the comparer on its
    // input (on both inputs for two streams), agrees with row mode. With the pages' result selectors, which contain a
    // string literal, the join inside it runs in row mode (CodeGenerationFailed, #221); with a key in place of the
    // literal, or with l.Value * 10 + r.Value, the query runs columnar. Without the comparer, or with it on one input of
    // two streams, something still runs in row mode.
    [TestMethod]
    [DoNotParallelize]
    public void ClipFallsBackOnEvAndAMemberComparerRunsItInColumnarMode()
    {
        const string page = "Start[1,inf)a:1 End[1,2)a:1 Start[3,inf)b:2 End[3,4)b:2 Interval[6,8)a:3";
        Assert.AreEqual("built", BuiltInColumnarMode(() => Operators.Ingress(Left()).ClipEventDuration(Operators.Ingress(Right()), l => l.Key, r => r.Key)));
        Assert.AreEqual($"row: {page} | columnar: {page}", ByMode(Diagram("clip-event-duration")));
        Assert.AreEqual(ClipFallsBack(), ReportsInColumnarMode(Diagram("clip-event-duration")));
        Func<List<EventDto>> pageByMembers = () =>
            Operators.Collect(ByMembers(Operators.Ingress(Left())).ClipEventDuration(Operators.Ingress(Right()), l => l.Key, r => r.Key));
        Assert.AreEqual($"row: {page} | columnar: {page}", ByMode(pageByMembers));
        Assert.AreEqual("", ReportsInColumnarMode(pageByMembers));
        Func<List<EventDto>> clip = () =>
            Operators.Collect(ByMembers(Operators.Ingress([I(1, 5)])).ClipEventDuration(Operators.Ingress([I(3, 4, "a", 2)]), l => l.Key, r => r.Key));
        const string clipped = "Start[1,inf)a:1 End[1,3)a:1";
        Assert.AreEqual($"row: {clipped} | columnar: {clipped}", ByMode(clip));
        Assert.AreEqual("", ColumnarFallbacks(clip));

        Func<List<EventDto>> startEdges = () => Operators.Collect(Operators.Ingress([I(1, 5)]).AlterEventDuration(StreamEvent.InfinitySyncTime)
            .ClipEventDuration(Operators.Ingress([I(3, 4, "a", 2)]), l => l.Key, r => r.Key));
        Assert.AreEqual("built", BuiltInColumnarMode(startEdges));
        Assert.AreEqual($"row: {clipped} | columnar: {clipped}", ByMode(startEdges));
        Assert.AreEqual(ClipFallsBack(), ReportsInColumnarMode(startEdges));

        Func<List<EventDto>> oneEv = () => Operators.Collect(AThenB(Operators.Ingress([Tick(1, "a", 1), Tick(3, "b", 3)]), 4));
        const string matched = "Start[3,inf)b:1,3 End[3,4)b:1,3";
        Assert.AreEqual($"row: {matched} | columnar: {matched}", ByMode(oneEv));
        Assert.AreEqual(ClipFallsBack(), ReportsInColumnarMode(oneEv));
        Func<List<EventDto>> one = () => Operators.Collect(AThenB(ByMembers(Operators.Ingress([Tick(1, "a", 1), Tick(3, "b", 3)])), 4));
        Assert.AreEqual($"row: {matched} | columnar: {matched}", ByMode(one));
        Assert.AreEqual("CodeGenerationFailed EquiJoinStreamable`4; CodeGenerationFailed EquiJoinStreamable`4", ColumnarFallbacks(one));
        // Control: the page's selector with second.Key in place of the literal "," keeps the same Out and the same boxing
        // of the two ints, and runs columnar. Read, not traced: the join's code generation checks that the result selector
        // is a closed expression (EquijoinTransformer.cs 107-110), and that check fails on any constant whose type is not
        // primitive, as string is not (ExpressionExtensions.cs 188-192). A ToString() form would also run columnar, but it removes the
        // boxing of the two ints as well, so it would differ from the page's selector in two ways.
        Func<List<EventDto>> oneNoLiteral = () => Operators.Collect(ByMembers(Operators.Ingress([Tick(1, "a", 1), Tick(3, "b", 3)]))
            .FollowedByImmediate(e => e.Key == "a", e => e.Key == "b", (first, second) => new Out(second.Key, first.Value + second.Key + second.Value), 4));
        Assert.AreEqual("row: Start[3,inf)b:1b3 End[3,4)b:1b3 | columnar: Start[3,inf)b:1b3 End[3,4)b:1b3", ByMode(oneNoLiteral));
        Assert.AreEqual("", ColumnarFallbacks(oneNoLiteral));
        Func<List<EventDto>> oneInt = () => Operators.Collect(ByMembers(Operators.Ingress([Tick(1, "a", 1), Tick(3, "b", 3)]))
            .FollowedByImmediate(e => e.Key == "a", e => e.Key == "b", (f, s) => f.Value * 10 + s.Value, 4));
        Assert.AreEqual("row: Start[3,inf)13 End[3,4)13 | columnar: Start[3,inf)13 End[3,4)13", ByMode(oneInt));
        Assert.AreEqual("", ColumnarFallbacks(oneInt));

        Func<List<EventDto>> twoEv = () => Operators.Collect(LeftAThenRightA(Operators.Ingress([Tick(1, "a", 1)]), Operators.Ingress([Tick(3, "a", 3)]), 4));
        Assert.AreEqual("row: Start[3,inf)a:1+3 End[3,4)a:1+3 | columnar: Start[3,inf)a:1+3 End[3,4)a:1+3", ByMode(twoEv));
        Assert.AreEqual(ClipFallsBack(), ReportsInColumnarMode(twoEv));
        Func<List<EventDto>> two = () => Operators.Collect(
            LeftAThenRightA(ByMembers(Operators.Ingress([Tick(1, "a", 1)])), ByMembers(Operators.Ingress([Tick(3, "a", 3)])), 4));
        const string paired = "Start[3,inf)a:1+3 End[3,4)a:1+3";
        Assert.AreEqual($"row: {paired} | columnar: {paired}", ByMode(two));
        Assert.AreEqual("CodeGenerationFailed EquiJoinStreamable`4; CodeGenerationFailed EquiJoinStreamable`4", ColumnarFallbacks(two));
        Func<List<EventDto>> twoNoLiteral = () => Operators.Collect(ByMembers(Operators.Ingress([Tick(1, "a", 1)]))
            .FollowedByImmediate(ByMembers(Operators.Ingress([Tick(3, "a", 3)])), l => l.Key == "a", r => r.Key == "a", (l, r) => new Out(l.Key, l.Value + r.Key + r.Value), 4));
        Assert.AreEqual("row: Start[3,inf)a:1a3 End[3,4)a:1a3 | columnar: Start[3,inf)a:1a3 End[3,4)a:1a3", ByMode(twoNoLiteral));
        Assert.AreEqual("", ColumnarFallbacks(twoNoLiteral));
        Func<List<EventDto>> twoInt = () => Operators.Collect(ByMembers(Operators.Ingress([Tick(1, "a", 1)]))
            .FollowedByImmediate(ByMembers(Operators.Ingress([Tick(3, "a", 3)])), l => l.Key == "a", r => r.Key == "a", (l, r) => l.Value * 10 + r.Value, 4));
        Assert.AreEqual("row: Start[3,inf)13 End[3,4)13 | columnar: Start[3,inf)13 End[3,4)13", ByMode(twoInt));
        Assert.AreEqual("", ColumnarFallbacks(twoInt));
        // Two streams need the comparer on both: on the left only, the join falls back; on the right only, the clip does.
        Func<List<EventDto>> leftOnlyInt = () => Operators.Collect(ByMembers(Operators.Ingress([Tick(1, "a", 1)]))
            .FollowedByImmediate(Operators.Ingress([Tick(3, "a", 3)]), l => l.Key == "a", r => r.Key == "a", (l, r) => l.Value * 10 + r.Value, 4));
        Assert.AreEqual("row: Start[3,inf)13 End[3,4)13 | columnar: Start[3,inf)13 End[3,4)13", ByMode(leftOnlyInt));
        Assert.AreEqual("NotSupported EquiJoinStreamable`4; NotSupported EquiJoinStreamable`4", ColumnarFallbacks(leftOnlyInt));
        Func<List<EventDto>> rightOnlyInt = () => Operators.Collect(Operators.Ingress([Tick(1, "a", 1)])
            .FollowedByImmediate(ByMembers(Operators.Ingress([Tick(3, "a", 3)])), l => l.Key == "a", r => r.Key == "a", (l, r) => l.Value * 10 + r.Value, 4));
        Assert.AreEqual("row: Start[3,inf)13 End[3,4)13 | columnar: Start[3,inf)13 End[3,4)13", ByMode(rightOnlyInt));
        Assert.AreEqual(ClipFallsBack(), ReportsInColumnarMode(rightOnlyInt));
    }

    // extend-lifetime.md: with a negative amount, the page's example (-3 on [1,5), [3,6) and [6,8)) on Ev, with row mode
    // not forced, builds, ExtendLifetime runs in row mode and reports NotSupported, and it gives row mode's events. With a
    // comparer that only reads members, or with a positive amount as in the diagram, ExtendLifetime runs in row mode
    // because its columnar code does not compile (#138).
    [TestMethod]
    [DoNotParallelize]
    public void ExtendLifetimeNegativeFallsBackOnEv()
    {
        Func<List<EventDto>> shorten = () => Operators.Collect(Operators.Ingress([I(1, 5), I(3, 6, "b", 2), I(6, 8, "a", 3)]).ExtendLifetime(-3));
        Assert.AreEqual("built", BuiltInColumnarMode(() => Operators.Ingress([I(1, 5)]).ExtendLifetime(-3)));
        Assert.AreEqual("row: Interval[1,2)a:1 | columnar: Interval[1,2)a:1", ByMode(shorten));
        Assert.AreEqual(FallsBack("ExtendLifetimeStreamable`2", "ExtendLifetime"), ReportsInColumnarMode(shorten));
        Func<List<EventDto>> byMembers = () => Operators.Collect(ByMembers(Operators.Ingress([I(1, 5)])).ExtendLifetime(-1));
        Assert.AreEqual("row: Interval[1,4)a:1 | columnar: Interval[1,4)a:1", ByMode(byMembers));
        Assert.AreEqual("CodeGenerationFailed ExtendLifetimeStreamable`2", ColumnarFallbacks(byMembers));
        const string extended = "Interval[1,7)a:1 Interval[3,11)b:2 Interval[6,10)a:3";
        Assert.AreEqual($"row: {extended} | columnar: {extended}", ByMode(Diagram("extend-lifetime")));
        Assert.AreEqual("CodeGenerationFailed ExtendLifetimeStreamable`2", ColumnarFallbacks(Diagram("extend-lifetime")));
    }

    // group-apply.md, #111: a key selector that compares its class payload with itself. Reading a field agrees.
    [TestMethod]
    [DoNotParallelize]
    public void GroupApplyKeyComparingThePayloadWithItselfByMode()
    {
        Assert.AreEqual("row: Start[1,inf)1 End[1,2)1 | columnar: Start[1,inf)0 End[1,2)0", ByMode(() => Operators.Collect(OneEventApart()
            .GroupApply(e => ReferenceEquals(e, e) ? 1 : 0, g => g.Count(), (k, c) => k.Key))));
        Assert.AreEqual("row: Start[1,inf)1 End[1,2)1 | columnar: Start[1,inf)1 End[1,2)1", ByMode(() => Operators.Collect(OneEventApart()
            .GroupApply(e => e.Value, g => g.Count(), (k, c) => k.Key))));
    }

    // select-many.md, #111: a selector whose count compares its class payload with itself. Reading a field agrees.
    [TestMethod]
    [DoNotParallelize]
    public void SelectManyComparingThePayloadWithItselfByMode()
    {
        Assert.AreEqual("row: Interval[1,2)7 Interval[1,2)7 | columnar: Interval[1,2)7", ByMode(() => Operators.Collect(OneEventApart()
            .SelectMany(e => Enumerable.Repeat(7, ReferenceEquals(e, e) ? 2 : 1)))));
        Assert.AreEqual("row: Interval[1,2)7 Interval[1,2)7 | columnar: Interval[1,2)7 Interval[1,2)7", ByMode(() => Operators.Collect(OneEventApart()
            .SelectMany(e => Enumerable.Repeat(7, e.Value == 1 ? 2 : 1)))));
    }

    // lambdas.md, "Comparing captured strings by reference": the rows a Where keeps in each mode, and the fallbacks in
    // columnar mode. Row 0 holds copy; rows 1 and 2 hold wanted, a different object with the same text; row 3 holds other
    // text. With pool, another string with wanted's text is in .NET's string pool first. Each run uses new text, since a run
    // can add its text to the pool. beforeRow is called as the subscribed query is about to be sent each row.
    static string KeptByMode(Func<string, string, Expression<Func<NamedRow, bool>>> make, bool pool = false, Action<int> beforeRow = null)
    {
        var forced = Config.ForceRowBasedExecution;
        var saved = Config.RowModeReporter;
        var fallbacks = new List<string>();
        try
        {
            string Kept(bool row)
            {
                Config.ForceRowBasedExecution = row;
                Config.RowModeReporter = row ? null : r => { lock (fallbacks) fallbacks.Add($"{r.Reason} {r.Operator.GetType().Name}"); };
                var wanted = "text " + Guid.NewGuid();
                var copy = new string(wanted.AsSpan());
                if (pool) string.Intern(new string(wanted.AsSpan()));
                var rows = new[] { copy, wanted, wanted, "other" }.Select((n, i) =>
                {
                    beforeRow?.Invoke(i);
                    return StreamEvent.CreateInterval(i + 1, i + 2, new NamedRow { Id = i, Name = n });
                });
                var query = rows.ToObservable().ToStreamable().Where(make(wanted, copy));
                return string.Join(" ", query.ToStreamEventObservable().ToEnumerable().Where(e => e.IsData).Select(e => e.Payload.Id).Order());
            }

            var inRowMode = Kept(true);
            return $"row: {inRowMode} | columnar: {Kept(false)} | {string.Join("; ", fallbacks)}";
        }
        finally
        {
            Config.ForceRowBasedExecution = forced;
            Config.RowModeReporter = saved;
        }
    }

    // lambdas.md, #396: comparing the text is right. By reference, a captured string can miss the rows that hold it, two
    // different strings with equal text can count as one, also inside a method, and a cast in the lambda does not help.
    [TestMethod]
    [DoNotParallelize]
    public void CapturedStringsComparedByMode()
    {
        Assert.AreEqual(string.Join("\n",
            "row: 0 1 2 | columnar: 0 1 2 | ",
            "row: 0 1 2 | columnar: 0 1 2 | ",
            "row: 1 2 | columnar:  | ",
            "row:  | columnar:  | ",
            "row: 0 1 2 3 | columnar: 0 1 2 3 | ",
            "row:  | columnar:  | ",
            "row:  | columnar:  | "), string.Join("\n",
            KeptByMode((wanted, copy) => r => r.Name == wanted, pool: true),
            KeptByMode((wanted, copy) => r => string.Equals(r.Name, wanted), pool: true),
            KeptByMode((wanted, copy) => r => ReferenceEquals(r.Name, wanted)),
            KeptByMode((wanted, copy) => r => ReferenceEquals(r.Name, wanted), pool: true),
            KeptByMode((wanted, copy) => r => ReferenceEquals(wanted, copy)),
            KeptByMode((wanted, copy) => r => ByReference.SameString(r.Name, wanted), pool: true),
            KeptByMode((wanted, copy) => r => ReferenceEquals(r.Name, (object)wanted), pool: true)));
    }

    // lambdas.md: a string captured in an object variable is compared as C# compares it, in row mode, and the variable is
    // read as events arrive: cleared before row 2 is sent, it keeps row 1 and loses row 2.
    [TestMethod]
    [DoNotParallelize]
    public void CapturedStringInAnObjectVariableByMode()
    {
        object changed = null;
        Assert.AreEqual(string.Join("\n",
            $"row: 1 2 | columnar: 1 2 | {FusedIngressFallsBack}",
            $"row: 1 2 | columnar: 1 2 | {FusedIngressFallsBack}",
            $"row: 1 | columnar: 1 | {FusedIngressFallsBack}"), string.Join("\n",
            KeptByMode((wanted, copy) => { object wantedObject = wanted; return r => ReferenceEquals(r.Name, wantedObject); }),
            KeptByMode((wanted, copy) => { object wantedObject = wanted; return r => ReferenceEquals(r.Name, wantedObject); }, pool: true),
            KeptByMode((wanted, copy) => { changed = wanted; return r => ReferenceEquals(r.Name, changed); }, beforeRow: i => { if (i == 2) changed = null; })));
    }

    // lambdas.md, #397: a model of the F# cases, because this project is C#. The trees are built by hand with the kinds of
    // constant that #397 saw in F# lambdas: a string typed string, a string typed object, and a boxed number. A StrongBox
    // approximates the ref cell. The F# program is in #397; a change in the trees that F# makes would not show here.
    [TestMethod]
    [DoNotParallelize]
    public void ConstantsInTheLambdaComparedByReferenceByMode()
    {
        static Expression<Func<NamedRow, bool>> SameAsName(Expression value)
        {
            var row = Expression.Parameter(typeof(NamedRow), "r");
            return Expression.Lambda<Func<NamedRow, bool>>(Same(Expression.Field(row, nameof(NamedRow.Name)), value), row);
        }

        static Expression Same(Expression x, Expression y) => Expression.Call(typeof(object), nameof(ReferenceEquals), null, AsObject(x), AsObject(y));

        static Expression AsObject(Expression e) => e.Type == typeof(object) ? e : Expression.Convert(e, typeof(object));

        static Expression<Func<NamedRow, bool>> SameObject(object x, object y) =>
            Expression.Lambda<Func<NamedRow, bool>>(
                Same(Expression.Constant(x, typeof(object)), Expression.Constant(y, typeof(object))),
                Expression.Parameter(typeof(NamedRow), "r"));

        System.Runtime.CompilerServices.StrongBox<string> cell = null;
        Expression<Func<NamedRow, bool>> InACell(string wanted)
        {
            cell = new(wanted);
            return SameAsName(Expression.Field(Expression.Constant(cell), "Value"));
        }

        object five = 5;
        Assert.AreEqual(string.Join("\n",
            "row:  | columnar:  | ",
            "row: 1 2 | columnar:  | ",
            "row:  | columnar: 0 1 2 3 | ",
            "row: 0 1 2 3 | columnar:  | ",
            $"row: 1 2 | columnar: 1 2 | {FusedIngressFallsBack}",
            $"row: 1 | columnar: 1 | {FusedIngressFallsBack}"), string.Join("\n",
            KeptByMode((wanted, copy) => SameAsName(Expression.Constant(wanted)), pool: true),
            KeptByMode((wanted, copy) => SameAsName(Expression.Constant(wanted, typeof(object))), pool: true),
            KeptByMode((wanted, copy) => SameObject(wanted, copy)),
            KeptByMode((wanted, copy) => SameObject(five, five)),
            KeptByMode((wanted, copy) => InACell(wanted), pool: true),
            KeptByMode((wanted, copy) => InACell(wanted), beforeRow: i => { if (i == 2) cell.Value = null; })));
    }

    // detect.md and define-pattern.md, #111: a step's condition, a step's aggregator and a multi-element step's
    // accumulator that compare the class payload with itself. Each has a control that reads a field.
    [TestMethod]
    [DoNotParallelize]
    public void DetectComparingThePayloadWithItselfByMode()
    {
        Assert.AreEqual("row: Interval[1,11)1 | columnar: ", ByMode(() => Operators.Collect(OneEventApart()
            .Detect(0, p => p.SingleElement(e => ReferenceEquals(e, e), (e, r) => 1), maxDuration: 10))));
        Assert.AreEqual("row: Interval[1,11)1 | columnar: Interval[1,11)1", ByMode(() => Operators.Collect(OneEventApart()
            .Detect(0, p => p.SingleElement(e => e.Value == 1, (e, r) => 1), maxDuration: 10))));
        Assert.AreEqual("row: Interval[1,11)1 | columnar: Interval[1,11)2", ByMode(() => Operators.Collect(OneEventApart()
            .Detect(0, p => p.SingleElement(e => true, (e, r) => ReferenceEquals(e, e) ? 1 : 2), maxDuration: 10))));
        Assert.AreEqual("row: Interval[1,11)1 | columnar: Interval[1,11)1", ByMode(() => Operators.Collect(OneEventApart()
            .Detect(0, p => p.SingleElement(e => true, (e, r) => e.Value), maxDuration: 10))));
        Assert.AreEqual("row: Interval[1,11)1 | columnar: Interval[1,11)10", ByMode(() => Operators.Collect(OneEventApart()
            .Detect(0, 0, p => p.MultiElement((t, r) => 0, (t, e, r, acc) => acc + (ReferenceEquals(e, e) ? 1 : 10), null,
                (t, acc, r) => true, (t, acc, r) => acc, null), 10))));
        Assert.AreEqual("row: Interval[1,11)1 | columnar: Interval[1,11)1", ByMode(() => Operators.Collect(OneEventApart()
            .Detect(0, 0, p => p.MultiElement((t, r) => 0, (t, e, r, acc) => acc + e.Value, null,
                (t, acc, r) => true, (t, acc, r) => acc, null), 10))));
    }

    // scheduler.md: OwnedThreads(n) starts n foreground threads as soon as it is called, before any query; assigning a
    // new Config.StreamScheduler does not stop them; Stop() ends them and waits for them. The threads are read through
    // the scheduler's internal fields.
    [TestMethod]
    [DoNotParallelize]
    public void OwnedThreadsStartsForegroundThreadsThatOnlyStopEnds()
    {
        var saved = Config.StreamScheduler;
        var scheduler = StreamScheduler.OwnedThreads(2);
        try
        {
            var threads = OwnedThreadsOf(scheduler);
            Assert.AreEqual(2, threads.Count);
            Assert.IsTrue(threads.All(t => t.IsAlive && !t.IsBackground));
            Config.StreamScheduler = scheduler;
            Config.StreamScheduler = StreamScheduler.Null();
            Assert.IsTrue(threads.All(t => t.IsAlive));
            scheduler.Stop();
            Assert.IsTrue(threads.All(t => !t.IsAlive));
        }
        finally
        {
            scheduler.Stop();
            Config.StreamScheduler = saved;
        }
    }

    static List<System.Threading.Thread> OwnedThreadsOf(StreamScheduler scheduler)
    {
        const System.Reflection.BindingFlags Inner = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var owned = typeof(StreamScheduler).GetField("scheduler", Inner).GetValue(scheduler);
        var units = (System.Collections.IDictionary)owned.GetType().GetField("activeThreads", Inner).GetValue(owned);
        return units.Values.Cast<object>().Select(u => (System.Threading.Thread)u.GetType().GetField("thread", Inner).GetValue(u)).ToList();
    }

    // Intervals of two ticks, one per value, starting at 1, 3, 5 and so on, for payloads other than Ev.
    static IStreamable<Empty, T> Intervals<T>(params T[] values) =>
        values.Select((v, i) => StreamEvent.CreateInterval(1 + 2 * i, 3 + 2 * i, v)).ToObservable().ToStreamable();

    // Runs a query of any payload type; ColumnarFallbacks needs only that it runs.
    static List<EventDto> Run<T>(IStreamable<Empty, T> s)
    {
        s.ToStreamEventObservable().ToEnumerable().ToList();
        return [];
    }

    static string DocsSource([System.Runtime.CompilerServices.CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "src"));

    // row-mode.md, "Forcing row mode": a query built on another thread runs in row mode and reports nothing. Without
    // forcing, both Chops would report a Beat fallback (ChopFallsBackOnEvAndAMemberComparerLeavesBeatInRowMode,
    // RowModeFallbackOrRefusalByPayloadComparer).
    [TestMethod]
    [DoNotParallelize]
    public void ForceRowBasedExecutionAppliesOnEveryThread()
    {
        var saved = (Config.ForceRowBasedExecution, Config.RowModeReporter);
        var reports = new System.Collections.Concurrent.ConcurrentQueue<string>();
        string chopped = null, ints = null;
        Exception thrown = null;
        try
        {
            Config.ForceRowBasedExecution = true;
            Config.RowModeReporter = r => reports.Enqueue($"{r.Reason} {r.Operator.GetType().Name}");
            var thread = new System.Threading.Thread(() =>
            {
                try
                {
                    chopped = Show(Operators.Collect(Operators.Ingress([I(1, 5)]).Chop(0, 3)));
                    ints = string.Join(" ", Intervals(1, 2).Chop(0, 3).ToStreamEventObservable().Where(e => e.IsData).ToEnumerable()
                        .Select(e => $"[{e.StartTime},{e.EndTime}){e.Payload}"));
                }
                catch (Exception e)
                {
                    thrown = e;
                }
            });
            thread.Start();
            thread.Join();
        }
        finally
        {
            (Config.ForceRowBasedExecution, Config.RowModeReporter) = saved;
        }
        Assert.IsNull(thrown, thrown?.ToString());
        Assert.AreEqual("Interval[1,3)a:1 Interval[3,5)a:1", chopped);
        Assert.AreEqual("[1,3)1 [3,5)2", ints);
        Assert.AreEqual("", string.Join("; ", reports));
    }

    // extend-lifetime.md: "When Trill knows that the stream has a constant duration, as after AlterEventDuration(n), ...
    // If it is positive, ExtendLifetime becomes AlterEventDuration with the new duration, which runs in columnar mode;
    // otherwise it becomes a Where that keeps no event." Neither query holds an ExtendLifetime operator, and nothing falls
    // back. The control, the same input with no constant duration, holds one, which falls back on Ev.
    [TestMethod]
    [DoNotParallelize]
    public void ExtendLifetimeNegativeOnAConstantDurationRunsInColumnarMode()
    {
        Func<long, IStreamable<Empty, Ev>> fiveTicks = amount =>
            Operators.Ingress([I(1, 6), I(2, 7, "b", 2)]).AlterEventDuration(5).ExtendLifetime(amount);
        Assert.AreEqual("built", BuiltInColumnarMode(() => fiveTicks(-1)));
        Assert.IsFalse(fiveTicks(-1).GetType().Name.StartsWith("ExtendLifetime", StringComparison.Ordinal), fiveTicks(-1).GetType().Name);
        Func<List<EventDto>> shorter = () => Operators.Collect(fiveTicks(-1));
        Assert.AreEqual("row: Interval[1,5)a:1 Interval[2,6)b:2 | columnar: Interval[1,5)a:1 Interval[2,6)b:2", ByMode(shorter));
        Assert.AreEqual("", ReportsInColumnarMode(shorter));
        Assert.AreEqual("built", BuiltInColumnarMode(() => fiveTicks(-5)));
        Assert.IsFalse(fiveTicks(-5).GetType().Name.StartsWith("ExtendLifetime", StringComparison.Ordinal), fiveTicks(-5).GetType().Name);
        Assert.AreEqual("row:  | columnar: ", ByMode(() => Operators.Collect(fiveTicks(-5))));
        Assert.AreEqual("", ReportsInColumnarMode(() => Operators.Collect(fiveTicks(-5))));

        Func<IStreamable<Empty, Ev>> control = () => Operators.Ingress([I(1, 6), I(2, 7, "b", 2)]).ExtendLifetime(-1);
        Assert.AreEqual("ExtendLifetimeStreamable`2", control().GetType().Name);
        Assert.AreEqual("row: Interval[1,5)a:1 Interval[2,6)b:2 | columnar: Interval[1,5)a:1 Interval[2,6)b:2", ByMode(() => Operators.Collect(control())));
        Assert.AreEqual(FallsBack("ExtendLifetimeStreamable`2", "ExtendLifetime"), ReportsInColumnarMode(() => Operators.Collect(control())));
    }

    // row-mode.md, "Fallback or refusal", through a Chop. A payload that passes columnar mode's equality check makes no
    // NotSupported report: int and a struct fall back at Beat only because its columnar code does not compile (#224), and
    // a string's ingress already runs in rows. For a payload comparer that Trill expects to compare values (Ev, compared
    // by its members; a class whose Equals override compares values; a class that implements IEquatable<T>), the query
    // builds and Beat falls back with NotSupported, giving row mode's events. For one that may compare references (a class
    // whose column members can hold the class again; a payload type that is its own IEqualityComparer<T>; a comparer that
    // the caller sets whose expressions use the payload itself, even one that compares values), Beat refuses the query
    // while it is built.
    [TestMethod]
    [DoNotParallelize]
    public void RowModeFallbackOrRefusalByPayloadComparer()
    {
        Assert.AreEqual("built", BuiltInColumnarMode(() => Intervals(1, 2).Chop(0, 3)));
        Assert.AreEqual("CodeGenerationFailed BeatStreamable`2", ColumnarFallbacks(() => Run(Intervals(1, 2).Chop(0, 3))));
        Assert.AreEqual("built", BuiltInColumnarMode(() => Intervals(new PointPayload { X = 1 }, new PointPayload { X = 2 }).Chop(0, 3)));
        Assert.AreEqual("CodeGenerationFailed BeatStreamable`2",
            ColumnarFallbacks(() => Run(Intervals(new PointPayload { X = 1 }, new PointPayload { X = 2 }).Chop(0, 3))));
        Assert.AreEqual("built", BuiltInColumnarMode(() => Intervals("x", "y").Chop(0, 3)));
        Assert.AreEqual("TypeNotColumnar StreamEventIngressStreamable`1", ColumnarFallbacks(() => Run(Intervals("x", "y").Chop(0, 3))));

        const string evRows = "Interval[1,3)a:1 Interval[3,5)a:1";
        Assert.AreEqual("built", BuiltInColumnarMode(() => Operators.Ingress([I(1, 5)]).Chop(0, 3)));
        Assert.AreEqual($"row: {evRows} | columnar: {evRows}", ByMode(() => Operators.Collect(Operators.Ingress([I(1, 5)]).Chop(0, 3))));
        Assert.AreEqual(FallsBack("BeatStreamable`2", "Beat"), ReportsInColumnarMode(() => Operators.Collect(Operators.Ingress([I(1, 5)]).Chop(0, 3))));
        const string twoRows = "Interval[1,3)a:1 Interval[3,5)b:2";
        Assert.AreEqual($"row: {twoRows} | columnar: {twoRows}", ByMode(() => Operators.Collect(Intervals(MakeValueEv("a", 1), MakeValueEv("b", 2)).Chop(0, 3))));
        Assert.AreEqual(FallsBack("BeatStreamable`2", "Beat", "TrillDocs.Tests.ValueEv"),
            ReportsInColumnarMode(() => Operators.Collect(Intervals(MakeValueEv("a", 1), MakeValueEv("b", 2)).Chop(0, 3))));
        Assert.AreEqual($"row: {twoRows} | columnar: {twoRows}", ByMode(() => Operators.Collect(Intervals(MakeEquatableEv("a", 1), MakeEquatableEv("b", 2)).Chop(0, 3))));
        Assert.AreEqual(FallsBack("BeatStreamable`2", "Beat", "TrillDocs.Tests.EquatableEv"),
            ReportsInColumnarMode(() => Operators.Collect(Intervals(MakeEquatableEv("a", 1), MakeEquatableEv("b", 2)).Chop(0, 3))));

        Assert.AreEqual(Refuses("Beat", "TrillDocs.Tests.LinkedEv"), BuiltInColumnarMode(() => Intervals(MakeLinkedEv("a", 1), MakeLinkedEv("b", 2)).Chop(0, 3)));
        Assert.AreEqual(Refuses("Beat", "TrillDocs.Tests.SelfEqualityEv"),
            BuiltInColumnarMode(() => Intervals(new SelfEqualityEv { Key = "a", Value = 1 }, new SelfEqualityEv { Key = "b", Value = 2 }).Chop(0, 3)));
        Assert.AreEqual(Refuses("Beat"), BuiltInColumnarMode(() => Operators.Ingress([I(1, 5)]).SetProperty().PayloadEqualityComparer(CallersByValue()).Chop(0, 3)));
    }

    // The events of an egress observable, as diagram events.
    static List<EventDto> Events<T>(IObservable<StreamEvent<T>> egress) => egress.Where(e => e.IsData).ToEnumerable().Select(e =>
        new EventDto(e.Kind.ToString(), e.StartTime, e.EndTime == StreamEvent.InfinitySyncTime ? null : e.EndTime,
            (e.Payload as Ev)?.Key, e.Payload is Ev ev ? ev.Value.ToString() : e.Payload?.ToString())).ToList();

    // The values that ToTemporalObservable's constructor returned, each shown as Value[0,1)value.
    static List<EventDto> Values<T>(IObservable<T> egress) => egress.ToEnumerable().Select(v => new EventDto("Value", 0, 1, null, v?.ToString())).ToList();

    // row-mode.md, "Fallback or refusal": on Ev, both egress forms that coalesce end edges, with the page's constructor,
    // build with row mode not forced, fall back at EndEdgeFreeOutputStreamable with NotSupported, and give row mode's
    // results. An int payload, and the constructor (s, e, p) => p, make no report. With AllowFloatingReorderPolicy on,
    // ToStreamable() followed directly by AlterEventDuration(3) fuses the constructor and makes no report; with no
    // constant duration, a Union before AlterEventDuration(3), or an ingress of ArraySegment batches, it falls back.
    [TestMethod]
    [DoNotParallelize]
    public void EgressThatCoalescesEndEdgesFallsBackOnEv()
    {
        static IStreamable<Empty, Ev> two() => Operators.Ingress([I(1, 5), I(3, 9, "b", 2)]);
        var endEdgeFree = FallsBack("EndEdgeFreeOutputStreamable`2", "EndEdgeFreeOutputStreamable");
        Assert.AreEqual("built", BuiltInColumnarMode(() => two().ToStreamEventObservable(ReshapingPolicy.CoalesceEndEdges)));
        Func<List<EventDto>> coalesced = () => Events(two().ToStreamEventObservable(ReshapingPolicy.CoalesceEndEdges));
        Assert.AreEqual("row: Interval[1,5)a:1 Interval[3,9)b:2 | columnar: Interval[1,5)a:1 Interval[3,9)b:2", ByMode(coalesced));
        Assert.AreEqual(endEdgeFree, ReportsInColumnarMode(coalesced));
        Assert.AreEqual("", ReportsInColumnarMode(() => Events(two().Select(e => e.Value).ToStreamEventObservable(ReshapingPolicy.CoalesceEndEdges))));
        Func<List<EventDto>> temporal = () => Values(two().ToTemporalObservable((s, e, p) => p.Value + (int)(e - s)));
        Assert.AreEqual("built", BuiltInColumnarMode(() => two().ToTemporalObservable((s, e, p) => p.Value + (int)(e - s))));
        Assert.AreEqual("row: Value[0,1)5 Value[0,1)8 | columnar: Value[0,1)5 Value[0,1)8", ByMode(temporal));
        Assert.AreEqual(endEdgeFree, ReportsInColumnarMode(temporal));
        Assert.AreEqual(endEdgeFree, ReportsInColumnarMode(() => Values(two().ToTemporalObservable((s, e, p) => p.Value))));
        Assert.AreEqual("", ReportsInColumnarMode(() => Values(two().ToTemporalObservable((s, e, p) => p))));
        Assert.AreEqual("", ReportsInColumnarMode(() => Values(two().Select(e => e.Value).ToTemporalObservable((s, e, p) => p + (int)(e - s)))));

        var floating = Config.AllowFloatingReorderPolicy;
        try
        {
            Config.AllowFloatingReorderPolicy = true;
            Func<List<EventDto>> fused = () => Values(two().AlterEventDuration(3).ToTemporalObservable((s, e, p) => p.Value + (int)(e - s)));
            Assert.AreEqual("row: Value[0,1)4 Value[0,1)5 | columnar: Value[0,1)4 Value[0,1)5", ByMode(fused));
            Assert.AreEqual("", ReportsInColumnarMode(fused));
            Assert.AreEqual(endEdgeFree, ReportsInColumnarMode(() => Values(two().ToTemporalObservable((s, e, p) => p.Value + (int)(e - s)))));
            Assert.AreEqual(endEdgeFree, ReportsInColumnarMode(() => Values(two().Union(Operators.Ingress([])).AlterEventDuration(3)
                .ToTemporalObservable((s, e, p) => p.Value + (int)(e - s)))));
            Assert.AreEqual(endEdgeFree, ReportsInColumnarMode(() => Values(new[] { new ArraySegment<StreamEvent<Ev>>(
                    [StreamEvent.CreateInterval(1, 5, new Ev { Key = "a", Value = 1 }), StreamEvent.CreateInterval(3, 9, new Ev { Key = "b", Value = 2 })]) }
                .ToObservable().ToStreamable().AlterEventDuration(3).ToTemporalObservable((s, e, p) => p.Value + (int)(e - s)))));
        }
        finally
        {
            Config.AllowFloatingReorderPolicy = floating;
        }
    }

    static ReferenceEv MakeReferenceEv(string key, int value) => new() { Key = key, Value = value };

    // equality.md, "Columnar mode": a class that compares references, on start and end edges where each end edge carries
    // its start edge's object (Edges). If its column members can hold the class again (LinkedEv), columnar Join and
    // WhereNotExists throw while the query runs, and ClipEventDuration refuses it while the query is built unless its left
    // input is known to hold only start edges, when it falls back. If instead its Equals override compares references
    // (ReferenceEv), all three fall back and none throws: Join and WhereNotExists give events row mode does not give, and
    // Clip, against a point at 8, ends a:1 at 8 where row mode ends it at 7.
    [TestMethod]
    [DoNotParallelize]
    public void AClassThatComparesReferencesOnEdgesByHowItCompares()
    {
        const string joined = "Start[5,inf)27 Start[5,inf)17 End[5,7)17 End[5,9)27";
        const string kept = "Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[6,inf)2 Start[6,inf)1 End[6,7)1 End[6,9)2";
        Assert.AreEqual($"row: {joined} | columnar: throws InvalidOperationException: Join cannot tell whether an end edge of payload type 'TrillDocs.Tests.LinkedEv' ended a start edge with the same start time and key, and its output depends on it.",
            ByMode(() => Operators.Collect(JoinOnEdges(MakeLinkedEv, a => a.Value))));
        Assert.AreEqual($"row: {kept} | columnar: throws InvalidOperationException: WhereNotExists cannot tell whether an end edge of payload type 'TrillDocs.Tests.LinkedEv' ended a start edge with the same start time and key, and its output depends on it.",
            ByMode(() => Operators.Collect(WhereNotExistsOnEdges(MakeLinkedEv, a => a.Value))));
        StringAssert.StartsWith(BuiltInColumnarMode(() => ClipOnEdges(MakeLinkedEv, a => a.Value)), Refuses("Clip", "TrillDocs.Tests.LinkedEv"));
        Assert.AreEqual("built", BuiltInColumnarMode(() => ClipOnKnownStartEdges(MakeLinkedEv, a => a.Value)));
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 | columnar: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1",
            ByMode(() => Operators.Collect(ClipOnKnownStartEdges(MakeLinkedEv, a => a.Value))));
        Assert.AreEqual(ClipFallsBack("TrillDocs.Tests.LinkedEv"), ReportsInColumnarMode(() => Operators.Collect(ClipOnKnownStartEdges(MakeLinkedEv, a => a.Value))));

        Assert.AreEqual($"row: {joined} | columnar: {joined} End[5,20)27 End[5,20)17", ByMode(() => Operators.Collect(JoinOnEdges(MakeReferenceEv, a => a.Value))));
        StringAssert.StartsWith(ReportsInColumnarMode(() => Operators.Collect(JoinOnEdges(MakeReferenceEv, a => a.Value))), "NotSupported EquiJoinStreamable`4");
        Assert.AreEqual($"row: {kept} | columnar: Start[1,inf)1 Start[4,inf)2 End[4,5)2 End[1,5)1 Start[6,inf)2 Start[6,inf)1",
            ByMode(() => Operators.Collect(WhereNotExistsOnEdges(MakeReferenceEv, a => a.Value))));
        StringAssert.StartsWith(ReportsInColumnarMode(() => Operators.Collect(WhereNotExistsOnEdges(MakeReferenceEv, a => a.Value))), "NotSupported LeftAntiSemiJoinStreamable`3");
        Func<List<EventDto>> clip = () => Operators.Collect(Edges(MakeReferenceEv).ClipEventDuration(One(StreamEvent.CreatePoint(8, 0)), a => 0, b => 0).Select(a => a.Value));
        Assert.AreEqual("row: Start[1,inf)1 Start[4,inf)2 End[1,7)1 End[4,8)2 | columnar: Start[1,inf)1 Start[4,inf)2 End[4,8)2 End[1,8)1", ByMode(clip));
        Assert.AreEqual(ClipFallsBack("TrillDocs.Tests.ReferenceEv"), ReportsInColumnarMode(clip));
    }

    // row-mode.md and cache.md: a class whose Equals override compares references, on start and end edges where each end
    // edge carries its start edge's object (Edges). Row mode matches each end edge to its start edge. Trill expects an
    // Equals override to compare values, so with row mode not forced each operator builds and falls back with NotSupported,
    // but the payloads it reads are rebuilt from columns as new objects: Chop, Stitch, the coalescing egress and
    // Cache(coalesceEndEdges: true), which runs the query when it is called, throw InvalidOperationException, and Clip
    // ends a:1 at 8 where row mode ends it at 7, with no error. The same queries on Ev give row mode's events.
    [TestMethod]
    [DoNotParallelize]
    public void AClassWhoseEqualsComparesReferencesFallsBackAndLosesItsEndEdges()
    {
        static ReferenceEv Make(string key, int value) => new() { Key = key, Value = value };
        const string type = "TrillDocs.Tests.ReferenceEv";
        const string chopped = "Start[1,inf)a:1 End[1,3)a:1 Start[3,inf)a:1 Start[4,inf)b:2 End[3,6)a:1 End[4,6)b:2 Start[6,inf)a:1 Start[6,inf)b:2 End[6,7)a:1 End[6,9)b:2";
        Assert.AreEqual("built", BuiltInColumnarMode(() => Edges(Make).Chop(0, 3)));
        Assert.AreEqual($"row: {chopped} | columnar: throws InvalidOperationException: Cannot advance time to infinity if unclosed open edges",
            ByMode(() => Operators.Collect(Edges(Make).Chop(0, 3))));
        Assert.AreEqual(FallsBack("BeatStreamable`2", "Beat", type), ReportsInColumnarMode(() => Outcome(() => Operators.Collect(Edges(Make).Chop(0, 3)))));
        Assert.AreEqual($"row: {chopped} | columnar: {chopped}", ByMode(() => Operators.Collect(Edges(MakeEv).Chop(0, 3))));

        const string stitched = "Start[1,inf)a:1 Start[4,inf)b:2 End[1,7)a:1 End[4,9)b:2";
        Assert.AreEqual("built", BuiltInColumnarMode(() => Edges(Make).Stitch()));
        Assert.AreEqual($"row: {stitched} | columnar: throws InvalidOperationException: Can't remove if it's not already there!",
            ByMode(() => Operators.Collect(Edges(Make).Stitch())));
        Assert.AreEqual(FallsBack("StitchStreamable`2", "Stitch", type), ReportsInColumnarMode(() => Outcome(() => Operators.Collect(Edges(Make).Stitch()))));
        Assert.AreEqual($"row: {stitched} | columnar: {stitched}", ByMode(() => Operators.Collect(Edges(MakeEv).Stitch())));

        const string intervals = "Interval[1,7)a:1 Interval[4,9)b:2";
        var endEdgeFree = FallsBack("EndEdgeFreeOutputStreamable`2", "EndEdgeFreeOutputStreamable", type);
        Assert.AreEqual("built", BuiltInColumnarMode(() => Edges(Make).ToStreamEventObservable(ReshapingPolicy.CoalesceEndEdges)));
        Assert.AreEqual($"row: {intervals} | columnar: throws InvalidOperationException: Found end edge without corresponding start edge",
            ByMode(() => Events(Edges(Make).ToStreamEventObservable(ReshapingPolicy.CoalesceEndEdges))));
        Assert.AreEqual(endEdgeFree, ReportsInColumnarMode(() => Outcome(() => Events(Edges(Make).ToStreamEventObservable(ReshapingPolicy.CoalesceEndEdges)))));
        Assert.AreEqual($"row: {intervals} | columnar: {intervals}", ByMode(() => Events(Edges(MakeEv).ToStreamEventObservable(ReshapingPolicy.CoalesceEndEdges))));
        Assert.AreEqual($"row: {intervals} | columnar: throws InvalidOperationException: Found end edge without corresponding start edge",
            ByMode(() => Operators.Collect(Edges(Make).Cache(coalesceEndEdges: true))));
        Assert.AreEqual(endEdgeFree, ReportsInColumnarMode(() => Outcome(() => Operators.Collect(Edges(Make).Cache(coalesceEndEdges: true)))));
        Assert.AreEqual($"row: {intervals} | columnar: {intervals}", ByMode(() => Operators.Collect(Edges(MakeEv).Cache(coalesceEndEdges: true))));

        Func<List<EventDto>> clip = () => Operators.Collect(Edges(Make).ClipEventDuration(One(StreamEvent.CreatePoint(8, 0)), a => 0, b => 0));
        Assert.AreEqual("built", BuiltInColumnarMode(() => Edges(Make).ClipEventDuration(One(StreamEvent.CreatePoint(8, 0)), a => 0, b => 0)));
        Assert.AreEqual("row: Start[1,inf)a:1 Start[4,inf)b:2 End[1,7)a:1 End[4,8)b:2 | columnar: Start[1,inf)a:1 Start[4,inf)b:2 End[4,8)b:2 End[1,8)a:1",
            ByMode(clip));
        Assert.AreEqual(ClipFallsBack(type), ReportsInColumnarMode(clip));
        Assert.AreEqual("row: Start[1,inf)a:1 Start[4,inf)b:2 End[1,7)a:1 End[4,8)b:2 | columnar: Start[1,inf)a:1 Start[4,inf)b:2 End[1,7)a:1 End[4,8)b:2",
            ByMode(() => Operators.Collect(Edges(MakeEv).ClipEventDuration(One(StreamEvent.CreatePoint(8, 0)), a => 0, b => 0))));
    }

    // row-mode.md, "Fallback or refusal": Sessionize on Ev builds, gives row mode's events, and its clip reports
    // NotSupported.
    [TestMethod]
    [DoNotParallelize]
    public void SessionizeOnEvFallsBackAtTheClip()
    {
        static IStreamable<Empty, Ev> sessions() => Operators.Ingress([I(1, 2, "a", 1), I(3, 4, "a", 2), I(5, 6, "b", 1), I(7, 8, "b", 2)])
            .Sessionize(e => e.Value == 1, e => e.Value == 2, e => e.Key, (s, t) => new Ev { Key = s.Key, Value = s.Value * 10 + t.Value });
        Assert.AreEqual("built", BuiltInColumnarMode(() => sessions()));
        var both = ByMode(() => Operators.Collect(sessions())).Split(" | columnar: ");
        Assert.AreEqual(both[0], "row: " + both[1]);
        StringAssert.StartsWith(both[1], "Start[");
        StringAssert.Contains(ColumnarFallbacks(() => Operators.Collect(sessions())), "NotSupported ClipJoinStreamable`3");
    }

    // consecutive-pairs.md, #221: with a member comparer only the join falls back, on the selector's string literal, so
    // the clip ran in columnar mode; with second.Key in place of the literal, nothing falls back.
    [TestMethod]
    [DoNotParallelize]
    public void ConsecutivePairsWithAMemberComparer()
    {
        var input = Operators.All.Single(e => e.Id == "consecutive-pairs").DefaultInputs[0];
        Func<List<EventDto>> page = () => Operators.Collect(Pairs(ByMembers(Operators.Ingress(input))));
        const string pairs = "Start[2,inf)b:1,2 End[2,3)b:1,2 Start[4,inf)a:2,3 End[4,5)a:2,3 Start[7,inf)b:3,4 End[7,8)b:3,4 Start[9,inf)a:4,5 End[9,10)a:4,5";
        Assert.AreEqual($"row: {pairs} | columnar: {pairs}", ByMode(page));
        Assert.AreEqual("CodeGenerationFailed EquiJoinStreamable`4; CodeGenerationFailed EquiJoinStreamable`4", ColumnarFallbacks(page));
        Func<List<EventDto>> noLiteral = () => Operators.Collect(ByMembers(Operators.Ingress(input))
            .ConsecutivePairs((first, second) => new Out(second.Key, first.Value + second.Key + second.Value)));
        Assert.AreEqual("", ColumnarFallbacks(noLiteral));
    }

    // row-mode.md's "Forcing row mode" section: every operator page that names `Config.ForceRowBasedExecution = true`
    // links that name to it.
    [TestMethod]
    public void ForceRowBasedExecutionLinksToRowMode()
    {
        const string code = "`Config.ForceRowBasedExecution = true`";
        const string linked = "[`Config.ForceRowBasedExecution = true`](../row-mode.md#forcing-row-mode)";
        var pages = Directory.EnumerateFiles(Path.Combine(DocsSource(), "operators"), "*.md").Select(p => (Path.GetFileName(p), File.ReadAllText(p))).ToList();
        Assert.AreEqual("", string.Join(", ", pages.Where(p => p.Item2.Replace(linked, "").Contains(code)).Select(p => p.Item1)));
        Assert.IsTrue(pages.Any(p => p.Item2.Contains(linked)), "no page links the setting");
        StringAssert.Contains(File.ReadAllText(Path.Combine(DocsSource(), "row-mode.md")).Replace("\r\n", "\n"), "\n## Forcing row mode\n");
    }
}
