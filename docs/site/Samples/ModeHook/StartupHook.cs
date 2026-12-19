// *********************************************************************
// Copyright (c) 2026 Peter Shrosbree.
// Licensed under the MIT License
// *********************************************************************

using System;
using Microsoft.StreamProcessing;

/// <summary>
/// Sets the mode that TRILL_SAMPLE_MODE names (row or columnar) before a sample's own code runs, and writes the mode and
/// each row-mode report to standard error, so that standard output is the sample's own. run_samples.py loads this
/// assembly into each sample with DOTNET_STARTUP_HOOKS: .NET calls Initialize before the sample's Main. So the samples
/// hold no code for choosing the mode, and the Get started page shows them as a reader would type them.
/// </summary>
internal static class StartupHook
{
    public static void Initialize()
    {
        var mode = Environment.GetEnvironmentVariable("TRILL_SAMPLE_MODE");
        Config.ForceRowBasedExecution = mode switch
        {
            "row" => true,
            "columnar" => false,
            _ => throw new InvalidOperationException($"TRILL_SAMPLE_MODE is '{mode}'; expected row or columnar"),
        };

        // One line per report: the operator, the reason, the type that could not be held in columns, and the detail's
        // first line. The operator's name is cut at its generic arity mark (EquiJoinStreamable`5 is EquiJoinStreamable).
        Config.RowModeReporter = r =>
        {
            var op = r.Operator?.GetType().Name ?? "-";
            var tick = op.IndexOf('`');
            var detail = (r.Detail ?? string.Empty).Split('\n')[0].Trim();
            Console.Error.WriteLine($"report: {(tick < 0 ? op : op[..tick])} | {r.Reason} | {r.NonColumnarType?.Name ?? "-"} | {detail}");
        };

        Console.Error.WriteLine($"mode: ForceRowBasedExecution={(Config.ForceRowBasedExecution ? "true" : "false")}");
    }
}
