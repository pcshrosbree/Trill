# Rules left out of the formal layer (term 6)

> Term 6 of the formal layer's terms: "A rule about internal state that no output can distinguish is not part of a
> formal definition. List each one you leave out, with its id and why." One line per rule left out, in the form
> `<file>.md <id>: <reason>`, read by the rule-coverage report (another session 2026-12-09 180631Z item 2). Each
> reason is the batch author's own, from its last report's "Left out" list. Compiled 2026-12-09 from the four batches'
> last reports (batch 1 round 14, batch 2 round 6, batch 3 round 22, batch 4 round 2, which says "unchanged"), against
> the coverage report at `bae0dfe1c` (`[withheld: record/work/rule-coverage-bae0dfe1c-20261209.md]`).

## Whole rules left out (cited by no module)

_temporal-model.md M15: cached key hashes and recomputation have no specified output effect (batch 1; batches 2 and 3 the same: "stored hashes have no specified role in results").
RULINGS.md RG9: an interval end opening a window that changes no output snapshot is expressly unobservable (batch 1).
Where.md C1: absence-bit polarity has no effect on specified outputs (batch 2).
Select.md C1: duplicated documentation supplies no independent output rule (batch 2; a duplicated summary, not internal state).
Aggregate.md R14: storage, sharing, temporary states and execution schedules without distinguishable output (batch 3).
Aggregate.md R15: storage, sharing, temporary states and execution schedules without distinguishable output (batch 3).

## Parts of rules left out (the rule itself is cited, so it is not listed above)

> The authors also left out these parts of rules whose other parts the code formalises and cites. They are kept here as
> notes, not as lines, so that the report does not read them as "left out but cited".
>
> - `RULINGS.md` RG8: "discarded calls and internal execution leaving no output trace are unobservable" (batch 1).
> - `_temporal-model.md` M19, M30: "internal batch layout and storage strategy are unobservable; delivery obligations
>   remain represented" (batch 1).
> - `Where.md` A2: "invocation counts with no observable effect; observable decisions and responses to paired
>   disagreements remain parameters" (batch 2).
> - `Select.md` A2: "invocation counts with no observable effect; physical-row and logical-event readings coincide on
>   interval input" (batch 2).
> - `Aggregate.md` R11 (with R14, R15): "storage, sharing, temporary states and execution schedules without
>   distinguishable output" (batch 3).
> - `Aggregate.md` R13, A3, A6; `Sum.md` A8: "invocation counts and internal evaluation schedules without specified
>   observable consequences" (batch 3).
> - `RULINGS.md` RG5, RG40; `Sum.md` A8; `Aggregate.md` A3: "internal distinctions between bare-failure
>   representations; empty interrupted named refusals retain independent RG5 permission" (batch 3). The form of a
>   named edge refusal across the eight modules is KNOWN-LIMITS 31.
> - `Join.md` Event form, "nothing is ever removed" for start-only inputs: "internal storage behavior; unbounded output
>   lifetimes remain represented"; and storing arrivals only before the other side's end-of-stream: "internal retention
>   strategy without an independently distinguishable complete output" (batch 4; the Event form has no id).
> - `GroupApply.md` R2, "materialized key/hash columns: physical implementation detail; payload, lifetime and form
>   preservation remain checked"; R14, "batching and compiler Map/Reduce rewrite: execution structure"; R16,
>   "allocation and sharing of aggregate instances: internal state organization; its scope condition remains
>   `groupStateLocal`" (batch 4).
>
> Withdrawn rules the authors also listed, which need no line (the report counts them as withdrawn): `Where.md` R8,
> `TumblingWindowLifetime.md` R5 (batch 2).
