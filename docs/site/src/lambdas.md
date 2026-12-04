# Lambdas must not change their argument

Many operators take a lambda that Trill calls on each event: a predicate such as `Where`'s, a selector such as `Select`'s, a key selector such as `GroupApply`'s. **A lambda must not change its argument.** When one does, what the query does is unspecified, in row mode and in columnar mode alike, and whether Trill runs the operator on its own or combines it with the ingress that reads the input events. The two modes need not agree.

The reason is that an operator is defined on the payload's value. `Where` keeps the events whose payload satisfies the predicate, and `Select` gives each event a payload computed from the old one. A lambda that changes the payload leaves no single value to define the result by.

For example, [#112](https://github.com/pcshrosbree/Trill/issues/112) runs `Where(p => p.Next() > 0)`, where `Next()` changes a field of the class payload, and gets different results in the two modes. The state-changing cases of [#101](https://github.com/pcshrosbree/Trill/issues/101), [#103](https://github.com/pcshrosbree/Trill/issues/103) and [#111](https://github.com/pcshrosbree/Trill/issues/111) are examples of the same thing.

The rule covers only a lambda that changes its argument. A lambda that only reads its argument is a valid query, including one that calls a method on a struct field that only reads the field, or one that passes a field by reference to a method that only reads it.

Within one evaluation of a lambda, its argument is one object, so a lambda that compares its argument with itself gets C#'s answer: for a class payload, `ReferenceEquals(p, p)` is `true`. Columnar mode does not yet keep this for every operator: see [#111](https://github.com/pcshrosbree/Trill/issues/111) and the notes on the affected operators' pages, such as [GroupAggregate](operators/group-aggregate.md), [GroupApply](operators/group-apply.md), [SelectMany](operators/select-many.md) and [Detect](operators/detect.md). Across evaluations, object identity is not preserved. The engine may give a lambda a newly built object each time it calls it, so a lambda must not rely on a payload being the same object as one seen in another call, another event or another operator.

**See also:** [Where](operators/where.md), [Row mode and the RowModeReporter hook](row-mode.md)
