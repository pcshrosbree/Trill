# Changelog

Notable changes to this fork of Trill. The format is based on [Keep a Changelog 1.1.0](https://keepachangelog.com/en/1.1.0/), and the fork's versions follow [Semantic Versioning 2.0.0](https://semver.org/spec/v2.0.0.html). A release's heading will give its version, which is the release's git tag without the leading `v`.

## [Unreleased]

Changes since the fork started from Microsoft's `master` at commit `b3d6b9bb48`. Related changes are grouped together. The [merged pull requests](https://github.com/pcshrosbree/Trill/pulls?q=is%3Apr+is%3Amerged) give more detail.

### Breaking changes

- **Strings order ordinally by default.** `Min`, `Max`, `TopK`, `SingleOrDefault`, ordered keys and sorted-stream properties compare strings by UTF-16 code unit, as `string.CompareOrdinal` does, not by the current culture. Results no longer depend on the thread's culture, except in the tuple cases below: ASCII capitals sort before lower case ("B" before "a"), and "ä" sorts after "z". Strings inside a `ValueTuple` or `System.Tuple` of 1 to 8 members, or inside a `Nullable<ValueTuple<…>>`, order the same way. A member declared as `object` or as an interface keeps culture order, and so do the string members of a tuple that has a member whose comparison cannot be built (its comparer's constructor or type initializer throws): such a tuple keeps its previous comparison. A type's own `CompareTo` still decides that type's order; `string.CompareOrdinal` inside it gives the fork's order. For culture order in `Min`, `Max` and `TopK`, pass a comparison, such as `(x, y) => string.Compare(x, y, StringComparison.CurrentCulture)`; `Window.TopK` now takes one too, so, as for `Min` and `Max`, an untyped `null` comparer argument to it is ambiguous and does not compile (CS0121). `IsSnapshotSorted` takes no comparison, so sort string keys with `StringComparer.Ordinal` before declaring them sorted.
- **The checkpoint version is now 2.1.0.** Checkpoints from earlier versions are refused, because their sorted state may be in culture order.
- **A class with no `Equals` of its own compares by its members.** A class that neither overrides `Equals(object)` nor implements `IEquatable<T>`, and that columnar mode can hold in columns, now compares and hashes by its public fields and auto-properties as a payload, as a key, and inside tuples that Trill compares member by member, anonymous types, other such classes, and structs that Trill compares field by field ([#319]). It used to compare references, so columnar mode, which rebuilds payload objects, gave wrong rows or threw where row mode did not. Results change, in row mode too. With the key `new PlainKey { A = V % 2 }` over 20 events, `GroupAggregate` gave 20 groups and a self-`Join` on the key no matches; they now give 2 groups and 200 matches. When Trill compares tuples member by member, distinct but member-equal instances of such a class count as equal in corresponding positions. A class moves between "by members" and "by reference" on details such as a private or read-only field, and a class whose members can hold the class again still compares references: [How Trill compares keys and payloads](https://pcshrosbree.github.io/Trill/equality.html) states the rule in full. Such a class's hash changes too, so checkpoints that hold one break.
- **Tuple keys compare member by member, and their hashes change.** Tuple keys (`ValueTuple`, `System.Tuple`, and a `Nullable` of a `ValueTuple`) are compared member by member, and their members' hashes are combined in order, so a tuple's hash is the same in every process when its members' hashes are. A tuple keeps .NET's comparer, and .NET's hash, which can vary by process, if a member's default comparer cannot be built or a member's type leads back to the tuple. Tuple key hashes change, including some that were already the same in every process, such as `Tuple<long, int>`. Checkpoints and binary streams written before hold the old hashes: replay the input to rebuild them ([#239]).
- **Some struct keys now compare and hash by non-public fields too.** A struct key with no public property and no equality of its own is compared and hashed by every instance field, public or not, so distinct keys stop merging; [#231] gives the conditions its fields must meet. Keys of CoreLib's inline arrays, such as `InlineArray2<T>`, all compared equal and now throw `NotSupportedException`. Equality and hashes can change for affected keys: replay the input to rebuild checkpoints and binary streams that hold them ([#231]).
- **Most operators read captured locals once, when the query is built.** This applies to a `bool`, `char`, `string`, built-in number or enum, unless the lambda writes to the variable or passes it by reference. Assigning the variable again afterwards no longer changes the results. Inside a map-reduce function, Trill reads the value at each subscription instead. This also applies to the aggregate in `GroupAggregate` when it uses map-reduce. Reading captured variables this way removes one reason for an operator to fall back to row mode. [Pull request #22](https://github.com/pcshrosbree/Trill/pull/22) has the details. Ingress and egress lambdas also read these captured locals once, when the query is built ([#129]).
- **Atemporal array ingress refuses a wall-clock punctuation interval.** A wall-clock policy whose punctuation interval is not `default(TimeSpan)` now throws `NotSupportedException`, because array ingress cannot honour the interval; before, the interval was ignored ([#106]).
- **Some queries that gave wrong rows now throw.** Rebuilding a class payload from columns can make an end edge miss its start edge. When Trill knows the rows were rebuilt, for a class with column fields, no `Equals(object)` override and Trill's generic default comparer, `Join` and `WhereNotExists` throw `InvalidOperationException` where their output depends on such a missed match ([#198]). After a `Join` that falls back to row mode, `ClipEventDuration` throws, instead of keeping an event open, if a start edge that such an end edge missed is still stored when time moves on or both inputs complete ([#201]). All three checks also cover payload comparers that use the payload itself and that Trill did not build to compare values, such as one set with `SetProperty().PayloadEqualityComparer` or a type's own comparer; Trill's default for a class it compares by its members is not one of them ([#265]). Some missed matches still give wrong rows with no error. Trill can lack the conversion information when a `Where`, a `Union` with one columnar input or a first-level grouping falls back to row mode, and a `Select` drops that information ([#198]). When a `Join` is followed by two `ClipEventDuration` calls, the first drops the conversion marker, leaving the second without it. If a `Join` upcasts a converted class with fields to `object`, an empty base class or an interface, the downstream `ClipEventDuration` can also miss the problem, because it examines the result type ([#201]). A `checked` expression that overflows in a `Select` or `Where` lambda now throws `OverflowException` in columnar mode, as it does in row mode; it used to give the wrapped value ([#295]).
- **With more than one shard, a binary sharded `Query` rejects mismatched recorded redistribution comparers.** With more than one shard, a binary sharded `Query` throws `ShardedKeyComparerMismatchException`, instead of returning a wrong result, when both inputs have a recorded redistribution comparer and the two differ ([#143]).
- **`HoppingWindowLifetime` refuses a negative period.** It now throws `ArgumentException` when called. Before, such a query could run and move each event's start to an earlier time ([#170]).
- **`SessionTimeoutWindow` refuses a timeout of 0 or less.** A timeout of 0 now throws `ArgumentException` when the operator is called. Before, the query could complete without producing any data events.
- **The state serializer writes compiler-generated fields it used to skip, or refuses the type.** When the serializer is created, it throws `SerializationException` if a backing field it now needs to write is read-only or if looking it up by name, ignoring case, does not uniquely identify the intended field. This rules out C# get-only auto-properties (`{ get; }`) in ordinary classes and structs, even when an initializer previously restored the right value. A class can use a private or `init` setter. A readonly struct can use `init`. F# options are refused too. The tested F# value options, struct records and struct unions now round-trip. Newly written fields change the binary format of the types that contain them, including enclosing types. Older checkpoints and binary streams of those types are unsupported and may fail to read or read back wrong values ([#288]).
- **The library and its tests target .NET 10 (`net10.0`) only.**
- **Trill builds against Roslyn 5.13.0.** It now depends on `Microsoft.CodeAnalysis.CSharp` 5.13.0 or later, in place of 3.1.0. A project that references an older version of that package directly gets NuGet's package-downgrade error, NU1605; reference 5.13.0 or later instead. Generated code compiles as C# 7.3.

### Added

- Diagnostics. When Trill's own tests disable fallback to row mode, the exception for a code-generation failure now names the operator and gives the compiler's errors. An application can set `Config.RowModeReporter` to be told about each operator that falls back to row mode.
- An application can set `Config.SchedulerErrorReporter`, an opt-in hook for exceptions on the error path of `StreamScheduler.OwnedThreads` ([#194]).

### Changed

- The binary serializer no longer allocates temporary arrays when reading and writing some values. The bytes it writes do not change. The change comes from Amir Burbea's fork ([#8]).
- The engine references `Microsoft.CodeAnalysis.CSharp` directly, and no longer depends on the Roslyn scripting packages ([#282]).
- The code Trill generates for columnar mode is compiled as C# 7.3. Before, the language version was the newest that the Roslyn loaded by the application supports ([#286]).

### Fixed

- Engine fixes for lost batches in `BinaryPipe`, a `CountAggregate.Sum` that subtracted, wrong `Pivot` results when an interval event ended while its group lived on, `Unpivot` mishandling `int` and `int?` members, `Reduce()` with no arguments throwing after a keyed `Map`, and wrong decisions about columnar mode for some payload types and operators.
- Fixes to code generation. Generated code can reach non-public members of user assemblies. The code generator writes bool, char, string, numeric and enum constants so that they keep their type and value, whatever the current culture.
- Columnar mode. A `GroupAggregate` with a `string` result now falls back to row mode instead of throwing. So does `ConsecutivePairs` when its class payload uses default equality, implements `IEquatable<T>` or overrides `Equals`. On a stream of start edges only, aggregates inside `GroupApply` no longer give later results the group's first start time.
- `Unpivot` uses reference equality when it checks members for null, and boxes value types assigned to a value field whose type is `object` or an interface. It can now run in columnar mode.
- `SessionTimeoutWindow` uses a session's first event to decide where to cut a long session, and with a grouping key it keeps its output in time order. Its XML docs and operator page now say how sessions are cut and which events each execution mode emits.
- Percentiles. `PercentileDiscrete(0)` returns the first value. If `percentile * count` is just above a whole number, `PercentileDiscrete` treats it as that whole number, so `PercentileDiscrete(0.07)` over 100 values gives the 7th value, not the 8th. `PercentileContinuous` and `PercentileDiscrete` can be called directly on a stream, as `Sum` can.
- `TopK`. When payloads tie and their type has no comparison of its own, `TopK` compares their public fields and properties to break most ties, where it used to throw. Its XML docs now say how it orders and ranks results.
- Payload types that columnar mode refuses. Some payload classes hide an inherited public field or auto-property with `new`, so that two of their members have the same name. Columnar ingress threw `ArgumentException` for these classes, even with fallback allowed. A payload whose base class keeps state outside the payload's columns, such as a private field, lost that state in columnar mode. Queries on both kinds of type now run in row mode.
- Columnar code that now compiles. Generated columnar ingress compiles for a class payload that Trill stores whole in one column, such as a class with no public fields or auto-properties. Generated columnar code also compiles for the internal `Ungroup` class used when there is no outer grouping key. Both used to fall back to row mode. In Trill's own tests with fallback disabled, both threw.
- Cached fallbacks. Trill caches a fallback to row mode when code generation throws and fallback is allowed. In Trill's own tests, rebuilding the query with fallback disabled now throws instead of reusing that cached fallback. If a generator declines to generate code without throwing, as `Select` can for some selectors, Trill still falls back to row mode even with fallback disabled.
- Percentiles over large windows. For windows with more than 2^31 - 1 values, `PercentileDiscrete` could return the wrong value and `PercentileContinuous` could loop forever ([#77]).
- `Select` with an object initializer. A columnar `Select` running separately from the ingress could lose the values passed to the constructor, as in `s => new P(s.A) { B = 7 }` ([#82]), or values set by the result type's parameterless constructor ([#107]). It now falls back to row mode when the constructor takes arguments, or when the parameterless constructor is not trivial.
- Columnar mode could return null for a non-null payload whose `operator ==` treated it as null. Generated null checks now test the reference ([#83]).
- Array ingress. Array ingress of `PartitionedStreamEvent` values lost the events in a partly filled last batch ([#95]). `ToAtemporalArrayStreamable` with `TimelinePolicy.Sequence(n)` skipped the value after each sample that ended inside an array segment, and threw `IndexOutOfRangeException` when a sample ended exactly as a batch filled ([#97]). Atemporal array ingress used to throw when called with no policy or with `TimelinePolicy.WallClock()`, and now accepts both ([#106]). All seven public array ingresses now keep every row of an anonymous-type payload in columnar mode. Before the fix, none of the seven reported a fallback to row mode. In the tests, six returned one real row and four rows of zeros for a five-element segment, and the seventh returned a different set of wrong rows. The seven are `ToStreamable` over an array of `StreamEvent` or `PartitionedStreamEvent`, `ToTemporalArrayStreamable`, both `ToPartitionedArrayStreamable` overloads, and `ToAtemporalArrayStreamable` with either timeline policy ([#342]).
- With `Config.UseMultiString`, a columnar `Select` after a `Where` wrote computed strings to the wrong rows ([#102]).
- Low watermarks. A low watermark in an array of `PartitionedStreamEvent` values became a data event in columnar mode ([#109]), and the low watermark that ends `ToPartitionedArrayStreamable` was treated as data in both modes ([#110]). `PointAtEnd` then gave wrong results. On a columnar partitioned stream, the code generated for `ToStreamEventObservable()` did not compile, because of the line that writes low watermarks. The egress fell back to row mode, reported as `CodeGenerationFailed`. It now runs in columnar mode ([#344]).
- A payload that is an `[InlineArray]` struct kept only its first element in columnar mode. It now runs in row mode, and the internal `RowToColumn()` keeps it in rows instead of throwing ([#118], [#122]).
- When Trill cannot write an ingress, egress, `Where` or `Select` lambda as C#, the operator now falls back to row mode. It throws if Trill's own tests disable fallback. It used to throw even when fallback was allowed ([#129]).
- Columnar `Where`. A separate `Where` whose predicate uses the whole payload builds the payload once per row, so calls within one predicate see the same copy. When the `Where` stays columnar, payloads whose constructors have side effects, and class payloads whose predicates change values stored in columns, are still rebuilt at each use ([#119]). A separate columnar `Where` and a `Where` fused into ingress run the predicate on a copy of a struct payload. A separate `Where` runs in row mode when Trill finds a possible write to a struct payload whose parameterless constructor is not trivial, even where the method only reads its argument ([#121], [#222]). These are safeguards, not a contract: a lambda must not change its argument, and what happens when one does is unspecified ([#213], [#222]).
- Custom key comparers. With a comparer on one input only, `Join`, `WhereNotExists` and `ClipEventDuration` could miss matches. An input whose key comparer differs from the one the operator compares keys with is now rehashed, and generated grouping code is cached by hash function ([#140]).
- Expression-tree comparison now tells apart trees it used to count as equal, which made a second aggregate return the first one's result and joins miss matches. Joins decide whether their inputs' comparers differ with the same check as the sharded `Query` guard, and `SetProperty().KeyEqualityComparer` updates stored key hashes ([#152]).
- Patterns. `Afa.Clone()` copies the default accumulator ([#162]). Pattern builders keep the default register and accumulator the caller gives ([#171]), also when `Concat`, `OrConcat` or `KleenePlus` is the first step ([#177]). In columnar mode, a `Detect` made only of multi-element arcs outputs the register after the last arc's transfer, not before it ([#174]).
- `Chop`, the three window lifetime operators and `ExtendLifetime` reject invalid arguments when called, with an exception that names the parameter. Before, some invalid arguments could hang a query, cause division by zero or cause a null-reference error. See Breaking changes for a negative `HoppingWindowLifetime` period ([#170]).
- Null class payloads. In columnar mode, a null class payload stays null when a separate `Where` or `SelectMany` uses the whole payload, and when columnar batches are converted to rows ([#181]). It also stays null in the `Group`, `Shuffle` and `GroupAggregate` key selectors, in multi-element `Detect` accumulators and in `Detect` list arcs. Struct payloads and member-only lambdas are unchanged, anonymous payload types and some anonymous key types are not covered, and a `Shuffle` key selector keeps the old rebuild for punctuation rows ([#188]). A columnar `Shuffle` now copies each data row's null bit into its output batch ([#190]).
- `StreamScheduler.OwnedThreads`. A late `Flush` and four `Shuffle` faults could end the process from a scheduler thread ([#194]). After an observer's callback throws, the scheduler removes its task entry and delivers no further queued callbacks after `OnError` ([#200]).
- A null string sorts first. It used to throw `NullReferenceException` when it was on the left of a comparison, as an ordering value or as a member of an anonymous-type key ([#205]).
- After a binary pipe's batch processing throws, a later call that takes its processing lock rethrows that error, instead of a bare `InvalidOperationException`. Queued batches go back to their pools at most once ([#215]).
- Four partitioned snapshot-window pipes keep a partition punctuation's incoming hash, and a record-class group key no longer throws ([#229]).
- `Cache`. With `inferProperties: true`, it infers properties from data rows only, skipping flush messages ([#233]). `Cache(limit)` counts only data events, and a batch the limit cuts keeps its rows whole ([#244]).
- Building a grouping or join query could end the process with a stack overflow when Trill compared a class by its members and one member was a struct as large as the stack. Building that struct's default comparer now reserves stack room for the struct only when the struct is its own comparer ([#260]).
- Built against Roslyn 3.1.0, Trill failed to generate columnar code when the application loaded Roslyn 5.13.0, so affected queries fell back to row mode or threw ([#284]).
- `IEquatable<T>` keys. When a key type implements `IEquatable<T>` and no earlier rule of Trill's default comparer applies (tuples, for example, have their own rule, [#239]), the default comparer now calls `EqualityComparer<T>.Default`, so row and columnar mode call the same `Equals` and `GetHashCode`. Columnar queries could throw or group wrongly before. For these keys, a null key now equals only a null key and hashes to 0, in every mode; it used to throw. Trill's registered comparers for `decimal`, `TimeSpan`, `DateTime` and `DateTimeOffset` are unchanged ([#291]).
- Some queries could silently give different results in columnar and row mode. When generating columnar code, Trill now checks each binary, unary, `new`, array, initializer and call node for differences in how C# would write or bind it. If a node fails the check, Trill runs the affected operator in row mode and names the node in the fallback report. Examples include F#'s `=` on a record, option, union or tuple, overloads C# could rebind, checked arithmetic and casts, arithmetic on `byte`, `sbyte`, `short` or `ushort`, and `new T[n]`. Some safe calls now fall back too, such as `FirstOrDefault(x => x > 0)` in a `Where`. The `Select` and `Where` pages give examples ([#295]).
- Five operators that match end edges to start edges now fall back to row mode when columnar code cannot use a payload comparer that Trill expects to compare values. They previously threw `InvalidOperationException` while the query was built. `Config.RowModeReporter` reports the fallback as `NotSupported`. This affects `Chop` and `RepetitiveHoppingWindowLifetime`, which share one operator, `Stitch`, `ExtendLifetime` with a negative amount unless Trill knows the stream has a constant duration, the conversion used by `Cache(coalesceEndEdges: true)` and by egresses that coalesce end edges, and the left input of `ClipEventDuration`. Trill expects its member-by-member comparer and a class's `Equals` override or `IEquatable<T>` implementation to compare values. If such an override compares references, the query can throw while it runs, or `ClipEventDuration` can silently end an event later than row mode does. For comparers Trill flags as possibly comparing references, the operators still throw when the query is built, except that `ClipEventDuration` already fell back when its left input was known to hold only start edges. In Trill's own tests, with fallback disabled, all five still throw for any payload comparer that columnar code cannot use ([#289]).
- Null anonymous-type members. A struct key whose field of anonymous type was null, or an anonymous key whose property of anonymous type was null, made `GroupAggregate` throw `NullReferenceException`. Such a member now equals only null and hashes to 0, as with .NET's default comparer; non-null members compare and hash as before. The anonymous-key case is fixed in row mode only: with columnar mode requested, an anonymous key with a property of anonymous type throws `MissingMethodException`, with or without a null member. An anonymous key or payload that is itself null still throws. For the nested anonymous key `new { B = new { A } }`, row-mode checkpoints taken before this fix and after it cannot be restored across the change, in either direction: `Restore` throws `StreamProcessingException`, for grouped windows and for Map/Reduce, though the checkpoint version is 2.1.0 on both sides. The flat key `new { A }` restored both ways ([#297]).
- `Select`, `Pivot` and `Unpivot` box values of value types assigned to `object` members. `Select` and `Unpivot` wrap values of type `T` assigned to `Nullable<T>` members. Before, reading such a member of the result could fail or give the wrong value ([#310]).
- Array ingress and row hashes. Array ingress now sends every batch with the right hash for each row: 0 for rows without a partition key, and the partition hash for partitioned rows ([#373]). In both modes, a `GroupAggregate` over partitioned array ingress could count one value as two groups, give wrong counts or throw `IndexOutOfRangeException` ([#114]). In columnar mode, an aggregate over `ToTemporalArrayStreamable` with start and end extractors could throw `IndexOutOfRangeException`, depending on which queries had run earlier in the process ([#115]). A join over array ingress without a partition key could miss rows ([#373]).
- Windowed aggregates. In columnar mode, a windowed aggregate could give wrong values or wrong window times. That fault is fixed ([#379], [#374]).
- Atemporal array egress. At completion or on a query flush, `ToAtemporalArrayObservable` and `RegisterAtemporalArrayOutput` could send a partly filled array as a segment of the array's full length. The consumer then received the unfilled slots as extra rows, such as default values or, when the generator handed back an array it had used before, rows it had already received. Such a segment now holds only the filled slots. Full arrays are sent as before ([#387], [#388]).

### Documentation

- The operator reference site: an interactive diagram on each operator page, where Trill runs in the browser through .NET WebAssembly and computes the output again when an input event is dragged ([#2]); pages for more operators ([#16], [#18], [#27], [#165], [#173], [#209], [#262]); a browser check of the operator index ([#14]); and a test that runs every diagram's query in both modes ([#161]). The site now builds with DocFX 2.82.0 instead of mdBook. Every article keeps its Markdown and HTML paths. The combined print view is gone. Diagram colours follow the selected site theme or, if none is selected, the operating system preference ([#293]).
- Documentation site updates. Search starts when a reader first uses the search box, instead of loading its index with every page ([#303]). Each operator page has an Overloads section, generated at each build, with the operator's C# and F# signatures and their XML comments other than the exception notes. The site has an API reference, which search covers and which gives the exception notes too, and its top bar shows the fork's logo ([#328]). The site's root is a home page with a live diagram and links to the main sections, in place of a redirect to "Reading the diagrams". Every article has a footer, the top bar links to the repository on GitHub, pages carry link-preview tags, and the 404 page links the home page and the operator index ([#358]). A Get started page shows how to build Trill from source and run a first query in C# or F#, followed by a port of Microsoft's HelloWorld sample. Its programs and their output come from sample projects that CI runs with row mode forced and with columnar mode allowed, checking the output and the expected fallbacks ([#360]). HelloWorld also comes in F#, as this fork's translation of the C# port. Like the first query, it has C# and F# tabs, and CI runs it as it runs the other samples ([#367]). The home page's three cards, for Get started, the operators and the API reference, now come before its diagram, which follows under a "Try it" heading. Each card is a tinted tile, and the whole tile is a link ([#371]). The site uses the new brand files: a new logo in the top bar, a favicon that keeps its colour in a dark theme, and a new link-preview image ([#372]). The site's footer says that the fork's logo is under the MIT licence, like the code and the documentation ([#366]). The site's link-preview image is replaced by one of the new brand images that came with the README's banner ([#386]).
- Notes on the operator and concept pages: where columnar mode differs from row mode, and how to avoid it ([#116], [#202], [#203], [#211], [#216]); a page saying that a lambda must not change its argument ([#213]); what `Config.ForceRowBasedExecution` covers and when row mode is a fallback ([#251]); what the argument checks on `Chop` and `RepetitiveHoppingWindowLifetime` do ([#172]); a hang, in both modes, when a `Select` directly followed by a `SelectMany` whose selector returns an array is fused into the ingress, with forms that complete, such as `Select(r => r.Arr.AsEnumerable()).SelectMany(a => a)` ([#253]); open faults and a question under `Config.AllowFloatingReorderPolicy` ([#263]); how `AlterEventDuration` differs by path for very large durations ([#269]); and the operators that `ConsecutivePairs` and `FollowedByImmediate` are built from ([#279]). A correction on the row-mode page: when columnar code cannot use a payload comparer that Trill expects to compare values, the query builds only if fallback to row mode is allowed ([#314]). The equality page names, for each type that can hold a class Trill compares by its members, whether that comparison holds there: it does in a tuple Trill compares member by member, an anonymous type, a struct Trill compares field by field and another such class. A struct with a public property and no equality of its own takes .NET's comparison, which compares such a class inside it by reference, and a record struct uses its own `Equals` ([#319]). The row-mode page says that an application cannot turn fallback to row mode off, and that where the pages describe fallback disabled or strict columnar mode, they describe what Trill's own tests check ([#362]). It also says which fallbacks strict columnar mode rejects in Trill's own tests: those where generating an operator's columnar code throws, and those where an operator cannot use the payload's equality comparer. Other fallbacks, such as for a type that an operator cannot hold in columns, still happen there ([#368]). The `Where`, `GroupApply` and `ClipEventDuration` pages have a "When you would use it" section, with one or two everyday situations, a small example and the use that Microsoft's *Trill Query Writing Guide* gives for the operator ([#390]).
- Definition lines on the operator pages: first links to written definitions in verification snapshot 1 ([#264]); then every Definition line moved to verification snapshot 2, where 36 pages link to definitions and 16 say the snapshot has none ([#276]); and now every Definition line points to verification snapshot 3, where 39 pages link to definitions and 13 say the snapshot has none ([#391]). Six operator pages reword sentences that snapshot 3 contradicts or leaves open. The `TopK` page no longer promises an order for events that share a rank; it describes the order that Trill's own tests show. The `SessionTimeoutWindow` page marks its argument checks as Trill's, not the definition's. The `Aggregate`, `AlterEventDuration`, `RepetitiveHoppingWindowLifetime` and `ShiftEventLifetime` pages qualify sentences too. The diagram tests now read the `verification-snapshot-3` tag ([#391]).
- XML docs: the rounding claims of `PercentileDiscrete` are qualified ([#64]). The XML docs and a new scheduler page say that a program must call `Stop()` on a `StreamScheduler.OwnedThreads` scheduler before it exits ([#227]). `Pivot` and the two `Select` overloads that take a dictionary of formulas or a single field pair now have summaries and descriptions of their parameters, type parameters and return values. Their remarks begin with "In this version" and describe only behaviour that tests check. For example, `Pivot` throws `NotImplementedException` for the computed key selector `e => e.Key + "x"` ([#300]). The comments for `AlterEventDuration(duration)` and `AlterEventLifetime(startTimeSelector, duration)` now describe `duration` as each event's new duration in ticks. A remark on `AlterEventDuration` explains when the fused and unfused paths give different results for very large durations. Five overloads now document their type parameters and return values ([#301]). The summary of `ConsecutivePairs`, which said it finds patterns of events that are repeated consecutively, now says what it does: within each grouping key, it pairs each event with every event at the next start time, earlier event first, and does not pair events that start at the same time ([#302]). The XML docs for the lifetime operators now describe the existing argument checks. Parameter descriptions state any value requirements, such as "Must be positive." The `<exception>` notes say which arguments cause each method to throw `ArgumentException` or `ArgumentNullException`. A new test checks every note against the code ([#309]). In the same way, the XML docs describe when `withinDuration` causes `ArgumentException` in both `FollowedByImmediate` overloads, and which null arguments cause `ArgumentNullException` in those overloads and in `ConsecutivePairs` ([#311]). They also describe the `maxDuration` checks on `Detect`, the `accumulatorBoolField` checks on `AnyElement` and `AllElement` with an accumulator, and the exceptions those checks throw ([#315]). Tests check the documented exceptions against the code. The summary of `Afa<TInput, TRegister, TAccumulator>` now says what an augmented finite automaton (AFA) is: states identified by integers, a start state, a set of final states, arcs that each lead from one state to one state, a default register and a default accumulator. `Detect` takes an AFA as the pattern to detect. The summary of the static `Afa` class calls its methods factory methods, not extension methods, and its three `Create` overloads now have summaries and descriptions of their parameters, type parameters and return values ([#382]).
- Microsoft's 2018 guides moved from `Documentation/` to `docs/microsoft-guides-2018/`, unchanged. Their README now opens with a note of the fork's own, which says that the guides describe Trill as Microsoft released it and links the fork's documentation and change log. Links to `Documentation/` on `master` no longer work ([#389]).
- The README: what the fork is ([#1]); a shorter opening section ([#3]); a link to the operator reference ([#4]); the plan and the list of fixes ([#23], [#64], [#75]); the title, the maintainer sentence and the planned package name `Rydra.Trill` ([#278]); the maintainer's name ([#281]); the logo on a plate, so that it reads in light and dark themes ([#335]); the first query in F# as well as C#, with a note that an F# record runs in row mode today ([#340]); a new top, with the logo in the heading ([#361]); a statement that the fork's logo and other images are under the MIT licence, like the code ([#366]); a title image from the new brand files ([#372]); and a full-width banner at the top, in place of the plated lockup, shown light or dark to match the reader's theme ([#386]). The README, the site's home page, the package's description and README, and `CITATION.cff` say that the fork targets .NET 10 and is tested on .NET 10 and .NET 11 ([#361]).

### Tests, CI and repository

- New and stricter tests: `int?` members unpivoted into an interface field, the suite run with `MultiString` off, exact join output pairs, and `Where` lambdas that change nothing ([#61], [#183], [#185], [#222]); a keyed-output check for grouping, joins and punctuations, with its row-mode reports ([#230], [#235]); a test-only option that tells a difference of order from a difference of content, both rows with one time trading places within a partition and partitions interleaving differently, and that can record a base build's output, then hand a tested build's own events on in the base build's order ([#236]); row-mode reports for tuple keys with null anonymous-type members, with a cross-process check of sharded tuple-key hashes ([#252]); F# key tests that compare results with row-mode output recorded as literals, rather than with a query run in the same mode ([#313]); a `Pivot` test of a `long` key bound to a `long?` member ([#316]); and five binding tests that check the exception's message or parameter name instead of its `Source`, which can name another assembly once the runtime inlines `Expression.Bind` ([#318]). For each of the seven array ingress routes that `AnonymousPayloadArrayIngressTests` already tested, a test sends anonymous-type payloads in one segment of one row more than a batch holds, and checks that every row keeps its values ([#369]). Eighteen test classes that ran only in Trill's default mode also run in row mode ([#375]).
- An F# test project, run once per execution mode in CI ([#285]). A CI job builds the README's F# program and runs it with row mode forced and with columnar mode allowed ([#340]).
- The test framework. SimpleTesting and FSharpTesting moved from MSTest 2.2.10 and Microsoft.NET.Test.Sdk 17.4.0 to MSTest 4.5.3 and Microsoft.NET.Test.Sdk 18.13.0. Thirty-two disorder tests that passed whether or not ingress threw now require `IngressException` ([#365]). To prepare for MSTest 4, the internal `ConfigModifier` moved from the engine into SimpleTesting. A scope opened by `ConfigModifier` can now be closed on any thread. SimpleTesting runs one test at a time ([#359]). The C# tests build against FSharp.Core 10.1.405 ([#357]). The tests now run on Microsoft.Testing.Platform instead of VSTest. `global.json` selects it as the runner for `dotnet test`, and CI and `CONTRIBUTING.md` name the test project with `--project`, as in `dotnet test --project Sources/Test/SimpleTesting/SimpleTesting.csproj -c Release`; filters and `-p:` properties are unchanged. SimpleTesting and FSharpTesting no longer use Microsoft.NET.Test.Sdk, and use Microsoft.Testing.Extensions.TrxReport 2.5.3 for TRX reports. The platform collects usage data unless `TESTINGPLATFORM_TELEMETRY_OPTOUT` or `DOTNET_CLI_TELEMETRY_OPTOUT` is `1`; CI sets both ([#377]).
- Build and dependencies. `Directory.Packages.props` sets the shared package versions, with exceptions for some projects, and `nuget.config` makes nuget.org the only package source. A committed `global.json` sets the lowest .NET SDK the build accepts, 10.0.405, and the build uses the newest .NET 10 SDK installed at or above it. Six CI jobs take their .NET 10 SDK from that file and fail if the SDK's major version is wrong. The package install jobs ask for `10.0.x` themselves ([#333], [#354]). The C# and F# tests, the performance tests and the README's F# program move from System.Reactive 5.0.0 to 7.0.0. Only the C# and performance tests drop System.Reactive.Linq. The package install check moves from System.Reactive 6.0.1 to 7.0.0 ([#356]). The C# and performance tests move from Newtonsoft.Json 13.0.1 to 13.0.4 ([#355]). The docs site's diagrams use the central System.Reactive 7.0.0 ([#363]). The package depends on neither System.Reactive nor Newtonsoft.Json, and its dependencies are unchanged.
- Checks. StyleCop.Analyzers 1.3.180, in place of 1.0.2, checks the engine in Release builds as well as Debug. Its rules moved from `.ruleset` files into `Sources/.editorconfig`, and the 15 rules that 1.3.180 newly reports and that stay off each give a reason there ([#334], [#338]). Engine code that calls the internal batch ingress, which only tests may use, fails to build with the diagnostic `TRILL0001` ([#346]). `.gitattributes` stores and checks out text files with LF line endings, and marks binary files ([#350]). A Dependabot configuration names the NuGet project folders and covers GitHub Actions ([#333], [#336]). The configuration also checks the .NET SDK in `global.json` weekly, skipping major versions, and its NuGet entry includes `/docs/site`, the folder that holds the DocFX tool manifest. GitHub's documentation does not say whether Dependabot checks such a manifest. Its commit messages and pull request titles start with `build(deps):` for NuGet and the SDK, and with `ci(deps):` for GitHub Actions ([#353]).
- CI: added with the fork's first pull request, and run on .NET 11 beside .NET 10 ([#1], [#250]). The CodeQL workflow pins its actions by commit, as the other workflows do, and no longer has conditions for Swift, which its language list does not include ([#329]). A workflow adds an advisory Claude Code review of pull requests. It skips drafts, pull requests from forks or from Dependabot, and pull requests labelled `no-claude-review` ([#385]).
- CodeRabbit review settings ([#182]) and the Trill brand assets ([#280]), with the full-colour lockup on a plate ([#320]) and a note in the brand guide on which reversed file goes on which plate ([#339]). The brand assets now have a new layout under `assets/`, where `assets/README.md` says which file to use. The artwork is Peter Shrosbree's own work and is under the repository's MIT licence, which grants no right in the name "Trill" ([#366]). The README, the package icon and the docs site use the new files, and the 46 old images in `assets/brand/` and their guide are removed ([#372]). The symbol also comes in one-colour versions in `assets/logo/` ([#378]). In `assets/`, 28 images are replaced, among them the README banner, the GitHub social preview, the link card and the Open Graph image, each light and dark, as SVG and PNG. Twenty-five are added: a content background for slides, a simple symbol for 32 px and below in four colourings, and an SVG favicon ([#386]).
- The `GroupStreamable.tt` template now writes the nested grouping's code as the checked-in `GroupStreamable.cs` has it, so regenerating that file no longer undoes an earlier change to nested grouping. Trill's behaviour does not change ([#327]). New tests check the earlier change to nested grouping, which the template now keeps. In them, a nested grouping on partitioned array ingress falls back to rows, with a new object for each payload, and its stream's properties say so. With a payload comparer that compares references, a keyed `Join`, a keyed `WhereNotExists` and a `ClipEventDuration` inside `GroupApply` then throw in columnar mode when their output depends on an end edge, instead of giving rows that row mode does not give ([#332]).
- An internal switch, `Config.ArraySegmentFlush`, off by default, makes array ingress send its batch at the end of an input segment once the batch holds a set number of rows, or once a set time has passed since the first segment end at which it held rows. An application cannot set it; only Trill's own tests do, and with it off nothing changes. `ArraySegmentFlushTests` runs each array ingress route with the switch on and off, and separate tests cover checkpoint and restore ([#383]).
- `SECURITY.md` asks for vulnerability reports through GitHub's private vulnerability reporting on this repository, not to Microsoft, and Microsoft's `azure-pipelines.yml` is removed ([#287]). It says that until the fork's first release only `master` is supported, and that security fixes are made there, and it gives an e-mail address for reporters who cannot use GitHub's private reporting ([#348]).
- Contributing. `CODE_OF_CONDUCT.md` adopts the Contributor Covenant 2.1. `CONTRIBUTING.md` says that a contribution is under the MIT licence unless its contributor says otherwise, with no contributor licence agreement to sign and no sign-off line, and asks contributors to say if AI tools wrote a substantial part of a change ([#347]). The repository has issue forms for bug reports, feature requests, documentation and questions, and a pull request template ([#349]). `CITATION.cff` lets GitHub offer a citation for the repository ([#351]). `CODEOWNERS` has GitHub request the maintainer's review when someone else opens a pull request that is not a draft ([#352]).
- Packaging. The engine is packed from its project file as the NuGet package `Rydra.Trill`, with a symbol package and Source Link, in place of Microsoft's `.nuspec`. A workflow installs the package into a new console project on Linux, Windows and macOS and runs a query in columnar mode. The assembly is now fully signed on every operating system. LICENSE adds the fork's copyright line. No package is published yet ([#298]). The release checklist in `docs/packaging.md` requires the commit's macOS build-and-test jobs to pass in CI or, if no macOS runner took them, the same tests run on a Mac at that commit to give the same totals as the Ubuntu job ([#307]). The package icon is the fork's new symbol on a dark tile, at 128 x 128 pixels ([#372]).

[Unreleased]: https://github.com/pcshrosbree/Trill/compare/b3d6b9bb48fad935d3a862ef0a0b072b80a647fb...master
[#1]: https://github.com/pcshrosbree/Trill/pull/1
[#2]: https://github.com/pcshrosbree/Trill/pull/2
[#3]: https://github.com/pcshrosbree/Trill/pull/3
[#4]: https://github.com/pcshrosbree/Trill/pull/4
[#8]: https://github.com/pcshrosbree/Trill/pull/8
[#14]: https://github.com/pcshrosbree/Trill/pull/14
[#16]: https://github.com/pcshrosbree/Trill/pull/16
[#18]: https://github.com/pcshrosbree/Trill/pull/18
[#23]: https://github.com/pcshrosbree/Trill/pull/23
[#27]: https://github.com/pcshrosbree/Trill/pull/27
[#61]: https://github.com/pcshrosbree/Trill/pull/61
[#64]: https://github.com/pcshrosbree/Trill/pull/64
[#75]: https://github.com/pcshrosbree/Trill/pull/75
[#77]: https://github.com/pcshrosbree/Trill/pull/77
[#82]: https://github.com/pcshrosbree/Trill/pull/82
[#83]: https://github.com/pcshrosbree/Trill/pull/83
[#95]: https://github.com/pcshrosbree/Trill/pull/95
[#97]: https://github.com/pcshrosbree/Trill/pull/97
[#102]: https://github.com/pcshrosbree/Trill/pull/102
[#106]: https://github.com/pcshrosbree/Trill/pull/106
[#107]: https://github.com/pcshrosbree/Trill/pull/107
[#109]: https://github.com/pcshrosbree/Trill/pull/109
[#110]: https://github.com/pcshrosbree/Trill/pull/110
[#114]: https://github.com/pcshrosbree/Trill/issues/114
[#115]: https://github.com/pcshrosbree/Trill/issues/115
[#116]: https://github.com/pcshrosbree/Trill/pull/116
[#118]: https://github.com/pcshrosbree/Trill/pull/118
[#119]: https://github.com/pcshrosbree/Trill/pull/119
[#121]: https://github.com/pcshrosbree/Trill/pull/121
[#122]: https://github.com/pcshrosbree/Trill/pull/122
[#129]: https://github.com/pcshrosbree/Trill/pull/129
[#140]: https://github.com/pcshrosbree/Trill/pull/140
[#143]: https://github.com/pcshrosbree/Trill/pull/143
[#152]: https://github.com/pcshrosbree/Trill/pull/152
[#161]: https://github.com/pcshrosbree/Trill/pull/161
[#162]: https://github.com/pcshrosbree/Trill/pull/162
[#165]: https://github.com/pcshrosbree/Trill/pull/165
[#170]: https://github.com/pcshrosbree/Trill/pull/170
[#171]: https://github.com/pcshrosbree/Trill/pull/171
[#172]: https://github.com/pcshrosbree/Trill/pull/172
[#173]: https://github.com/pcshrosbree/Trill/pull/173
[#174]: https://github.com/pcshrosbree/Trill/pull/174
[#177]: https://github.com/pcshrosbree/Trill/pull/177
[#181]: https://github.com/pcshrosbree/Trill/pull/181
[#182]: https://github.com/pcshrosbree/Trill/pull/182
[#183]: https://github.com/pcshrosbree/Trill/pull/183
[#185]: https://github.com/pcshrosbree/Trill/pull/185
[#188]: https://github.com/pcshrosbree/Trill/pull/188
[#190]: https://github.com/pcshrosbree/Trill/pull/190
[#194]: https://github.com/pcshrosbree/Trill/pull/194
[#198]: https://github.com/pcshrosbree/Trill/pull/198
[#200]: https://github.com/pcshrosbree/Trill/pull/200
[#201]: https://github.com/pcshrosbree/Trill/pull/201
[#202]: https://github.com/pcshrosbree/Trill/pull/202
[#203]: https://github.com/pcshrosbree/Trill/pull/203
[#205]: https://github.com/pcshrosbree/Trill/pull/205
[#209]: https://github.com/pcshrosbree/Trill/pull/209
[#211]: https://github.com/pcshrosbree/Trill/pull/211
[#213]: https://github.com/pcshrosbree/Trill/pull/213
[#215]: https://github.com/pcshrosbree/Trill/pull/215
[#216]: https://github.com/pcshrosbree/Trill/pull/216
[#222]: https://github.com/pcshrosbree/Trill/pull/222
[#227]: https://github.com/pcshrosbree/Trill/pull/227
[#229]: https://github.com/pcshrosbree/Trill/pull/229
[#230]: https://github.com/pcshrosbree/Trill/pull/230
[#231]: https://github.com/pcshrosbree/Trill/pull/231
[#233]: https://github.com/pcshrosbree/Trill/pull/233
[#235]: https://github.com/pcshrosbree/Trill/pull/235
[#236]: https://github.com/pcshrosbree/Trill/pull/236
[#239]: https://github.com/pcshrosbree/Trill/pull/239
[#244]: https://github.com/pcshrosbree/Trill/pull/244
[#250]: https://github.com/pcshrosbree/Trill/pull/250
[#251]: https://github.com/pcshrosbree/Trill/pull/251
[#252]: https://github.com/pcshrosbree/Trill/pull/252
[#253]: https://github.com/pcshrosbree/Trill/pull/253
[#260]: https://github.com/pcshrosbree/Trill/pull/260
[#262]: https://github.com/pcshrosbree/Trill/pull/262
[#263]: https://github.com/pcshrosbree/Trill/pull/263
[#264]: https://github.com/pcshrosbree/Trill/pull/264
[#265]: https://github.com/pcshrosbree/Trill/pull/265
[#269]: https://github.com/pcshrosbree/Trill/pull/269
[#276]: https://github.com/pcshrosbree/Trill/pull/276
[#278]: https://github.com/pcshrosbree/Trill/pull/278
[#279]: https://github.com/pcshrosbree/Trill/pull/279
[#280]: https://github.com/pcshrosbree/Trill/pull/280
[#281]: https://github.com/pcshrosbree/Trill/pull/281
[#282]: https://github.com/pcshrosbree/Trill/pull/282
[#284]: https://github.com/pcshrosbree/Trill/pull/284
[#285]: https://github.com/pcshrosbree/Trill/pull/285
[#286]: https://github.com/pcshrosbree/Trill/pull/286
[#287]: https://github.com/pcshrosbree/Trill/pull/287
[#288]: https://github.com/pcshrosbree/Trill/pull/288
[#289]: https://github.com/pcshrosbree/Trill/pull/289
[#291]: https://github.com/pcshrosbree/Trill/pull/291
[#293]: https://github.com/pcshrosbree/Trill/pull/293
[#295]: https://github.com/pcshrosbree/Trill/pull/295
[#297]: https://github.com/pcshrosbree/Trill/pull/297
[#298]: https://github.com/pcshrosbree/Trill/pull/298
[#300]: https://github.com/pcshrosbree/Trill/pull/300
[#301]: https://github.com/pcshrosbree/Trill/pull/301
[#302]: https://github.com/pcshrosbree/Trill/pull/302
[#303]: https://github.com/pcshrosbree/Trill/pull/303
[#307]: https://github.com/pcshrosbree/Trill/pull/307
[#309]: https://github.com/pcshrosbree/Trill/pull/309
[#310]: https://github.com/pcshrosbree/Trill/pull/310
[#311]: https://github.com/pcshrosbree/Trill/pull/311
[#313]: https://github.com/pcshrosbree/Trill/pull/313
[#314]: https://github.com/pcshrosbree/Trill/pull/314
[#315]: https://github.com/pcshrosbree/Trill/pull/315
[#316]: https://github.com/pcshrosbree/Trill/pull/316
[#318]: https://github.com/pcshrosbree/Trill/pull/318
[#319]: https://github.com/pcshrosbree/Trill/pull/319
[#320]: https://github.com/pcshrosbree/Trill/pull/320
[#327]: https://github.com/pcshrosbree/Trill/pull/327
[#328]: https://github.com/pcshrosbree/Trill/pull/328
[#329]: https://github.com/pcshrosbree/Trill/pull/329
[#332]: https://github.com/pcshrosbree/Trill/pull/332
[#333]: https://github.com/pcshrosbree/Trill/pull/333
[#334]: https://github.com/pcshrosbree/Trill/pull/334
[#335]: https://github.com/pcshrosbree/Trill/pull/335
[#336]: https://github.com/pcshrosbree/Trill/pull/336
[#338]: https://github.com/pcshrosbree/Trill/pull/338
[#339]: https://github.com/pcshrosbree/Trill/pull/339
[#340]: https://github.com/pcshrosbree/Trill/pull/340
[#342]: https://github.com/pcshrosbree/Trill/pull/342
[#344]: https://github.com/pcshrosbree/Trill/pull/344
[#346]: https://github.com/pcshrosbree/Trill/pull/346
[#347]: https://github.com/pcshrosbree/Trill/pull/347
[#348]: https://github.com/pcshrosbree/Trill/pull/348
[#349]: https://github.com/pcshrosbree/Trill/pull/349
[#350]: https://github.com/pcshrosbree/Trill/pull/350
[#351]: https://github.com/pcshrosbree/Trill/pull/351
[#352]: https://github.com/pcshrosbree/Trill/pull/352
[#353]: https://github.com/pcshrosbree/Trill/pull/353
[#354]: https://github.com/pcshrosbree/Trill/pull/354
[#355]: https://github.com/pcshrosbree/Trill/pull/355
[#356]: https://github.com/pcshrosbree/Trill/pull/356
[#357]: https://github.com/pcshrosbree/Trill/pull/357
[#358]: https://github.com/pcshrosbree/Trill/pull/358
[#359]: https://github.com/pcshrosbree/Trill/pull/359
[#360]: https://github.com/pcshrosbree/Trill/pull/360
[#361]: https://github.com/pcshrosbree/Trill/pull/361
[#362]: https://github.com/pcshrosbree/Trill/pull/362
[#363]: https://github.com/pcshrosbree/Trill/pull/363
[#365]: https://github.com/pcshrosbree/Trill/pull/365
[#366]: https://github.com/pcshrosbree/Trill/pull/366
[#367]: https://github.com/pcshrosbree/Trill/pull/367
[#368]: https://github.com/pcshrosbree/Trill/pull/368
[#369]: https://github.com/pcshrosbree/Trill/pull/369
[#371]: https://github.com/pcshrosbree/Trill/pull/371
[#372]: https://github.com/pcshrosbree/Trill/pull/372
[#373]: https://github.com/pcshrosbree/Trill/pull/373
[#374]: https://github.com/pcshrosbree/Trill/pull/374
[#375]: https://github.com/pcshrosbree/Trill/pull/375
[#377]: https://github.com/pcshrosbree/Trill/pull/377
[#378]: https://github.com/pcshrosbree/Trill/pull/378
[#379]: https://github.com/pcshrosbree/Trill/issues/379
[#382]: https://github.com/pcshrosbree/Trill/pull/382
[#383]: https://github.com/pcshrosbree/Trill/pull/383
[#385]: https://github.com/pcshrosbree/Trill/pull/385
[#386]: https://github.com/pcshrosbree/Trill/pull/386
[#387]: https://github.com/pcshrosbree/Trill/issues/387
[#388]: https://github.com/pcshrosbree/Trill/pull/388
[#389]: https://github.com/pcshrosbree/Trill/pull/389
[#390]: https://github.com/pcshrosbree/Trill/pull/390
[#391]: https://github.com/pcshrosbree/Trill/pull/391
