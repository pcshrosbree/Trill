// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    [TestClass]
    public class SelectArgumentNotesTests : TestWithConfigSettingsAndMemoryLeakDetection
    {
        // The <exception> notes in SelectExtensions.cs: a row for each null check, for each condition a note lists, and
        // for a few accepted calls. The overloads that build a new payload type pass their members to Expression.Bind,
        // Enumerable.Single and Dictionary.Add at the call, and those throw too; their exceptions name the parameter
        // "member" or none, so those rows also match the message. Each row gives the call, the exception type it throws,
        // and the parameter name the exception carries; a row with no exception type must not throw. Every call is made
        // while the query is built, before any subscription.
        [TestMethod, TestCategory("Gated")]
        public void EachArgumentCheckThrowsWhatItsNoteSays()
        {
            IStreamable<Empty, Old> none = null;
            var rows = new List<Row>();

            rows.Add(new Row("Select(selector), source", () => none.Select(o => o.I), typeof(ArgumentNullException), "source"));
            rows.Add(new Row("Select(selector), selector", () => Input().Select((Expression<Func<Old, int>>)null), typeof(ArgumentNullException), "selector"));
            rows.Add(new Row("Select(selector) is accepted", () => Input().Select(o => o.I), null, null));
            rows.Add(new Row("Select(start, selector), source", () => none.Select((t, o) => o.I), typeof(ArgumentNullException), "source"));
            rows.Add(new Row("Select(start, selector), selector", () => Input().Select((Expression<Func<long, Old, int>>)null), typeof(ArgumentNullException), "selector"));
            rows.Add(new Row("Select(start, selector) is accepted", () => Input().Select((t, o) => o.I), null, null));
            rows.Add(new Row("SelectByKey(selector), source", () => none.SelectByKey((k, o) => o.I), typeof(ArgumentNullException), "source"));
            rows.Add(new Row("SelectByKey(selector), selector", () => Input().SelectByKey((Expression<Func<Empty, Old, int>>)null), typeof(ArgumentNullException), "selector"));
            rows.Add(new Row("SelectByKey(selector) is accepted", () => Input().SelectByKey((k, o) => o.I), null, null));
            rows.Add(new Row("SelectByKey(start, selector), source", () => none.SelectByKey((t, k, o) => o.I), typeof(ArgumentNullException), "source"));
            rows.Add(new Row("SelectByKey(start, selector), selector", () => Input().SelectByKey((Expression<Func<long, Empty, Old, int>>)null), typeof(ArgumentNullException), "selector"));
            rows.Add(new Row("SelectByKey(start, selector) is accepted", () => Input().SelectByKey((t, k, o) => o.I), null, null));

            Expression<Func<New>> init = () => new New();
            Expression<Func<New>> noInit = null;
            Expression<Func<New>> withMembers = () => new New { Twice = 1 };
            Expression<Func<New>> methodCall = () => New.Make();
            rows.Add(new Row("Select(dictionary), source", () => none.Select(init, Formula("Twice", o => o.I * 2)), typeof(ArgumentNullException), "source"));
            rows.Add(new Row("Select(dictionary), initializer", () => Input().Select(noInit, Formula("Twice", o => o.I * 2)), typeof(ArgumentNullException), "initializer"));
            rows.Add(new Row("Select(dictionary), initializer with an object initializer", () => Input().Select(withMembers, Formula("Twice", o => o.I * 2)), typeof(ArgumentException), "initializer"));
            rows.Add(new Row("Select(dictionary), initializer a method call", () => Input().Select(methodCall, Formula("Twice", o => o.I * 2)), typeof(ArgumentException), "initializer"));
            rows.Add(new Row("Select(dictionary), a key that names no member", () => Input().Select(init, Formula("Nope", o => o.I)), typeof(ArgumentException), "newColumnFormulas"));
            rows.Add(new Row("Select(dictionary), a key that names a method", () => Input().Select(init, Formula("M", o => o.I)), typeof(ArgumentException), "member", "FieldInfo or PropertyInfo"));
            rows.Add(new Row("Select(dictionary), a key that names an overloaded method", () => Input().Select(init, Formula("Ov", o => o.I)), typeof(InvalidOperationException), null, "more than one element"));
            rows.Add(new Row("Select(dictionary), a key that names a property with no setter", () => Input().Select(init, Formula("GetOnly", o => o.I)), typeof(ArgumentException), "member", "'set' accessor"));
            rows.Add(new Row("Select(dictionary), an int formula for a string member", () => Input().Select(init, Formula("Text", o => o.I)), typeof(ArgumentException), null, "Argument types do not match"));
            rows.Add(new Row("Select(dictionary), a long formula for an int member", () => Input().Select(init, Formula("Twice", o => o.L)), typeof(ArgumentException), null, "Argument types do not match"));
            rows.Add(new Row("Select(dictionary), an int formula for a long member", () => Input().Select(init, Formula("Big", o => o.I)), typeof(ArgumentException), null, "Argument types do not match"));
            rows.Add(new Row("Select(dictionary), a shared name, string in the new type and int in the old", () => Input().Select(() => new Clash(), Formula("Twice", o => o.I)), typeof(ArgumentException), null, "Argument types do not match"));
            rows.Add(new Row("Select(dictionary), a shared name, long in the new type and int in the old", () => Input().Select(() => new SharedLong(), Formula("Twice", o => o.I)), typeof(ArgumentException), null, "Argument types do not match"));
            rows.Add(new Row("Select(dictionary), a shared name that is a property with no setter", () => Input().Select(() => new SharedGetOnly(), Formula("Twice", o => o.I)), typeof(ArgumentException), "member", "'set' accessor"));
            rows.Add(new Row("Select(dictionary), a key ending in * that matches one member is accepted", () => Input().Select(init, Formula("Tw*", o => o.I)), null, null));
            rows.Add(new Row("Select(dictionary), a key ending in * does not stop the shared member it matches from being copied", () => Input().Select(() => new SharedLong(), Formula("I*", o => o.L)), typeof(ArgumentException), null, "Argument types do not match"));
            rows.Add(new Row("Select(dictionary) with no formulas is accepted", () => Input().Select<Empty, Old, New>(init, null), null, null));
            rows.Add(new Row("Select(dictionary), an int formula for an object member is accepted", () => Input().Select(init, Formula("O", o => o.I)), null, null));
            rows.Add(new Row("Select(dictionary), an int formula for an int? member is accepted", () => Input().Select(init, Formula("N", o => o.I)), null, null));
            rows.Add(new Row("Select(dictionary) is accepted", () => Input().Select(init, Formula("Twice", o => o.I * 2)), null, null));

            Expression<Func<New, int>> twice = n => n.Twice;
            Expression<Func<Old, int>> doubled = o => o.I * 2;
            Expression<Func<New, int>> notMember = n => n.Twice + 1;
            Expression<Func<New, int>> getOnly = n => n.GetOnly;
            Expression<Func<New, int>> nested = n => n.Inner.Z;
            Expression<Func<New, object>> textAsObject = n => n.Text;
            Expression<Func<Old, object>> intAsObject = o => o.I;
            rows.Add(new Row("Select(1 pair), source", () => none.Select(init, twice, doubled), typeof(ArgumentNullException), "source"));
            rows.Add(new Row("Select(1 pair), initializer", () => Input().Select(noInit, twice, doubled), typeof(ArgumentNullException), "initializer"));
            rows.Add(new Row("Select(1 pair), initializer with an object initializer", () => Input().Select(withMembers, twice, doubled), typeof(ArgumentException), "initializer"));
            rows.Add(new Row("Select(1 pair), fieldSelector1 not a member access", () => Input().Select(init, notMember, doubled), typeof(ArgumentException), "fieldSelector1"));
            rows.Add(new Row("Select(1 pair), fieldSelector1 a property with no setter", () => Input().Select(init, getOnly, doubled), typeof(ArgumentException), "member", "'set' accessor"));
            rows.Add(new Row("Select(1 pair), fieldSelector1 a member of a member whose name the new type lacks", () => Input().Select(init, nested, doubled), typeof(InvalidOperationException), null, "no elements"));
            rows.Add(new Row("Select(1 pair), fieldSelector1 a member of a new object whose name the new type lacks", () => Input().Select(init, n => new Other().Z, doubled), typeof(InvalidOperationException), null, "no elements"));
            rows.Add(new Row("Select(1 pair), fieldSelector1 a member of a member whose name is an overloaded method of the new type", () => Input().Select(init, n => n.Inner.Ov, doubled), typeof(InvalidOperationException), null, "more than one element"));
            rows.Add(new Row("Select(1 pair), fieldSelector1 a member of a member whose name is a method of the new type", () => Input().Select(init, n => n.Inner.M, doubled), typeof(ArgumentException), "member", "FieldInfo or PropertyInfo"));
            rows.Add(new Row("Select(1 pair), an int body for a string member", () => Input().Select(init, textAsObject, intAsObject), typeof(ArgumentException), null, "Argument types do not match"));
            rows.Add(new Row("Select(1 pair), an int body typed long for a long member is accepted", () => Input().Select(init, n => n.Big, o => o.I), null, null));
            rows.Add(new Row("Select(1 pair), a shared name, string in the new type and int in the old", () => Input().Select(() => new Clash(), (Expression<Func<Clash, int>>)(n => n.Twice), doubled), typeof(ArgumentException), null, "Argument types do not match"));
            rows.Add(new Row("Select(1 pair), a shared name, long in the new type and int in the old", () => Input().Select(() => new SharedLong(), (Expression<Func<SharedLong, int>>)(n => n.Twice), doubled), typeof(ArgumentException), null, "Argument types do not match"));
            rows.Add(new Row("Select(1 pair), a shared name that is a property with no setter", () => Input().Select(() => new SharedGetOnly(), (Expression<Func<SharedGetOnly, int>>)(n => n.Twice), doubled), typeof(ArgumentException), "member", "'set' accessor"));
            rows.Add(new Row("Select(1 pair) is accepted", () => Input().Select(init, twice, doubled), null, null));

            Expression<Func<New, string>> text = n => n.Text;
            Expression<Func<Old, string>> marked = o => o.S + "!";
            Expression<Func<New, string>> textNotMember = n => n.Text + "?";
            rows.Add(new Row("Select(2 pairs), source", () => none.Select(init, twice, doubled, text, marked), typeof(ArgumentNullException), "source"));
            rows.Add(new Row("Select(2 pairs), initializer", () => Input().Select(noInit, twice, doubled, text, marked), typeof(ArgumentNullException), "initializer"));
            rows.Add(new Row("Select(2 pairs), initializer with an object initializer", () => Input().Select(withMembers, twice, doubled, text, marked), typeof(ArgumentException), "initializer"));
            rows.Add(new Row("Select(2 pairs), fieldSelector1 not a member access", () => Input().Select(init, notMember, doubled, text, marked), typeof(ArgumentException), "fieldSelector1"));
            rows.Add(new Row("Select(2 pairs), fieldSelector1 a property with no setter", () => Input().Select(init, getOnly, doubled, text, marked), typeof(ArgumentException), "member", "'set' accessor"));
            rows.Add(new Row("Select(2 pairs), fieldSelector2 not a member access", () => Input().Select(init, twice, doubled, textNotMember, marked), typeof(ArgumentException), "fieldSelector2"));
            rows.Add(new Row("Select(2 pairs), fieldSelector2 a property with no setter", () => Input().Select(init, twice, doubled, getOnly, doubled), typeof(ArgumentException), "member", "'set' accessor"));
            rows.Add(new Row("Select(2 pairs), fieldSelector2 the member fieldSelector1 selects", () => Input().Select(init, twice, doubled, twice, doubled), typeof(ArgumentException), null, "same key"));
            rows.Add(new Row("Select(2 pairs), fieldSelector2 a member of a member with the name fieldSelector1 selects", () => Input().Select(init, twice, doubled, n => n.Inner.Twice, doubled), typeof(ArgumentException), null, "same key"));
            rows.Add(new Row("Select(2 pairs), fieldSelector1 a member of a member whose name the new type lacks", () => Input().Select(init, nested, doubled, text, marked), typeof(InvalidOperationException), null, "no elements"));
            rows.Add(new Row("Select(2 pairs), fieldSelector2 a member of a member whose name the new type lacks", () => Input().Select(init, twice, doubled, nested, doubled), typeof(InvalidOperationException), null, "no elements"));
            rows.Add(new Row("Select(2 pairs), fieldSelector1 a member of a member whose name is a method of the new type", () => Input().Select(init, n => n.Inner.M, doubled, text, marked), typeof(ArgumentException), "member", "FieldInfo or PropertyInfo"));
            rows.Add(new Row("Select(2 pairs), fieldSelector2 a member of a member whose name is a method of the new type", () => Input().Select(init, text, marked, n => n.Inner.M, doubled), typeof(ArgumentException), "member", "FieldInfo or PropertyInfo"));
            rows.Add(new Row("Select(2 pairs), fieldSelector1 a member of a member whose name is an overloaded method of the new type", () => Input().Select(init, n => n.Inner.Ov, doubled, text, marked), typeof(InvalidOperationException), null, "more than one element"));
            rows.Add(new Row("Select(2 pairs), fieldSelector2 a member of a member whose name is an overloaded method of the new type", () => Input().Select(init, text, marked, n => n.Inner.Ov, doubled), typeof(InvalidOperationException), null, "more than one element"));
            rows.Add(new Row("Select(2 pairs), an int body for a string member, first pair", () => Input().Select(init, textAsObject, intAsObject, twice, doubled), typeof(ArgumentException), null, "Argument types do not match"));
            rows.Add(new Row("Select(2 pairs), an int body for a string member, second pair", () => Input().Select(init, twice, doubled, textAsObject, intAsObject), typeof(ArgumentException), null, "Argument types do not match"));
            rows.Add(new Row("Select(2 pairs), a shared name, string in the new type and int in the old", () => Input().Select(() => new Clash(), (Expression<Func<Clash, int>>)(n => n.Twice), doubled, (Expression<Func<Clash, int>>)(n => n.Extra), doubled), typeof(ArgumentException), null, "Argument types do not match"));
            rows.Add(new Row("Select(2 pairs), a shared name, long in the new type and int in the old", () => Input().Select(() => new SharedLong(), (Expression<Func<SharedLong, int>>)(n => n.Twice), doubled, (Expression<Func<SharedLong, int>>)(n => n.Extra), doubled), typeof(ArgumentException), null, "Argument types do not match"));
            rows.Add(new Row("Select(2 pairs), a shared name that is a property with no setter", () => Input().Select(() => new SharedGetOnly(), (Expression<Func<SharedGetOnly, int>>)(n => n.Twice), doubled, (Expression<Func<SharedGetOnly, int>>)(n => n.Extra), doubled), typeof(ArgumentException), "member", "'set' accessor"));
            rows.Add(new Row("Select(2 pairs) is accepted", () => Input().Select(init, twice, doubled, text, marked), null, null));

            var failures = new List<string>();
            foreach (var row in rows)
            {
                try
                {
                    row.Build();
                    if (row.Expected != null) failures.Add($"{row.Call}: no exception");
                }
                catch (Exception e)
                {
                    var actualParam = (e as ArgumentException)?.ParamName;
                    var expectedMessage = row.Message == null ? string.Empty : $" containing \"{row.Message}\"";
                    if (row.Expected == null)
                        failures.Add($"{row.Call}: {e.GetType().Name} ({actualParam ?? "no parameter"}), expected no exception");
                    else if (e.GetType() != row.Expected || actualParam != row.ParamName
                        || (row.Message != null && !e.Message.Contains(row.Message, StringComparison.Ordinal)))
                        failures.Add($"{row.Call}: {e.GetType().Name} ({actualParam ?? "no parameter"}) \"{e.Message}\", expected {row.Expected.Name} ({row.ParamName ?? "no parameter"}){expectedMessage}");
                }
            }

            Assert.AreEqual(68, rows.Count);
            Assert.AreEqual(0, failures.Count, string.Join(Environment.NewLine, failures));
        }

        // The "In this version" remark for #306 in the field-pair overloads: only the last member name of a field
        // selector is used, so n => n.Inner.Twice sets the top-level Twice and leaves Inner as the constructor left it.
        [TestMethod, TestCategory("Gated")]
        public void AFieldSelectorThroughAMemberSetsTheTopLevelMemberOfThatName()
        {
            var onePair = Run(Input().Select(() => new New(), n => n.Inner.Twice, o => o.I * 2));
            var twoPairsFirst = Run(Input().Select(() => new New(), n => n.Inner.Twice, o => o.I * 2, n => n.Text, o => o.S));
            var twoPairsSecond = Run(Input().Select(() => new New(), n => n.Text, o => o.S, n => n.Inner.Twice, o => o.I * 2));

            Assert.AreEqual("Twice=2 Text= Inner=null", onePair);
            Assert.AreEqual("Twice=2 Text=a Inner=null", twoPairsFirst);
            Assert.AreEqual("Twice=2 Text=a Inner=null", twoPairsSecond);
        }

        private static string Run(IStreamable<Empty, New> stream)
        {
            var payloads = stream.ToStreamEventObservable().Where(e => e.IsData).Select(e => e.Payload).ToEnumerable().ToArray();
            Assert.AreEqual(1, payloads.Length);
            var p = payloads[0];
            return $"Twice={p.Twice} Text={p.Text} Inner={(p.Inner == null ? "null" : "set")}";
        }

        private static IStreamable<Empty, Old> Input()
            => new[] { StreamEvent.CreateInterval(1, 5, new Old { I = 1, L = 2, S = "a" }) }.ToObservable().ToStreamable();

        private static Dictionary<string, Expression<Func<Old, object>>> Formula(string name, Expression<Func<Old, object>> formula)
            => new Dictionary<string, Expression<Func<Old, object>>> { { name, formula } };

        private sealed class Row
        {
            public Row(string call, Action build, Type expected, string paramName, string message = null)
            {
                this.Call = call;
                this.Build = build;
                this.Expected = expected;
                this.ParamName = paramName;
                this.Message = message;
            }

            public string Call { get; }

            public Action Build { get; }

            public Type Expected { get; }

            public string ParamName { get; }

            public string Message { get; }
        }

        public sealed class Old
        {
            public int I;
            public long L;
            public string S;
        }

        public sealed class Other
        {
            public int Z;
            public int Twice;
            public int M;
            public int Ov;
        }

        public sealed class New
        {
            public int I;
            public int Twice;
            public string Text;
            public object O;
            public int? N;
            public long Big;
            public Other Inner;

            public int GetOnly => this.Twice;

            public static New Make() => new New();

            public void M()
            {
            }

            public void Ov()
            {
            }

            public void Ov(int x)
            {
            }
        }

        public sealed class Clash
        {
            public string I;
            public int Twice;
            public int Extra;
        }

        public sealed class SharedLong
        {
            public long I;
            public int Twice;
            public int Extra;
        }

        public sealed class SharedGetOnly
        {
            public int Twice;
            public int Extra;

            public int I => this.Twice;
        }
    }
}
