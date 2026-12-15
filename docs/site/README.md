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
| `template/` | Additions to DocFX's modern template: they load the widget on pages that have a diagram. |
| `docfx.json`, `dotnet-tools.json` | The DocFX build, and the DocFX version it uses (restored with `dotnet tool restore`). |
| `check/` | A page for `check-site.mjs` only, with two diagrams; CI does not publish it. |
| `urls.txt` | The page URLs the site must keep serving: add to it, never remove from it. `UrlInventoryTests` requires it to hold the 62 URLs the mdBook site served, which the test lists itself, and the URL of every page now under `src/`. It cannot tell when a later page's line and the page are deleted together. |
| `build.sh` | Publishes `Marbles`, builds the site into `_site/` with DocFX, and copies the WebAssembly files next to the widget. It gives `404.html` the site's base, `/Trill/`, because GitHub Pages serves that page at any missing address under the site. |
| `check-site.mjs` | Serves the site under `/Trill/`, as GitHub Pages does. Requests every URL in `urls.txt`: each must serve an article, except DocFX's contents page `toc.html`, and `index.html` and `print.html`, which must redirect where they should. Then opens the introduction, the operator pages, the operator index, the two-diagram test page and the 404 page at a nested missing address in headless Chrome. As the template draws them, the top bar must link to every article outside `operators/`, and the sidebar its Operators link opens must link to every operator page. Each diagram must run its query with no console error, its live output must equal the recorded run, and no event glyph may extend outside its diagram. Two drags check that the axis widens for output, and for a label, past its end; a third must change Join's output. The axis stays fixed during a drag, so a dragged event must stay under the pointer, and no drag may raise a console error. It checks the data and the bounds of what is drawn, not whether the drawing is otherwise right. |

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
