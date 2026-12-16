using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace TrillDocs.Tests;

/// <summary>
/// Checks the Definition line on each operator page against definitions.json, and every linked file against the bytes
/// of the published verification snapshot. The snapshot is read from the repository with git, so its tag must be
/// fetched first (the Pages workflow does so); nothing from the snapshot is copied into the site.
/// </summary>
[TestClass]
public sealed class DefinitionLinksTests
{
    // A line that shows a Definition label with emphasis of either kind: **Definition:**, **Definition**:, __Definition__:.
    // Prose such as "a map definition" has no colon after the word and does not match.
    static readonly System.Text.RegularExpressions.Regex MarkerPattern = new(@"Definition[\W_]{0,4}:");

    const string PinPhrase = "not pinned by the snapshot's latest agreed pin";

    static string Site([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, ".."));

    static JsonElement Table() => JsonDocument.Parse(File.ReadAllText(Path.Combine(Site(), "definitions.json"))).RootElement;

    static Dictionary<string, JsonElement> Rows() => Table().GetProperty("pages").EnumerateObject().ToDictionary(p => p.Name, p => p.Value);

    static string State(JsonElement row) => row.GetProperty("state").GetString();

    static string PagePath(string page) => Path.Combine(Site(), "src", "operators", page + ".md");

    static string Url(JsonElement snapshot, string path, string anchor = null) =>
        $"{snapshot.GetProperty("repository").GetString()}/blob/{snapshot.GetProperty("commit").GetString()}/{path}"
        + (anchor is null ? "" : "#" + anchor);

    static string Label(JsonElement snapshot) => snapshot.GetProperty("tag").GetString().Replace('-', ' ');

    static string Optional(JsonElement row, string name) => row.TryGetProperty(name, out var value) ? value.GetString() : null;

    static string BuiltFrom(JsonElement row) => Optional(row, "builtFrom") is { } from ? $" It is built from {from}." : "";

    /// <summary>The Definition line a page must carry for its row, or null for a deferred page, which carries none.</summary>
    internal static string ExpectedLine(JsonElement snapshot, JsonElement row)
    {
        switch (State(row))
        {
            case "deferred":
                return null;
            case "none":
                return $"**Definition:** none in {Label(snapshot)}." + BuiltFrom(row);
            case "defined":
                var definition = row.GetProperty("definition").GetProperty("path").GetString();
                var line = $"**Definition:** [{row.GetProperty("name").GetString()}]({Url(snapshot, definition, Optional(row, "anchor"))})";
                if (Optional(row, "at") is { } at) line += $", {at},";
                line += $" in {Label(snapshot)}";
                if (!row.GetProperty("pinned").GetBoolean())
                    line += $", {PinPhrase} ([README]({Url(snapshot, snapshot.GetProperty("readme").GetProperty("path").GetString())}))";
                var modules = row.GetProperty("haskell").EnumerateArray().ToList();
                var haskell = modules.Select(m => ModuleText(snapshot, m)).ToList();
                // A module's clause has commas of its own, so two modules with clauses are separated by "; and".
                var clauses = modules.Any(m => m.TryGetProperty("covers", out _) || m.TryGetProperty("cites", out _));
                if (haskell.Count > 0) line += ", with its Haskell model " + string.Join(clauses ? "; and " : " and ", haskell);
                return line + "." + BuiltFrom(row);
            default:
                throw new InvalidOperationException($"unknown state {row.GetProperty("state")}");
        }
    }

    static string ModuleText(JsonElement snapshot, JsonElement module)
    {
        var path = module.GetProperty("path").GetString();
        var link = $"[{Path.GetFileName(path)}]({Url(snapshot, path)})";
        if (Optional(module, "covers") is { } covers) return $"{link}, which covers {covers}";
        if (module.TryGetProperty("cites", out var cites)) return $"{link}, whose comments cite {RenderCites(Cites(cites))}";
        return link;
    }

    static Dictionary<string, List<string>> Cites(JsonElement cites) =>
        cites.EnumerateObject().ToDictionary(k => k.Name, k => k.Value.EnumerateArray().Select(i => i.GetString()).ToList());

    static readonly string[] KindOrder = ["forms", "rules", "ambiguities", "conventions"];

    static readonly Dictionary<string, string> Singular =
        new() { ["forms"] = "form", ["rules"] = "rule", ["ambiguities"] = "ambiguity", ["conventions"] = "convention" };

