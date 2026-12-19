#!/usr/bin/env bash
# Build the documentation site into docs/site/_site/ with DocFX.
#
#   1. Publish the browser host (Trill under .NET WASM) to obj/marbles-publish.
#      This also builds Trill in Release, with its XML documentation file, into bin/Release/net10.0.
#   2. Write DocFX's metadata for that build into obj/api (the metadata section of docfx.json),
#      with DocFX pinned in dotnet-tools.json. The API reference is built from it.
#   3. Generate each operator page's Overloads section from the same build, into generated/overloads,
#      with Overloads/. It fails if any F# signature disagrees with its C# declaration.
#   4. Check that template/layout/_master.tmpl is still the pinned DocFX's layout, apart from the site's lines, and
#      build the site with DocFX.
#   5. Copy the published _framework/ next to the widget script in the site.
#   6. Remove the template's source maps, which no page loads.
#   7. Make the 404 page's links work at any address under the site's base, /Trill/.
#   8. Drop the 404 page and the check-only page, and every entry's lastmod date, from the sitemap.
#   9. Check that the template still loads its highlighter from the file main.js names.
#
# Run docs/site/DiagramTests first: it checks that src/marbles/catalog.json,
# which the pages draw before Trill loads, matches the engine.
# _site/check/ holds a page for check-site.mjs only; CI removes it before publishing.
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

# A reused publish folder keeps older fingerprinted copies of each assembly; start clean so _site holds one.
rm -rf "$here/obj/marbles-publish"
dotnet publish "$here/Marbles/Marbles.csproj" -c Release -o "$here/obj/marbles-publish" --disable-build-servers -nodeReuse:false
# Start the API metadata, the Overloads sections and the site clean too, so that nothing removed leaves a page behind.
rm -rf "$here/obj/api" "$here/generated" "$here/_site"
(cd "$here" && dotnet tool restore && dotnet docfx metadata docfx.json --warningsAsErrors)
dotnet build "$here/Overloads/Overloads.fsproj" -c Release --disable-build-servers -nodeReuse:false
dotnet "$here/Overloads/bin/Release/net10.0/Overloads.dll" "$here" "$here/obj/api" \
  "$here/../../bin/Release/net10.0/Microsoft.StreamProcessing.dll" "$here/generated/overloads"
# template/layout/_master.tmpl is the pinned DocFX's own layout with the site's lines added, each ending {{!trill}}.
# Without those lines it must still be DocFX's, so that a new DocFX version cannot be built with an old copy of its layout.
docfx_version="$(grep -o -E '"version": "[0-9][0-9.]*"' "$here/dotnet-tools.json" | grep -o -E '[0-9][0-9.]*')"
# The restore above used NuGet's global-packages folder: NUGET_PACKAGES, else a NuGet.Config's globalPackagesFolder,
# else ~/.nuget/packages. Ask NuGet for it, from here, so the same configuration files apply.
if ! nuget_packages="$(cd "$here" && dotnet nuget locals global-packages --list | sed -n -e 's/^global-packages: //p')" \
    || [ -z "$nuget_packages" ]; then
  echo "build.sh: could not read NuGet's global-packages folder from dotnet nuget locals global-packages --list" >&2
  exit 1
fi
docfx_master="${nuget_packages%/}/docfx/$docfx_version/templates/modern/layout/_master.tmpl"
if ! grep -v -F '{{!trill}}' "$here/template/layout/_master.tmpl" | cmp -s - "$docfx_master"; then
  echo "build.sh: template/layout/_master.tmpl without its {{!trill}} lines is not DocFX $docfx_version's $docfx_master" >&2
  exit 1
fi
(cd "$here" && dotnet docfx build docfx.json --warningsAsErrors)
rm -rf "$here/_site/marbles/_framework"
cp -r "$here/obj/marbles-publish/wwwroot/_framework" "$here/_site/marbles/_framework"
find "$here/_site/public" -name '*.map' -delete

