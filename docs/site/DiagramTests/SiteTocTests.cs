using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace TrillDocs.Tests;

/// <summary>
/// The navigation, read from the top bar (src/toc.yml) through the folder entries that open each sidebar, lists every
/// page under src/ exactly once, and every entry names a page or a folder that exists, except the generated API
/// reference (ApiReference below) and the repository on GitHub (GitHub below). DocFX builds every Markdown file
/// it is given, listed or not, so without this a page could be published but unreachable. The top bar's entries
/// must also be those of TopBar below, in its order.
/// </summary>
[TestClass]
public sealed class SiteTocTests
{
    static string Src([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "src"));

    // The only line forms the navigation uses, each a YAML form with one meaning: a name in double quotes with no
    // escapes, and a path made of letters, digits, '.', '-', '_' and '/', or the one address off the site, GitHub
    // below. Any other line fails the test, so an entry cannot escape the checks by being spelled another way (a
    // comment, a block scalar, a flow mapping, a tab).
    static readonly Regex Name = new(@"^(?<indent> *)- name: ""(?<name>[^""\\]*[^""\\\s][^""\\]*)""$");
    static readonly Regex Link = new(@"^(?<indent> +)(?<key>href|topicHref): (?<value>https://github\.com/pcshrosbree/Trill|[A-Za-z0-9._][A-Za-z0-9._/-]*)$");
    static readonly Regex Items = new(@"^(?<indent> +)items:$");

    // The pages kept out of the navigation on purpose: the 404 page, the home page (the top bar's logo leads to it),
    // and the old URL that redirects to the home page.
    static readonly string[] OffNavigation = ["404.md", "index.md", "print.md"];
    static readonly string[] Redirects = ["print.md"];

    // The top bar's link to the repository, the one entry that leaves the site. The top bar must link it exactly
    // once, at its top level, named "GitHub", with no topicHref and no items.
    const string GitHub = "https://github.com/pcshrosbree/Trill";

    // The top bar's API reference. DocFX writes its pages and their toc.yml into obj/api when it builds the site, from
    // the built assembly (the metadata section of docfx.json), so the folder does not exist when this test runs. The
    // top bar must link it exactly once, at its top level, as a folder with no topicHref and no items; check-site.mjs
    // checks that its sidebar lists every page built there.
    const string ApiReference = "../obj/api/";

    // The top bar's entries, in order, each as its name and its href (null for the Concepts menu). Get started comes
    // first. check-site.mjs checks the same order in the built top bar, with each entry's destination.
    static readonly (string Name, string Href)[] TopBar =
        [("Get started", "get-started.md"), ("Operators", "operators/"), ("Concepts", null), ("API reference", ApiReference), ("GitHub", GitHub)];

    sealed class Entry(int column, int line, string name)
    {
        public int Column { get; } = column;
        public int Line { get; } = line;
        public string Name { get; } = name;
        public string? Href, TopicHref;
        public bool HasItems;
        public int Children;
    }

