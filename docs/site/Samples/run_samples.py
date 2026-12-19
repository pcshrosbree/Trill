#!/usr/bin/env python3
"""Build the sample projects that the Get started page shows, run each twice, once with row mode forced and once with
columnar mode allowed, and check what it prints.

The samples are the folders that samples.txt lists, and only those. Each must hold exactly one project file, NAME.csproj
or NAME.fsproj, with NAME.out and reports.txt beside it; a listed folder that is missing or does not, or a folder here
that samples.txt does not list (other than ModeHook), fails the run before anything is built. Each run must:
- exit with code 0;
- start in the mode asked for. ModeHook, loaded into the sample with DOTNET_STARTUP_HOOKS, sets
  Config.ForceRowBasedExecution before the sample's own code runs and writes it to standard error as the run's only
  "mode: " line, so the samples hold no code for it;
- print the lines of NAME.out, each as many times as NAME.out has it, in any order: where a query falls back to row
  mode, the same rows can come out in another order;
- make exactly the row-mode reports (Config.RowModeReporter) that reports.txt lists for that mode, in any order. They
  show which mode each query ends in.
The two runs of a sample must also print the same rows. A difference between the modes is a fault in Trill, reported
as such: report it, and do not change the sample or its .out file to hide it.

Usage: run_samples.py [NAME ...]   (from anywhere; needs dotnet on PATH; with no NAME, every sample)
"""
import collections
import os
import pathlib
import subprocess
import sys

HERE = pathlib.Path(__file__).resolve().parent
HOOK = HERE / "ModeHook" / "ModeHook.csproj"
HOOK_DLL = HERE / "ModeHook" / "bin" / "Release" / "net10.0" / "ModeHook.dll"
MODES = ("row", "columnar")


def lines(text):
    return text.replace("\r\n", "\n").splitlines()


def listed():
    """The folder names in samples.txt; '#' lines and blank lines are comments."""
    return [l.strip() for l in lines((HERE / "samples.txt").read_text(encoding="utf-8")) if l.strip() and not l.startswith("#")]


def projects(d):
    return sorted(p for p in d.iterdir() if p.suffix in (".csproj", ".fsproj"))


def layout_problems(names):
    """Every listed sample is a folder with exactly one project file, named for the folder, and its .out and
    reports.txt; every folder here but ModeHook is listed."""
    problems = [] if names else ["samples.txt lists no sample"]
    for name in sorted(set(n for n in names if names.count(n) > 1)):
        problems.append(f"samples.txt lists {name} more than once")
    for name in names:
        d = HERE / name
        if not d.is_dir():
            problems.append(f"{name}: samples.txt lists it, but Samples/{name} is not a folder")
            continue
        found = projects(d)
        if [p.stem for p in found] != [name]:
            problems.append(f"{name}: the folder holds the project files {[p.name for p in found]}; want exactly one, "
                            f"{name}.csproj or {name}.fsproj")
        for f in (f"{name}.out", "reports.txt"):
            if not (d / f).is_file():
                problems.append(f"{name}: {f} is missing")
    for d in sorted(p for p in HERE.iterdir() if p.is_dir() and not p.name.startswith((".", "__"))):
        if d.name != "ModeHook" and d.name not in names:
            problems.append(f"Samples/{d.name} is a folder that samples.txt does not list: list it, or move it out")
    return problems


def run(cmd, env=None):
    print("+ " + " ".join(str(c) for c in cmd), flush=True)
    return subprocess.run([str(c) for c in cmd], cwd=HERE, env=env, capture_output=True, text=True)


def build(project):
    r = run(["dotnet", "build", project, "-c", "Release", "--disable-build-servers", "-nodeReuse:false"])
    print(r.stdout + r.stderr, flush=True)
    return r.returncode == 0


def expected_reports(name, problems):
    """reports.txt: a "row: " or "columnar: " line per report; '#' lines and blank lines are comments."""
    want = {mode: [] for mode in MODES}
    for i, line in enumerate(lines((HERE / name / "reports.txt").read_text(encoding="utf-8")), 1):
        if not line.strip() or line.startswith("#"):
            continue
        mode, sep, report = line.partition(": ")
        if not sep or mode not in want:
            problems.append(f"{name}/reports.txt line {i}: want 'row: REPORT' or 'columnar: REPORT', not {line!r}")
            continue
        want[mode].append(report)
    return want


def check(name):
    problems = []
    d = HERE / name
    project = projects(d)[0]
    if not build(project):
        return [f"{name}: the project does not build"]
    expected = lines((d / f"{name}.out").read_text(encoding="utf-8"))
    want_reports = expected_reports(name, problems)
    printed = {}
    for mode in MODES:
        env = dict(os.environ, TRILL_SAMPLE_MODE=mode, DOTNET_STARTUP_HOOKS=str(HOOK_DLL))
        r = run(["dotnet", d / "bin" / "Release" / "net10.0" / f"{project.stem}.dll"], env)
        print(r.stdout + r.stderr, flush=True)
        out, err = lines(r.stdout), lines(r.stderr)
        printed[mode] = out
        if r.returncode != 0:
            problems.append(f"{name}, {mode} mode: exit code {r.returncode}")
        want_mode = f"mode: ForceRowBasedExecution={'true' if mode == 'row' else 'false'}"
        mode_lines = [line for line in err if line.startswith("mode: ")]
        if mode_lines != [want_mode]:
            problems.append(f"{name}, {mode} mode: the run reported the modes {mode_lines}; want exactly ['{want_mode}']")
        if collections.Counter(out) != collections.Counter(expected):
            problems.append(f"{name}, {mode} mode: the output's lines differ from {name}.out's, in any order:\n"
                            + "\n".join(out))
        reports = [line[len("report: "):] for line in err if line.startswith("report: ")]
        if collections.Counter(reports) != collections.Counter(want_reports[mode]):
            problems.append(f"{name}, {mode} mode: the row-mode reports are {sorted(reports)}; "
                            f"reports.txt lists {sorted(want_reports[mode])}")
    if collections.Counter(printed["row"]) != collections.Counter(printed["columnar"]):
        problems.append(f"FAULT: {name} prints different rows in row mode and in columnar mode. This is a fault in "
                        "Trill: report it, and do not change the sample or its .out file to hide it.")
    return problems


def main():
    every = listed()
    problems = layout_problems(every)
    names = sys.argv[1:] or every
    problems += [f"no such sample: {n}" for n in names if n not in every]
    if problems:
        for p in problems:
            print(f"::error::{p}")
        sys.exit(1)
    if not build(HOOK):
        print("::error::ModeHook does not build")
        sys.exit(1)
    for name in names:
        problems += check(name)
    for p in problems:
        print(f"::error::{p}")
    if problems:
        sys.exit(1)
    print(f"Each sample ({', '.join(names)}) printed its .out file's lines with row mode forced and with columnar mode "
          "allowed, with the row-mode reports its reports.txt lists.")


if __name__ == "__main__":
    main()
