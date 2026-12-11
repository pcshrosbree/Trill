// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Threading;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ecma335 = System.Reflection.Metadata.Ecma335;
using PE = System.Reflection.PortableExecutable;
using SRM = System.Reflection.Metadata;

namespace SimpleTesting
{
    // Compared by its members: public fields and auto-properties, a public parameterless constructor, no Equals.
    public class ClassByMembersKey
    {
        public int A;

        public string S { get; set; }
    }

    // Declared B first; the members are hashed in the ordinal order of their names, A then B.
    public sealed class ClassByMembersOrdered
    {
        public int B;
        public int A;
    }

    public sealed class ClassByMembersThree
    {
        public int C;
        public int A;
        public int B;
    }

    public sealed class ClassByMembersDerived : ClassByMembersKey
    {
        public int Extra;
    }

    public struct ClassByMembersStructHolder
    {
        public ClassByMembersKey P;
        public int X;
    }

    public sealed class ClassByMembersHolder
    {
        public ClassByMembersKey P;
        public int X;
    }

    // Holds another class compared by its members.
    public sealed class ClassByMembersChain
    {
        public int A;
        public ClassByMembersKey Next;
    }

    public sealed class ClassByMembersGeneric<T>
    {
        public T F;
    }

    // Each class below keeps its own equality or compares references; each differs from ClassByMembersKey or
    // ClassByMembersChain in one detail.
    public sealed class ClassByMembersOverridesEquals
    {
        public int A;
        public int B;

        public override bool Equals(object obj) => obj is ClassByMembersOverridesEquals other && other.A == this.A;

        public override int GetHashCode() => this.A;
    }

    public class ClassByMembersEqualsBase
    {
        public int A;

        public override bool Equals(object obj) => obj is ClassByMembersEqualsBase other && other.A == this.A;

        public override int GetHashCode() => this.A;
    }

    public sealed class ClassByMembersInheritsEquals : ClassByMembersEqualsBase
    {
        public int B;
    }

#pragma warning disable CA1067 // Override Object.Equals(object) when implementing IEquatable<T>
    public sealed class ClassByMembersEquatable : IEquatable<ClassByMembersEquatable>
#pragma warning restore CA1067
    {
        public int A;
        public int B;

        public bool Equals(ClassByMembersEquatable other) => other != null && other.A == this.A;

        public override int GetHashCode() => this.A;
    }

    public sealed class ClassByMembersOwnComparer : IEqualityComparerExpression<ClassByMembersOwnComparer>
    {
        public int A;
        public int B;

        public Expression<Func<ClassByMembersOwnComparer, ClassByMembersOwnComparer, bool>> GetEqualsExpr() => (x, y) => x.A == y.A;

        public Expression<Func<ClassByMembersOwnComparer, int>> GetGetHashCodeExpr() => x => x.A;
    }

    // Its own IEqualityComparer<T>, which compares A only and reads A of a null argument too.
    public sealed class ClassByMembersOwnEqualityComparer : IEqualityComparer<ClassByMembersOwnEqualityComparer>
    {
        public int A;
        public int B;

        public bool Equals(ClassByMembersOwnEqualityComparer x, ClassByMembersOwnEqualityComparer y) => x.A == y.A;

        public int GetHashCode(ClassByMembersOwnEqualityComparer obj) => obj.A;
    }

    // Compared by its members, M by M's own comparer: the holder of the two classes above.
    public sealed class ClassByMembersPair<T>
    {
        public T M;
        public int X;
    }

    public sealed class ClassByMembersNoParameterlessConstructor
    {
        public int A;

        public ClassByMembersNoParameterlessConstructor(int a) => this.A = a;
    }

    internal sealed class ClassByMembersInternal
    {
        public int A;
    }

    public sealed class ClassByMembersPrivateField
    {
        public int A;
        private int b;

        public void SetB(int value) => this.b = value;

        public override string ToString() => this.A + "," + this.b;
    }

    public sealed class ClassByMembersReadOnlyField
    {
        public int A;
        public readonly int B;

        public ClassByMembersReadOnlyField() { }

        public ClassByMembersReadOnlyField(int b) => this.B = b;
    }

    public sealed class ClassByMembersGetOnly
    {
        public int A;

        public ClassByMembersGetOnly() { }

        public ClassByMembersGetOnly(int b) => this.B = b;

        public int B { get; }
    }

    public sealed class ClassByMembersPrivateSetter
    {
        public int A;

        public int B { get; private set; }
    }

    public sealed class ClassByMembersPrivateGetter
    {
        public int A;

        public int B { private get; set; }
    }

    public sealed class ClassByMembersInitOnly
    {
        public int A;

        public int B { get; init; }
    }

    public class ClassByMembersHiddenBase
    {
        public int A;
    }

    public sealed class ClassByMembersHiding : ClassByMembersHiddenBase
    {
        public new long A;
    }

    public class ClassByMembersPrivateBase
    {
        private int hidden;

        public void SetHidden(int value) => this.hidden = value;

        public override string ToString() => this.hidden.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    public sealed class ClassByMembersPrivateBaseState : ClassByMembersPrivateBase
    {
        public int A;
    }

    // Abstract, with a public parameterless constructor, so that only the abstract-type rule refuses it.
    public abstract class ClassByMembersAbstract
    {
        public int A;

#pragma warning disable CA1012 // Abstract types should not have public constructors
        public ClassByMembersAbstract()
#pragma warning restore CA1012
        {
        }
    }

    public sealed class ClassByMembersConcrete : ClassByMembersAbstract
    {
    }

    public sealed class ClassByMembersEmpty
    {
    }

    // A column member whose type's default comparer cannot be built.
    public sealed class ClassByMembersThrowingMember
    {
        public int A;
        public TupleKeyThrowingDefault T;
    }

    // Classes whose column members can hold the class again: directly, through a generic argument, and through a
    // struct's private field.
    public sealed class ClassByMembersNode
    {
        public int A;
        public ClassByMembersNode Next;
    }

    public sealed class ClassByMembersListNode
    {
        public int A;
        public List<ClassByMembersListNode> Children;
    }

    public struct ClassByMembersLoopStruct
    {
        private ClassByMembersStructLoop owner;

        public ClassByMembersLoopStruct(ClassByMembersStructLoop owner) => this.owner = owner;

        public override string ToString() => this.owner == null ? "none" : "owner";
    }

    public sealed class ClassByMembersStructLoop
    {
        public int A;
        public ClassByMembersLoopStruct S;
    }

    // Each field names a larger type than the last: ClassByMembersGrow<int> holds a ClassByMembersGrow<int[]>, which
    // holds a ClassByMembersGrow<int[][]>, and so on without end.
    public sealed class ClassByMembersGrow<T>
    {
        public int A;
        public ClassByMembersGrow<T[]> Next;
    }

    public sealed class ClassByMembersGrowHolder
    {
        public int A;
        public ClassByMembersGrow<int> G;
    }

    // Not equal to any object, itself included.
#pragma warning disable CA1067 // Override Object.Equals(object) when implementing IEquatable<T>
    public sealed class ClassByMembersNeverEqual : IEquatable<ClassByMembersNeverEqual>
#pragma warning restore CA1067
    {
        public bool Equals(ClassByMembersNeverEqual other) => false;

        public override int GetHashCode() => 0;
    }

    public sealed class ClassByMembersUnequalMember
    {
        public int A;
        public ClassByMembersNeverEqual N;
    }

    // Declared Aa first. Ordinal order puts AB first ('B' is 0x42, 'a' is 0x61); culture order puts Aa first.
    public sealed class ClassByMembersCaseOrder
    {
        public int Aa;
        public int AB;
    }

    // Its == answers true for any two objects; the comparer must not call it. V = 1 and V = 0x1_0000_0001 hash alike.
#pragma warning disable CS0660, CS0661 // Defines == but does not override Equals(object) or GetHashCode()
    public sealed class ClassByMembersTrueOperator
    {
        public long V;

        public static bool operator ==(ClassByMembersTrueOperator x, ClassByMembersTrueOperator y) => true;

