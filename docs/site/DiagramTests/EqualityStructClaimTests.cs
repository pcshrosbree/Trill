using System.Linq.Expressions;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;

namespace TrillDocs.Tests;

/// <summary>equality.md: a class that Trill compares by its members, held in a struct key.</summary>
public sealed class StructHeldClass
{
    public int A;
}

/// <summary>Public fields only and no equality of its own: Trill compares it field by field (rule 7).</summary>
public struct FieldsHoldingClass
{
    public StructHeldClass P;
}

/// <summary>A public property and no equality of its own: .NET's comparison (rule 9).</summary>
public struct PropertyHoldingClass
{
    public StructHeldClass P { get; set; }
}

/// <summary>A record struct: it implements IEquatable&lt;T&gt; for itself (rule 4).</summary>
public record struct RecordHoldingClass(StructHeldClass P);

/// <summary>
/// A record struct with its own typed Equals: two keys are equal when their values of A have the same parity. Its hash is
/// constant, so only Equals can separate the keys.
/// </summary>
public record struct ParityRecordHoldingClass(StructHeldClass P)
{
    public readonly bool Equals(ParityRecordHoldingClass other) => P.A % 2 == other.P.A % 2;

    public override readonly int GetHashCode() => 0;
}

/// <summary>row-mode.md: an ingress of this payload is reported as TypeNotColumnar when it is built, unless row mode is forced.</summary>
public sealed class ReadOnlyFieldSentinel
{
    public readonly int A = 1;
}

/// <summary>
/// equality.md, line 15: whether a class compared by its members stays so inside a struct key depends on the struct.
/// Each key holds a new object unless a test says otherwise, so 20 events with two distinct values of A give 2 groups
/// where the class inside is compared by its members and 20 where it is compared by reference.
/// </summary>
[TestClass]
public sealed class EqualityStructClaimTests
{
    // One object that every key holds, read from a static field so that columnar code can name it.
    public static readonly StructHeldClass Shared = new() { A = 0 };

    // The number of groups that GroupAggregate finds for 20 events keyed by key(v), in row mode and in columnar mode.
    // Building the sentinel's ingress makes a report only when row mode is not forced, so each run's sentinel shows which
    // mode it ran in: the row run is marked if it was not forced, and the columnar run says whether it was. The columnar
    // run also gives the fallbacks the query itself reported.
    static string Groups<TKey>(Expression<Func<int, TKey>> key)
    {
        var saved = (Config.ForceRowBasedExecution, Config.RowModeReporter);
        var reports = 0;
        try
        {
            Config.RowModeReporter = r => Interlocked.Increment(ref reports);

            (int Groups, int Fallbacks, bool NotForced) GroupsIn(bool rowMode)
            {
                Config.ForceRowBasedExecution = rowMode;
                reports = 0;
                var groups = Enumerable.Range(0, 20).Select(v => StreamEvent.CreateInterval(1, 2, v)).ToObservable().ToStreamable()
                    .GroupAggregate(key, w => w.Count(), (g, c) => c)
                    .ToStreamEventObservable().ToEnumerable().Count(e => e.IsData && !e.IsEnd);
                var fallbacks = reports;
                Array.Empty<StreamEvent<ReadOnlyFieldSentinel>>().ToObservable().ToStreamable();
                return (groups, fallbacks, reports > fallbacks);
            }

            var row = GroupsIn(true);
            var columnar = GroupsIn(false);
            return $"row: {row.Groups}{(row.NotForced ? " (not forced)" : "")} | "
                + $"columnar: {columnar.Groups} ({(columnar.NotForced ? "columnar" : "forced to rows")}), fallbacks: {columnar.Fallbacks}";
        }
        finally
        {
            (Config.ForceRowBasedExecution, Config.RowModeReporter) = saved;
        }
    }

    // Rule 7: the struct is compared field by field, so the class inside is compared by its members.
    [TestMethod]
    [DoNotParallelize]
    public void StructWithFieldsOnlyComparesTheClassInsideByItsMembers() =>
        Assert.AreEqual("row: 2 | columnar: 2 (columnar), fallbacks: 0",
            Groups(v => new FieldsHoldingClass { P = new StructHeldClass { A = v % 2 } }));

    // Rule 9: a public property gives the struct .NET's comparison, which compares the class inside by reference:
    // distinct objects with equal members are distinct keys, and the same object is one key.
    [TestMethod]
    [DoNotParallelize]
    public void StructWithAPublicPropertyComparesTheClassInsideByReference()
    {
        Assert.AreEqual("row: 20 | columnar: 20 (columnar), fallbacks: 0",
            Groups(v => new PropertyHoldingClass { P = new StructHeldClass { A = v % 2 } }));
        Assert.AreEqual("row: 1 | columnar: 1 (columnar), fallbacks: 0", Groups(v => new PropertyHoldingClass { P = Shared }));
    }

    // Rule 4: a record struct's own Equals decides. The compiler's compares the class inside with .NET's default, by
    // reference; one that compares parity gives 2 groups for four values of A, where comparison by members would give 4.
    [TestMethod]
    [DoNotParallelize]
    public void RecordStructUsesItsOwnEquals()
    {
        Assert.AreEqual("row: 20 | columnar: 20 (columnar), fallbacks: 0",
            Groups(v => new RecordHoldingClass(new StructHeldClass { A = v % 2 })));
        Assert.AreEqual("row: 2 | columnar: 2 (columnar), fallbacks: 0",
            Groups(v => new ParityRecordHoldingClass(new StructHeldClass { A = v % 4 })));
    }
}
