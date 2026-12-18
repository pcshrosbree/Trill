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
| `Overloads/` | `build.sh` runs this generator in every site build. It writes each operator page's Overloads section to `generated/overloads/<page>.md`. Git ignores these files. DocFX supplies the C# declarations and XML comments. The F# Compiler Service reads the same Release assembly. The generator compares signature metadata and checks the written F# text against an independent rendering of the C# metadata. When it reads a section back, each overload block must close before the next opens, and each must sit under its receiver's heading. The only code blocks allowed are each overload's C# and F# signatures. On the split pages of `Select` and `FollowedByImmediate`, each overload must be on its own page. Across all pages for an operator, each matching public method on `Streamable`, `Properties`, `Window` or `FilteredWindow` must occur exactly once. Other types' methods, including the pattern interfaces' `Detect` methods, are outside its scope. A mismatch fails the build. |
| `template/` | Extends DocFX's modern template and loads the widget on pages with diagrams. When overload signatures are the only code blocks and the browser supports IntersectionObserver, the highlighter loads when a signature enters the viewport or a reader opens an overload. Signatures restored after that wait get a copy control that looks like the template's. Unlike the template's, it stays in the tab order, shows when it has focus, shows at all times on a screen without hover, and copies again if pressed while it shows its tick. Signatures on a page the template highlights at load get the same control. The site remembers the reader's language choice when local storage permits. A `tabs` value in the address other than `csharp` or `fsharp` is dropped before the template reads it. On a focused language tab, Left and Right switch languages. Home selects C# and End selects F#. The top bar's home link, which shows only the lockup, is named "Trill documentation home". Search starts when a reader first uses the box. Readers can type while the index loads. If the worker fails to load or the index takes more than ten seconds, the box asks the reader to reload. Only the search box may have the id `search-query`. Without browser support for workers, the box stays disabled. |
| `docfx.json`, `dotnet-tools.json` | Configures DocFX and pins its version (restored with `dotnet tool restore`). The site build generates the API reference under `api/` from the Release assembly. The top bar links to its first page. |
| `check/` | A page for `check-site.mjs` only, with two diagrams; CI does not publish it. |
| `urls.txt` | The page URLs the site must keep serving: add to it, never remove from it. `UrlInventoryTests` requires it to hold the 62 URLs the mdBook site served, which the test lists itself, and the URL of every page now under `src/`. It cannot tell when a later page's line and the page are deleted together. |
| `build.sh` | Publishes `Marbles`, builds the site into an emptied `_site/` with DocFX, and copies the WebAssembly files next to the widget. It gives `404.html` the site's base, `/Trill/`, because GitHub Pages serves that page at any missing address under the site. |
| `check-site.mjs` | Serves the site under `/Trill/`, as GitHub Pages does. Checks the published URLs, redirects, navigation, diagrams and search in headless Chrome. See the checks below. |

The check requests every URL in `urls.txt`. Each must serve an article except the contents page, `toc.html`, and the two redirects, `index.html` and `print.html`. The top bar must link to each of those articles outside `operators/`, except `404.html`. This includes the first API reference page. Clicking Operators must open a sidebar that links to every operator page. After scrolling, part of each link's box must remain inside the viewport and the clipping boundaries the check supports. The check measures boxes, not pixels, so a positive intersection can be empty padding. It supports overflow clipping and rectangular `inset()` clip paths, and treats any other clip, or a clip combined with a rotation or skew, as hiding the link.

Each diagram must run its query without a console error. Its live output must match the recorded run, and every event glyph must fit inside the diagram. The drag checks cover axis width, label placement, pointer position and changes to Join's output. They check the data and drawing bounds. Other aspects of the drawing still need visual review.

On a cold load of `operators/join.html`, Chrome must start no worker and fetch neither the search worker script nor the index. Only the search box may have the id `search-query`: the check parses every built page to see.