        public static bool operator !=(ClassByMembersTrueOperator x, ClassByMembersTrueOperator y) => false;
    }
#pragma warning restore CS0660, CS0661

    public sealed class ClassByMembersTrueOperatorHolder
    {
        public ClassByMembersTrueOperator P;
    }

    public struct ClassByMembersTrueOperatorStruct
    {
        public ClassByMembersTrueOperator P;
    }

    // 16 members of type T: 16 x (1 + the member comparisons of T's own comparison).
    public class ClassByMembersSixteen<T>
    {
        public T A;
        public T B;
        public T C;
        public T D;
        public T E;
        public T F;
        public T G;
        public T H;
        public T I;
        public T J;
        public T K;
        public T L;
        public T M;
        public T N;
        public T O;
        public T P;
    }

    // 16 x (1 + 3) = 64, the most member comparisons a class compared by its members holds.
    public class ClassByMembersAtLimit : ClassByMembersSixteen<ClassByMembersThree>
    {
    }

    // One member more: 65, so it compares references.
    public sealed class ClassByMembersPastLimit : ClassByMembersAtLimit
    {
        public int X;
    }

    // A struct compared by its fields: 1 + T's own.
    public struct ClassByMembersWrap<T>
    {
        public T F;
    }

    // Two member comparisons: it compares by members, and its member past the limit by reference.
    public sealed class ClassByMembersPastLimitHolder
    {
        public ClassByMembersPastLimit P;
        public int X;
    }

    // The default comparer of a class with no Equals of its own compares its column members when columnar mode can hold
    // the class in columns, it has at least one such member, and none of them can hold the class again; otherwise it
    // compares references.
    [TestClass]
    public class ClassByMembersComparerTests
    {
        // Answers: equals(x, a member-equal copy), equals(x, one that differs in a member), equals(x, x).
        [TestMethod, TestCategory("Gated")]
        public void MemberEqualCopiesAreEqual() => Assert.AreEqual("True False True", Answers(Key(1, "s"), Key(1, "s"), Key(1, "t")));

        [TestMethod, TestCategory("Gated")]
        public void FieldThatDiffersMakesThemUnequal() => Assert.AreEqual("True False True", Answers(Key(1, "s"), Key(1, "s"), Key(2, "s")));

        [TestMethod, TestCategory("Gated")]
        public void MemberEqualCopiesHashAlike() => Assert.AreEqual(Hash(Key(1, "s")), Hash(Key(1, new string('s', 1))));

        [TestMethod, TestCategory("Gated")]
        public void NullEqualsNull() => Assert.IsTrue(Equal<ClassByMembersKey>(null, null));

        [TestMethod, TestCategory("Gated")]
        public void NullDoesNotEqualAValue() => Assert.AreEqual("False False", Equal(null, Key(0, null)) + " " + Equal(Key(0, null), null));

        [TestMethod, TestCategory("Gated")]
        public void NullHashesToZero() => Assert.AreEqual(0, Hash<ClassByMembersKey>(null));

        // A null member equals only a null member.
        [TestMethod, TestCategory("Gated")]
        public void NullMembersCompare() => Assert.AreEqual("True False True", Answers(Key(1, null), Key(1, null), Key(1, "s")));

        // The values are fixed by the combiner: (A, B) = (0, 1) gives the combiner of (0, 1), whichever is declared first.
        [TestMethod, TestCategory("Gated")]
        public void TwoMemberHashIsPinned() => Assert.AreEqual(885181228, Hash(new ClassByMembersOrdered { B = 1, A = 0 }));

        [TestMethod, TestCategory("Gated")]
        public void ThreeMemberHashIsPinned() => Assert.AreEqual(-658732795, Hash(new ClassByMembersThree { C = 3, A = 1, B = 2 }));

        // (AB, Aa) = (1, 0) in ordinal order gives the combiner of (1, 0); culture order would give that of (0, 1).
        [TestMethod, TestCategory("Gated")]
        public void MembersAreHashedInOrdinalNotCultureOrder() => Assert.AreEqual(174003225, Hash(new ClassByMembersCaseOrder { Aa = 0, AB = 1 }));

        // The same object is equal to itself, even when a member is not equal to itself.
        [TestMethod, TestCategory("Gated")]
        public void SameObjectIsEqualEvenWhenAMemberIsNot()
        {
            var x = new ClassByMembersUnequalMember { A = 1, N = new ClassByMembersNeverEqual() };
            Assert.AreEqual("False True", Equal(x, new ClassByMembersUnequalMember { A = 1, N = x.N }) + " " + Equal(x, x));
        }

        [TestMethod, TestCategory("Gated")]
        public void OneMemberHashIsTheMembersOwnHash() => Assert.AreEqual(5, Hash(new ClassByMembersGeneric<int> { F = 5 }));

        // The diagonal (i, i) keeps at least 65,535 hash codes of 65,536.
        [TestMethod, TestCategory("Gated")]
        public void DiagonalKeepsItsCodes()
            => Assert.IsTrue(new HashSet<int>(Enumerable.Range(0, 65536).Select(i => Hash(new ClassByMembersOrdered { A = i, B = i }))).Count >= 65535);

        // A class whose comparison holds 64 member comparisons compares by members; one with 65 compares references.
        [TestMethod, TestCategory("Gated")]
        public void ClassAtTheLimitComparesByMembers()
            => Assert.AreEqual("True False True", Answers(AtLimit<ClassByMembersAtLimit>(1), AtLimit<ClassByMembersAtLimit>(1), AtLimit<ClassByMembersAtLimit>(2)));

        [TestMethod, TestCategory("Gated")]
        public void ClassPastTheLimitComparesReferences()
            => Assert.AreEqual("False False True", Answers(AtLimit<ClassByMembersPastLimit>(1), AtLimit<ClassByMembersPastLimit>(1), AtLimit<ClassByMembersPastLimit>(2)));

        // The count takes in what a member's comparer inlines: 16 members of a struct compared by its one field, of a class
        // of 3, make 16 x (1 + 1 + 3) = 80, and so do 16 PartitionKey members of that class.
        [TestMethod, TestCategory("Gated")]
        public void ClassOfStructsPastTheLimitComparesReferences()
            => Assert.AreEqual("False False True", Answers(Sixteen(Wrap(1)), Sixteen(Wrap(1)), Sixteen(Wrap(2))));

        [TestMethod, TestCategory("Gated")]
        public void ClassOfPartitionKeysPastTheLimitComparesReferences()
            => Assert.AreEqual("False False True", Answers(Sixteen(PartitionKeyOf(1)), Sixteen(PartitionKeyOf(1)), Sixteen(PartitionKeyOf(2))));

        // A class that holds one past the limit compares by members, and that member by reference: a holder of the same
        // object is equal, a holder of a member-equal copy is not.
        [TestMethod, TestCategory("Gated")]
        public void MemberPastTheLimitComparesByReference()
        {
            var past = AtLimit<ClassByMembersPastLimit>(1);
            Assert.AreEqual(
                "True False True",
                Answers(
                    new ClassByMembersPastLimitHolder { P = past, X = 1 },
                    new ClassByMembersPastLimitHolder { P = past, X = 1 },
                    new ClassByMembersPastLimitHolder { P = AtLimit<ClassByMembersPastLimit>(1), X = 1 }));
        }

        // A class held as a member is compared by its own members too.
        [TestMethod, TestCategory("Gated")]
        public void HeldClassComparesByItsMembers()
            => Assert.AreEqual("True False True", Answers(Chain(1, Key(2, "s")), Chain(1, Key(2, "s")), Chain(1, Key(3, "s"))));

        // A class held in a ValueTuple, a System.Tuple, an anonymous type, a by-field struct or a class: two containers
        // that hold distinct but member-equal objects are equal, and hash alike.
        [TestMethod, TestCategory("Gated")]
        public void ValueTupleHoldingMemberEqualObjectsIsEqual() => AssertEqualContainers(k => ValueTuple.Create(k, 0));

