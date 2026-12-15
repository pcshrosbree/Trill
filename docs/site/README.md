# Operator reference with diagrams

The source of the operator reference published on this fork's GitHub Pages. It has a page per operator and an interactive diagram on each operator page, in the manner of [RxMarbles](https://rxmarbles.com/). Every diagram is computed by Trill: the page first draws a recorded run, then loads Trill into the browser (row mode, under .NET WebAssembly) and re-runs the query whenever an input is dragged.

The documentation, its build and its tests live under `docs/site/`, and its workflow is `.github/workflows/pages.yml`. None of it is under `Sources/`, so that commits there stay easy to offer upstream.

## Layout

| Path | What it is |
|---|---|
| `Catalog/` | The diagrams: each entry's inputs and query. The code a page shows is captured from the query lambda by `[CallerArgumentExpression]`, so it is the code that runs. |
| `Marbles/` | The browser host: Trill under .NET WebAssembly, exposing one `[JSExport]` call. Trims the assemblies marked trimmable (the framework and System.Reactive) but keeps Trill whole, and lazy-loads Roslyn, since row mode never invokes Roslyn. |
| `DiagramTests/` | Checks that `src/marbles/catalog.json`, the recorded runs the pages draw first, equals a fresh native run, and that the check can fail. |
| `src/` | The pages, built by [DocFX](https://dotnet.github.io/docfx/). `src/toc.yml` is the top bar and `src/operators/toc.yml` the operators' sidebar. `src/marbles/` holds the widget script, its stylesheet and `catalog.json`. |
| `template/` | Extends DocFX's modern template and loads the widget on pages with diagrams. Search starts when a reader first uses the box. Readers can type while the index loads. If the worker fails to load or the index takes more than ten seconds, the box asks the reader to reload. Only the search box may have the id `search-query`. Without browser support for workers, the box stays disabled. |
| `docfx.json`, `dotnet-tools.json` | The DocFX build, and the DocFX version it uses (restored with `dotnet tool restore`). |
| `check/` | A page for `check-site.mjs` only, with two diagrams; CI does not publish it. |
| `urls.txt` | The page URLs the site must keep serving: add to it, never remove from it. `UrlInventoryTests` requires it to hold the 62 URLs the mdBook site served, which the test lists itself, and the URL of every page now under `src/`. It cannot tell when a later page's line and the page are deleted together. |
| `build.sh` | Publishes `Marbles`, builds the site into `_site/` with DocFX, and copies the WebAssembly files next to the widget. It gives `404.html` the site's base, `/Trill/`, because GitHub Pages serves that page at any missing address under the site. |
| `check-site.mjs` | Serves the site under `/Trill/`, as GitHub Pages does. Checks the published URLs, redirects, navigation, diagrams and search in headless Chrome. See the checks below. |

The check requests every URL in `urls.txt`. Each must serve an article except the contents page, `toc.html`, and the two redirects, `index.html` and `print.html`. The top bar must link to every article outside `operators/`. Clicking Operators must open a sidebar that links to every operator page. After scrolling, part of each link's box must remain inside the viewport and the clipping boundaries the check supports. The check measures boxes, not pixels, so a positive intersection can be empty padding. It supports overflow clipping and rectangular `inset()` clip paths, and treats any other clip, or a clip combined with a rotation or skew, as hiding the link.

Each diagram must run its query without a console error. Its live output must match the recorded run, and every event glyph must fit inside the diagram. The drag checks cover axis width, label placement, pointer position and changes to Join's output. They check the data and drawing bounds. Other aspects of the drawing still need visual review.

On a cold load of `operators/join.html`, Chrome must start no worker and fetch neither the search worker script nor the index. Only the search box may have the id `search-query`: the check parses every built page to see.

The check opens `equality.html` twice and holds back the search index. In one run it tabs into the box and types "join". In the other it clicks the box, types "join" and presses Enter. It checks the loading message, focus, the query and the results. The keyboard run also searches for "tumbling". Each run must start one worker and fetch the index once.

Two more runs cover a missing worker script and a delayed index. In both, the box must keep the query and ask the reader to reload. After a missing worker script, it must still do so, and say that search failed, 12 seconds after first use. The delayed-index warning must appear within 9 to 12 seconds of first use. When the index arrives, the query must run. At a nested missing address, the 404 page must load its styles and navigation, and a search for "join" must find Join.

## Build and check

Prerequisites: the .NET 10 SDK, Node 22 or later, Chrome or Chromium, and GNU `sed` and `grep` (as on Linux; on macOS, install them and put them first on `PATH`). `build.sh` restores DocFX itself.

```bash
dotnet build docs/site/DiagramTests/DiagramTests.csproj -c Release
dotnet docs/site/DiagramTests/bin/Release/net10.0/DiagramTests.dll
bash docs/site/build.sh
node docs/site/check-site.mjs docs/site/_site chromium
```

Run the test executable directly rather than through `dotnet test`. `DiagramTests` uses Microsoft.Testing.Platform, and `dotnet test` needs an SDK opt-in for that, which the repository's VSTest-based tests do not use.

## Adding or changing a diagram

1. Add or change an entry in `Catalog/Operators.cs`. Choose inputs that show the operator's behaviour at a glance.
2. Regenerate the recorded runs by running the test executable with the environment variable `TRILL_DOCS_UPDATE=1`. That run rewrites `src/marbles/catalog.json` and fails on purpose. Review the diff, then run the tests again without the variable.
3. Add or edit the page in `src/operators/`, with `<div class="trill-marbles" data-op="ID"></div>` where the diagram goes, list it in `src/operators/toc.yml` under its category and in `src/operators.md`, and add its URL to `urls.txt`. Tests check that the pages and the catalogue name the same diagrams, that each page appears once in the navigation, and that `urls.txt` lists it.
4. If a page claims more than its own diagram shows, such as what a drag will do or how other parameters behave, add a test for that claim to `PageClaimTests`.

The colours are a categorical palette checked for colour-vision deficiency and for contrast against the light and dark surfaces. A diagram never relies on colour alone: every event is labelled and every diagram has a legend.