The check opens `equality.html` twice and holds back the search index. In one run it tabs into the box and types "join". In the other it clicks the box, types "join" and presses Enter. It checks the loading message, focus, the query and the results. The keyboard run also searches for "tumbling". Each run must start one worker and fetch the index once.

Two more runs cover a missing worker script and a delayed index. In both, the box must keep the query and ask the reader to reload. After a missing worker script, it must still do so, and say that search failed, 12 seconds after first use. The delayed-index warning must appear within 9 to 12 seconds of first use. When the index arrives, the query must run. At a nested missing address, the 404 page must load its styles and navigation, and a search for "join" must find Join.

The check requests each generated API article and looks for it in the sidebar data and search index. It also checks the top bar's logo in both themes, opening the page in the light theme whatever the browser prefers, the home link's accessible name, the favicon and the page title.

Each operator page must have a generated section. The check compares the overload IDs in the built HTML with those in the generated Markdown, in order. For each overload, the check requires a C# tab and an F# tab, each containing its own generated signature. Sum starts with every overload collapsed. Printing first must restore all signatures as plain code. Opening the first overload must fetch the highlighter once and colour every signature. On a fresh Sum page that has not been printed, each signature must have a copy control that looks like the template's: the same classes, title and icon. Clicking the first C# control must copy its signature. After F# is chosen, clicking the first F# control must copy its signature. With the pointer away from the signatures, Tab from the F# tab must reach that control, which must show and must be a button with an accessible name; Enter must copy the signature, and the control must keep focus. On an emulated touch screen, the control must show without hover or focus. Pressing a control again while it shows its tick must copy its signature again and restart the tick. Publish, which the template highlights at load, must start with `?tabs=%22` in the address, and its signatures' controls must be named buttons that keep focus while they show the tick. Where starts with both overloads open below the first screen. Scrolling a signature into view must fetch the highlighter once and colour all four signatures. If the download fails when an overload out of sight is opened, closing and reopening that overload must download it again and colour every signature. A link to a collapsed overload must open it. At a phone's width of 375 pixels, each description on Detect's page must keep at least 80% of its list's width, and nothing on the page may extend past the right edge.

Choosing F# on Sum must select F# on Where. Choosing C# on Where must select C# on Sum. From an overload's summary, Tab must reach the selected language tab. Left and Right switch languages and wrap at either end. Home selects C# and End selects F#. Home on the first tab and End on the last must leave the scroll position unchanged. The tab handler leaves modified navigation keys to the browser. Tab and Shift+Tab leave the tab list. A keyboard choice must carry to Sum. If storage rejects the tab key, readers must still be able to switch languages without an error.

For each operator name except Where, the first page of search results must list every matching operator page above any API result. Where is an English stop word. The check currently requires DocFX's no-results message and an empty result list for it.

## Build and check

Use the .NET 10 SDK, Node 22 or later, Chrome or Chromium, and GNU `sed` and `grep`. CI installs Node 24. The browser check uses Node's built-in WebSocket client. On macOS, install the GNU tools and put them first on `PATH`. Fetch the `verification-snapshot-2` tag before running DiagramTests.

`build.sh` restores the pinned DocFX tool. Building the Overloads project restores FSharp.Core, the F# Compiler Service and YamlDotNet through NuGet.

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
3. Add or edit the operator page in `src/operators/`. Put `<div class="trill-marbles" data-op="ID"></div>` where the diagram belongs. Include `generated/overloads/<page>.md` between Definition and See also, with a blank line on each side of the include. Add the page to `src/operators/toc.yml`, `src/operators.md` and `urls.txt`. The tests check the diagram identifiers, navigation, URL inventory and placement of the include.
4. If a page claims more than its own diagram shows, such as what a drag will do or how other parameters behave, add a test for that claim to `PageClaimTests`.

The colours are a categorical palette checked for colour-vision deficiency and for contrast against the light and dark surfaces. A diagram never relies on colour alone: every event is labelled and every diagram has a legend.