        [TestMethod, TestCategory("Gated")]
        public void SystemTupleHoldingMemberEqualObjectsIsEqual() => AssertEqualContainers(k => Tuple.Create(k, 0));

        [TestMethod, TestCategory("Gated")]
        public void NullableValueTupleHoldingMemberEqualObjectsIsEqual() => AssertEqualContainers(k => (ValueTuple<ClassByMembersKey, int>?)ValueTuple.Create(k, 0));

        [TestMethod, TestCategory("Gated")]
        public void AnonymousTypeHoldingMemberEqualObjectsIsEqual() => AssertEqualContainers(k => new { P = k, X = 0 });

        [TestMethod, TestCategory("Gated")]
        public void StructHoldingMemberEqualObjectsIsEqual() => AssertEqualContainers(k => new ClassByMembersStructHolder { P = k, X = 0 });

        [TestMethod, TestCategory("Gated")]
        public void ClassHoldingMemberEqualObjectsIsEqual() => AssertEqualContainers(k => new ClassByMembersHolder { P = k, X = 0 });

        // A base class's comparer compares the base class's members only, also for instances of a derived class.
        [TestMethod, TestCategory("Gated")]
        public void BaseComparerIgnoresDerivedMembers()
        {
            Assert.AreEqual("True False True", Answers<ClassByMembersKey>(Derived(1, 10), Derived(1, 20), Derived(2, 10)));
            Assert.AreEqual(Hash<ClassByMembersKey>(Derived(1, 10)), Hash<ClassByMembersKey>(Derived(1, 20)));
        }

        // A derived class's comparer compares its own and its base class's members.
        [TestMethod, TestCategory("Gated")]
        public void DerivedComparerComparesEveryMember()
            => Assert.AreEqual("True False True False", Answers(Derived(1, 10), Derived(1, 10), Derived(1, 20)) + " " + Equal(Derived(1, 10), Derived(2, 10)));

        // The boundary: each pair below is one class on each side of one rule. Identity: a member-equal copy is not equal.
        [TestMethod, TestCategory("Gated")]
        public void GenericClassComparesByMembers() => Assert.AreEqual("True False True", Answers(Generic(1), Generic(1), Generic(2)));

        [TestMethod, TestCategory("Gated")]
        public void AnonymousTypeFieldKeepsIdentity() => Assert.AreEqual("False False True", Answers(Generic(new { V = 1 }), Generic(new { V = 1 }), Generic(new { V = 2 })));

        // A class with its own equality keeps it: these compare A only, so a copy that differs in B is equal.
        [TestMethod, TestCategory("Gated")]
        public void OverridingEqualsKeepsItsOwnEquality()
            => Assert.AreEqual("True False True", Answers(new ClassByMembersOverridesEquals { A = 1, B = 1 }, new ClassByMembersOverridesEquals { A = 1, B = 2 }, new ClassByMembersOverridesEquals { A = 2, B = 1 }));

        [TestMethod, TestCategory("Gated")]
        public void InheritingAnEqualsOverrideKeepsIt()
            => Assert.AreEqual("True False True", Answers(new ClassByMembersInheritsEquals { A = 1, B = 1 }, new ClassByMembersInheritsEquals { A = 1, B = 2 }, new ClassByMembersInheritsEquals { A = 2, B = 1 }));

        [TestMethod, TestCategory("Gated")]
        public void EquatableKeepsItsOwnEquality()
            => Assert.AreEqual("True False True", Answers(new ClassByMembersEquatable { A = 1, B = 1 }, new ClassByMembersEquatable { A = 1, B = 2 }, new ClassByMembersEquatable { A = 2, B = 1 }));

        [TestMethod, TestCategory("Gated")]
        public void OwnComparerExpressionIsKept()
            => Assert.AreEqual("True False True", Answers(new ClassByMembersOwnComparer { A = 1, B = 1 }, new ClassByMembersOwnComparer { A = 1, B = 2 }, new ClassByMembersOwnComparer { A = 2, B = 1 }));

        // A member whose type brings its own comparer is compared by that comparer: these compare A only, so a member
        // that differs in B is equal.
        [TestMethod, TestCategory("Gated")]
        public void OwnComparerExpressionMemberIsComparedByIt()
            => Assert.AreEqual("True False True", Answers(Pair(new ClassByMembersOwnComparer { A = 1, B = 1 }), Pair(new ClassByMembersOwnComparer { A = 1, B = 2 }), Pair(new ClassByMembersOwnComparer { A = 2, B = 1 })));

        [TestMethod, TestCategory("Gated")]
        public void OwnEqualityComparerMemberIsComparedByIt()
            => Assert.AreEqual("True False True", Answers(Pair(new ClassByMembersOwnEqualityComparer { A = 1, B = 1 }), Pair(new ClassByMembersOwnEqualityComparer { A = 1, B = 2 }), Pair(new ClassByMembersOwnEqualityComparer { A = 2, B = 1 })));

        // A null member of such a type equals only null and hashes to 0, and its comparer never sees null, which these
        // two would dereference: equals(null, null), equals(null, x), equals(x, null).
        [TestMethod, TestCategory("Gated")]
        public void NullOwnComparerExpressionMemberEqualsOnlyNull() => Assert.AreEqual("True False False", NullMemberAnswers(new ClassByMembersOwnComparer { A = 1 }));

        [TestMethod, TestCategory("Gated")]
        public void NullOwnEqualityComparerMemberEqualsOnlyNull() => Assert.AreEqual("True False False", NullMemberAnswers(new ClassByMembersOwnEqualityComparer { A = 1 }));

        // M is hashed first, then X: (0, 1), as for ClassByMembersOrdered { A = 0, B = 1 }.
        [TestMethod, TestCategory("Gated")]
        public void NullOwnComparerExpressionMemberHashIsPinned() => Assert.AreEqual(885181228, Hash(Pair<ClassByMembersOwnComparer>(null)));

        [TestMethod, TestCategory("Gated")]
        public void NullOwnEqualityComparerMemberHashIsPinned() => Assert.AreEqual(885181228, Hash(Pair<ClassByMembersOwnEqualityComparer>(null)));

        [TestMethod, TestCategory("Gated")]
        public void NoParameterlessConstructorKeepsIdentity()
            => Assert.AreEqual("False False True", Answers(new ClassByMembersNoParameterlessConstructor(1), new ClassByMembersNoParameterlessConstructor(1), new ClassByMembersNoParameterlessConstructor(2)));

        [TestMethod, TestCategory("Gated")]
        public void NonPublicClassKeepsIdentity()
            => Assert.AreEqual("False False True", Answers(new ClassByMembersInternal { A = 1 }, new ClassByMembersInternal { A = 1 }, new ClassByMembersInternal { A = 2 }));

        [TestMethod, TestCategory("Gated")]
        public void PrivateFieldKeepsIdentity()
            => Assert.AreEqual("False False True", Answers(new ClassByMembersPrivateField { A = 1 }, new ClassByMembersPrivateField { A = 1 }, new ClassByMembersPrivateField { A = 2 }));

        [TestMethod, TestCategory("Gated")]
        public void ReadOnlyFieldKeepsIdentity()
            => Assert.AreEqual("False False True", Answers(new ClassByMembersReadOnlyField { A = 1 }, new ClassByMembersReadOnlyField { A = 1 }, new ClassByMembersReadOnlyField { A = 2 }));

        [TestMethod, TestCategory("Gated")]
        public void GetOnlyAutoPropertyKeepsIdentity()
            => Assert.AreEqual("False False True", Answers(new ClassByMembersGetOnly { A = 1 }, new ClassByMembersGetOnly { A = 1 }, new ClassByMembersGetOnly { A = 2 }));

        [TestMethod, TestCategory("Gated")]
        public void PrivateSetterKeepsIdentity()
            => Assert.AreEqual("False False True", Answers(new ClassByMembersPrivateSetter { A = 1 }, new ClassByMembersPrivateSetter { A = 1 }, new ClassByMembersPrivateSetter { A = 2 }));