# GitHub Pages answers every missing address under the site, such as /Trill/operators/missing.html, with 404.html,
# so that page's links must not depend on the address. A base fixes the page's own links; the template's script
# resolves the two contents paths against the address itself, so those become absolute.
site_base=/Trill/
sed -i -e "s|^\( *\)<head>\$|&\n\1  <base href=\"$site_base\">|" \
  -e "s#<meta name=\"docfx:\(navrel\|tocrel\)\" content=\"toc.html\">#<meta name=\"docfx:\1\" content=\"${site_base}toc.html\">#g" \
  "$here/_site/404.html"
for want in "<base href=\"$site_base\">" "<meta name=\"docfx:navrel\" content=\"${site_base}toc.html\">" \
    "<meta name=\"docfx:tocrel\" content=\"${site_base}toc.html\">"; do
  # grep -o prints each occurrence on its own line, so two on one line count as two.
  # Compared as a number: some wc implementations pad the count with spaces.
  if [ "$(grep -o -F -e "$want" "$here/_site/404.html" | wc -l)" -ne 1 ]; then
    echo "build.sh: the template's 404 page changed; could not write $want into it once" >&2
    exit 1
  fi
done

# DocFX's sitemap lists every built article. Drop the 404 page and the check-only pages, which CI does not publish.
# Each entry is a <url> block of lines, with its address on the line after <url>. Exactly the entries matched must go:
# grep -c exits 1 when it counts nothing, so its count is kept either way.
loc_skip="<loc>https\?://[^/<]*${site_base}\(404\.html\|check/[^<]*\)</loc>"
urls_before="$(grep -c -e '^ *<url>$' "$here/_site/sitemap.xml" || true)"
urls_skipped="$(grep -c -e "${loc_skip}" "$here/_site/sitemap.xml" || true)"
sed -i -e "/^ *<url>\$/{N;\\%${loc_skip}\$%{:a;N;\\%</url>\$%!ba;d}}" "$here/_site/sitemap.xml"
urls_after="$(grep -c -e '^ *<url>$' "$here/_site/sitemap.xml" || true)"
if [ "$urls_after" -ne $((urls_before - urls_skipped)) ] || grep -q -e "${loc_skip}" "$here/_site/sitemap.xml" \
    || ! grep -q -F "<loc>" "$here/_site/sitemap.xml"; then
  echo "build.sh: the sitemap's format changed; could not drop the 404 and check-only pages from it" \
    "($urls_before entries, $urls_skipped to drop, $urls_after left)" >&2
  exit 1
fi
# DocFX stamps every entry with the build's time, on a 12-hour clock, so the date is both wrong and the same for every
# page. lastmod is optional in the sitemap protocol: drop it.
sed -i -e '/^ *<lastmod>[^<]*<\/lastmod>$/d' "$here/_site/sitemap.xml"
if grep -q -F "<lastmod" "$here/_site/sitemap.xml"; then
  echo "build.sh: the sitemap's format changed; could not drop its lastmod dates" >&2
  exit 1
fi

# main.js loads the template's highlighter itself, by file name, when a reader first opens an overload. A new DocFX
# version can rename that file: fail here rather than leave the signatures uncoloured.
if ! highlighter="$(grep -o -E "const highlighter = '\./[A-Za-z0-9_.-]+\.js'" "$here/template/public/main.js" | grep -o -E "[A-Za-z0-9_.-]+\.js")"; then
  echo "build.sh: could not read the highlighter's file name from template/public/main.js; want a line const highlighter = './NAME.js'" >&2
  exit 1
fi
if ! grep -q -F "import(\"./$highlighter\")" "$here/_site/public/docfx.min.js" || [ ! -f "$here/_site/public/$highlighter" ]; then
  echo "build.sh: the template no longer loads its highlighter from $highlighter; update the name in template/public/main.js" >&2
  exit 1
fi
echo "Built $here/_site"
