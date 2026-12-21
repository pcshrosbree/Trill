# How the comparer judges inexact aggregates under M9

The rule for comparing a Sum or an Average result of an inexact type with its definition, under model M9
(`_temporal-model.md`). `Sum.md` A4 and `Average.md` A3 and A5 leave the comparison to this rule: it belongs to the
comparison, and it adds no reading to either definition. Placed in the definitions on 2026-12-05 (`RULINGS.md` RG43).

**Where the text comes from.** The sections from "Which aggregates" to "Controls for the new comparer version" are
those of `[withheld: record/work/proposal-m9-inexact-compare-20261204-v2.md]`, carried word for word except where
one of the owner's rulings listed next changes them. Each changed passage names its ruling. That file was written to
the owner: in carried text "you" and "your" are the owner.

**The rulings cited.** Where they differ, the later governs. The files are in `[withheld: record]`.

- "2026-12-03 ~14:05": `[withheld: record/RULING-20261203-1405-m9-inexact-compare.md]`, which accepted the rule with changes.
- "2026-12-04 ~14:09": `[withheld: record/RULING-20261204-1409-rg36-bound-source-same-f7-plan.md]`; its item 2f
  reads "Item 7 of the 12-03 14:05 ruling stands." (Added at pin ar by the advisor's adjudication of
  2026-12-20 07:01 under the owner's word of 2026-12-18 18:38: the Status section cites it.)
- "~14:48", "~15:06" and "~15:34", given with no date: the owner's bound rulings of 2026-12-04
  (`[withheld: record/RULING-20261204-1448-rump-admitted-bound-zones-rg20-same.md]`,
  `[withheld: record/RULING-20261204-1506-1448-governs-margins-parity-r6.md]`,
  `[withheld: record/RULING-20261204-1534-wboth-same-runner-slip-model-checks.md]`).
- "13:49": 2026-12-05, `[withheld: record/RULING-20261205-1349-bound-v2-answers.md]`; its words are in
  `[withheld: record/OWNER-PASTE-20261205-1349-bound-v2-answers.md]`, below the header.
- "~14:00": 2026-12-05, `[withheld: record/RULING-20261205-1400-rg33-cs837.md]`.
- "~14:06": 2026-12-05, `[withheld: record/RULING-20261205-1406-etaw-containment-matches-c.md]`, three answers of ~14:04 to
  ~14:08. Each answer is an option that the owner chose; the option's text is quoted as the file gives it.
- "~14:33": 2026-12-05, `[withheld: record/RULING-20261205-1433-pinq-findings.md]`, three answers on the findings of the read of
  this file as first placed (`defcheck-pinq-20261205.RESULT.md`). Each answer is an option that the owner chose.

Each folded passage names the RESULT file that carries its check; the RESULT files are in
`[withheld: record/work/]` and each names its report.

**Labels.** Each statement that the rulings of 2026-12-04 and 2026-12-05 add or change carries one of three labels.
Text carried from the proposal of 2026-12-03 keeps the form it had.

- **DERIVED:** quoted from an admitted source, or derived by one checker and confirmed by the other. The RESULT's own
  word (QUOTED, IMPLIES, CONFIRMED) is given beside it.
- **CONVENTION:** your ruling, where no source or derivation decides.
- **ASSUMPTION:** a condition that a bound rests on and that no admitted source gives.

## Which aggregates

Sum and Average over `float`, `double` and `Complex`, and Aggregate positions built from them. `Complex` is checked
part by part, since complex addition adds the real parts and the imaginary parts separately. That Average's division
by the count, and the bounds, apply part by part, to the real part and to the imaginary part, each in the scalar
rounding model, is an ASSUMPTION (labelled so by ruling of 2026-12-05, ~14:33, answer 2;
`defcheck-pinq-20261205.RESULT.md`, finding 4: "the RESULTs cover float and double"). It is listed in "What the
figures rest on". Integer types and
`decimal` stay exact comparisons. The admitted sources say nothing about how `decimal` rounds, so it gets no bound.

## The rule, for one output value `v` at time `t`

Let `X` be the snapshot's non-null values at `t`, and `n` how many there are.

(In this heading and the line above, `t` is the time. From rule 3 on, `t` is the rulings' symbol for the combined
unit roundoff, `(1+u)(1+w) − 1`; the time is not named again.)

Where the snapshot at `t` is empty there is no output (`Sum.md` R2; `Average.md` R2), and an output there is judged
by those two rules, not by rule 1 or rule 3 below (~14:33, answer 2).

1. **All null** (`n` = 0, snapshot not empty). This rule applies to Sum (~14:33, answer 1): `v` must be 0 (C3). A
   result of negative zero passes as zero
   (CONVENTION; 2026-12-03 ~14:05, item 2: "Rule 1: a result of negative zero passes as zero."). Anything else is a
   finding against M9 and C3. In your example, 2.7755575615628914e-17 on [1,2) is such a finding.
   For an all-null Average, `Average.md` A6 stays open, and whatever comes out is reported as informational. There is
   no new convention. (CONVENTION; ~14:33, answer 1, "Sum only; Average open (Recommended)", whose text is: "Rule 1
   applies to Sum. For an all-null Average, A6 stays open and whatever comes out is reported as informational. No
   new convention." A6 is "The value for a non-empty snapshot whose values are all null (V2, V4)", and it says:
   "Convention C3 of `Sum.md` was decided for Sum only.")
2. **Special values in `X`.**
   - If `X` holds a NaN, or both +∞ and −∞, every order of addition gives NaN, so `v` must be NaN. Any other value is
     a finding.
   - If `X` holds +∞ but no NaN or −∞, `v` must be +∞, and likewise for −∞. This holds only if the finite values of
     `X` cannot overflow in any order: rule 3's test, applied to the finite values alone. Where `X` holds no finite
     value, that set is empty, and an empty set cannot overflow: with `X` = {+∞}, `v` must be +∞ (~14:33, answer 2).
     Any other value is then a finding. Otherwise the case is informational.
     (CONVENTION; 2026-12-03 ~14:05, item 1: "Rule 2, one infinity:
     "the result must be that infinity" holds only if the finite values cannot overflow in any order (rule 3's test,
     applied to the finite values alone). Otherwise the case is informational. Example to record: -1e308, -1e308,
     +infinity can give NaN.")
   - The example, recorded as the ruling asks: the values −1e308, −1e308 and +∞ can give NaN.
3. **All finite.** Let `S` be the exact sum of `X`, computed with exact fractions, and `A` the sum of the absolute
   values. Let `u` be the unit roundoff: 2^-53 for `double`, 2^-24 for `float`. The bound is
   `B = γ(n−1) · A`, where `γ(k) = k·u / (1 − k·u)`.
   - If `A · (1 + γ(n−1))` is at most the type's largest finite value, no order of addition can overflow. Then `v` must
     be finite, and its residue `|v − S|` is judged by the three zones below. A NaN or an infinity is a finding
     against M9.
   - Otherwise some order of addition may overflow, and the case is informational.

   **The three zones** (CONVENTION; ruling of ~14:48, item 2c: "Three zones, for Sum and for Average. Within B:
   passes. Between B and W: informational, reported with the permission that would explain it. Beyond W: a finding
   against M9. The overflow test is unchanged, as you found."; changed by the ruling of 2026-12-05, 13:49, items 2
   and 3, which are quoted in "How the figures share the middle zone, and the outer edge" below):
   - **Within B,** `|v − S| ≤ B`: passes. A residue within B always passes, and that test comes first (13:49, item 3).
   - **Between B and W:** informational, reported with every figure of W that the residue fits within (13:49,
     item 2).
   - **Beyond W:** a finding against M9. The outer edge is `max(B, W_BOTH)`, and a finding beyond W says that W_BOTH
     rests on the assumption (13:49, item 3; the assumption is "The assumption W_BOTH rests on", below).

   W and its permissions are in "The wider bound W" below. B itself is unchanged (~14:48, item 2b: "B stays as
   accepted on 12-03").

   **Conditions of rule 3** (~15:34, item 1c; `bound-w-check-20261204.RESULT.md`, "Conditions both reads require";
   `bound-quote-20261204.RESULT.md`, "rule 3 does not state n ≥ 1 and (n−1)u < 1 (at equality γ is undefined): to be
   stated in the fold"):
   - `n ≥ 1`. (`n` = 0 is rule 1.)
   - `(n−1)·u < 1`, for B's γ form, and `(n−1)·t < 1`, for the γ form in `t`. Where `(n−1)·t` is not below 1, the case
     is informational (CONVENTION; ~15:34, item 1c: "Where (n-1)t is not below 1, the case is informational").
     (The folder's note: `t` is larger than `u` by its definition, so this includes every case where `(n−1)·u` is not
     below 1.)
   - No overflow. This stays with rule 3's test above (~15:34, item 1c: "Overflow stays with rule 3's test"). The
     test and "`v` must be finite" hold under higher precision too (DERIVED; `bound-rederive-20261204.RESULT.md`,
     claims 2 and 5: CONFIRMED, "claim 2 and 'v is finite' survive nested wider rounding").
   - For Average, division by an exactly represented `n` (rule 4).
4. **Average:** compare `v` with `S / n` using the total tolerance `B / n + u · (|S| + B) / n + η/2`. The second term
   allows for rounding in the division. The third term allows for a division whose result is subnormal; `η` is the
   smallest positive subnormal of the result type.
   - **The assumption that Average is the sum divided by the count** (2026-12-03 ~14:05, item 3: "Average: state the
     assumption that the value is the sum divided by the count, and cite where Average's definition says so. If the
     definition does not say so, tell me before building the rule."). Comparing `v` with `S / n` assumes that the
     value of an Average is the sum of the values that count divided by their number. Average's definition says so,
     in `Average.md` R1: the payload "is the mean of `N_k(t)`: the sum of its values divided by their number". The
     ground that R1 gives for it is the owner's ruling of 2026-12-03, 15:54 (`RULINGS.md` RG31).
   - **The third term is a correction** (~14:48, item 2a: "Average's η/2 is a correction, not a margin. Your example
     fails on any machine. Add η/2 to Average's tolerance in rule 4, where η is the smallest positive subnormal of
     the result type."; ~15:06, item 1c: "η/2 where a clean read confirms it is sufficient, otherwise η. Rule 4 gains
     an absolute term either way"). Without it the tolerance fails on inputs `η`, 0: `ŝ = S = η`, where `ŝ` is the
     rounded sum before the division and not the output `v` (renamed 2026-12-05; ~14:33, answer 2); the division
     gives 0 (ties to even), and the error `η/2` is above `γ(1)·η` (`bound-rederive-20261204.RESULT.md`, claim 4).
     That
     `η/2` is sufficient where no wider precision is used is DERIVED: the composition `|fl(z) − z| ≤ u·|z| + η/2`,
     "confirmed by both" (`bound-w-check-20261204.RESULT.md`).
   - **The zones apply to Average as to Sum** (CONVENTION; ~14:48, item 2c). The tolerance above is Average's B. Its
     W figures are in "The wider bound W". The absolute term differs by zone (DERIVED;
     `bound-w-check-20261204.RESULT.md`): `η/2` where no wider precision is used; `D = η/2 + (1+u)·η_w/2` in the
     higher-precision zone; `N` where results are flushed. `D` is bounded in "The wider bound W", under "The value
     of `η_w`": `D ≤ (2+u)·η/2` (13:49, item 1).
   - **Condition:** division by an exactly represented `n`. `n` is exact in the type for `n` ≤ 2^24 (`float`) and
     `n` ≤ 2^53 (`double`), "which `(n−1)u < 1` already gives" (`bound-rederive-20261204.RESULT.md`, claim 4). A
     rounded denominator needs its own term (`bound-wboth-cond-20261204.RESULT.md`).
   - **The tolerance and convention RG33** (CONVENTION; ~14:00, items 1 and 5; `Average.md` A3 and Conventions;
     `RULINGS.md` RG33, RG34, RG43). RG33 is the owner's convention for how Average's quotient is formed: "In forming
     the quotient from the sum and the count, the only permitted departure from the exact quotient is rounding in
     the result type. A fraction that the result type can hold is not dropped before conversion." By item 5 of his
     answer of 2026-12-03 ~16:57, as RG33 records it, this rule's tolerance for Average cites that convention as its
     ground: "The 14:05 comparison rule for Average cites 1 as the ground for its tolerance." Added to the convention
     by ruling of 2026-12-05 (~14:00, item 1): "A departure in the division that the C# specification permits
     (Types, 8.3.7: an operation carried out at higher precision and then converted to the result type, or a result
     type without subnormals) is not counted against this convention. The comparer reports it in the middle zone
     with its permission." So a departure in Average's division that `CS 8.3.7` permits is not counted against RG33,
     and is reported in the middle zone with its permission. The `η/2` term in B's zone is rounding in the result
     type (~14:00, item 5: "Your unclear case, a flushed quotient: it is the second permission, so the added
     sentence covers it. The η/2 term in B's zone is rounding in the result type and was always within the
     convention."). The check of the added sentence: `rg33-cs837-20261205.RESULT.md`, in which both checkers confirm
     that it does not readmit reading (c) of `Average.md` A3 and admits nothing beyond the two permissions.

## The wider bound W

W covers what the C# specification permits and B does not assume: higher precision, and an implementation without
subnormals (CONVENTION; ~14:48, item 2b). Its ground is the specification's two sentences (~14:48, item 2e: "The C#
specification's two sentences are the ground for W"), `CS 8.3.7`:

- "Floating-point operations may be performed with higher precision than the result type of the operation."
- "C# neither requires nor forbids that a conforming implementation support denormalized floating-point numbers."

**Notation** (as `bound-w-derive-20261204.RESULT.md` and its report give it):

- `k = n − 1`, the number of additions; `q` stands for `u` or for `t`.
- `P_q = (1+q)^k − 1` and `Q_q = P_q / q`. For `k` = 0 both are zero.
- `t = (1+u)(1+w) − 1`, where `w` is the unit roundoff of the wider format.
- `N` is the type's smallest positive normal and `η` its smallest positive subnormal; `N_w` and `η_w` are the same for
  the wider format.

| Type | `u` | `N` | `η` |
|---|---|---|---|
| `float` | 2^-24 | 2^-126 | 2^-149 |
| `double` | 2^-53 | 2^-1022 | 2^-1074 |

**The value of `w`.** A wider binary format, radix 2 with more significand bits than the type, has `w ≤ u/2`, whatever
its exponent range (DERIVED; `bound-w-confirm-20261204.RESULT.md`: CONFIRMED for greater binary precision; the claim
for any wider format was REFUSED as stated, since "a larger range or more storage alone does not suffice; a different
radix needs its own comparison"). `t` is written `(1+u)(1+w) − 1`, and `w ≤ u/2` is the bound used; this is confirmed
only for a wider binary format of greater precision (CONVENTION; 13:49, item 5: "Notation: write t = (1+u)(1+w) - 1,
and state w ≤ u/2 as the bound used. Say in the rule that this is confirmed only for a wider binary format of greater
precision."). So, for such a format, W uses `t = (1+u)(1+u/2) − 1` (CONVENTION; ~14:48, item 2d: "If it holds, W uses
t = (1+u)(1+u/2) - 1 whatever the width"; its "whatever the width" is narrowed by the ruling of 13:49, the later of
the two). The per-addition bound `(1+u)(1+u/2) − 1` holds when neither rounding overflows and both are to nearest
(the same RESULT).

**The step for one operation** (DERIVED; derived in `bound-w-derive-20261204.RESULT.md`, checked in
`bound-w-check-20261204.RESULT.md` and `bound-wboth-cond-20261204.RESULT.md`, each with its plant caught):

- **Higher precision.** A rounding in the wider format and then the rounding to the type give a relative error of at
  most `t`. This holds for an addition, or where no underflow occurs. With gradual underflow, additions need no
  absolute term. The division keeps its absolute terms, as the figures below already do. (Qualified by ruling of
  2026-12-05, ~14:33, answer 2; `defcheck-pinq-20261205.RESULT.md`, finding 3: "η/2 rounded to 0 has relative error
  1", and "the six figures keep their absolute terms correctly".)
- **No subnormals.** `|fl(z) − z| ≤ u·|z| + N`: a flushed result loses less than `N`.
- **Both.** The combined operation, a wider-format operation and then the conversion to the type, satisfies
  `|fl(z) − z| ≤ t·|z| + N`, with one additive `N` per operation, under the assumption stated below. The coefficient
  is `t`, not `u`: two roundings can exceed `u·|z| + N` with no flush at all (inputs 1 and `u + 2u²` in a format with
  one more bit and the type's exponent range; `bound-wboth-cond-20261204.RESULT.md`).
- **Over any addition tree,** a local error of at most `q·|z| + c` gives a total error of at most `P_q·A + c·Q_q`.

**The six figures** (DERIVED for W_HP and W_FTZ: CONFIRMED, both types, `bound-w-check-20261204.RESULT.md`. W_BOTH
was REFUTED as stated and holds under the assumption below: `bound-wboth-cond-20261204.RESULT.md`):

| | Sum | Average |
|---|---|---|
| **W_HP** (higher precision) | `H = P_t·A` | `H/n + t·(\|S\|+H)/n + D`, with `D = η/2 + (1+u)·η_w/2` (`D = η/2` if the wide division keeps relative error ≤ `w`) |
| **W_FTZ** (no subnormals) | `L = P_u·A + N·Q_u` | `L/n + u·(\|S\|+L)/n + N` |
| **W_BOTH** | `J = P_t·A + N·Q_t` | `J/n + t·(\|S\|+J)/n + N` |

**The value of `η_w`,** in W_HP's Average figure (13:49, item 1; its ground as settled by answer 1 of ~14:06, the
later of the two).

- Use `η_w ≤ η`, so `D ≤ (2+u)·η/2` (13:49, item 1: "η_w: use η_w ≤ η, so D ≤ (2+u)·η/2"). The step is DERIVED:
  `bound-etaw-20261205.RESULT.md`, `ARITHMETIC: CONFIRMED`, for both types; given `η_w ≤ η`,
  `D = η/2 + (1+u)·η_w/2 ≤ (2+u)·η/2`, and "the bound on `D` is equivalent to `η_w ≤ η`".
- The ground of `η_w ≤ η` is the existing assumption of "a wider binary format that contains the type", which is
  among "What the figures rest on" below (ASSUMPTION, the existing one, and no new one). `η` is a value of the type,
  so a wider format that contains the type holds `η`, and so `η_w ≤ η` (the same RESULT, `FURTHER CONDITIONS`). Answer
  1 of ~14:06, "Containment (Recommended)": "Ground η_w ≤ η on the existing 'wider binary format that contains the
  type' assumption. Say so in the rule, beside W_HP's Average figure, and in KNOWN-LIMITS beside W_BOTH, noting that
  (C)'s first branch also gives it and its second branch does not. No new assumption." (C) is "The assumption W_BOTH
  rests on", below.
- The first branch of that assumption, `N_w ≤ N`, also gives it: with `η = 2uN` and `η_w = 2wN_w`, `N_w ≤ N` and
  `w ≤ u/2` give `η_w ≤ η/2` (the same RESULT, `ETA_W <= ETA FROM (C): FIRST BRANCH ONLY`).
- Its second branch, that every flush happens at the type's own `N`, does not give it. That branch "does not
  constrain the wider format's subnormals; with no flushing it holds vacuously". The RESULT's counter-examples satisfy
  the second branch with `η_w = 4η`: "`float` with a wider format (p 25, emin −123), `double` with (p 54, emin
  −1019); both have `N_w = 8N` and do not contain every value of the type."
- The ruling of 13:49, item 1, had named the W_BOTH assumption as the ground: "It rests on the assumption I ruled for
  W_BOTH on 12-04 at 15:34, not on a new one. So W_HP's Average figure carries that assumption too: say so in the
  rule and in KNOWN-LIMITS, beside W_BOTH." Answer 1 of ~14:06 followed the check and governs the ground.

**The γ forms.** When `k·q < 1`, `P_q ≤ γ_q(k) = k·q / (1 − k·q)` and `Q_q ≤ k / (1 − k·q)`. Substituting `t` needs
`(n−1)·t < 1`, which `(n−1)·u < 1` does not give. The product forms in the table need neither
(`bound-w-derive-20261204.RESULT.md`; `bound-wboth-cond-20261204.RESULT.md`: "(n−1)t < 1 is needed only for the γ
forms, not for the product bounds").

**What the figures rest on** (ASSUMPTION, as the RESULTs list them; `CS 8.3.7` supports nearest rounding and wider
evaluation and does not itself establish the rest): a positive integer `n`; unchanged inputs; `n − 1` additions in
any tree, and the conversions modelled; rounding to nearest; no overflow in operations or conversions; a wider
binary format that contains the type; flushing of results only, below `N`, to zero; division by an exactly
represented `n`; and, for `Complex`, that the division by the count and the bounds apply part by part, to the real
part and to the imaginary part, each in the scalar rounding model (added by ruling of 2026-12-05, ~14:33, answer 2:
the RESULTs cover `float` and `double`). The examples in the RESULTs also use ties to even, which `CS 8.3.7` does
not fix.

**The assumption W_BOTH rests on** (ASSUMPTION, not DERIVED; ~15:34, item 1: "W_BOTH: option (a). State the condition:
the wider format's smallest normal is no larger than the type's, or every flush happens at the type's own N."):

- The wider format's smallest normal is no larger than the type's, `N_w ≤ N`, or every flush happens at the type's own
  `N`.
- Its ground, as you state it (~15:34, item 1a): "the specification's own example describes the wider format as one
  'with greater range and precision than the double type' (Types, 8.3.7). The example is not a rule, so the condition
  is recorded as an assumption W rests on, in the rule and in KNOWN-LIMITS, and is not labelled DERIVED. The formats
  runtimes use are an illustration, not the ground."
- Why it is needed (`bound-w-check-20261204.RESULT.md`): a format with 3 more bits and a minimum exponent 3 higher
  contains the type but has `N_w = 8N`; `7N + 0` flushes to 0, and the error `7N` is above `J`.
- Under it, one additive `N` per operation is enough and both W_BOTH figures hold, for `float` and for `double`
  (`bound-wboth-cond-20261204.RESULT.md`, counted there as the clean check that ~15:34 item 1b asks for).

**How the figures share the middle zone, and the outer edge** (CONVENTION; 13:49, items 2 and 3. Item 2: "Sharing
the middle zone: one change to your reading. A residue beyond B is reported with every figure it fits within, not
with the first in a fixed order. W_HP and W_FTZ are not ordered: which is smaller depends on A. A residue that fits
only W_BOTH is reported as BOTH. Beyond W_BOTH is beyond W." Item 3: "The outer edge: max(B, W_BOTH). A residue
within B always passes, and that test comes first. A finding beyond W says that W_BOTH rests on the assumption."
This replaces the folder's reading that stood here in the proposal's version 2.)

- A residue within B always passes, and that test comes first.
- A residue beyond B is reported with every figure it fits within, not with the first in a fixed order.
- W_HP and W_FTZ are not ordered: which is smaller depends on `A`.
- A residue that fits only W_BOTH is reported as BOTH.
- Beyond W_BOTH is beyond W. The outer edge is `max(B, W_BOTH)`.
- A finding beyond W says that W_BOTH rests on the assumption.

## Why this bound

Each sentence names the paper it rests on (~14:48, item 1). `JR` is Jeannerod and Rump 2013; `RUMP` is Rump, "Error
estimation of floating-point summation and dot product", BIT. Both are admitted (`SOURCES.md`, addendum of
2026-12-04).

- **It accepts every result that an order of addition can produce.** Whatever the order, the rounded sum of `n`
  numbers lies within `γ(n−1) · Σ|x|` of the exact sum.
  - **Any order: rests on `JR`** (DERIVED; QUOTED, `bound-quote-20261204.RESULT.md`). Proposition 3.1, p.4: "For
    n ∈ ℕ>0 and given x1,…,xn ∈ F, any order of evaluation of the sum Σ xi produces an approximation r̂ such that,
    in the absence of overflow, |r̂ − Σ xi| ≤ (n−1)u Σ|xi|." Its setting: one fixed IEEE format, rounding to nearest
    with "no assumption on the way of breaking ties" (p.3), every permutation and parenthesization, underflow allowed
    (Lemma 2.2 "holds even if underflow occurs", p.4), and "valid for any n and in particular does not require
    (n−1)u<1". It implies `|v − S| ≤ B` under `(n−1)·u < 1`, since `(n−1)·u ≤ γ(n−1)` (IMPLIES, the same RESULT;
    CONFIRMED with conditions by the re-deriving checker, `bound-rederive-20261204.RESULT.md`, claim 1).
  - **Adding numbers one after another: rests on `RUMP`** (DERIVED; QUOTED,
    `bound-margins-and-rump-20261204.RESULT.md`). Theorem 3.4, p.4: "Let pi ∈ F for 1 ≤ i ≤ n, and let s̃n be the
    quantity computed by recursive summation as in Algorithm 3.1. Then |s̃n − Σpi| ≤ (n−1)u Σ|pi|." Remark 1: "no
    restriction on n". Its setting: binary IEEE 754, "we assume that no overflow occurs, but allow underflow" (p.1),
    rounding to nearest with any tie rule (p.2). It covers any permutation of the inputs, not any parenthesization.
  - **The classical bound in B's form: `RUMP` states it and cites Higham for it.** `RUMP` p.3, (3.1): "For nu ≤ 1, the
    computed approximation s̃n satisfies the well-known error estimate (cf. [3], Lemma 8.4)"
    `|s̃n − Σpi| ≤ γ(n−1) Σ|pi|`; [3] is Higham, *Accuracy and Stability of Numerical Algorithms*, 2nd ed. No one
    here has read Higham, and it is not a ground (~15:06, item 1e).
  - **Near underflow: rests on `RUMP`,** p.2, quoted: "addition and subtraction is exact near underflow" (~15:06,
    item 1d).
  - Every result that some order of addition can produce, under B's setting, lies within B and so passes (reworded
    by ruling of 2026-12-05, ~14:33, answer 2). This rests on `JR`, and it holds in B's zone:
    additions rounded to nearest in the type's own format, with subnormals. The ground for B's zone is the admitted
    .NET reference (~14:48, item 2e; QUOTED, `bound-w-confirm-20261204.RESULT.md`): "The Double type complies with the
    IEC 60559:1989 (IEEE 754) standard for binary floating-point arithmetic." and "The Single type complies with the
    IEC 60559:1989 (IEEE 754) standard for binary floating-point arithmetic." Under `CS 8.3.7`'s higher-precision
    sentence neither type is guaranteed `JR`'s fixed-format rounding (`bound-quote-20261204.RESULT.md`, item c), and
    flushing subnormals to zero does not support the derivation (`bound-rederive-20261204.RESULT.md`, claim 1). W
    covers those two permissions, and a result that only they explain is informational, not a finding.
- **It is cheap and decided by one formula.** Checking every ordering would take n! steps. (Rests on neither paper.)
- **Its cost: it is not tight.** A value inside `B` that no ordering can actually produce still passes. A residue from
  values that have left, if it is smaller than `B`, is missed. Your example is caught only because its snapshot is all
  null, where rule 1 applies. With values present, a residue of about 1e-17 hides inside `B` whenever `n ≥ 2` and
  `Σ|x|` is above about 0.1; for `n` = 1, `γ(0) = 0` and `B = 0` (`n ≥ 2` added by ruling of 2026-12-05, ~14:33,
  answer 2). That limit would go into KNOWN-LIMITS. (Rests on neither paper.)

**Correction, 2026-12-03 ~15:10 (the owner's ruling of ~15:05, item 4;
`[withheld: record/RULING-20261203-1505-a3-part2-exact-types-decimal.md]`).** "Integer types and `decimal` stay exact comparisons"
is withdrawn for `decimal`. `decimal` is not assumed exact. Both checkers are answering from the admitted .NET
reference (`DOTNET:Decimal`) whether decimal addition can round. If it can, `decimal` follows A4's reading (a): a
result equal to the exact sum passes, and a result that differs is a finding only where no order of addition can round
(sufficient test: scale every value to the largest scale present; if the sum of the absolute values then fits the
type's 96-bit integer, every partial sum is exact); otherwise the difference is informational. If it cannot, `decimal`
joins the integer types under Sum A3's part 2. The rule's text above is kept as ruled at 14:05; this note governs.

## KNOWN-LIMITS: what each zone can miss

(~14:48, item 2g: "KNOWN-LIMITS says what each zone can miss"; ruling of 2026-12-03 ~14:05, item 6; ~15:34, item 1a;
13:49, items 1 to 3; ~14:06, answer 1.)

- **Within B.** A residue inside B is missed. A pair of scenarios with the same snapshot and different histories
  would expose such a residue; it is noted here and not built, and a difference between the two would be
  informational, not a finding (2026-12-03 ~14:05, item 6).
- **Between B and W.** The residue is reported as informational, with every figure it fits within (13:49, item 2). A
  real defect whose residue lies there is not reported as a finding.
- **Beyond W.** A finding here rests on what W rests on. Where one of those assumptions does not hold, a result that
  the specification permits can lie beyond W and be reported as a finding. This covers the assumption W_BOTH rests on:
  the wider format's smallest normal is no larger than the type's, or every flush happens at the type's own `N`. It
  is an assumption and is not DERIVED; its ground is the specification's example, which is not a rule, and the
  formats runtimes use are an illustration only. A finding beyond W says that W_BOTH rests on that assumption (13:49,
  item 3). Beside it (13:49, item 1; ~14:06, answer 1): W_HP's Average figure uses `η_w ≤ η`, and so
  `D ≤ (2+u)·η/2`. That rests on the existing assumption of a wider binary format that contains the type, and on no
  new one. The first branch of the W_BOTH assumption, `N_w ≤ N`, also gives it. The second branch, that every flush
  happens at the type's own `N`, does not: the counter-examples of `bound-etaw-20261205.RESULT.md` satisfy that
  branch with `η_w = 4η`, in wider formats that have `N_w = 8N` and do not contain every value of the type. It also
  covers a wider format that is not binary: "a different radix needs its own comparison"
  (`bound-w-confirm-20261204.RESULT.md`).

## Controls for the new comparer version

The controls of 2026-12-03 (~14:05, item 5), in your words:

- "must pass: for small sets of random values, every order of addition gives a result within B, tested exhaustively
  for n up to 8;"
- "must fail: a planted residue just beyond B, a planted non-zero value on an all-null snapshot, and a planted NaN on
  a finite snapshot that cannot overflow."

They gain two plants (~14:48, item 2f: "Then the 12-03 controls gain two plants: a residue between B and W that must
report informational, and one just beyond W that must fail."):

- a residue between B and W, which must report informational;
- a residue just beyond W, which must fail.

**Changed by ruling of 2026-12-05** (CONVENTION; 13:49, item 4: "The 12-03 control: changed by ruling of 2026-12-05.
The plant just beyond B becomes must-be-informational. Add a must-fail plant just beyond W. Add two labelling plants:
a residue that fits W_FTZ and not W_HP, and one that fits W_HP and not W_FTZ, each of which must carry the right
figure. The must-pass control stays."). The controls as they stand after it:

- **Must pass** (it stays): for small sets of random values, every order of addition gives a result within B, tested
  exhaustively for `n` up to 8.
- **Must be informational:** the planted residue just beyond B, which the list of 2026-12-03 had under "must fail";
  and the plant of ~14:48, a residue between B and W.
- **Must fail:** a planted non-zero value on an all-null snapshot; a planted NaN on a finite snapshot that cannot
  overflow; and a planted residue just beyond W, which both ~14:48, item 2f, and 13:49, item 4, ask for.
- **Labelling:** a residue that fits W_FTZ and not W_HP, and one that fits W_HP and not W_FTZ. Each must carry the
  right figure.

## Status

Until the one planted review before first use (2026-12-03 ~14:05, item 7, which stands by the ruling of 2026-12-04
~14:09, item 2f), every case the rule would call a finding is reported as informational. The ruling of 13:49 says the
same: "The comparer still reports every would-be finding as informational until its one planted review."

Written 2026-12-05. Not read by a checker as placed here: the two reads of the definition check have not been made.

Changed 2026-12-05, by the owner's answers of ~14:33. The line above was true when it was written: both checkers
have since read the file as first placed, each with a planted error, which each caught
(`defcheck-pinq-20261205.RESULT.md`). The passages changed for their findings each name ~14:33: the sentence on an
empty snapshot, rule 1, rule 2, rule 4's example, `Complex` in "Which aggregates" and in "What the figures rest on",
the step for higher precision, and two sentences of "Why this bound". The list under "Open" loses its second point,
the reading of ~14:00, item 4, which answer 3 of ~14:33 closed: 13:49, items 2 and 3, govern how the middle zone is
shared (`RULINGS.md` RG43). Not read by a checker: those passages.

## Open

Points that the rulings and the RESULTs leave open, each with what would settle it. The fold decides none of them.

1. **"The comparer reports it in the middle zone with its permission"** (the sentence added to RG33; rule 4). Both
   checkers remarked that a departure which the permissions explain can also lie within B, where it passes, and that
   the sentence reads as if every such departure goes to the middle zone (`rg33-cs837-20261205.RESULT.md`, remark 3,
   "to the owner; not folded without his word"). The owner's words are folded as he gave them. The zones are tested
   as 13:49, item 3, orders them: a residue within B always passes, and that test comes first. What would settle it:
   the owner's word on whether the added sentence is reworded.
2. **`decimal`.** The Correction of 2026-12-03 ~15:10 is carried as it was written, with its two cases ("If it can",
   "If it cannot"). It is not brought up to `RULINGS.md` RG30, by which `Sum.md` A4 has the fact as NOT ESTABLISHED
   and judges `decimal` by the owner's sufficient test. The two `decimal` entries of the draft limits
   (`[withheld: record/work/inexact-compare-known-limits-20261203.md]`, entries 2 and 3) are not in KNOWN-LIMITS
   above. No ruling of 2026-12-04 or 2026-12-05 folds either, and the ruling of 13:49 says: "The decimal-verdict
   question: my answer follows separately." What would settle it: that answer, and a fold of RG30 and of those two
   entries into this rule.
