#!/usr/bin/env python3
"""Compile and run the README's F# program in row mode and in columnar mode, and check what it prints.

Copies the F# program from README.md ("A first query", the <details> block "The same query in F#") into
.github/readme-fsharp/obj/readme/Program.fs, after one line that sets the mode, builds .github/readme-fsharp, then
runs it once per mode. Each run must:
- print exactly the output block that follows the C# program in the README;
- run in the mode asked for (Mode.fs writes the mode to standard error, as the run's only "mode: " line);
- in row mode, make no row-mode report; in columnar mode, make exactly the reports the README's note describes, an
  F# record falling back to row mode (issue #321). When #321 is fixed, this check fails until the note is updated.

Usage: readme_fsharp.py   (from anywhere; needs dotnet on PATH)
"""
import os
import pathlib
import re
import subprocess
import sys

ROOT = pathlib.Path(__file__).resolve().parents[2]
PROJECT = ROOT / ".github" / "readme-fsharp" / "ReadmeFSharp.fsproj"
PROGRAM = PROJECT.parent / "obj" / "readme" / "Program.fs"
SUMMARY = "<summary>The same query in F#</summary>"
SET_MODE = "ReadmeFSharp.Mode.set ()\n\n"
COLUMNAR_REPORTS = {"TypeNotColumnar | Reading | field Key@ is not public"}


def fail(message):
    print(f"::error::{message}")
    sys.exit(1)


def one(pattern, text, what):
    found = re.findall(pattern, text, re.S | re.M)
    if len(found) != 1:
        fail(f"README.md: expected one {what}, found {len(found)}")
    return found[0]


def extract(readme):
    """The F# program and the expected output, from the README's "A first query" section."""
    section = one(r"\n## A first query\n(.*?)(?=\n## |\Z)", readme, '"## A first query" section')
    details = one(r"<details>\s*" + re.escape(SUMMARY) + r"(.*?)</details>", section, f"<details> with {SUMMARY}")
    # A fence opens and closes only on a line of its own, so ``` inside the code does not end the block.
    program = one(r"^```fsharp\n(.*?)^```$", details, "```fsharp block in the F# <details> block")
    outside = section.replace(details, "")
    expected = one(r"^```text\n(.*?)^```$", outside, "```text output block outside the F# <details> block")
    return program, expected


def run(cmd, env=None):
    print("+ " + " ".join(cmd), flush=True)
    return subprocess.run(cmd, cwd=ROOT, env=env, capture_output=True, text=True)


def main():
    readme = (ROOT / "README.md").read_text(encoding="utf-8").replace("\r\n", "\n")
    program, expected = extract(readme)
    PROGRAM.parent.mkdir(parents=True, exist_ok=True)
    # The one added line sets the mode; the README's text follows unchanged, so compiler line numbers are 2 higher.
    PROGRAM.write_text(SET_MODE + program, encoding="utf-8", newline="\n")

    build = run(["dotnet", "build", str(PROJECT), "-c", "Release"])
    print(build.stdout + build.stderr)
    if build.returncode != 0:
        fail("the README's F# program does not build")

    failures = []
    for mode in ("row", "columnar"):
        env = dict(os.environ, TRILL_FSHARP_MODE=mode)
        r = run(["dotnet", "run", "--no-build", "-c", "Release", "--project", str(PROJECT)], env)
        print(r.stdout + r.stderr)
        err = r.stderr.replace("\r\n", "\n").splitlines()
        reports = {line[len("report: "):] for line in err if line.startswith("report: ")}
        want_mode = f"mode: ForceRowBasedExecution={'true' if mode == 'row' else 'false'}"
        want_reports = set() if mode == "row" else COLUMNAR_REPORTS
        if r.returncode != 0:
            failures.append(f"{mode}: exit code {r.returncode}")
        mode_lines = [line for line in err if line.startswith("mode: ")]
        if mode_lines != [want_mode]:
            failures.append(f"{mode}: the run reported modes {mode_lines}, expected exactly ['{want_mode}']")
        if r.stdout.replace("\r\n", "\n") != expected:
            failures.append(f"{mode}: the output differs from the README's output block:\n{r.stdout}")
        if reports != want_reports:
            hint = "; if F# records now run columnar, update the README's note" if mode == "columnar" else ""
            failures.append(f"{mode}: row-mode reports {sorted(reports)}, expected {sorted(want_reports)}{hint}")
    for f in failures:
        print(f"::error::README F# program, {f}")
    if failures:
        sys.exit(1)
    print("The README's F# program printed the README's output in row and columnar mode, with the expected reports.")


if __name__ == "__main__":
    main()
