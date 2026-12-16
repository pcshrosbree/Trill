// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SimpleTesting
{
    [TestClass]
    public class AfaArgumentNotesTests : TestWithConfigSettingsAndMemoryLeakDetection
    {
        // The <exception> notes in AfaExtensions.cs: a row for each null check, a row for each branch of the
        // maxDuration condition (0 or not; every event's duration known to be the same, known length, or not), and a
        // row for each way accumulatorBoolField can fail or pass its checks, and one for a read-only field, which
        // Expression.Assign refuses at the call with an ArgumentException that names its own parameter, left. Each row gives the call, the exception type
        // it throws, and the parameter name the exception carries; a row with no exception type must not throw. Every
        // call is made while the query is built, before any subscription. The maxDuration and accumulatorBoolField
        // checks name no parameter. The throwing maxDuration rows also match the check's message: without its
        // known-length half, reading the missing duration would throw an InvalidOperationException of its own,
        // which a check of the type alone would accept.
        [TestMethod, TestCategory("Gated")]
        public void EachArgumentCheckThrowsWhatItsNoteSays()
        {
            IStreamable<Empty, int> none = null;
            var afa = new Afa<int, int, bool>();
            afa.AddSingleElementArc(0, 1, (ts, ev, reg) => ev > 0, (ts, ev, reg) => reg + ev);
            Func<IAbstractPatternRoot<Empty, int, Empty, bool>, IPattern<Empty, int, Empty, bool>> pattern = p => p.SingleElement(e => e > 0);
            Func<IAbstractPatternRoot<Empty, int, int, bool>, IPattern<Empty, int, int, bool>> withRegister = p => p.SingleElement(e => e > 0);
            Func<IAbstractPatternRoot<Empty, int, int, Acc>, IPattern<Empty, int, int, Acc>> withAccumulator = p => p.SingleElement(e => e > 0);
            var detects = new (string Name, Func<IStreamable<Empty, int>, long, object> Call, Type Thrown)[]
            {
                ("Detect(afa)", (s, d) => s.Detect(afa, d), typeof(InvalidOperationException)),
                ("Detect(pattern)", (s, d) => s.Detect(pattern, d), typeof(InvalidOperationException)),
                ("Detect(defaultRegister, pattern)", (s, d) => s.Detect(0, withRegister, d), typeof(InvalidOperationException)),
                ("Detect(defaultRegister, defaultAccumulator, pattern)", (s, d) => s.Detect(0, new Acc(), withAccumulator, d), typeof(ArgumentException)),
            };
            var rows = new List<Row>();
            foreach (var detect in detects)
            {
                var name = detect.Name;
                var call = detect.Call;
                var thrown = detect.Thrown;
                rows.Add(new Row($"{name}, source", () => call(none, 5), typeof(ArgumentNullException), "source"));
                rows.Add(new Row($"{name}, maxDuration 0, no constant duration", () => call(Input(), 0), thrown, null, "Either specify a MaxDuration parameter"));
                rows.Add(new Row($"{name}, maxDuration 0, constant duration of unknown length", () => call(Input().SetProperty().IsConstantDuration(true), 0), thrown, null, "Either specify a MaxDuration parameter"));
                rows.Add(new Row($"{name}, maxDuration 0, a length but no constant-duration flag", () => call(Input().SetProperty().IsConstantDuration(false, 5), 0), thrown, null, "Either specify a MaxDuration parameter"));
                rows.Add(new Row($"{name}, maxDuration 0, constant duration of known length is accepted", () => call(Input().SetProperty().IsConstantDuration(true, 5), 0), null, null));
                rows.Add(new Row($"{name}, maxDuration 0, after AlterEventDuration(5) is accepted", () => call(Input().AlterEventDuration(5), 0), null, null));
                rows.Add(new Row($"{name}, maxDuration 5 is accepted", () => call(Input(), 5), null, null));
                rows.Add(new Row($"{name}, maxDuration -1 is accepted", () => call(Input(), -1), null, null));
            }

            Expression<Func<Acc>> init = () => new Acc();
            Expression<Func<long, int, int, bool>> fence = (ts, ev, reg) => ev > 0;
            var macros = new (string Name, Func<Expression<Func<Acc, bool>>, object> Call)[]
            {
                ("AnyElement", field => Root().AnyElement(init, field, fence)),
                ("AllElement", field => Root().AllElement(init, field, fence)),
            };
            foreach (var macro in macros)
            {
                var name = macro.Name;
                var call = macro.Call;
                rows.Add(new Row($"{name}, accumulatorBoolField not a member access", () => call(a => true), typeof(InvalidOperationException), null));
                rows.Add(new Row($"{name}, accumulatorBoolField a member of a member", () => call(a => a.Inner.Done), typeof(InvalidOperationException), null));
                rows.Add(new Row($"{name}, accumulatorBoolField a property with no setter", () => call(a => a.ReadOnly), typeof(InvalidOperationException), null));
                rows.Add(new Row($"{name}, accumulatorBoolField a field is accepted", () => call(a => a.Done), null, null));
                rows.Add(new Row($"{name}, accumulatorBoolField a property with a setter is accepted", () => call(a => a.Settable), null, null));
                rows.Add(new Row($"{name}, accumulatorBoolField a read-only field", () => call(a => a.Fixed), typeof(ArgumentException), "left"));
            }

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

            Assert.AreEqual(44, rows.Count);
            Assert.AreEqual(0, failures.Count, string.Join(Environment.NewLine, failures));
        }

        private static IStreamable<Empty, int> Input()
            => new[] { StreamEvent.CreateInterval(1, 5, 1), StreamEvent.CreateInterval(2, 9, 2) }.ToObservable().ToStreamable();

        private static IAbstractPatternRoot<Empty, int, int, Acc> Root() => Input().DefinePattern(0, new Acc());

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

        public sealed class Acc
        {
            public readonly bool Fixed = true;

            public bool Done;
            public Acc Inner;

            public bool Settable { get; set; }

            public bool ReadOnly => this.Done;
        }
    }
}
