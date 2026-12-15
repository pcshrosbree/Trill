#!/usr/bin/env bash
# Build the documentation site into docs/site/_site/ with DocFX.
#
#   1. Publish the browser host (Trill under .NET WASM) to obj/marbles-publish.
#   2. Build the site with DocFX (pinned in dotnet-tools.json).
#   3. Copy the published _framework/ next to the widget script in the site.
#   4. Remove the template's source maps, which no page loads.
#   5. Make the 404 page's links work at any address under the site's base, /Trill/.
#
# Run docs/site/DiagramTests first: it checks that src/marbles/catalog.json,
# which the pages draw before Trill loads, matches the engine.
# _site/check/ holds a page for check-site.mjs only; CI removes it before publishing.
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

# A reused publish folder keeps older fingerprinted copies of each assembly; start clean so _site holds one.
rm -rf "$here/obj/marbles-publish"
dotnet publish "$here/Marbles/Marbles.csproj" -c Release -o "$here/obj/marbles-publish" --disable-build-servers -nodeReuse:false
(cd "$here" && dotnet tool restore && dotnet docfx docfx.json --warningsAsErrors)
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
echo "Built $here/_site"
