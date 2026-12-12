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

    static string Url(JsonElement snapshot, string path) =>
        $"{snapshot.GetProperty("repository").GetString()}/blob/{snapshot.GetProperty("commit").GetString()}/{path}";

    /// <summary>The Definition line a page must carry for its row, or null for a deferred page, which carries none.</summary>
    internal static string ExpectedLine(JsonElement snapshot, JsonElement row)
    {
        switch (State(row))
        {
            case "deferred":
                return null;
            case "none":
                return "**Definition:** none in verification snapshot 1."
                    + (row.TryGetProperty("builtFrom", out var from) ? $" It is built from {from.GetString()}." : "");
            case "defined":
                var definition = row.GetProperty("definition").GetProperty("path").GetString();
                var line = $"**Definition:** [{row.GetProperty("name").GetString()}]({Url(snapshot, definition)}) in verification snapshot 1";
                if (!row.GetProperty("pinned").GetBoolean())
                    line += $", {PinPhrase} ([README]({Url(snapshot, snapshot.GetProperty("readme").GetProperty("path").GetString())}))";
                var haskell = row.GetProperty("haskell").EnumerateArray()
                    .Select(h => h.GetProperty("path").GetString())
                    .Select(p => $"[{Path.GetFileName(p)}]({Url(snapshot, p)})").ToList();
                if (haskell.Count > 0) line += ", with its Haskell model " + string.Join(" and ", haskell);
                return line + ".";
            default:
                throw new InvalidOperationException($"unknown state {row.GetProperty("state")}");
        }
    }

    /// <summary>definitions.json has one row for each operator page, and no other row.</summary>
    [TestMethod]
    public void EveryPageHasARowAndEveryRowAPage()
    {
        var pages = Directory.GetFiles(Path.Combine(Site(), "src", "operators"), "*.md").Select(Path.GetFileNameWithoutExtension).ToList();
        CollectionAssert.AreEquivalent(pages, Rows().Keys.ToList(), "definitions.json and the operator pages name different sets");
    }

    /// <summary>Exactly join.md, group-apply.md and group-aggregate.md are deferred until the next snapshot (the owner's ruling).</summary>
    [TestMethod]
    public void ExactlyJoinGroupApplyAndGroupAggregateAreDeferred() =>
        CollectionAssert.AreEqual(new[] { "group-aggregate", "group-apply", "join" },
            Rows().Where(r => State(r.Value) == "deferred").Select(r => r.Key).Order().ToList());

    /// <summary>
    /// A deferred page has no line containing the marker. Every other page has exactly one, which is its row's line,
    /// unindented, followed by a blank line and the See also line. This guards against accident, such as a line lost or
    /// left stale in an edit; it does not parse Markdown, so a page written to hide its line inside a comment or a code
    /// block would pass.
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
            if (lines[i] != expected)
                failures.Add($"{page}: line {i + 1} is\n  {lines[i]}\nexpected\n  {expected}");
            else if (i + 2 >= lines.Length || lines[i + 1] != "" || !lines[i + 2].StartsWith("**See also:**"))
                failures.Add($"{page}: the Definition line is not directly above the See also line");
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

    const string FetchHint = "If the snapshot is not in the clone, fetch its tag: "
        + "git fetch --no-tags origin +refs/tags/verification-snapshot-1:refs/tags/verification-snapshot-1";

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