        [TestMethod, TestCategory("Gated")]
        public void PrivateGetterKeepsIdentity()
            => Assert.AreEqual("False False True", Answers(new ClassByMembersPrivateGetter { A = 1 }, new ClassByMembersPrivateGetter { A = 1 }, new ClassByMembersPrivateGetter { A = 2 }));

        [TestMethod, TestCategory("Gated")]
        public void InitOnlySetterKeepsIdentity()
            => Assert.AreEqual("False False True", Answers(new ClassByMembersInitOnly { A = 1 }, new ClassByMembersInitOnly { A = 1 }, new ClassByMembersInitOnly { A = 2 }));

        [TestMethod, TestCategory("Gated")]
        public void SameNamedMembersKeepIdentity()
            => Assert.AreEqual("False False True", Answers(new ClassByMembersHiding { A = 1 }, new ClassByMembersHiding { A = 1 }, new ClassByMembersHiding { A = 2 }));

        [TestMethod, TestCategory("Gated")]
        public void BaseClassStateWithoutColumnKeepsIdentity()
            => Assert.AreEqual("False False True", Answers(new ClassByMembersPrivateBaseState { A = 1 }, new ClassByMembersPrivateBaseState { A = 1 }, new ClassByMembersPrivateBaseState { A = 2 }));

        [TestMethod, TestCategory("Gated")]
        public void AbstractClassKeepsIdentity()
            => Assert.AreEqual("False False True", Answers<ClassByMembersAbstract>(new ClassByMembersConcrete { A = 1 }, new ClassByMembersConcrete { A = 1 }, new ClassByMembersConcrete { A = 2 }));

        [TestMethod, TestCategory("Gated")]
        public void ClassWithoutColumnMembersKeepsIdentity() => Assert.AreEqual("False", Equal(new ClassByMembersEmpty(), new ClassByMembersEmpty()).ToString());

        [TestMethod, TestCategory("Gated")]
        public void MemberWithoutDefaultKeepsIdentity()
            => Assert.AreEqual("False False True", Answers(new ClassByMembersThrowingMember { A = 1 }, new ClassByMembersThrowingMember { A = 1 }, new ClassByMembersThrowingMember { A = 2 }));

        // A public pointer field: columnar mode's test does not refuse it, but a pointer cannot be a generic argument, so
        // the member has no default comparer. C# needs unsafe code to declare it, so the class is emitted at run time.
        [TestMethod, TestCategory("Gated")]
        public void PointerFieldKeepsIdentity()
        {
            var type = EmittedClass("ClassByMembersPointerField", typeof(int).MakePointerType());
            Assert.IsTrue(type.CanRepresentAsColumnar());
            Assert.AreEqual("False True", AnswersForNewObjects(type));
        }

        // A public function-pointer field (delegate*<void>): as a pointer, it cannot be a generic argument. C# and
        // Reflection.Emit on .NET 10 cannot declare it without unsafe code, so the assembly is written with
        // System.Reflection.Metadata and loaded from its bytes.
        [TestMethod, TestCategory("Gated")]
        public void FunctionPointerFieldKeepsIdentity()
        {
            var type = ClassWithAFunctionPointerField();
            Assert.IsTrue(type.GetField("P").FieldType.IsFunctionPointer);
            Assert.IsTrue(type.CanRepresentAsColumnar());
            Assert.AreEqual("False True", AnswersForNewObjects(type));
        }

        // A public class with a public field of an anonymous type: the anonymous-type rule alone refuses it (the
        // class itself is visible), so it compares references.
        [TestMethod, TestCategory("Gated")]
        public void AnonymousTypeFieldOfAPublicClassKeepsIdentity()
        {
            var type = EmittedClass("ClassByMembersAnonymousField", new { V = 1 }.GetType());
            Assert.AreEqual("field P has an anonymous type", type.ColumnarRefusal());
            Assert.AreEqual("False True", AnswersForNewObjects(type));
        }

        internal static string Answers<T>(T x, T equalCopy, T other) => Equal(x, equalCopy) + " " + Equal(x, other) + " " + Equal(x, x);

        internal static bool Equal<T>(T x, T y) => EqualityComparerExpression<T>.DefaultEqualsFunction(x, y);

        internal static int Hash<T>(T value) => EqualityComparerExpression<T>.DefaultGetHashCodeFunction(value);

        internal static ClassByMembersKey Key(int a, string s) => new ClassByMembersKey { A = a, S = s };

        // A class of the limit's size whose first member's A is A; its other members are null.
        internal static T AtLimit<T>(int a)
            where T : ClassByMembersAtLimit, new()
            => new T { A = new ClassByMembersThree { A = a } };

        private static ClassByMembersSixteen<T> Sixteen<T>(T a) => new ClassByMembersSixteen<T> { A = a };

        private static ClassByMembersWrap<ClassByMembersThree> Wrap(int a) => new ClassByMembersWrap<ClassByMembersThree> { F = new ClassByMembersThree { A = a } };

        private static PartitionKey<ClassByMembersThree> PartitionKeyOf(int a) => new PartitionKey<ClassByMembersThree>(new ClassByMembersThree { A = a });

        private static ClassByMembersChain Chain(int a, ClassByMembersKey next) => new ClassByMembersChain { A = a, Next = next };

        private static ClassByMembersDerived Derived(int a, int extra) => new ClassByMembersDerived { A = a, Extra = extra };

        private static ClassByMembersGeneric<T> Generic<T>(T f) => new ClassByMembersGeneric<T> { F = f };

        private static ClassByMembersPair<T> Pair<T>(T m) => new ClassByMembersPair<T> { M = m, X = 1 };

        // Two holders of a null member, each its own object, and one holder of FULL.
        private static string NullMemberAnswers<T>(T full)
            where T : class
            => Equal(Pair<T>(null), Pair<T>(null)) + " " + Equal(Pair<T>(null), Pair(full)) + " " + Equal(Pair(full), Pair<T>(null));

        private static void AssertEqualContainers<TContainer>(Func<ClassByMembersKey, TContainer> make)
        {
            Assert.AreEqual("True False True", Answers(make(Key(1, "s")), make(Key(1, "s")), make(Key(2, "s"))));
            Assert.AreEqual(Hash(make(Key(1, "s"))), Hash(make(Key(1, "s"))));
        }

        // Equals(x, a new object of the same fields), Equals(x, x).
        private static string NewObjectAnswers<T>()
            where T : new()
        {
            var x = new T();
            return Equal(x, new T()) + " " + Equal(x, x);
        }

        private static string AnswersForNewObjects(Type type)
            => (string)typeof(ClassByMembersComparerTests).GetMethod(nameof(NewObjectAnswers), BindingFlags.NonPublic | BindingFlags.Static).MakeGenericMethod(type).Invoke(null, null);

        // A public class NAME, emitted at run time, with a public int field A, a public field P of type PTYPE and a
        // public parameterless constructor.
        private static Type EmittedClass(string name, Type pType)
        {
            var module = System.Reflection.Emit.AssemblyBuilder.DefineDynamicAssembly(new AssemblyName(name), System.Reflection.Emit.AssemblyBuilderAccess.Run)
                .DefineDynamicModule(name);
            var builder = module.DefineType(name, TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Class);
            builder.DefineField("A", typeof(int), FieldAttributes.Public);
            builder.DefineField("P", pType, FieldAttributes.Public);
            builder.DefineDefaultConstructor(MethodAttributes.Public);
            return builder.CreateType();
        }

