# Row mode and the RowModeReporter hook

Trill runs most operators in **columnar mode**. It stores each batch of events as one array per field and generates code for the operator that works on those arrays. When an operator cannot do that, it falls back to **row mode**, which handles one event object at a time. Row mode is usually slower.

Row mode normally gives the same results as columnar mode. Where a known difference remains, the operator's page has a note citing the issue. For example, within one evaluation of a lambda, its argument is one object, so for a class payload `ReferenceEquals(p, p)` is `true`, as in C#. Columnar mode stores a class payload with fields as one column per field, and for a `GroupAggregate` key selector or an aggregate's selector it builds a new object from those columns at each use of `p`, so there the comparison is `false` ([#111](https://github.com/pcshrosbree/Trill/issues/111)). A lambda that changes its argument is a different matter: what the query does is then unspecified, in every mode, and the two modes can differ, as in [#112](https://github.com/pcshrosbree/Trill/issues/112) and the state-changing cases of [#111](https://github.com/pcshrosbree/Trill/issues/111). See [Lambdas must not change their argument](lambdas.md).

Fallback is automatic. Before this hook was added, a fallback left a trace in the operator's `ErrorMessages` only when code generation failed. The hook reports each fallback as it happens, with its reason.

An application cannot turn fallback off, so where these pages say "when fallback is allowed", that is always so in an application. Only Trill's own tests use the internal setting `Config.CodegenOptions.DontFallBackToRowBasedExecution` (strict columnar mode). With it on, Trill rejects a query if generating an operator's columnar code throws an exception, or if an operator would otherwise fall back because it cannot use the payload's equality comparer. Other fallbacks are still allowed: for example, an operator that cannot hold a type in columns still falls back to row mode. Where these pages say what happens with fallback disabled or in strict columnar mode, they describe what those tests check.

The diagrams on this site run every query in row mode on purpose, through `Config.ForceRowBasedExecution`, because the browser cannot compile the generated code. The hook is not called when that setting is on.

## Forcing row mode

`Config.ForceRowBasedExecution` is a static setting, so it applies to the whole process: every query built while it is `true` runs in row mode, whichever thread builds it, and `Config.RowModeReporter` then reports nothing. Trill reads it while a query is built and again when the query's batches and memory pools are created, so set it once, before building any query, and leave it unchanged while any query is built or running.

## Fallback or refusal

This section is about the operators that check the payload's equality while the query is built: `Chop`, `RepetitiveHoppingWindowLifetime`, `Stitch`, `ExtendLifetime`, `ClipEventDuration`, `FollowedByImmediate`, `Cache(coalesceEndEdges: true)` and an egress that coalesces end edges. `ExtendLifetime` makes the check only for a negative amount on a stream that Trill does not know to have a constant duration. Examples of such an egress are `ToStreamEventObservable(ReshapingPolicy.CoalesceEndEdges)` and `ToTemporalObservable` with any constructor other than `(s, e, p) => p`, such as `(s, e, p) => p.Value + (int)(e - s)`. With `Config.AllowFloatingReorderPolicy` on, there is one exception. Trill can then fuse the constructor of `ToTemporalObservable` into the ingress, but only for a stream that it knows to have a constant duration; a fused egress makes no equality check, so nothing falls back for it. One case is `ToStreamable()` on an `IObservable<StreamEvent<T>>` followed directly by `AlterEventDuration(3)`. An ingress of `ArraySegment` batches does not fuse, and makes the check. `ConsecutivePairs` and `Sessionize` reach the same check through `ClipEventDuration` with a start-edge-only left input. Other operators can fall back for other reasons; for example, a `Select` whose lambda reads the object that `GetProperties` returns reports `CodeGenerationFailed` ([GetProperties](operators/get-properties.md)).

> **Open faults, and one open question, with `Config.AllowFloatingReorderPolicy` on:** the setting is off by default. Each comes from operators that Trill fuses into the ingress or the egress when it is on:
>
> - #255: when an `AlterEventDuration` and the egress both fuse into the ingress, the new end time is written into the caller's input objects if the end time is read from a field or property that can be set, and the query throws `ArgumentException` if the end time is computed.
> - #256: in columnar mode, a fused `AlterEventDuration` followed by `Count()`, or by a `Union` with an empty stream, can keep the original durations.
> - #257 asks whether an ingress fused straight into its egress should still apply its disorder and punctuation policies; at present it applies none of them.
> - #258: a `Select` fused into the ingress and followed directly by `ToStreamEventObservable()` with no arguments throws `InvalidOperationException` when it is subscribed.

The check passes when the payload is a value type such as `int` or a struct, a type stored as one column such as `string`, or a class whose payload comparer reads only its fields or properties (for a two-stream `FollowedByImmediate`, set on both inputs). The check then causes no fallback, though part of the query can still run in row mode for another reason: `Chop` on `int` or a struct reports `CodeGenerationFailed`, because `Beat`'s columnar code does not compile yet ([#224](https://github.com/pcshrosbree/Trill/issues/224)), and on `string` the ingress already runs in row mode and reports `TypeNotColumnar`. When the check fails, what happens depends on the payload comparer:

- If Trill expects the comparer to compare values and fallback is allowed, the query builds, the operator falls back to row mode, and `Config.RowModeReporter` reports `NotSupported`, naming `Beat`, `Clip`, `Stitch`, `ExtendLifetime` or `EndEdgeFreeOutputStreamable`. Examples include Trill's member-by-member comparer for `Ev` and default comparers that use a class's `Equals(object)` override or its `IEquatable<T>` implementation. With fallback to row mode disabled, the operator throws `InvalidOperationException` while the query is built.
- If the comparer may compare references, the operator refuses the query while it is built, with `InvalidOperationException`. Examples include the comparer for a class whose column members can hold the class again, a payload type's own `IEqualityComparer<T>`, and a comparer set with `SetProperty().PayloadEqualityComparer` whose expressions use the payload itself, even if it compares values. For `Clip`, another example is a payload type's own `IEqualityComparerExpression<T>` whose expressions use the payload itself. The one exception is `Clip` when Trill knows that its left input holds only start edges and fallback is allowed: it falls back instead of refusing.

Trill decides by the kind of comparer, not by what the comparer does. It expects an `Equals` override to compare values, so the operators also fall back for a class whose `Equals` override compares references, and then read payloads rebuilt from columns as new objects. Row mode is right for such a class on start and end edges where each end edge carries its start edge's object. On such input, with row mode not forced, `Chop`, `Stitch`, an egress that coalesces end edges and `Cache(coalesceEndEdges: true)` throw `InvalidOperationException` while the query runs. `ClipEventDuration` throws nothing and reports the fallback, but gives a different event: clipped by a point at 8, an event from 1 to 7 comes out from 1 to 8. No issue tracks this difference yet, and of the operators' pages only [Cache](operators/cache.md) has a note on it.

## Setting the hook

`Config.RowModeReporter` is a static `Action<RowModeReport>`. Set it before you build your queries:

```csharp
Config.RowModeReporter = report =>
    Console.WriteLine($"{report.Operator.GetType().Name}: {report.Reason} ({report.Detail})");
```

For example, this payload type has a read-only field:

```csharp
public sealed class Reading { public readonly string Sensor; public int Value; }
```

Building a query with this payload type reports the ingress with the reason `TypeNotColumnar` and the detail `field Sensor is read-only`. Downstream operators generally run in row mode too, without reports of their own, because their input is already in rows.

Some operators directly after the ingress do trigger another report. For an ingress built by calling `ToStreamable()` on `StreamEvent`s, Trill fuses certain operators directly after it into a new ingress. These are `Where`, `Select`, `SelectByKey`, the `SelectMany` and `SelectManyByKey` overloads whose selector returns an `IEnumerable<T>`, and the constant-duration overload `AlterEventDuration(n)`. The new ingress makes its own check and reports again. It checks the fused operators' result type first, then the original payload type, so its reason depends on the result type. A `Where` keeps the original payload type, and a `Select` that returns an `int` gives a type that columnar mode supports, so both report the original reason again. `Select(r => new { r.Value })` instead reports `NotSupported` with the detail `the ingress result type is an anonymous type`. The `AlterEventDuration` overloads that take a function are not fused, and add no report.

## What a report contains

| Property | What it holds |
|---|---|
| `Operator` | The operator that falls back: the `IStreamable` instance, or, for egress, the observable the egress method returned. It is typed `object`, so match on its type name. |
| `Reason` | One of the four reasons below. |
| `NonColumnarType` | For `TypeNotColumnar`, the type that failed the check. It may be the operator's input, its output or another type it holds. Otherwise null. |
| `Detail` | A plain-language reason, or null if the operator recorded none. For `TypeNotColumnar`, the rule the type broke. |
| `Diagnostics` | Diagnostics recorded during code generation, or null. They include the compiler's diagnostics if compilation ran. |
| `Exception` | The exception that stopped code generation, or null. |
| `AtSubscribe` | True if the fallback decision was made during a subscription that Trill tracks: through an egress method or `Cache()`. False if it was made while building the query or during an untracked subscription. One untracked path is a direct call to `IStreamable.Subscribe`, which is intended for internal use. |

`report.ToString()` gives a one-line summary, such as `Row mode: <operator> (TypeNotColumnar): field Sensor is read-only`.

## The four reasons

| Reason | When | Look at |
|---|---|---|
| `TypeNotColumnar` | A type the operator would hold in columns cannot be represented as columns. | `NonColumnarType` and `Detail` |
| `CodeGenerationFailed` | Trill tried to generate the operator's columnar code and failed. | `Diagnostics` and `Exception` |
| `PartitionedStream` | The stream is partitioned, and the operator has no columnar form for partitioned streams. | `Detail` is "partitioned streams run in row mode" |
| `NotSupported` | The operator has no columnar form for this query. | `Detail`, when the operator recorded a reason; otherwise null |

### Types that cannot be held in columns

For `TypeNotColumnar`, `Detail` names the first rule the type breaks. Trill stops at the first failure. It follows the table from top to bottom, treating the three consecutive property checks as one group and the two base-class checks as another. For each property, it checks for a missing setter, a non-public getter or setter, and an init-only setter, in that order. It then moves to the next property in reflection order. For the base-class checks, it starts with the nearest base class and checks every field that class declares, auto-property backing fields included, before it moves to the next base class.

| `Detail` | Typical cause |
|---|---|
| `field X has an anonymous type` | A public field whose type is anonymous. |
| `property X has an anonymous type` | An anonymous type with a property whose type is also anonymous. An anonymous type with no such property passes the check without applying the remaining rules. |
| `the type is not public` | Generated code must name the type, so it must be visible outside its assembly. |
| `the type is an inline array` | A struct marked `[InlineArray(n)]`. Reflection returns only the field for its first element, so columns would keep only that element. |
| `field X is not public` | A non-public instance field other than an auto-property's backing field. An F# record stops here, because it keeps its state in fields such as `Key@`. Reflection on a class does not return a private field that a base class declares, so that field falls under `field X of base class B has no column` instead. |
| `field X is read-only` | A `readonly` field, as in a `readonly struct`. |
| `property X has no setter` | A get-only auto-property. |
| `property X is not public` | An auto-property whose getter or setter is not public. |
| `property X has an init-only setter` | A `{ get; init; }` property. A C# positional record stops here. |
| `more than one member is named X` | A class that uses `new` to hide an inherited public field or auto-property. A property that hides an auto-property of the same type does not break this rule, because reflection then returns only the derived property. The hidden base auto-property falls under `property X of base class B has no column` instead. |
| `field X of base class B has no column` | A field that a base class declares and that has no column, such as a private field. |
| `property X of base class B has no column` | A base class's auto-property that has no column, such as one hidden by a property of the same type. |
| `the type is abstract or an interface` | A class that is abstract, or an interface. |
| `the type has no public parameterless constructor` | A class that Trill cannot create. |

A struct skips the last two rules. For types other than anonymous types, columnar mode requires a public type that keeps all its state, including the state its base classes declare, in public, settable fields and auto-properties, no two with the same name. A class must also be concrete and have a public parameterless constructor.

## When the hook is called

- On the thread that builds or subscribes to the query, at the moment the operator decides. It is never called while data flows.
- Once for each fallback decision, with no deduplication. A query built twice reports twice. Map-reduce builds its query in its constructor and again at `Subscribe`, and each build reports. `Multicast` builds its selector once to work out the stream's properties, and that build reports too.
- It is process-wide: it sees reports from every query, and it may be called on several threads at once.
- Not at all when `Config.ForceRowBasedExecution` is set, and not for a code generation failure that throws because fallback to row mode is disabled.
- If the hook throws, the exception is caught and counted in `Config.RowModeReporterFailures`, and the query is built as usual.

Operators that convert between rows and columns on purpose, such as `Union`, do not report. A binary operator also does not report when it converts one input to rows because the other input is already in rows. The operator upstream that fell back has already reported.

**See also:** [Reading the diagrams](introduction.md)
