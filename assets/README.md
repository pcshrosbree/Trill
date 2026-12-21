> **TL;DR:** The logos, icons and images of this maintained fork of Trill, under the repository's MIT licence. Pick a file from the table below. On a dark background, use the `-dark` file, or the `-mono-white` file for one colour. The artwork is the maintainer's own and is not a Microsoft mark.

# Brand assets

This folder holds the fork's logos, icons, banners, social images and slide backgrounds, and the rules the project follows when it uses them. Every image comes as SVG. Outside `source/`, each drawing also comes as PNG; the PNG of `icon/favicon.svg` is `icon/favicon-48.png`. The brand sheet is also available as PDF and the favicons as ICO.

**Licence.** The images in this folder are the maintainer's own work, copyright © 2026 Peter Shrosbree. They are under the repository's MIT licence, like the code (see `LICENSE` at the repository's root). The rules below describe how the project uses its own mark. The licence does not oblige you to follow them; following them keeps the logo recognisable.

**The name.** "Trill" is the name of Microsoft's project, and this repository is a maintained fork of it. The licence grants no right in the name "Trill" or in any Microsoft trademark, and this project claims none. The artwork is not Microsoft's and uses nothing of Microsoft's.

**Inside this repository the artwork is used as it is.** Please do not edit, recolour or re-export these files in a pull request. If you need a size or a variant that is not here, open an issue.

## How the project identifies itself

- **The symbol is the project's mark:** two square brackets framing three event bars. Use it alone for icons and avatars.
- **The word "Trill" does not stand alone as this project's identity.** Wherever a lockup stands for the project, say nearby that this is a maintained fork and is not affiliated with Microsoft, as the repository's README does. The README banner, the GitHub social preview, the link card and the Open Graph image carry the line "Maintained fork" for that reason. The social header and the LinkedIn cover omit that line. In the accompanying profile, say that this is a maintained fork and is not affiliated with Microsoft.
- **Nothing is borrowed from Microsoft:** not its logo, its colours or its typeface. The word "Microsoft" appears in no artwork.

## Which file to use

| For | Use | Where |
|---|---|---|
| A landing page or a presentation cover, with room for the tagline | The horizontal lockup with the tagline (370 x 100). It is larger than the lockup without the tagline (216 x 76), so do not swap one for the other in a fixed-size slot | `logo/trill-lockup-horizontal-tagline…` |
| A logo for a documentation header | The horizontal lockup: the symbol with the name beside it. Prefer SVG. Where SVG is not accepted, use `trill-lockup-horizontal@2x.png` or its dark variant | `logo/trill-lockup-horizontal…` |
| A page whose background cannot be known, such as a README that GitHub shows in light and dark themes | The lockup on a plate (140 x 63), which carries its own background | `logo/trill-lockup-horizontal-plated…` |
| A narrow or portrait space | The stacked lockup: the symbol above the name. Switch to it rather than squeezing the horizontal one | `logo/trill-lockup-stacked…` |
| The name alone, beside the symbol or the project's description | The wordmark. Use the artwork; do not retype the name as a logo | `logo/trill-wordmark…` |
| The symbol alone in a document or page | The symbol, at 1x or 2x | `logo/trill-symbol…` |
| The symbol alone at 32 px or smaller, without a tile | The simple symbol: the symbol as drawn in the 32 px icon, without its tile, on a transparent background. SVG, and PNG at 16, 32, 48 and 96 px, in the usual, `-dark`, `-mono-ink` and `-mono-white` versions | `logo/trill-symbol-simple…` |
| A website's favicon | Choose `favicon.ico` for a Warm Paper tile or `favicon-dark.ico` for an Ink tile, and serve the chosen file as `/favicon.ico`. Each contains the 16, 32 and 48 px PNGs beside it. A site that serves an SVG favicon can use `favicon.svg`, the same drawing as the 48 px favicon | `icon/favicon.ico`, `icon/favicon-dark.ico` or `icon/favicon.svg` |
| An app or package icon, an avatar | The size you need: the 16 to 512 px icons, the 1024 px profile picture, the 48 px favicon PNG or the 180 px Apple touch icon. Keep icons free of words | `icon/` |
| A web app icon that the system may crop | The full-bleed 512 x 512 maskable PNG. Do not crop it or enlarge the mark inside it | `icon/trill-maskable-512…` |
| A full-width banner for a README | The 1280 x 640 banner | `readme/` |
| A repository or documentation link preview | The 1280 x 640 GitHub preview PNG or the 1200 x 630 Open Graph PNG | `social/` |
| A social profile | The 1500 x 500 header or the 1128 x 191 LinkedIn cover | `social/` |
| A presentation | The 1920 x 1080 title background for the first slide, and the content background for the others | `slides/` |
| A one-page reference | The brand sheet, which shows the marks, palette and type together | `brand/` |
| Making a new size or format for use outside this repository | The master drawings of the symbol | `source/` |

When a lockup carries the tagline, the wording stays: **Stream queries over time**

## Light or dark background

- **On a light background,** use the file without `-dark`: Ink brackets and lettering, with Stream Blue bars.
- **On a dark background,** use the `-dark` file: Warm Paper brackets and lettering, with Light Stream Blue bars. Never put the Ink wordmark on a dark background.
- **In one colour,** for print or wherever colour is not available, use a `-mono-ink` file on a light background or a `-mono-white` file on a dark one. The `-mono-white` files are Warm Paper, not pure white. Do not recolour the two-colour artwork yourself. The horizontal lockup, the horizontal lockup with the tagline, the stacked lockup, the symbol and the simple symbol each come in `-mono-ink` and `-mono-white` versions in `logo/`; the lockup on a plate does not. The symbol's one-colour SVG masters are in `source/`. The wordmark is one colour already: Ink in `trill-wordmark`, Warm Paper in `trill-wordmark-dark`.
- **Over a photograph or a pattern,** use the lockup on a plate, or put the logo on a solid Ink or Warm Paper tile with clear space inside the tile as well as around it.

## Clear space and small sizes

Leave at least one-quarter of the symbol's width on every side of the symbol or of a lockup. Measure from the outer edge of the visible artwork, tagline included. A 64 px symbol needs 16 px of clear space on each side. Keep text, other marks, borders and crop edges out of that space. Scale the artwork in proportion.

- **Symbol alone:** 16 x 16 px or larger.
- **Horizontal lockup:** 24 px high or larger. If it will not fit and the name is already visible nearby, use the symbol alone.
- **Lockup on a plate:** 36 px high or larger, so that the lockup inside is at least 24 px high.
- **Lockup with the tagline:** if the tagline becomes hard to read, use the lockup without it; do not shrink it further.

## Palette

| Name | Hex | Role |
|---|---|---|
| Ink | `#181D25` | Brackets and lettering on light backgrounds; dark surfaces |
| Stream Blue | `#2A78D6` | The event bars on light backgrounds |
| Light Stream Blue | `#79B7FF` | The event bars on dark backgrounds |
| Warm Paper | `#FAF8F2` | Light surfaces; brackets and lettering on dark backgrounds |

There is no pure white and no black in the artwork.

## Type

The wordmark is set in **IBM Plex Sans SemiBold** and the tagline in **IBM Plex Sans Medium**. Use the lockup files; do not rebuild the wordmark or the tagline from live type.

## What not to do

- Do not stretch, squash or rotate the symbol or a lockup, or change the space between the symbol and the name.
- Do not add gradients, outlines, shadows or other effects. The artwork is flat.
- Do not combine or swap parts to make a new logo. Use the files here in their light, dark or one-colour forms.
- Do not place the artwork so that it suggests that Microsoft maintains, sponsors or endorses this fork.

## Before you publish

Check that:

- the variant suits the background;
- the artwork keeps its proportions and clear space;
- the logo is readable at its final size;
- the exported dimensions are still right after any platform crop, and the crop leaves the important content visible.

For an Open Graph image, keep what matters inside the centred 1200 x 600 area.

## File names

Every file name starts `trill-`, except the favicons (`favicon…`) and the Apple touch icon (`apple-touch-icon-…`), which are named for their use. Where a name carries a size, such as `-512` or `-1280x640`, that is the PNG's size in pixels. A name ending `@2x.png` is a PNG of the same-named SVG rendered at twice that SVG's size, for high-density screens. The suffix `-dark` marks artwork for a dark background or an icon on an Ink tile. One-colour versions of two-colour artwork use `-mono-ink` and `-mono-white` instead, never `-dark`.

`source/` holds six SVG masters of the symbol, each 512 x 512:

- `trill-symbol.svg`: two colours, transparent background
- `trill-symbol-tight.svg`: the same drawing, cropped close
- `trill-icon.svg`: on a Warm Paper tile
- `trill-icon-dark.svg`: on an Ink tile
- `trill-symbol-mono-ink.svg`: Ink only
- `trill-symbol-mono-white.svg`: Warm Paper only
