using System.Runtime.CompilerServices;

namespace TrillDocs.Tests;

/// <summary>
/// urls.txt lists the URLs check-site.mjs requires the built site to serve. It must keep every URL the mdBook site
/// served (listed here, so that removing one also means editing this test), and it must list the URL of every page now
/// under src/, so that a new page joins it. A later page's URL is protected only while its page exists: deleting the
/// page and its line together passes.
/// </summary>
[TestClass]
public sealed class UrlInventoryTests
{
    static string Site([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, ".."));

    /// <summary>Every .html page the mdBook build of master 6be6ea48 produced, outside marbles/_framework.</summary>
    static readonly string[] MdBookUrls =
    [
        "404.html",
        "equality.html",
        "index.html",
        "introduction.html",
        "lambdas.html",
        "operators.html",
        "operators/aggregate.html",
        "operators/alter-event-duration.html",
        "operators/alter-event-lifetime.html",
        "operators/average.html",
        "operators/cache.html",
        "operators/chop.html",
        "operators/clip-event-duration.html",
        "operators/consecutive-pairs.html",
        "operators/count.html",
        "operators/define-pattern.html",
        "operators/detect.html",
        "operators/distinct.html",
        "operators/extend-lifetime.html",
        "operators/followed-by-immediate-two-streams.html",
        "operators/followed-by-immediate.html",
        "operators/full-outer-join.html",
        "operators/get-properties.html",
        "operators/group-aggregate.html",
        "operators/group-apply.html",
        "operators/hopping-window.html",
        "operators/join.html",
        "operators/left-outer-join.html",
        "operators/map.html",
        "operators/max.html",
        "operators/min.html",
        "operators/multicast.html",
        "operators/percentile-continuous.html",
        "operators/pivot.html",
        "operators/point-at-end.html",
        "operators/progressive-quantize-lifetime.html",
        "operators/publish.html",
        "operators/quantize-lifetime.html",
        "operators/reduce.html",
        "operators/repetitive-hopping-window.html",
        "operators/select-by-key.html",
        "operators/select-many-by-key.html",
        "operators/select-many.html",
        "operators/select-start-time.html",
        "operators/select.html",
        "operators/session-timeout-window.html",
        "operators/sessionize.html",
        "operators/set-properties.html",
        "operators/set-property.html",
        "operators/shift-event-lifetime.html",
        "operators/stitch.html",
        "operators/sum.html",
        "operators/top-k.html",
        "operators/tumbling-window.html",
        "operators/union.html",
        "operators/unpivot.html",
        "operators/where-not-exists.html",
        "operators/where.html",
        "print.html",
        "row-mode.html",
        "scheduler.html",
        "toc.html",
    ];

    [TestMethod]
    public void UrlsTxtKeepsEveryServedUrlAndListsEveryPage()
    {
        var site = Site();
        var listed = File.ReadAllLines(Path.Combine(site, "urls.txt")).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        var src = Path.Combine(site, "src");
        var pages = Directory.EnumerateFiles(src, "*.md", SearchOption.AllDirectories)
            .Select(f => Path.ChangeExtension(Path.GetRelativePath(src, f), ".html").Replace('\\', '/'));
        var problems = new List<string>();
        problems.AddRange(MdBookUrls.Where(u => !listed.Contains(u)).Select(u => $"{u} (an mdBook URL) is missing from urls.txt"));
        problems.AddRange(pages.Where(p => !listed.Contains(p)).Select(p => $"{p} (a page under src/) is missing from urls.txt"));
        problems.AddRange(listed.GroupBy(u => u).Where(g => g.Count() > 1).Select(g => $"{g.Key} is in urls.txt {g.Count()} times"));
        Assert.AreEqual(0, problems.Count, string.Join("; ", problems));
    }
}
