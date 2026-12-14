# How Trill compares keys and payloads

Trill compares two keys, or two payloads, with a comparer. A query can give one, with `SetProperty().PayloadEqualityComparer(comparer)` or `SetProperty().KeyEqualityComparer(comparer)`. Otherwise Trill uses the type's default comparer, which it chooses by the first of these rules that fits:

1. The type is `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `decimal`, `string`, `TimeSpan`, `DateTime`, `DateTimeOffset` or `Empty`: Trill's built-in comparer. It hashes a `string` with Trill's own stable string hash, not with `string.GetHashCode()`.
2. The type implements `IEqualityComparerExpression<T>` for itself and is a struct or has a public parameterless constructor, or it implements `IEqualityComparer<T>` for itself and has a public parameterless constructor: Trill uses that.
3. The type is a `ValueTuple` or a `System.Tuple`, or a `Nullable` of a `ValueTuple`: member by member, unless a member's type can hold the tuple again (as in `Tuple<Node>` with `struct Node { public Tuple<Node> Next; }`; Trill follows types as for a class, below) or Trill cannot build a member's default comparer. Then the tuple keeps .NET's own equality through a later rule: rule 4, its `IEquatable<T>`, for a `ValueTuple`, and rule 9, `EqualityComparer<T>.Default`, for a `System.Tuple` or a `Nullable`.
4. The type implements `IEquatable<T>` for itself: its `Equals` and `GetHashCode`. A C# record is such a type, and so are `bool`, `float` and `double`.
5. The type is one of Trill's own key types, `PartitionKey<T>` or the compound key of a nested grouping: part by part, each part by its own type's default comparer.
6. The type is an anonymous type: member by member.
7. The type is a struct with no public properties and no `Equals` or `GetHashCode` of its own, whose fields generated code can name: every instance field, public or not.
8. The type is a class that meets the rule below: its public fields and auto-properties, member by member.
9. Otherwise, .NET's `EqualityComparer<T>.Default`. For a class that does not override `Equals(object)`, that compares references: two objects are equal only if they are the same object.

"Member by member" means that each member is compared, and hashed, by its own type's default comparer, chosen by the same rules. So a class that meets the rule below is compared by its members also where it is held in a tuple, an anonymous type, a struct or another such class. Two tuples that hold distinct objects with equal members are equal keys, although .NET's own tuple equality says they differ.

## A class with no Equals of its own

A class is compared by its members when all of these hold:

- Neither the class nor any base class overrides `Equals(object)`. (A class that implements `IEquatable<T>`, `IEqualityComparerExpression<T>` or `IEqualityComparer<T>` for itself takes rule 2 or 4 instead.)
- Columnar mode can hold the class in columns. That is, the class:
  - is public, and is not abstract;
  - has a public parameterless constructor;
  - has no instance field that is not public, other than the backing field of an auto-property, and no public field that is read-only;
  - has a public getter and a public setter, not an init-only one, on each auto-property;
  - has no public field of an anonymous type;
  - has no two members of the same name, as when a member hides an inherited one with `new`;
  - keeps no state in a base class outside these columns, such as a base class's private field.
- It has at least one column member: a public instance field, or a public instance auto-property with a getter and a setter.
- No column member can hold the class again. Trill follows the types of the column members, and from each type the types of its instance fields (public or not, those of base classes included), its generic type arguments and its array or pointer element type. For a type of .NET's core library (System.Private.CoreLib), such as `List<T>`, it follows only the generic type arguments. If that reaches the class, the class compares references. So `class Node { public int A; public Node Next; }` compares references, and so does a class with a member of type `List<Node>` holding itself, or a struct whose private field holds it. If the walk visits more than 256 types, as for `class Grow<T> { public Grow<T[]> Next; }`, whose fields name ever larger types, Trill stops and the class compares references.
- No column member is a pointer or a function pointer.
- Trill can build each column member's own default comparer.

Two such objects are equal when they are the same object, or when neither is null and each pair of column members is equal; a C# auto-property that holds a struct of more than 1,024 bytes, and that no subclass can override, is read like a field, so a comparer that writes its argument writes the struct the object holds. Null equals only null. The hash of null is 0. Otherwise the hash combines the column members' hashes in the ordinal order of the members' names, so it does not depend on the order in which the members are declared. A column member of a reference type that is null equals only a null member and hashes to 0, so an `Equals` or a comparer that the member type defines for itself is never given null.

A class that overrides `Equals(object)`, itself or through a base class, keeps that override (rule 9), unless it also meets rule 2 or implements `IEquatable<T>` for itself (rule 4), which come first. Every other class that no rule from 1 to 8 covers compares references, as before.

**Small details move a class from one side to the other.** Making one field private or read-only, giving an auto-property a private or init-only setter, removing the parameterless constructor, making the class abstract, adding a member that can hold the class again, or overriding `Equals` each moves a class from comparison by members to comparison by reference, or to its own `Equals`. A change the other way moves it back. When a query depends on which applies, check the class against the rule, or give the stream a comparer of your own.

## Derived classes

Trill chooses the comparer by the type the stream declares, not by the type of each object. When the declared class compares by its members, a stream of it that carries objects of a derived class compares only the declared class's members, in every mode: two objects that differ only in a member the derived class adds are equal. (A base class's own `Equals` override, which the derived objects inherit or override, can read what it likes.) Row mode passes the derived objects on. Columnar mode builds new objects of the declared class from its columns, so the members the derived class adds are lost.

## Columnar mode

Columnar mode rebuilds a class payload from its columns, so a payload that comes out is a new object. A class that compares its members is not affected by that: a rebuilt end edge still finds its start edge. Columnar code cannot use such a comparer itself, though, because it tests the payload for null. So a columnar `WhereNotExists` on such a payload falls back to [row mode](row-mode.md) (strict columnar mode refuses it when both inputs are columnar), and a columnar `Chop`, `ClipEventDuration` or `Stitch` refuses it while the query is built. A columnar `Join` of two inputs of intervals on such a payload falls back to row mode. Trill can run `ExtendLifetime` with a negative amount on such a payload when it knows that the stream has a constant duration: `AlterEventDuration(5).ExtendLifetime(-1)` is built in columnar mode, while `ExtendLifetime(-1)` on the same input without `AlterEventDuration(5)` is refused while the query is built. (When Trill knows that the left input of `ClipEventDuration` holds only start edges, and fallback to row mode is allowed, Clip falls back to row mode instead; see [ClipEventDuration](operators/clip-event-duration.md).) An operator that already reads rows, such as a `ClipEventDuration` after a `Join` that fell back, uses the comparer as row mode does.

A class key with a column member whose type implements `IEqualityComparer<T>` for itself (rule 2) falls back to row mode in columnar mode, and strict columnar mode refuses it, as for a struct key that holds such a member. That happens where Trill writes the rule-2 type's comparison into the key's own comparison. It does not happen, for this reason, where the rule-2 member sits inside a member that Trill compares in a function of its own: a tuple compared member by member (rule 3); a struct of more than 1,024 bytes read through a property of a type that is not anonymous; or a struct compared by its fields or a class compared by its members, provided generated code can name that type, its equality and hash expressions together hold more than 256 nodes, and its holder's comparison includes more than 64 member comparisons, nested members included.

A class that compares references loses its identity when columnar mode rebuilds it. `Join`, `WhereNotExists` and `ClipEventDuration` then throw `InvalidOperationException` where their output would depend on whether an end edge ended a start edge. A payload comparer whose expressions use the payload itself rather than only its fields or properties, whether you set it with `SetProperty().PayloadEqualityComparer` or the payload type is its own `IEqualityComparerExpression<T>`, can compare references too, as can the comparer of a payload type that is its own `IEqualityComparer<T>`; if the comparer does, `Join` and `WhereNotExists`, falling back to row mode when fallback is allowed, throw while the query runs where an end edge matches no start edge and their output depends on that. A columnar `ClipEventDuration` refuses any such comparer on its left input, even one that compares values, while the query is built, unless Trill knows that the input holds only start edges and fallback is allowed. For such a comparer, give the input a comparer whose expressions read only the payload's fields or properties, or run in row mode (#261).

## Do not change a key or payload after it has entered a stream

A table stores each key's hash when the key goes in. If a member of a key that compares by its members changes afterwards, the stored hash no longer matches, and the key's entry may never be found again: a later key equal to the changed one starts a group of its own, and a `Join` misses the pair. A payload changed between its start edge and its end edge gives different results in row mode, which compares the stored object, and columnar mode, which compares the copy it took when the payload went in. So, as a lambda must not change its argument ([Lambdas must not change their argument](lambdas.md)), code must not change a key or payload object after it has entered a stream. If it does, the result is unspecified.

**See also:** [Lambdas must not change their argument](lambdas.md), [Row mode and the RowModeReporter hook](row-mode.md), [Join](operators/join.md), [WhereNotExists](operators/where-not-exists.md)
