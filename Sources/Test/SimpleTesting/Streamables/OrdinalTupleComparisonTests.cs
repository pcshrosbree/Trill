// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    // Counts its comparisons, to show how often a tuple comparison reaches a member.
    public sealed class OrdinalCountingKey : IComparable<OrdinalCountingKey>
    {
        [ThreadStatic]
        private static int calls;

        public int Value;

        public static int Calls
        {
            get => calls;
            set => calls = value;
        }

        public int CompareTo(OrdinalCountingKey other)
        {
            calls++;
            return this.Value.CompareTo(other.Value);
        }
    }

    // The tuple comparison as the first form built it: compare == 0 ? rest : compare for every member, the last one
    // included, so each member's comparison appears twice, with nested tuples written out in place. A member of any
    // other type takes Trill's default. Kept here only to check that the compiled form gives the same answers.
    internal static class DoubledTupleComparison
    {
        private static readonly Expression Zero = Expression.Constant(0, typeof(int));
        private static readonly Expression One = Expression.Constant(1, typeof(int));
        private static readonly Expression MinusOne = Expression.Constant(-1, typeof(int));
        private static readonly string[] Members = { "Item1", "Item2", "Item3", "Item4", "Item5", "Item6", "Item7", "Rest" };

        private static readonly Type[] Definitions =
        {
            typeof(ValueTuple<>), typeof(ValueTuple<,>), typeof(ValueTuple<,,>), typeof(ValueTuple<,,,>),
            typeof(ValueTuple<,,,,>), typeof(ValueTuple<,,,,,>), typeof(ValueTuple<,,,,,,>), typeof(ValueTuple<,,,,,,,>),
            typeof(Tuple<>), typeof(Tuple<,>), typeof(Tuple<,,>), typeof(Tuple<,,,>),
            typeof(Tuple<,,,,>), typeof(Tuple<,,,,,>), typeof(Tuple<,,,,,,>), typeof(Tuple<,,,,,,,>),
        };

        public static Expression<Comparison<T>> Build<T>()
        {
            var left = Expression.Parameter(typeof(T), "left");
            var right = Expression.Parameter(typeof(T), "right");
            return Expression.Lambda<Comparison<T>>(Compare(left, right), left, right);
        }

        private static bool IsTuple(Type t) => t.GetTypeInfo().IsGenericType && Array.IndexOf(Definitions, t.GetGenericTypeDefinition()) >= 0;

        private static Expression Compare(Expression left, Expression right)
        {
            var t = left.Type;
            var inner = Nullable.GetUnderlyingType(t);
            if (inner != null && IsTuple(inner))
            {
                var leftHas = Expression.Property(left, "HasValue");
                var rightHas = Expression.Property(right, "HasValue");
                var innerCompare = CompareMembers(Expression.Property(left, "Value"), Expression.Property(right, "Value"));
                return Expression.Condition(leftHas, Expression.Condition(rightHas, innerCompare, One), Expression.Condition(rightHas, MinusOne, Zero));
            }

            if (IsTuple(t)) return CompareMembers(left, right);
            var comparer = typeof(ComparerExpression<>).MakeGenericType(t).GetTypeInfo().GetProperty("Default").GetValue(null);
            var lambda = (LambdaExpression)comparer.GetType().GetTypeInfo().GetMethod("GetCompareExpr").Invoke(comparer, null);
            return lambda.ReplaceParametersInBody(left, right);
        }

        private static Expression CompareMembers(Expression left, Expression right)
        {
            var isValueTuple = left.Type.GetTypeInfo().IsValueType;
            var arity = left.Type.GetTypeInfo().GetGenericArguments().Length;
            Expression body = Zero;
            for (int i = arity; i >= 1; i--)
            {
                var name = Members[i - 1];
                var l = isValueTuple ? Expression.Field(left, name) : Expression.Property(left, name);
                var r = isValueTuple ? Expression.Field(right, name) : Expression.Property(right, name);
                var compare = Compare(l, r);
                if (!l.Type.GetTypeInfo().IsValueType && l.Type != typeof(string)) compare = NullsFirst(l, r, compare);
                body = Expression.Condition(Expression.Equal(compare, Zero), body, compare);
            }
            if (!isValueTuple) body = NullsFirst(left, right, body);
            return body;
        }

        private static Expression NullsFirst(Expression left, Expression right, Expression compare)
        {
            var nullObject = Expression.Constant(null, typeof(object));
            var leftIsNull = Expression.ReferenceEqual(Expression.Convert(left, typeof(object)), nullObject);
            var rightIsNull = Expression.ReferenceEqual(Expression.Convert(right, typeof(object)), nullObject);
            return Expression.Condition(leftIsNull, Expression.Condition(rightIsNull, Zero, MinusOne), Expression.Condition(rightIsNull, One, compare));
        }
    }

    [TestClass]
    public class OrdinalTupleComparisonTests
    {
        // The compiled comparison gives the doubled form's sign for every ordered pair of each shape, and throws the same
        // exception type in the same cases.
        [TestMethod, TestCategory("Gated")]
        public void CompiledComparisonGivesTheDoubledFormsAnswers()
        {
            var o1 = new object();
            var o2 = new object();
            var s1 = new OrdinalSymbol { Name = "a" };
            var s2 = new OrdinalSymbol { Name = "B" };
            var differences = new List<string>();
            differences.AddRange(Same(ValueTuple.Create("a"), ValueTuple.Create("B"), ValueTuple.Create((string)null)));
            differences.AddRange(Same(ValueTuple.Create("a", 1), ValueTuple.Create("a", 2), ValueTuple.Create("B", 1), ValueTuple.Create((string)null, 1)));
            differences.AddRange(Same(ValueTuple.Create(1, "a", 1), ValueTuple.Create(1, "B", 1), ValueTuple.Create(2, "a", 0)));
            differences.AddRange(Same(ValueTuple.Create(1, 2, 3, 4, 5, 6, 7, "a"), ValueTuple.Create(1, 2, 3, 4, 5, 6, 7, "B"), ValueTuple.Create(0, 2, 3, 4, 5, 6, 7, "B")));
            differences.AddRange(Same(Nine(1, "a", "x"), Nine(1, "a", "y"), Nine(1, "B", "x"), Nine(0, "B", "x")));
            differences.AddRange(Same(Tuple.Create(1, 2, 3, 4, 5, 6, 7, "a"), Tuple.Create(1, 2, 3, 4, 5, 6, 7, "B"), null));
            differences.AddRange(Same(TupleNine(1, "a", "x"), TupleNine(1, "a", "y"), TupleNine(1, "B", "x")));
            differences.AddRange(Same(ValueTuple.Create(ValueTuple.Create("a", 1), 1), ValueTuple.Create(ValueTuple.Create("B", 1), 1), ValueTuple.Create(ValueTuple.Create("a", 1), 0)));
            differences.AddRange(Same(ValueTuple.Create(1, ValueTuple.Create("a", 1)), ValueTuple.Create(1, ValueTuple.Create("B", 1)), ValueTuple.Create(0, ValueTuple.Create("a", 2))));
            differences.AddRange(Same(Tuple.Create("a", 1), Tuple.Create("B", 1), null));
            differences.AddRange(Same<ValueTuple<string, int>?>(null, ValueTuple.Create("a", 1), ValueTuple.Create("B", 1)));
            differences.AddRange(Same(ValueTuple.Create((OrdinalSymbol)null, 1), ValueTuple.Create(s1, 1), ValueTuple.Create(s2, 1)));
            differences.AddRange(Same(ValueTuple.Create(o1, 1), ValueTuple.Create(o2, 1)));
            differences.AddRange(Same(ValueTuple.Create(1, o1), ValueTuple.Create(2, o2), ValueTuple.Create(1, o2)));
            Assert.AreEqual(string.Empty, string.Join(" | ", differences));
        }

        // Each member is compared at most once at every depth, and not at all once a member before it differs.
        [TestMethod, TestCategory("Gated")]
        public void EachMemberIsComparedAtMostOnce()
        {
            var k1 = new OrdinalCountingKey { Value = 1 };
            var k2 = new OrdinalCountingKey { Value = 2 };
            var counts = new List<string>
            {
                Count("flat pair, first member differs", ValueTuple.Create(k1, k1), ValueTuple.Create(k2, k1)),
                Count("3 levels in first position", ValueTuple.Create(ValueTuple.Create(ValueTuple.Create(k1, 0), 0), 0), ValueTuple.Create(ValueTuple.Create(ValueTuple.Create(k2, 0), 0), 0)),
                Count("10 levels in first position", Nest10(k1), Nest10(k2)),
                Count("three Rest levels", RestChain(k1), RestChain(k2)),
            };
            Assert.AreEqual("1 1 1 1", string.Join(" ", counts.Select(c => c.Split(':')[1].Trim())), string.Join(" | ", counts));
        }

        private static List<string> Same<T>(params T[] values)
        {
            var compiled = ComparerExpression<T>.Default.GetCompareExpr().Compile();
            var doubled = DoubledTupleComparison.Build<T>().Compile();
            var differences = new List<string>();
            foreach (var x in values)
            {
                foreach (var y in values)
                {
                    var a = Outcome(compiled, x, y);
                    var b = Outcome(doubled, x, y);
                    if (a != b) differences.Add(typeof(T).Name + " (" + x + ", " + y + "): compiled " + a + ", doubled " + b);
                }
            }
            return differences;
        }

        private static string Outcome<T>(Comparison<T> compare, T x, T y)
        {
            try
            {
                return Math.Sign(compare(x, y)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            catch (Exception e)
            {
                return e.GetType().Name;
            }
        }

        private static string Count<T>(string name, T x, T y)
        {
            var compare = ComparerExpression<T>.Default.GetCompareExpr().Compile();
            compare(x, y);
            OrdinalCountingKey.Calls = 0;
            compare(x, y);
            return name + ": " + OrdinalCountingKey.Calls.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private static ValueTuple<int, int, int, int, int, int, int, ValueTuple<string, string>> Nine(int first, string eighth, string ninth)
            => new ValueTuple<int, int, int, int, int, int, int, ValueTuple<string, string>>(first, 2, 3, 4, 5, 6, 7, ValueTuple.Create(eighth, ninth));

        private static Tuple<int, int, int, int, int, int, int, Tuple<string, string>> TupleNine(int first, string eighth, string ninth)
            => new Tuple<int, int, int, int, int, int, int, Tuple<string, string>>(first, 2, 3, 4, 5, 6, 7, Tuple.Create(eighth, ninth));

        // Three Rest levels: the outer tuple's Rest is an 8-tuple, whose Rest is an 8-tuple, whose Rest holds the key.
        private static ValueTuple<int, int, int, int, int, int, int, ValueTuple<int, int, int, int, int, int, int, ValueTuple<int, int, int, int, int, int, int, ValueTuple<OrdinalCountingKey>>>> RestChain(OrdinalCountingKey k)
            => new ValueTuple<int, int, int, int, int, int, int, ValueTuple<int, int, int, int, int, int, int, ValueTuple<int, int, int, int, int, int, int, ValueTuple<OrdinalCountingKey>>>>(
                1, 2, 3, 4, 5, 6, 7, new ValueTuple<int, int, int, int, int, int, int, ValueTuple<int, int, int, int, int, int, int, ValueTuple<OrdinalCountingKey>>>(
                    1, 2, 3, 4, 5, 6, 7, new ValueTuple<int, int, int, int, int, int, int, ValueTuple<OrdinalCountingKey>>(1, 2, 3, 4, 5, 6, 7, ValueTuple.Create(k))));

        private static ValueTuple<ValueTuple<ValueTuple<ValueTuple<ValueTuple<ValueTuple<ValueTuple<ValueTuple<ValueTuple<ValueTuple<OrdinalCountingKey, int>, int>, int>, int>, int>, int>, int>, int>, int>, int> Nest10(OrdinalCountingKey k)
            => ValueTuple.Create(ValueTuple.Create(ValueTuple.Create(ValueTuple.Create(ValueTuple.Create(ValueTuple.Create(ValueTuple.Create(ValueTuple.Create(ValueTuple.Create(ValueTuple.Create(k, 0), 0), 0), 0), 0), 0), 0), 0), 0), 0);
    }
}