        // The public class ClassByMembersFunctionPointer.Holder, written as a new assembly: a public int field A, a public
        // field P of type delegate*<void> and a public parameterless constructor.
        private static Type ClassWithAFunctionPointerField()
        {
            var metadata = new Ecma335.MetadataBuilder();
            metadata.AddModule(0, metadata.GetOrAddString("ClassByMembersFunctionPointer.dll"), metadata.GetOrAddGuid(Guid.NewGuid()), default, default);
            metadata.AddAssembly(metadata.GetOrAddString("ClassByMembersFunctionPointer"), new Version(1, 0, 0, 0), default, default, 0, AssemblyHashAlgorithm.None);
            var mscorlib = metadata.AddAssemblyReference(
                metadata.GetOrAddString("mscorlib"), new Version(4, 0, 0, 0), default, metadata.GetOrAddBlob(new byte[] { 0xB7, 0x7A, 0x5C, 0x56, 0x19, 0x34, 0xE0, 0x89 }), default, default);
            var objectType = metadata.AddTypeReference(mscorlib, metadata.GetOrAddString("System"), metadata.GetOrAddString("Object"));

            var ctorSignature = new SRM.BlobBuilder();
            new Ecma335.BlobEncoder(ctorSignature).MethodSignature(isInstanceMethod: true).Parameters(0, r => r.Void(), p => { });
            var ctorSignatureHandle = metadata.GetOrAddBlob(ctorSignature);
            var objectCtor = metadata.AddMemberReference(objectType, metadata.GetOrAddString(".ctor"), ctorSignatureHandle);

            var intField = new SRM.BlobBuilder();
            new Ecma335.BlobEncoder(intField).FieldSignature().Int32();
            var pointerField = new SRM.BlobBuilder();
            new Ecma335.BlobEncoder(pointerField).FieldSignature().FunctionPointer().Parameters(0, r => r.Void(), p => { });
            var firstField = metadata.AddFieldDefinition(FieldAttributes.Public, metadata.GetOrAddString("A"), metadata.GetOrAddBlob(intField));
            metadata.AddFieldDefinition(FieldAttributes.Public, metadata.GetOrAddString("P"), metadata.GetOrAddBlob(pointerField));

            var il = new SRM.BlobBuilder();
            var code = new Ecma335.InstructionEncoder(new SRM.BlobBuilder());
            code.LoadArgument(0);
            code.Call(objectCtor);
            code.OpCode(SRM.ILOpCode.Ret);
            var ctor = metadata.AddMethodDefinition(
                MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName,
                MethodImplAttributes.IL,
                metadata.GetOrAddString(".ctor"),
                ctorSignatureHandle,
                new Ecma335.MethodBodyStreamEncoder(il).AddMethodBody(code),
                Ecma335.MetadataTokens.ParameterHandle(1));

            metadata.AddTypeDefinition(default, default, metadata.GetOrAddString("<Module>"), default, firstField, ctor);
            metadata.AddTypeDefinition(
                TypeAttributes.Class | TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.BeforeFieldInit,
                metadata.GetOrAddString("ClassByMembersFunctionPointer"),
                metadata.GetOrAddString("Holder"),
                objectType,
                firstField,
                ctor);

            var image = new SRM.BlobBuilder();
            new PE.ManagedPEBuilder(PE.PEHeaderBuilder.CreateLibraryHeader(), new Ecma335.MetadataRootBuilder(metadata), il).Serialize(image);
            return Assembly.Load(image.ToArray()).GetType("ClassByMembersFunctionPointer.Holder", throwOnError: true);
        }
    }

    // A class whose column members can hold the class again keeps comparing references. Without that rule, choosing
    // its comparer would not end.
    [TestClass]
    public class ClassByMembersSelfReferenceTests
    {
        [TestMethod, TestCategory("Gated")]
        public void ClassHoldingItselfKeepsIdentity()
            => Assert.AreEqual("False False True", ClassByMembersComparerTests.Answers(new ClassByMembersNode { A = 1 }, new ClassByMembersNode { A = 1 }, new ClassByMembersNode { A = 2 }));

        [TestMethod, TestCategory("Gated")]
        public void ClassHoldingAListOfItselfKeepsIdentity()
            => Assert.AreEqual("False False True", ClassByMembersComparerTests.Answers(new ClassByMembersListNode { A = 1 }, new ClassByMembersListNode { A = 1 }, new ClassByMembersListNode { A = 2 }));

        [TestMethod, TestCategory("Gated")]
        public void ClassHeldInAStructsPrivateFieldKeepsIdentity()
            => Assert.AreEqual("False False True", ClassByMembersComparerTests.Answers(new ClassByMembersStructLoop { A = 1 }, new ClassByMembersStructLoop { A = 1 }, new ClassByMembersStructLoop { A = 2 }));

        // A walk through ever larger types stops after a fixed number of types and answers that the class can hold
        // itself.
        [TestMethod, TestCategory("Gated")]
        public void ClassOfAnExpandingGenericTypeKeepsIdentity()
            => Assert.AreEqual("False False True", ClassByMembersComparerTests.Answers(new ClassByMembersGrow<int> { A = 1 }, new ClassByMembersGrow<int> { A = 1 }, new ClassByMembersGrow<int> { A = 2 }));

        [TestMethod, TestCategory("Gated")]
        public void ClassHoldingAnExpandingGenericTypeKeepsIdentity()
            => Assert.AreEqual("False False True", ClassByMembersComparerTests.Answers(new ClassByMembersGrowHolder { A = 1 }, new ClassByMembersGrowHolder { A = 1 }, new ClassByMembersGrowHolder { A = 2 }));
    }

    // A class that keeps comparing references keeps the check for lost payload identity: on rows converted from columnar
    // batches, Join, WhereNotExists and ClipEventDuration throw where their rows would depend on an end edge that missed
    // its start edge. Row mode gives the rows; strict columnar mode refuses Join's and WhereNotExists's comparer when the
    // query is built, and runs Clip on converted rows. The query stops in the middle of a batch, so these tests do not
    // check the memory pools.
    public abstract class ClassByMembersSelfReferencePayloadTestsBase : TestWithConfigSettingsWithoutMemoryLeakDetection
    {
        private readonly bool columnar;
        private readonly bool strict;

        internal ClassByMembersSelfReferencePayloadTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
        {
            this.columnar = columnar;
            this.strict = strict;
        }

