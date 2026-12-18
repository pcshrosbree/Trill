// *********************************************************************
// Copyright (c) 2026 Peter Shrosbree.
// Licensed under the MIT License
// *********************************************************************

/// Sets the execution mode named by TRILL_FSHARP_MODE and writes the mode and each row-mode report to standard error,
/// so that standard output is the README program's own.
module ReadmeFSharp.Mode

open System
open Microsoft.StreamProcessing

/// Called by the line readme_fsharp.py puts before the README's program. A top-level `do` here would not run: the
/// program never uses this file, and an executable starts by running its last file's top-level code only.
let set () =
    match Environment.GetEnvironmentVariable "TRILL_FSHARP_MODE" with
    | "row" -> Config.ForceRowBasedExecution <- true
    | "columnar" -> Config.ForceRowBasedExecution <- false
    | other -> failwithf "TRILL_FSHARP_MODE is '%s'; expected row or columnar" other

    Config.RowModeReporter <-
        Action<RowModeReport>(fun r ->
            let t = if isNull r.NonColumnarType then "-" else r.NonColumnarType.Name
            eprintfn "report: %O | %s | %s" r.Reason t r.Detail)

    eprintfn "mode: ForceRowBasedExecution=%b" Config.ForceRowBasedExecution
