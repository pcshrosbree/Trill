// Run by CI against the packed Rydra.Trill package, installed into a new console project. It checks that a query
// runs in columnar mode from the package: the result is right, Trill reports no fall back to row mode, and Trill
// compiled and loaded generated code. A control query that must run in row mode checks that the report hook works.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using Microsoft.StreamProcessing;

var failures = new List<string>();
var reports = new List<RowModeReport>();
Config.ForceRowBasedExecution = false;
Config.RowModeReporter = r => { lock (reports) reports.Add(r); };

// Generated assemblies are loaded from memory, so they have no file location.
static int InMemoryAssemblies() => AppDomain.CurrentDomain.GetAssemblies().Count(a => !a.IsDynamic && a.Location.Length == 0);

// 1. A columnar query: keep multiples of three and double them.
var before = InMemoryAssemblies();
var output = new List<int>();
Enumerable.Range(0, 3000)
    .Select(i => StreamEvent.CreateInterval(i, i + 1, i))
    .ToObservable()
    .ToStreamable()
    .Where(x => x % 3 == 0)
    .Select(x => x * 2)
    .ToStreamEventObservable()
    .Where(e => e.IsData)
    .ForEachAsync(e => output.Add(e.Payload))
    .Wait();
var generated = InMemoryAssemblies() - before;
var expected = Enumerable.Range(0, 3000).Where(x => x % 3 == 0).Select(x => x * 2).ToList();
if (!output.SequenceEqual(expected))
    failures.Add($"columnar query: {output.Count} results, expected {expected.Count}, or a value differs");
if (reports.Count != 0)
    failures.Add("columnar query fell back to row mode: " + string.Join("; ", reports));
if (generated == 0)
    failures.Add("columnar query: Trill loaded no generated assembly, so it did not run columnar code");
Console.WriteLine($"columnar query: {output.Count} results, {reports.Count} row-mode reports, {generated} generated assemblies");

// 2. The control: a payload with an init-only property cannot be held in columns, so Trill must report.
reports.Clear();
var control = new List<int>();
new[] { StreamEvent.CreateInterval(0, 1, new InitOnly { Key = 7 }) }
    .ToObservable()
    .ToStreamable()
    .Select(p => p.Key)
    .ToStreamEventObservable()
    .Where(e => e.IsData)
    .ForEachAsync(e => control.Add(e.Payload))
    .Wait();
if (!reports.Any(r => r.Reason == RowModeReason.TypeNotColumnar && r.NonColumnarType == typeof(InitOnly)))
    failures.Add("control: no TypeNotColumnar report for InitOnly, so the report hook cannot be trusted");
if (!control.SequenceEqual(new[] { 7 }))
    failures.Add("control: wrong result " + string.Join(",", control));
Console.WriteLine($"control query: {reports.Count} row-mode reports (expected at least 1)");

var identity = typeof(StreamEvent).Assembly.GetName();
Console.WriteLine($"assembly: {identity.Name} {identity.Version}");
foreach (var f in failures)
    Console.WriteLine("FAIL: " + f);
Console.WriteLine(failures.Count == 0 ? "PASS" : "FAILED");
return failures.Count == 0 ? 0 : 1;

/// <summary>A payload Trill cannot hold in columns: its property has an init-only setter.</summary>
public sealed class InitOnly
{
    public int Key { get; init; }
}