        [TestMethod, TestCategory("Gated")]
        public void JoinOnEdgesOfAClassHoldingItself()
            => this.RowsOrCannotTell(
                "Join", JoinClassPayloadHelpers.JoinedEdges, () => Nodes().Join(JoinClassPayloadHelpers.Seven(), (l, r) => r), JoinClassPayloadHelpers.IntText, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void WhereNotExistsOnEdgesOfAClassHoldingItself()
            => this.RowsOrCannotTell(
                "WhereNotExists", JoinClassPayloadHelpers.UnmatchedEdges, () => Nodes().WhereNotExists(JoinClassPayloadHelpers.PointAtFive()), NodeText, refusedWhenStrict: true);

        [TestMethod, TestCategory("Gated")]
        public void ClipOnConvertedEdgesOfAClassHoldingItself()
            => this.RowsOrCannotTell(
                "ClipEventDuration", ClipIdentityHelpers.ClippedEdges, () => Nodes().ColumnToRow().ClipEventDuration(ClipIdentityHelpers.PointAt(8)), NodeText, refusedWhenStrict: false);

        // An end edge that matches no start edge, with no stored start edge it may have ended: Clip records nothing for
        // it. Where the check applies (columnar and strict columnar mode, on rows converted from columnar batches),
        // recording it would leave an entry in the pipe's list. The rows do not show that, so the test reads the list.
        [TestMethod, TestCategory("Gated")]
        public void ClipRecordsNoMissWithoutAStartEdgeOfAClassHoldingItself()
            => RecordsNoMiss<Empty>(s => s.ColumnToRow(), s => s, q => q.ToStreamEventObservable().Subscribe(e => { }));

        [TestMethod, TestCategory("Gated")]
        public void PartitionedClipRecordsNoMissWithoutAStartEdgeOfAClassHoldingItself()
            => RecordsNoMiss<PartitionKey<int>>(s => s.Partition(e => 1), s => s.Partition(e => 1), q => q.ToStreamEventObservable().Subscribe(e => { }));

        // a1 over [1,7) and b2 over [4,9) as start and end edges of ClassByMembersNode, whose A is 1 and 2.
        private static IStreamable<Empty, ClassByMembersNode> Nodes() => JoinClassPayloadHelpers.Edges((n, v) => new ClassByMembersNode { A = v });

        private static void RecordsNoMiss<TKey>(
            Func<IStreamable<Empty, ClassByMembersNode>, IStreamable<TKey, ClassByMembersNode>> left,
            Func<IStreamable<Empty, int>, IStreamable<TKey, int>> right,
            Func<IStreamable<TKey, ClassByMembersNode>, IDisposable> subscribe)
        {
            var leftInput = new Subject<StreamEvent<ClassByMembersNode>>();
            var rightInput = new Subject<StreamEvent<int>>();
            var capture = new ClipIdentityCapture<TKey, ClassByMembersNode>(left(leftInput.ToStreamable()));
            using (subscribe(capture.ClipEventDuration(right(rightInput.ToStreamable()))))
            {
                leftInput.OnNext(StreamEvent.CreateEnd(7, 1, new ClassByMembersNode { A = 2 }));
                leftInput.OnNext(StreamEvent.CreatePunctuation<ClassByMembersNode>(7));
                rightInput.OnNext(StreamEvent.CreatePunctuation<int>(7));
                var pipe = capture.Pipe();
                Assert.AreEqual(0, ((BinaryPipe<TKey, ClassByMembersNode, int, ClassByMembersNode>)pipe).CurrentlyBufferedLeftInputCount, "the end edge was not processed");
                Assert.AreEqual(0, ClipIdentityHelpers.MissedEnds(pipe));
                leftInput.OnCompleted();
                rightInput.OnCompleted();
            }
        }

        private static string NodeText(ClassByMembersNode p) => p.A == 1 ? "a1" : "b2";

        // Row mode gives the rows; strict columnar mode refuses the comparer when the query is built, if the operator
        // reads columnar batches; otherwise the operator throws for lost payload identity.
        private void RowsOrCannotTell<T>(string operatorName, string rowModeRows, Func<IStreamable<Empty, T>> build, Func<T, string> text, bool refusedWhenStrict)
        {
            if (this.strict && refusedWhenStrict)
            {
                var refused = Assert.ThrowsException<StreamProcessingException>(() => build());
                StringAssert.Contains(refused.Message, "does not implement the interface IEqualityComparerExpression");
            }
            else if (!this.columnar)
            {
                Assert.AreEqual(rowModeRows, JoinClassPayloadHelpers.Rows(build(), text));
            }
            else
            {
                Exception thrown = null;
                try
                {
                    JoinClassPayloadHelpers.Rows(build(), text);
                }
                catch (Exception e)
                {
                    thrown = e;
                    while (thrown is AggregateException && thrown.InnerException != null)
                    {
                        thrown = thrown.InnerException;
                    }
                }

                Assert.IsInstanceOfType(thrown, typeof(InvalidOperationException), thrown?.ToString() ?? "no exception");
                StringAssert.StartsWith(thrown.Message, operatorName + " cannot tell whether an end edge of payload type 'SimpleTesting.ClassByMembersNode' ended a start edge", thrown.ToString());
            }
        }
    }

    [TestClass]
    public class ClassByMembersSelfReferencePayloadTestsRow : ClassByMembersSelfReferencePayloadTestsBase
    {
        public ClassByMembersSelfReferencePayloadTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class ClassByMembersSelfReferencePayloadTestsColumnar : ClassByMembersSelfReferencePayloadTestsBase
    {
        public ClassByMembersSelfReferencePayloadTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class ClassByMembersSelfReferencePayloadTestsColumnarStrict : ClassByMembersSelfReferencePayloadTestsBase
    {
        public ClassByMembersSelfReferencePayloadTestsColumnarStrict() : base(true, true) { }
    }

    // Grouping and joining on class keys, alone and held in containers: which rows fall under which key and which rows
    // pair, in each mode. The key of row V holds a ClassByMembersKey whose A is V's parity, a new object for each row.
    public abstract class ClassByMembersOperatorTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        private readonly bool columnar;
        private readonly bool strict;

        internal ClassByMembersOperatorTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict))
        {
            this.columnar = columnar;
            this.strict = strict;
        }

        [TestMethod, TestCategory("Gated")]
        public void GroupByClass() => Check(StructKeyHelpers.ByParity(), () => StructKeyHelpers.Groups(e => new ClassByMembersKey { A = e.V % 2 }));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnClass() => Check(StructKeyHelpers.WithinParity(), () => StructKeyHelpers.Pairs(e => new ClassByMembersKey { A = e.V % 2 }));