    /// <summary>
    /// Reads one toc.yml into its entries. Each entry starts with a "- name:" line; its href, topicHref and items lines
    /// are indented two columns past its dash, and the entries under its items start at that same column. A line that
    /// belongs to no entry, or repeats a key, is a problem.
    /// </summary>
    static List<Entry> Parse(string file, string label, List<string> problems)
    {
        var entries = new List<Entry>();
        var open = new List<Entry>(); // The entry being read at each depth, outermost first.
        var lines = File.ReadAllLines(file);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var at = $"{label} line {i + 1}";
            if (line.Length == 0) continue;
            if (Name.Match(line) is { Success: true } n)
            {
                var column = n.Groups["indent"].Length;
                while (open.Count > 0 && open[^1].Column > column) open.RemoveAt(open.Count - 1);
                if (open.Count > 0 && open[^1].Column == column) open.RemoveAt(open.Count - 1);
                var parent = open.Count > 0 ? open[^1] : null;
                if (parent is null ? column != 0 : !parent.HasItems || column != parent.Column + 2)
                {
                    problems.Add($"{at}: an entry at column {column} is under no items list");
                    continue;
                }
                if (parent is not null) parent.Children++;
                var entry = new Entry(column, i + 1, n.Groups["name"].Value);
                entries.Add(entry);
                open.Add(entry);
                continue;
            }
            var property = Link.Match(line) is { Success: true } l ? l : Items.Match(line);
            if (!property.Success) { problems.Add($"{at}: unsupported line \"{line}\""); continue; }
            var owner = open.FindLastIndex(e => e.Column + 2 == property.Groups["indent"].Length);
            if (owner < 0) { problems.Add($"{at}: \"{line.Trim()}\" belongs to no entry"); continue; }
            open.RemoveRange(owner + 1, open.Count - owner - 1);
            var o = open[owner];
            var key = property.Groups["key"].Success ? property.Groups["key"].Value : "items";
            var repeated = key switch
            {
                "href" => o.Href is not null,
                "topicHref" => o.TopicHref is not null,
                _ => o.HasItems,
            };
            if (repeated) { problems.Add($"{at}: a second {key} for the entry on line {o.Line}"); continue; }
            if (key == "href") o.Href = property.Groups["value"].Value;
            else if (key == "topicHref") o.TopicHref = property.Groups["value"].Value;
            else o.HasItems = true;
        }
        return entries;
    }

    /// <summary>
    /// The lines of a page's leading front matter: those between a first line "---" and the next line "---". Empty
    /// if the page has none; null if it opens one and never closes it.
    /// </summary>
    static List<string>? FrontMatter(string[] lines)
    {
        if (lines.Length == 0 || lines[0].TrimEnd() != "---") return [];
        var close = Array.FindIndex(lines, 1, l => l.TrimEnd() == "---");
        return close < 0 ? null : lines[1..close].ToList();
    }

    static string Relative(string src, string path) => Path.GetRelativePath(src, path).Replace('\\', '/');

    [TestMethod]
    public void EveryPageIsInTheTocOnceAndEveryEntryExists()
    {
        var src = Src();
        var problems = new List<string>();
        var listed = new List<string>();
        var listedBy = new Dictionary<string, HashSet<string>>(); // toc.yml -> the pages its entries list
        var topics = new List<(string Where, string Page, string Toc)>(); // a folder entry's topicHref, and the toc.yml it opens
        var visited = new HashSet<string>();
        var queue = new Queue<string>([Path.Combine(src, "toc.yml")]);
        var apiEntries = 0;
        var gitHubEntries = 0;
        var topBar = new List<(string Name, string Href)>();
        while (queue.Count > 0)
        {
            var toc = queue.Dequeue();
            var label = Relative(src, toc);
            if (!visited.Add(toc)) { problems.Add($"{label} is opened twice"); continue; }
            var dir = Path.GetDirectoryName(toc)!;
            var here = listedBy[toc] = [];
            foreach (var entry in Parse(toc, label, problems))
            {
                var where = $"{label} line {entry.Line}";
                if (label == "toc.yml" && entry.Column == 0) topBar.Add((entry.Name, entry.Href));
                if (entry.HasItems && entry.Children == 0) problems.Add($"{where}: an items list with no entries");
                if (entry.Href is null)
                {
                    if (!entry.HasItems) problems.Add($"{where}: an entry with no href and no items");
                    if (entry.TopicHref is not null) problems.Add($"{where}: a topicHref without a folder href");
                    continue;
                }
                if (entry.Href == ApiReference)
                {
                    apiEntries++;
                    if (label != "toc.yml" || entry.Column != 0) problems.Add($"{where}: the API reference may be linked only from the top bar's top level");
                    if (entry.TopicHref is not null || entry.HasItems) problems.Add($"{where}: the API reference entry has a topicHref or items");
                    continue;
                }
                if (entry.Href == GitHub)
                {
                    gitHubEntries++;
                    if (label != "toc.yml" || entry.Column != 0) problems.Add($"{where}: GitHub may be linked only from the top bar's top level");
                    if (entry.TopicHref is not null || entry.HasItems) problems.Add($"{where}: the GitHub entry has a topicHref or items");
                    if (entry.Name != "GitHub") problems.Add($"{where}: the GitHub entry is named \"{entry.Name}\", not \"GitHub\"");
                    continue;
                }
                var target = Path.GetFullPath(Path.Combine(dir, entry.Href));
                if (!target.StartsWith(src + Path.DirectorySeparatorChar)) { problems.Add($"{where}: {entry.Href} is outside src/"); continue; }
                if (entry.Href.EndsWith('/'))
                {
                    // A folder entry opens that folder's own toc.yml (its sidebar) and shows its topicHref page.
                    var sub = Path.Combine(target, "toc.yml");
                    if (!File.Exists(sub)) { problems.Add($"{where}: {entry.Href} names no folder with a toc.yml"); continue; }
                    queue.Enqueue(sub);
                    if (entry.TopicHref is null) { problems.Add($"{where}: the folder entry {entry.Href} has no topicHref"); continue; }
                    var page = Path.GetFullPath(Path.Combine(dir, entry.TopicHref));
                    if (!entry.TopicHref.EndsWith(".md") || !File.Exists(page)) problems.Add($"{where}: topicHref {entry.TopicHref} names no page");
                    else topics.Add((where, Relative(src, page), sub));
                    continue;
                }
                if (entry.TopicHref is not null) problems.Add($"{where}: a topicHref without a folder href");
                if (!entry.Href.EndsWith(".md") || !File.Exists(target)) { problems.Add($"{where}: {entry.Href} names no page"); continue; }
                listed.Add(Relative(src, target));
                here.Add(Relative(src, target));
            }
        }
        // The page a folder entry opens must be one its sidebar lists, so the sidebar shows where the reader is.
        foreach (var (where, page, toc) in topics)
            if (listedBy.TryGetValue(toc, out var inSidebar) && !inSidebar.Contains(page))
                problems.Add($"{where}: topicHref {page} is not listed in {Relative(src, toc)}");
        problems.AddRange(Directory.EnumerateFiles(src, "toc.yml", SearchOption.AllDirectories)
            .Where(t => !visited.Contains(t)).Select(t => $"{Relative(src, t)} is not reached from toc.yml"));

        var pages = Directory.EnumerateFiles(src, "*.md", SearchOption.AllDirectories)
            .Select(f => Relative(src, f)).OrderBy(p => p, StringComparer.Ordinal).ToList();
        // Only the old print URL redirects: a redirect_url key in any other page's front matter would turn an article
        // into a redirect. (The site check also refuses a redirect in any other built page.)
        foreach (var page in pages)
        {
            var front = FrontMatter(File.ReadAllLines(Path.Combine(src, page)));
            if (front is null) { problems.Add($"{page} has front matter with no closing ---"); continue; }
            var redirects = front.Any(l => Regex.IsMatch(l, @"^\s*[""']?redirect_url[""']?\s*:"));
            if (redirects != Redirects.Contains(page)) problems.Add(redirects ? $"{page} redirects" : $"{page} does not redirect");
        }
        var articles = pages.Where(p => !OffNavigation.Contains(p)).ToList();
        problems.AddRange(listed.GroupBy(e => e).Where(g => g.Count() > 1).Select(g => $"{g.Key} is in the navigation {g.Count()} times"));
        problems.AddRange(listed.Where(OffNavigation.Contains).Distinct().Select(p => $"{p} is in the navigation but is kept out of it on purpose"));
        problems.AddRange(OffNavigation.Where(p => !pages.Contains(p)).Select(p => $"{p} is missing"));
        problems.AddRange(articles.Where(p => !listed.Contains(p)).Select(p => $"{p} is not in the navigation"));
        if (apiEntries != 1) problems.Add($"the navigation links the API reference {apiEntries} times; want once");
        if (gitHubEntries != 1) problems.Add($"the navigation links GitHub {gitHubEntries} times; want once");
        static string Show(IEnumerable<(string Name, string Href)> bar) => string.Join(", ", bar.Select(e => $"{e.Name} ({e.Href ?? "a menu"})"));
        if (!topBar.SequenceEqual(TopBar)) problems.Add($"the top bar's entries are {Show(topBar)}; want {Show(TopBar)}");
        Assert.AreEqual(0, problems.Count, string.Join("; ", problems));
        Assert.IsTrue(articles.Count > 50, $"only {articles.Count} pages found under {src}");
    }
}
