// *********************************************************************
// Copyright (c) 2026 Peter Shrosbree.
// Licensed under the MIT License
// *********************************************************************

using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace TrillDocs.Tests;

/// <summary>
/// The C# and F# code on the pages under src/ comes from the sample projects that CI builds and runs
/// (Samples/run_samples.py, over the folders Samples/samples.txt lists), so that the code a page shows is code that runs.
/// The test fails on a fenced C# or F# block (also in a block quote or a list item), on an HTML code or pre element whose
/// class marks it as C# or F#, and on a DocFX code include of C# or F# whose file is not in a listed sample folder that
/// holds exactly one project file. It reads the Markdown line by line with the patterns below, not with a Markdown
/// parser, so a form they do not match is not seen. The pages written before this rule (Exempt below) may keep their
/// own blocks; an exempt page with no such block left, or one that is missing, fails, so that a converted page comes
/// off the list. Adding a page to the list is for review to refuse. Get started must include its three programs from
/// three different sample files. The generated Overloads sections are not pages under src/, and their signatures are
/// not examples.
/// </summary>
[TestClass]
public sealed class SampleCodeTests
{
    static string Site([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, ".."));

    // The pages that had C# blocks of their own when the rule came in.
    static readonly string[] Exempt = ["operators/publish.md", "row-mode.md", "scheduler.md"];

    // An opening or closing fence: three or more backticks or tildes, after any indentation, block quote markers (with or
    // without a space after them) or list markers, then the info string, whose first word is the language.
    static readonly Regex Fence = new(@"^(?:[ \t]*(?:>|(?:[-*+]|\d{1,9}[.)])(?=[ \t]|$)))*[ \t]*(?<fence>`{3,}|~{3,})[ \t]*(?<info>[^\s{]*)(?<rest>.*)$");
    static readonly Regex CodeLanguage = new(@"^(?:c#|cs|csharp|f#|fs|fsharp|fsx|fsi|fsscript)$", RegexOptions.IgnoreCase);
    // DocFX's code include, [!code-LANG[NAME](PATH)] or [!code[NAME](PATH)], with an optional query or fragment.
    static readonly Regex Include = new(@"\[!code(?:-(?<lang>[^\[\s]+))?\[[^\]]*\]\((?<path>[^)\s?#]+)(?<query>[?#][^)\s]*)?\)\]", RegexOptions.IgnoreCase);
    static readonly Regex CodeExtension = new(@"\.(?:cs|csx|fs|fsx|fsi|fsscript)$", RegexOptions.IgnoreCase);
    // An HTML code or pre element whose class marks it as C# or F#, as Markdig writes a fenced block. The tag may run over
    // several lines, so it is matched in the page's text outside fenced blocks, not line by line.
    static readonly Regex HtmlCode = new(@"<(?:code|pre)\b[^>]*?\bclass\s*=\s*[""'][^""']*?\b(?:lang|language)-(?:c#|cs|csharp|f#|fs|fsharp)(?=[\s""'])", RegexOptions.IgnoreCase);

    /// <summary>The sample folders run_samples.py runs: those Samples/samples.txt lists that hold exactly one project file.</summary>
    static HashSet<string> SampleFolders(string site, List<string> problems)
    {
        var samples = Path.Combine(site, "Samples");
        var folders = new HashSet<string>();
        foreach (var name in File.ReadAllLines(Path.Combine(samples, "samples.txt")).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#')))
        {
            var dir = Path.Combine(samples, name);
            var projects = Directory.Exists(dir)
                ? Directory.EnumerateFiles(dir).Where(f => f.EndsWith(".csproj") || f.EndsWith(".fsproj")).ToList() : [];
            if (projects.Count == 1) folders.Add(Path.GetFullPath(dir) + Path.DirectorySeparatorChar);
            else problems.Add($"Samples/{name}, which samples.txt lists, holds {projects.Count} project files; want one");
        }
        return folders;
    }

    /// <summary>The page's inline C# or F# blocks, its other problems, and the sample files its C# or F# includes name.</summary>
    static (List<string> Inline, List<string> Other, List<string> Included) Scan(string site, string page, HashSet<string> folders)
    {
        var src = Path.Combine(site, "src");
        var path = Path.Combine(src, page);
        var dir = Path.GetDirectoryName(path)!;
        var lines = File.ReadAllLines(path);
        var inline = new List<string>();
        var other = new List<string>();
        var included = new List<string>();
        var outside = new string[lines.Length]; // The page with the lines inside fenced blocks blanked, for HtmlCode.
        string open = null; // The opening fence while inside a fenced block.
        for (var i = 0; i < lines.Length; i++)
        {
            outside[i] = "";
            var at = $"{page} line {i + 1}";
            var fence = Fence.Match(lines[i]);
            if (open is not null)
            {
                // A fence closes on the same character, at least as long, with nothing after it.
                if (fence.Success && fence.Groups["fence"].Value[0] == open[0] && fence.Groups["fence"].Length >= open.Length
                    && fence.Groups["info"].Length == 0 && fence.Groups["rest"].Value.Trim().Length == 0)
                    open = null;
                continue;
            }
            if (fence.Success)
            {
                open = fence.Groups["fence"].Value;
                if (CodeLanguage.IsMatch(fence.Groups["info"].Value))
                    inline.Add($"{at}: a fenced {fence.Groups["info"].Value} block");
                continue;
            }
            outside[i] = lines[i];
            foreach (Match m in Include.Matches(lines[i]))
            {
                var lang = m.Groups["lang"].Value;
                var target = m.Groups["path"].Value;
                if (!CodeLanguage.IsMatch(lang) && !CodeExtension.IsMatch(target)) continue;
                var full = Path.GetFullPath(Path.Combine(dir, target));
                if (!folders.Any(f => full.StartsWith(f, StringComparison.Ordinal)))
                    other.Add($"{at}: includes {target}, which is not in a sample folder that run_samples.py runs");
                else if (!File.Exists(full)) other.Add($"{at}: includes {target}, which does not exist");
                else included.Add(full);
            }
        }
        if (open is not null) other.Add($"{page}: a fenced block that opens with {open} never closes");
        var text = string.Join("\n", outside);
        foreach (Match m in HtmlCode.Matches(text))
            inline.Add($"{page} line {text[..m.Index].Count(c => c == '\n') + 1}: an HTML code element marked as C# or F#");
        return (inline, other, included);
    }

    [TestMethod]
    public void EveryCodeBlockIsIncludedFromASample()
    {
        var site = Site();
        var src = Path.Combine(site, "src");
        var pages = Directory.EnumerateFiles(src, "*.md", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(src, f).Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal).ToList();
        var problems = new List<string>();
        var folders = SampleFolders(site, problems);
        var gettingStarted = 0;
        foreach (var page in pages)
        {
            var (inline, other, included) = Scan(site, page, folders);
            if (page == "get-started.md") gettingStarted = included.Distinct().Count();
            problems.AddRange(other);
            if (Exempt.Contains(page))
            {
                if (inline.Count == 0) problems.Add($"{page} is on the exemption list but has no C# or F# block of its own; take it off the list");
            }
            else problems.AddRange(inline.Select(p => $"{p}, not included from a sample"));
        }
        problems.AddRange(Exempt.Where(p => !pages.Contains(p)).Select(p => $"{p}, on the exemption list, is missing"));
        Assert.AreEqual(0, problems.Count, string.Join("; ", problems));
        // Get started shows three programs, each from its own sample file; a scan that finds fewer proves nothing.
        Assert.IsTrue(gettingStarted >= 3, $"get-started.md includes {gettingStarted} distinct C# or F# sample files; want its three programs");
    }
}