    // Three or more consecutive ids are written as a range.
    internal static string RenderCites(Dictionary<string, List<string>> cites)
    {
        var kinds = KindOrder.Where(cites.ContainsKey).Concat(cites.Keys.Except(KindOrder).Order()).Where(k => cites[k].Count > 0);
        return AndList(kinds.Select(k => $"{(cites[k].Count == 1 ? Singular.GetValueOrDefault(k, k) : k)} {AndList(Runs(cites[k]), false)}").ToList(), true);
    }

    static (string Prefix, int Number) Split(string id) => (id.TrimEnd("0123456789".ToCharArray()), int.Parse(id.TrimStart("ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray())));

    static List<string> Runs(List<string> ids)
    {
        var sorted = ids.Select(Split).OrderBy(i => i.Prefix, StringComparer.Ordinal).ThenBy(i => i.Number).ToList();
        var parts = new List<string>();
        for (var i = 0; i < sorted.Count;)
        {
            var j = i;
            while (j + 1 < sorted.Count && sorted[j + 1].Prefix == sorted[i].Prefix && sorted[j + 1].Number == sorted[j].Number + 1) j++;
            if (j - i >= 2) parts.Add($"{sorted[i].Prefix}{sorted[i].Number}–{sorted[j].Prefix}{sorted[j].Number}");
            else parts.AddRange(sorted.Skip(i).Take(j - i + 1).Select(s => $"{s.Prefix}{s.Number}"));
            i = j + 1;
        }

        return parts;
    }

    static string AndList(List<string> items, bool serialComma) =>
        items.Count == 1 ? items[0] : string.Join(", ", items.Take(items.Count - 1)) + (serialComma ? ", and " : " and ") + items[^1];

    // An id defined in bold, such as **R12** or **R12.** text, or a range written **G3** to **G15**.
    static readonly System.Text.RegularExpressions.Regex DefinedId = new(@"\*\*([A-Z]{1,2})(\d+)\b(?:[.:]?\*\*)?(?:\s+to\s+\*\*\1(\d+)\*\*)?");

    // An id in a comment, or a range such as R1-R7 or R1 to R7.
    static readonly System.Text.RegularExpressions.Regex CitedId = new(@"\b([A-Z]{1,2})(\d+)(?:\s*(?:-|to)\s*(?:\*\*)?\1?(\d+))?\b");

    static readonly System.Text.RegularExpressions.Regex FileName = new(@"[\w-]+\.md");

    static IEnumerable<string> Expand(System.Text.RegularExpressions.Match m)
    {
        int low = int.Parse(m.Groups[2].Value), high = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : low;
        return Enumerable.Range(low, Math.Max(0, high - low + 1)).Select(n => m.Groups[1].Value + n);
    }

    // The kind of item a heading files its ids under: "Signature" holds forms; "Conventions (decided by the owner)" conventions.
    static string KindOf(string heading)
    {
        var kind = System.Text.RegularExpressions.Regex.Replace(heading, @"\s*\(.*\)\s*$", "").Trim().ToLowerInvariant();
        return kind == "signature" ? "forms" : kind;
    }

    /// <summary>Each id the definition file defines in bold, with the kind of the second-level heading it sits under.</summary>
    internal static Dictionary<string, string> DefinedIds(string definition)
    {
        var kinds = new Dictionary<string, string>();
        var heading = "";
        foreach (var line in definition.Split('\n'))
        {
            if (line.StartsWith("## ")) heading = line[3..].Trim();
            foreach (System.Text.RegularExpressions.Match m in DefinedId.Matches(line))
                foreach (var id in Expand(m)) kinds.TryAdd(id, KindOf(heading));
        }

        return kinds;
    }

    /// <summary>
    /// The ids a module's comments cite from its definition file, by kind: on a comment line, the ids after each mention of
    /// the file, up to the next file name, leaving out ids the file does not define.
    /// </summary>
    internal static Dictionary<string, List<string>> CitedIds(string module, string definitionFile, Dictionary<string, string> defined)
    {
        var ids = new HashSet<string>();
        foreach (var line in module.Split('\n').Select(l => l.Trim()).Where(l => l.StartsWith("--")))
            foreach (var after in line.Split(definitionFile).Skip(1))
                foreach (System.Text.RegularExpressions.Match m in CitedId.Matches(FileName.Split(after)[0])) ids.UnionWith(Expand(m));

        return ids.Where(defined.ContainsKey).GroupBy(id => defined[id])
            .ToDictionary(g => g.Key, g => g.OrderBy(id => Split(id).Prefix, StringComparer.Ordinal).ThenBy(id => Split(id).Number).ToList());
    }

    static string Show(string commit, string path)
    {
        var (code, bytes, error) = Git("show", $"{commit}:{path}");
        Assert.AreEqual(0, code, $"{path} cannot be read at {commit}: {error}. {FetchHint}");
        return System.Text.Encoding.UTF8.GetString(bytes);
    }

    // GitHub's link anchor for a heading: lower case, punctuation other than '-' and '_' dropped, spaces as '-'.
    static string Slug(string heading) =>
        System.Text.RegularExpressions.Regex.Replace(heading.Trim().ToLowerInvariant(), @"[^\w\- ]", "").Replace(' ', '-');

    /// <summary>definitions.json has one row for each operator page, and no other row.</summary>
    [TestMethod]
    public void EveryPageHasARowAndEveryRowAPage()
    {
        var pages = Directory.GetFiles(Path.Combine(Site(), "src", "operators"), "*.md").Select(Path.GetFileNameWithoutExtension).ToList();
        CollectionAssert.AreEquivalent(pages, Rows().Keys.ToList(), "definitions.json and the operator pages name different sets");
    }

    /// <summary>No page is deferred in this snapshot. The state stays so that a later snapshot can hold a page back again.</summary>
    [TestMethod]
    public void NoPageIsDeferred() =>
        CollectionAssert.AreEqual(Array.Empty<string>(), Rows().Where(r => State(r.Value) == "deferred").Select(r => r.Key).Order().ToList());

    // An "at" text: an optional kind word, then ids joined by ", " or " and ".
    static readonly System.Text.RegularExpressions.Regex AtText =
        new(@"^(?:(?<kind>forms?|rules?|ambiguity|ambiguities|conventions?) )?(?<ids>[A-Z]{1,2}\d+(?:(?:, | and )[A-Z]{1,2}\d+)*)$");

    /// <summary>A row's anchor is a heading's link anchor in its definition file; its "at" ids are defined there under one kind.</summary>
    [TestMethod]
    public void EveryAnchorAndNamedItemIsInTheDefinition()
    {
        var commit = Table().GetProperty("snapshot").GetProperty("commit").GetString();
        var failures = new List<string>();
        foreach (var (page, row) in Rows())
        {
            if (State(row) != "defined") continue;
            var path = row.GetProperty("definition").GetProperty("path").GetString();
            var anchor = Optional(row, "anchor");
            var at = Optional(row, "at");
            if (anchor is null && at is null) continue;
            var text = Show(commit, path);
            if (anchor is not null)
            {
                var headings = text.Split('\n').Where(l => System.Text.RegularExpressions.Regex.IsMatch(l, "^#{1,6} ")).Select(l => Slug(l.TrimStart('#')));
                if (!headings.Contains(anchor)) failures.Add($"{page}: no heading in {path} has the anchor #{anchor}");
            }

            if (at is null) continue;
            var form = AtText.Match(at);
            if (!form.Success)
            {
                failures.Add($"{page}: \"{at}\" is not an optional kind word followed by ids");
                continue;
            }

            var defined = DefinedIds(text);
            var named = System.Text.RegularExpressions.Regex.Matches(form.Groups["ids"].Value, @"[A-Z]{1,2}\d+").Select(m => m.Value).ToList();
            var word = form.Groups["kind"].Value;
            if (word != "" && (named.Count == 1) != Singular.ContainsValue(word))
                failures.Add($"{page}: \"{at}\" uses \"{word}\" for {named.Count} id(s)");
            var kinds = new HashSet<string>();
            foreach (var id in named)
                if (defined.TryGetValue(id, out var filed)) kinds.Add(filed);
                else failures.Add($"{page}: {id} is not defined in {path}");
            var said = word == "" ? null : Singular.FirstOrDefault(s => s.Key == word || s.Value == word).Key;
            if (kinds.Count > 1) failures.Add($"{page}: \"{at}\" names ids of different kinds ({string.Join(", ", kinds.Order())})");
            else if (said is not null && kinds.Count == 1 && kinds.Single() != said)
                failures.Add($"{page}: \"{at}\" calls its ids {said}, but {path} files them under {kinds.Single()}");
        }

        Assert.AreEqual(0, failures.Count, string.Join("\n", failures));
    }

    static readonly System.Text.RegularExpressions.Regex CoversKind = new(@"\b(forms?|rules?|ambiguity|ambiguities|conventions?) ([A-Z]{1,2}\d+)\b");

    /// <summary>One clause per module: its citations, or its scope's evidence and ids. Review checks the rest of a scope's wording.</summary>
    [TestMethod]
    public void EveryHaskellClauseMatchesTheModulesComments()
    {
        var commit = Table().GetProperty("snapshot").GetProperty("commit").GetString();
        var failures = new List<string>();
        foreach (var (page, row) in Rows())
        {
            if (State(row) != "defined") continue;
            var definition = row.GetProperty("definition").GetProperty("path").GetString();
            foreach (var module in row.GetProperty("haskell").EnumerateArray())
            {
                var path = module.GetProperty("path").GetString();
                var comments = Show(commit, path).Split('\n').Select(l => l.Trim()).Where(l => l.StartsWith("--")).Select(l => l[2..].Trim()).ToList();
                if (module.TryGetProperty("cites", out _) && module.TryGetProperty("covers", out _))
                    failures.Add($"{page}: {Path.GetFileName(path)} has both a covers and a cites clause");
                else if (module.TryGetProperty("cites", out var cites))
                {
                    var expected = CitedIds(Show(commit, path), Path.GetFileName(definition), DefinedIds(Show(commit, definition)));
                    var actual = Cites(cites);
                    var same = expected.Count == actual.Count
                        && expected.All(k => actual.TryGetValue(k.Key, out var ids) && ids.ToHashSet().SetEquals(k.Value) && ids.Count == k.Value.Count);
                    if (!same) failures.Add($"{page}: {Path.GetFileName(path)} cites {RenderCites(actual)}, but its comments cite {(expected.Count == 0 ? "nothing" : RenderCites(expected))}");
                }
                else if (Optional(module, "covers") is { } covers)
                {
                    var evidence = module.TryGetProperty("evidence", out var e) ? e.EnumerateArray().Select(x => x.GetString()).ToList() : [];
                    if (evidence.Count == 0) failures.Add($"{page}: {Path.GetFileName(path)} has a covers clause with no evidence");
                    foreach (var phrase in evidence.Where(p => string.IsNullOrWhiteSpace(p) || !comments.Any(c => c.Contains(p))))
                        failures.Add($"{page}: {Path.GetFileName(path)}'s comments do not say \"{phrase}\"");
                    var defined = DefinedIds(Show(commit, definition));
                    var ids = System.Text.RegularExpressions.Regex.Matches(covers, @"\b[A-Z]{1,2}\d+\b").Select(m => m.Value).ToList();
                    if (ids.Count == 0) failures.Add($"{page}: {Path.GetFileName(path)}'s covers clause names no id");
                    foreach (var id in ids)
                        if (!defined.ContainsKey(id)) failures.Add($"{page}: {id} in the covers clause is not defined in {definition}");
                        else if (!comments.Any(c => System.Text.RegularExpressions.Regex.IsMatch(c, $@"\b{id}\b")))
                            failures.Add($"{page}: {Path.GetFileName(path)}'s comments do not name {id}");
                    foreach (System.Text.RegularExpressions.Match m in CoversKind.Matches(covers))
                    {
                        var said = Singular.First(s => s.Key == m.Groups[1].Value || s.Value == m.Groups[1].Value).Key;
                        if (defined.TryGetValue(m.Groups[2].Value, out var filed) && filed != said)
                            failures.Add($"{page}: the covers clause calls {m.Groups[2].Value} one of the {said}, but {definition} files it under {filed}");
                    }
                }
                else failures.Add($"{page}: {Path.GetFileName(path)} has neither a covers nor a cites clause");
            }
        }

        Assert.AreEqual(0, failures.Count, string.Join("\n", failures));
    }

    /// <summary>Only comment lines naming the file contribute ids, so a citation written only on another line is missed.</summary>
    [TestMethod]
    public void CitedIdsReadsCommentsAfterTheFileName()
    {
        var defined = new Dictionary<string, string>
        {
            ["R1"] = "rules", ["R2"] = "rules", ["R3"] = "rules", ["R4"] = "rules", ["R5"] = "rules", ["R6"] = "rules",
            ["R7"] = "rules", ["A2"] = "ambiguities", ["C3"] = "conventions",
        };
        var module = string.Join('\n',
            "-- Where.md R1-R3, A2; RULINGS.md R4.",
            "--   continued: R5",
            "quote = \"Where.md R6\"",
            "-- Count.md R7",
            "-- Where.md C3 to C4, R9.");
        var cited = CitedIds(module, "Where.md", defined);
        Assert.AreEqual("rules R1–R3, ambiguity A2, and convention C3", RenderCites(cited));
    }

    /// <summary>
    /// A deferred page has no line containing the marker. Every other page has exactly one, which is its row's line,
    /// unindented, followed by a blank line, the line that includes the page's own generated Overloads section, a
    /// blank line and the See also line. This guards against accident, such as a line lost or left stale in an edit;
    /// it does not parse Markdown, so a page written to hide its line inside a comment or a code block would pass.
    /// </summary>
    [TestMethod]
    public void EveryPageCarriesItsDefinitionLine()
    {
        var snapshot = Table().GetProperty("snapshot");
        var failures = new List<string>();
        foreach (var (page, row) in Rows())
        {
            var path = PagePath(page);
            if (!File.Exists(path)) continue; // EveryPageHasARowAndEveryRowAPage reports it
            var lines = File.ReadAllLines(path);
            var marked = Enumerable.Range(0, lines.Length).Where(i => MarkerPattern.IsMatch(lines[i])).ToList();
            var expected = ExpectedLine(snapshot, row);
            if (expected is null)
            {
                if (marked.Count != 0) failures.Add($"{page}: deferred, but line {marked[0] + 1} carries a Definition");
                continue;
            }

            if (marked.Count != 1)
            {
                failures.Add($"{page}: {marked.Count} lines carry a Definition; expected one:\n  {expected}");
                continue;
            }

            var i = marked[0];
            var overloads = $"[!include[Overloads](../../generated/overloads/{page}.md)]";
            if (lines[i] != expected)
                failures.Add($"{page}: line {i + 1} is\n  {lines[i]}\nexpected\n  {expected}");
            else if (i + 4 >= lines.Length || lines[i + 1] != "" || lines[i + 2] != overloads || lines[i + 3] != ""
                || !lines[i + 4].StartsWith("**See also:**"))
                failures.Add($"{page}: the Definition line is not followed by a blank line, {overloads}, a blank line and the See also line");
        }

        Assert.AreEqual(0, failures.Count, string.Join("\n", failures));
    }

    /// <summary>The snapshot tag, resolved as a tag, names the recorded commit.</summary>
    [TestMethod]
    public void TheSnapshotTagNamesTheCommit()
    {
        var snapshot = Table().GetProperty("snapshot");
        var (code, output, error) = Git("rev-parse", "--verify", $"refs/tags/{snapshot.GetProperty("tag").GetString()}^{{commit}}");
        Assert.AreEqual(0, code, $"the snapshot tag cannot be resolved: {error}. {FetchHint}");
        Assert.AreEqual(snapshot.GetProperty("commit").GetString(), System.Text.Encoding.UTF8.GetString(output).Trim(),
            "the snapshot tag does not name the recorded commit");
    }

    /// <summary>
    /// Every linked file exists at the snapshot commit with the recorded sha256. Failures name the page, so moving to a
    /// new snapshot lists the pages whose linked files changed, which are the pages to re-read.
    /// </summary>
    [TestMethod]
    public void EveryLinkedFileMatchesTheSnapshot()
    {
        var snapshot = Table().GetProperty("snapshot");
        var commit = snapshot.GetProperty("commit").GetString();
        var failures = new List<string>();
        void Check(string owner, JsonElement file)
        {
            var path = file.GetProperty("path").GetString();
            var (code, bytes, error) = Git("show", $"{commit}:{path}");
            if (code != 0)
            {
                failures.Add($"{owner}: {path} cannot be read at {commit}: {error}");
                return;
            }

            var actual = Convert.ToHexStringLower(SHA256.HashData(bytes));
            if (actual != file.GetProperty("sha256").GetString())
                failures.Add($"{owner}: {path} differs at {commit} (sha256 {actual}); re-read the page, then record the new digest");
        }

        Check("the snapshot README", snapshot.GetProperty("readme"));
        foreach (var (page, row) in Rows())
        {
            if (State(row) != "defined") continue;
            Check(page, row.GetProperty("definition"));
            foreach (var module in row.GetProperty("haskell").EnumerateArray()) Check(page, module);
        }

        Assert.AreEqual(0, failures.Count, string.Join("\n", failures) + (failures.Count > 0 ? $"\n{FetchHint}" : ""));
    }

    static string FetchHint
    {
        get
        {
            var tag = Table().GetProperty("snapshot").GetProperty("tag").GetString();
            return $"If the snapshot is not in the clone, fetch its tag: git fetch --no-tags origin +refs/tags/{tag}:refs/tags/{tag}";
        }
    }

    // Runs git in the repository and returns its exit code, standard output and standard error.
    static (int Code, byte[] Output, string Error) Git(params string[] args)
    {
        var start = new ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("-C");
        start.ArgumentList.Add(Site());
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var git = Process.Start(start)!;
        using var output = new MemoryStream();
        var copy = git.StandardOutput.BaseStream.CopyToAsync(output);
        var error = git.StandardError.ReadToEndAsync();
        git.WaitForExit();
        copy.Wait();
        return (git.ExitCode, output.ToArray(), error.Result.Trim());
    }
}