        // Every even key is null; the odd keys differ.
        [TestMethod, TestCategory("Gated")]
        public void GroupByNullableClass() => Check(TupleKeyExpected.Groups(NullWhenEven), () => StructKeyHelpers.Groups(e => e.V % 2 == 0 ? null : new ClassByMembersKey { A = e.V }));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnNullableClass() => Check(TupleKeyExpected.Pairs(NullWhenEven), () => StructKeyHelpers.Pairs(e => e.V % 2 == 0 ? null : new ClassByMembersKey { A = e.V }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByValueTupleOfClass() => Check(StructKeyHelpers.ByParity(), () => StructKeyHelpers.Groups(e => ValueTuple.Create(new ClassByMembersKey { A = e.V % 2 }, 0)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnValueTupleOfClass() => Check(StructKeyHelpers.WithinParity(), () => StructKeyHelpers.Pairs(e => ValueTuple.Create(new ClassByMembersKey { A = e.V % 2 }, 0)));

        [TestMethod, TestCategory("Gated")]
        public void GroupBySystemTupleOfClass() => Check(StructKeyHelpers.ByParity(), () => StructKeyHelpers.Groups(e => Tuple.Create(new ClassByMembersKey { A = e.V % 2 }, 0)));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnSystemTupleOfClass() => Check(StructKeyHelpers.WithinParity(), () => StructKeyHelpers.Pairs(e => Tuple.Create(new ClassByMembersKey { A = e.V % 2 }, 0)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByAnonymousTypeOfClass() => Check(StructKeyHelpers.ByParity(), () => StructKeyHelpers.Groups(e => new { P = new ClassByMembersKey { A = e.V % 2 }, X = 0 }), anyFallback: true);

        [TestMethod, TestCategory("Gated")]
        public void JoinOnAnonymousTypeOfClass() => Check(StructKeyHelpers.WithinParity(), () => StructKeyHelpers.Pairs(e => new { P = new ClassByMembersKey { A = e.V % 2 }, X = 0 }), anyFallback: true);

        [TestMethod, TestCategory("Gated")]
        public void GroupByStructOfClass() => Check(StructKeyHelpers.ByParity(), () => StructKeyHelpers.Groups(e => new ClassByMembersStructHolder { P = new ClassByMembersKey { A = e.V % 2 }, X = 0 }));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnStructOfClass() => Check(StructKeyHelpers.WithinParity(), () => StructKeyHelpers.Pairs(e => new ClassByMembersStructHolder { P = new ClassByMembersKey { A = e.V % 2 }, X = 0 }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByClassOfClass() => Check(StructKeyHelpers.ByParity(), () => StructKeyHelpers.Groups(e => new ClassByMembersHolder { P = new ClassByMembersKey { A = e.V % 2 }, X = 0 }));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnClassOfClass() => Check(StructKeyHelpers.WithinParity(), () => StructKeyHelpers.Pairs(e => new ClassByMembersHolder { P = new ClassByMembersKey { A = e.V % 2 }, X = 0 }));

        // A class whose == answers true, alone, held by a class and held by a struct: the comparer compares references
        // and members, never calling ==, so the two keys of equal hash stay apart. On input whose events end, and on
        // start edges that never end.
        [TestMethod, TestCategory("Gated")]
        public void GroupByClassWithTrueOperator() => Check(StructKeyHelpers.ByParity(), () => StructKeyHelpers.Groups(e => TrueOperator(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByClassHoldingClassWithTrueOperator()
            => Check(StructKeyHelpers.ByParity(), () => StructKeyHelpers.Groups(e => new ClassByMembersTrueOperatorHolder { P = TrueOperator(e.V) }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByStructHoldingClassWithTrueOperator()
            => Check(StructKeyHelpers.ByParity(), () => StructKeyHelpers.Groups(e => new ClassByMembersTrueOperatorStruct { P = TrueOperator(e.V) }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByClassWithTrueOperatorOnStartEdges() => Check(StructKeyHelpers.ByParity(), () => StartEdgeGroups(e => TrueOperator(e.V)));

        [TestMethod, TestCategory("Gated")]
        public void GroupByClassHoldingClassWithTrueOperatorOnStartEdges()
            => Check(StructKeyHelpers.ByParity(), () => StartEdgeGroups(e => new ClassByMembersTrueOperatorHolder { P = TrueOperator(e.V) }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByStructHoldingClassWithTrueOperatorOnStartEdges()
            => Check(StructKeyHelpers.ByParity(), () => StartEdgeGroups(e => new ClassByMembersTrueOperatorStruct { P = TrueOperator(e.V) }));

        // A class key at the limit groups by members; one past it compares references, so each row's new key is alone.
        [TestMethod, TestCategory("Gated")]
        public void GroupByClassAtTheLimit()
            => Check(StructKeyHelpers.ByParity(), () => StructKeyHelpers.Groups(e => new ClassByMembersAtLimit { A = new ClassByMembersThree { A = e.V % 2 } }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByClassPastTheLimit()
            => Check(StructKeyHelpers.EachAlone(), () => StructKeyHelpers.Groups(e => new ClassByMembersPastLimit { A = new ClassByMembersThree { A = e.V % 2 } }));

        // A key declared as the base class that holds a derived object: only the base class's members are compared, so
        // rows whose derived members differ still fall under one key.
        [TestMethod, TestCategory("Gated")]
        public void GroupByBaseClassOfDerivedObjects()
            => Check(StructKeyHelpers.ByParity(), () => StructKeyHelpers.Groups(e => (ClassByMembersKey)new ClassByMembersDerived { A = e.V % 2, Extra = e.V }));

        [TestMethod, TestCategory("Gated")]
        public void JoinOnBaseClassOfDerivedObjects()
            => Check(StructKeyHelpers.WithinParity(), () => StructKeyHelpers.Pairs(e => (ClassByMembersKey)new ClassByMembersDerived { A = e.V % 2, Extra = e.V }));

        // A payload declared as the base class, carrying derived objects: an end edge that carries another object, equal
        // in the base class's members but not in its own, ends the start edge. Columnar code cannot use the comparer, so
        // the Join runs on converted rows, and strict columnar mode refuses it when it is built.
        [TestMethod, TestCategory("Gated")]
        public void DerivedEndEdgeEndsStartEdgeByBaseMembers()
        {
            Func<IStreamable<Empty, int>> build = () => JoinClassPayloadHelpers.Ingress<ClassByMembersKey>(
                false,
                StreamEvent.CreateStart<ClassByMembersKey>(1, new ClassByMembersDerived { A = 1, S = "a", Extra = 1 }),
                StreamEvent.CreateEnd<ClassByMembersKey>(7, 1, new ClassByMembersDerived { A = 1, S = "a", Extra = 2 }))
                .Join(JoinClassPayloadHelpers.Seven(), (l, r) => r);
            if (this.strict)
            {
                var refused = Assert.ThrowsException<StreamProcessingException>(() => build());
                StringAssert.Contains(refused.Message, "does not implement the interface IEqualityComparerExpression");
                return;
            }

            Assert.AreEqual("1+:7, end 1-7:7", JoinClassPayloadHelpers.Rows(build()));
        }

        // Which class the payloads that come out are: row mode passes the derived objects on; columnar mode builds new
        // objects of the declared class from its columns, so the derived members are gone.
        [TestMethod, TestCategory("Gated")]
        public void DerivedPayloadsComeOutAsDeclaredInColumnarMode()
        {
            var rows = JoinClassPayloadHelpers.Rows(
                JoinClassPayloadHelpers.Ingress<ClassByMembersKey>(false, StreamEvent.CreateInterval<ClassByMembersKey>(1, 5, new ClassByMembersDerived { A = 1, S = "a", Extra = 9 })).Where(p => p.A > 0),
                p => p.GetType().Name + " " + p.A + p.S);
            Assert.AreEqual(this.columnar ? "1-5:ClassByMembersKey 1a" : "1-5:ClassByMembersDerived 1a", rows);
        }

        private static int NullWhenEven(int v) => v % 2 == 0 ? -1 : v;

        // V = 1 for an even row, V = 0x1_0000_0001 for an odd one: the two hash alike.
        private static ClassByMembersTrueOperator TrueOperator(int v) => new ClassByMembersTrueOperator { V = v % 2 == 0 ? 1L : 0x1_0000_0001L };

        // As StructKeyHelpers.Groups, on 20 start edges at 1, V = 0 to 19, that never end.
        private static string StartEdgeGroups<TKey>(Expression<Func<StructKeyEvent, TKey>> key)
        {
            var masks = Enumerable.Range(0, 20).Select(v => StreamEvent.CreateStart(1, new StructKeyEvent { V = v })).ToObservable().ToStreamable()
                .GroupAggregate(key, w => w.Sum(e => 1L << e.V), (g, m) => m)
                .ToStreamEventObservable().ToEnumerable().Where(e => e.IsData).Select(e => e.Payload).ToList();
            return string.Join("|", masks.Select(m => Enumerable.Range(0, 20).Where(v => (m & (1L << v)) != 0).ToList()).OrderBy(vs => vs[0]).Select(vs => string.Join(" ", vs)));
        }

        private static void Check(string expected, Func<string> query, bool anyFallback = false)
        {
            string rows = null;
            var reports = StructKeyHelpers.Fallbacks(() => rows = query());
            Assert.AreEqual(expected, rows);
            if (!anyFallback)
            {
                Assert.AreEqual(0, reports.Count, string.Join("; ", reports.Select(r => r.Operator.GetType().Name + " " + r.Reason)));
            }
        }
    }

    [TestClass]
    public class ClassByMembersOperatorTestsRow : ClassByMembersOperatorTestsBase
    {
        public ClassByMembersOperatorTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class ClassByMembersOperatorTestsColumnar : ClassByMembersOperatorTestsBase
    {
        public ClassByMembersOperatorTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class ClassByMembersOperatorTestsColumnarStrict : ClassByMembersOperatorTestsBase
    {
        public ClassByMembersOperatorTestsColumnarStrict() : base(true, true) { }
    }

    // Grouping on a class key whose member has its own comparer and is null for every row: the keys are equal within
    // each parity, and the member's comparer is never called on null. An IEqualityComparer<T> member's comparer holds
    // an instance that generated code cannot name, so columnar mode falls back to row mode for that key
    // (CodeGenerationFailed reports), and its reports are not checked here.
    public abstract class ClassByMembersNullMemberTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        internal ClassByMembersNullMemberTestsBase(bool columnar)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar)) { }

        [TestMethod, TestCategory("Gated")]
        public void GroupByClassWithNullOwnComparerExpressionMember()
            => Check(() => StructKeyHelpers.Groups(e => new ClassByMembersPair<ClassByMembersOwnComparer> { M = e.V < 0 ? new ClassByMembersOwnComparer { A = e.V } : null, X = e.V % 2 }));

        [TestMethod, TestCategory("Gated")]
        public void GroupByClassWithNullOwnEqualityComparerMember()
            => Check(() => StructKeyHelpers.Groups(e => new ClassByMembersPair<ClassByMembersOwnEqualityComparer> { M = e.V < 0 ? new ClassByMembersOwnEqualityComparer { A = e.V } : null, X = e.V % 2 }), anyFallback: true);

        private static void Check(Func<string> query, bool anyFallback = false)
        {
            string rows = null;
            var reports = StructKeyHelpers.Fallbacks(() => rows = query());
            Assert.AreEqual(StructKeyHelpers.ByParity(), rows);
            if (!anyFallback)
            {
                Assert.AreEqual(0, reports.Count, string.Join("; ", reports.Select(r => r.Operator.GetType().Name + " " + r.Reason)));
            }
        }
    }

    [TestClass]
    public class ClassByMembersNullMemberTestsRow : ClassByMembersNullMemberTestsBase
    {
        public ClassByMembersNullMemberTestsRow() : base(false) { }
    }

    [TestClass]
    public class ClassByMembersNullMemberTestsColumnar : ClassByMembersNullMemberTestsBase
    {
        public ClassByMembersNullMemberTestsColumnar() : base(true) { }
    }

    // A struct of 8 MB, the size of a Linux process's main stack, and a class that holds one.
    [StructLayout(LayoutKind.Sequential, Size = 8 << 20)]
    public struct ClassByMembersLargeStruct
    {
        public int A;
    }

    public sealed class ClassByMembersLargeStructHolder
    {
        public ClassByMembersLargeStruct S;
        public int X;
    }

    // The control's struct of one int, and a class of the same shape that holds one.
    public struct ClassByMembersSmallStruct
    {
        public int A;
    }

    public sealed class ClassByMembersSmallStructHolder
    {
        public ClassByMembersSmallStruct S;
        public int X;
    }

    // Grouping on a class key that holds an 8 MB struct: the class's comparer builds the struct's default comparer,
    // which must not need room for the struct on the stack. The query runs on a thread with a 4 MB stack, so a comparer
    // that needed it would end the process on any platform. Every key's struct is all zero, so the keys are equal
    // within each parity. The control runs the same query on a class holding a struct of one int, also on a thread with
    // a 4 MB stack, and passes without the fix as well.
    public abstract class ClassByMembersLargeStructTestsBase : TestWithConfigSettingsAndMemoryLeakDetection
    {
        internal ClassByMembersLargeStructTestsBase(bool columnar, bool strict)
            : base(new ConfigModifier().ForceRowBasedExecution(!columnar).DontFallBackToRowBasedExecution(strict)) { }

        [TestMethod, TestCategory("Gated")]
        public void GroupByClassHoldingLargeStruct() => GroupOnThreadWith4MBStack(e => new ClassByMembersLargeStructHolder { X = e.V % 2 });

        [TestMethod, TestCategory("Gated")]
        public void GroupByClassHoldingSmallStruct() => GroupOnThreadWith4MBStack(e => new ClassByMembersSmallStructHolder { X = e.V % 2 });

        private static void GroupOnThreadWith4MBStack<TKey>(Expression<Func<StructKeyEvent, TKey>> key)
        {
            string rows = null;
            List<RowModeReport> reports = null;
            Exception error = null;
            var thread = new Thread(
                () =>
                {
                    try
                    {
                        reports = StructKeyHelpers.Fallbacks(() => rows = StructKeyHelpers.Groups(key));
                    }
                    catch (Exception e)
                    {
                        error = e;
                    }
                },
                4 << 20);
            thread.Start();
            thread.Join();
            Assert.IsNull(error, error?.ToString());
            Assert.AreEqual(StructKeyHelpers.ByParity(), rows);
            Assert.AreEqual(0, reports.Count, string.Join("; ", reports.Select(r => r.Operator.GetType().Name + " " + r.Reason)));
        }
    }

    [TestClass]
    public class ClassByMembersLargeStructTestsRow : ClassByMembersLargeStructTestsBase
    {
        public ClassByMembersLargeStructTestsRow() : base(false, false) { }
    }

    [TestClass]
    public class ClassByMembersLargeStructTestsColumnar : ClassByMembersLargeStructTestsBase
    {
        public ClassByMembersLargeStructTestsColumnar() : base(true, false) { }
    }

    [TestClass]
    public class ClassByMembersLargeStructTestsColumnarStrict : ClassByMembersLargeStructTestsBase
    {
        public ClassByMembersLargeStructTestsColumnarStrict() : base(true, true) { }
    }

    // Loads Trill and this test assembly afresh and refuses every Microsoft.CodeAnalysis assembly, as the docs site's
    // browser host does.
    internal sealed class ClassByMembersNoCompilerContext : AssemblyLoadContext
    {
        private readonly string folder;

        public ClassByMembersNoCompilerContext(string folder)
            : base("ClassByMembersNoCompiler", isCollectible: true) => this.folder = folder;

        public static string Run(string method)
        {
            var context = new ClassByMembersNoCompilerContext(Path.GetDirectoryName(typeof(ClassByMembersNoCompilerContext).Assembly.Location));
            try
            {
                var entry = context.LoadFromAssemblyName(typeof(ClassByMembersNoCompilerEntry).Assembly.GetName()).GetType(typeof(ClassByMembersNoCompilerEntry).FullName);
                Assert.AreNotSame(typeof(ClassByMembersNoCompilerEntry), entry);
                return (string)entry.GetMethod(method).Invoke(null, null);
            }
            finally
            {
                context.Unload();
            }
        }

        protected override Assembly Load(AssemblyName assemblyName)
        {
            if (assemblyName.Name.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal))
                throw new FileNotFoundException("Refused by the test: " + assemblyName.FullName, assemblyName.Name);
            if (assemblyName.Name == typeof(Config).Assembly.GetName().Name || assemblyName.Name == typeof(ClassByMembersNoCompilerEntry).Assembly.GetName().Name)
                return this.LoadFromAssemblyPath(Path.Combine(this.folder, assemblyName.Name + ".dll"));
            return null;
        }
    }

    // Run only inside ClassByMembersNoCompilerContext, where Trill and these types are their own copies.
    public static class ClassByMembersNoCompilerEntry
    {
        // Equality of a key with a member-equal copy and with another key, then whether the copies hash alike; then the
        // same for a class that keeps identity.
        public static string CompareClasses()
            => Compare(ClassByMembersComparerTests.Key(1, "s"), ClassByMembersComparerTests.Key(1, "s"), ClassByMembersComparerTests.Key(2, "s"))
                + " " + ClassByMembersComparerTests.Equal(new ClassByMembersPrivateField { A = 1 }, new ClassByMembersPrivateField { A = 1 });

        public static string GroupByClassInRowMode()
        {
            Config.ForceRowBasedExecution = true;
            return StructKeyHelpers.Groups(e => new ClassByMembersKey { A = e.V % 2 });
        }

        public static string UseCompiler() => Microsoft.CodeAnalysis.CSharp.SyntaxFacts.GetText(Microsoft.CodeAnalysis.CSharp.SyntaxKind.EventKeyword);

        private static string Compare<T>(T a, T equal, T other)
            => ClassByMembersComparerTests.Equal(a, equal) + " " + ClassByMembersComparerTests.Equal(a, other) + " " + (ClassByMembersComparerTests.Hash(a) == ClassByMembersComparerTests.Hash(equal));
    }

    // Choosing the default comparer of a class, and a row-mode query on a class key, need no compiler assembly.
    [TestClass]
    public class ClassByMembersNoCompilerTests
    {
        [TestMethod, TestCategory("Gated")]
        public void CodeInContextCannotReachCompiler()
        {
            try
            {
                ClassByMembersNoCompilerContext.Run(nameof(ClassByMembersNoCompilerEntry.UseCompiler));
            }
            catch (Exception e)
            {
                for (var inner = e; inner != null; inner = inner.InnerException)
                {
                    if (inner is FileNotFoundException || inner is FileLoadException)
                    {
                        StringAssert.Contains(e.ToString(), "Microsoft.CodeAnalysis.CSharp");
                        return;
                    }
                }

                Assert.Fail("no load failure: " + e.ToString());
            }

            Assert.Fail("no exception");
        }

        [TestMethod, TestCategory("Gated")]
        public void ComparerOfClassNeedsNoCompiler() => Assert.AreEqual("True False True False", ClassByMembersNoCompilerContext.Run(nameof(ClassByMembersNoCompilerEntry.CompareClasses)));

        [TestMethod, TestCategory("Gated")]
        public void RowModeGroupByClassNeedsNoCompiler()
            => Assert.AreEqual(StructKeyHelpers.ByParity(), ClassByMembersNoCompilerContext.Run(nameof(ClassByMembersNoCompilerEntry.GroupByClassInRowMode)));
    }
}
