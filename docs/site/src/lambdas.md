# Lambdas must not change their argument

Many operators take a lambda that Trill calls on each event: a predicate such as `Where`'s, a selector such as `Select`'s, a key selector such as `GroupApply`'s. **A lambda must not change its argument.** When one does, what the query does is unspecified, in row mode and in columnar mode alike, and whether Trill runs the operator on its own or combines it with the ingress that reads the input events. The two modes need not agree.

The reason is that an operator is defined on the payload's value. `Where` keeps the events whose payload satisfies the predicate, and `Select` gives each event a payload computed from the old one. A lambda that changes the payload leaves no single value to define the result by.

For example, [#112](https://github.com/pcshrosbree/Trill/issues/112) runs `Where(p => p.Next() > 0)`, where `Next()` changes a field of the class payload, and gets different results in the two modes. The state-changing cases of [#101](https://github.com/pcshrosbree/Trill/issues/101), [#103](https://github.com/pcshrosbree/Trill/issues/103) and [#111](https://github.com/pcshrosbree/Trill/issues/111) are examples of the same thing.

The rule covers only a lambda that changes its argument. A lambda that only reads its argument is a valid query, including one that calls a method on a struct field that only reads the field, or one that passes a field by reference to a method that only reads it.

Within one evaluation of a lambda, its argument is one object, so a lambda that compares its argument with itself gets C#'s answer: for a class payload, `ReferenceEquals(p, p)` is `true`. Columnar mode does not yet keep this for every operator: see [#111](https://github.com/pcshrosbree/Trill/issues/111) and the notes on the affected operators' pages, such as [GroupAggregate](operators/group-aggregate.md), [GroupApply](operators/group-apply.md), [SelectMany](operators/select-many.md) and [Detect](operators/detect.md). Across evaluations, object identity is not preserved. The engine may give a lambda a newly built object each time it calls it, so a lambda must not rely on a payload being the same object as one seen in another call, another event or another operator.

## Comparing captured strings by reference

**Compare captured strings by their text whenever you can.** For two strings, `==` in C# and `=` in F# give the right answer, and so does `string.Equals` in C#.

Even in a lambda that only reads its argument, comparing a captured string by reference can give the wrong answer, with no error. In C#, Trill usually turns a captured local of type `string` into a constant when it builds the operator. In F#, the string may already be a constant in the lambda that Trill receives. The compiled code can use another string object with the same text. So `ReferenceEquals(r.Name, wanted)` can miss the very rows that hold `wanted`, and two different string objects with equal text can count as one.

This can happen in both modes. It can also happen inside a method that the lambda calls. In F# columnar mode, a reference comparison can also fail for a captured string or boxed number of type `obj`.

If `Where` must compare a string field by reference, capture the string in an `object` variable in C#, or read it through a `ref` cell in F#:

- **C#:** write `object wantedObject = wanted;` before the query, then `stream.Where(r => ReferenceEquals(r.Name, wantedObject))`. Make the assignment outside the lambda. A cast inside it does not help.
- **F#:** write `let wantedCell = ref wanted` before the query, then `stream.Where(fun r -> Object.ReferenceEquals(r.Name, wantedCell.Value))`.

These examples have two costs:

- With columnar mode allowed, both filters fall back to [row mode](row-mode.md).
- Each filter reads the variable or cell as events arrive. Changing `wantedObject` or `wantedCell.Value` after building the query can change the results.

See [#396](https://github.com/pcshrosbree/Trill/issues/396) for C# and [#397](https://github.com/pcshrosbree/Trill/issues/397) for F#.

**See also:** [Where](operators/where.md), [Row mode and the RowModeReporter hook](row-mode.md)
