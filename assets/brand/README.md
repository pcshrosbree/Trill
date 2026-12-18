# Trill logo usage: written guide

Trill’s windowed-events symbol uses brackets to frame three event bars. Use the **horizontal lockup** when the name needs to be visible, such as in a documentation header or banner. Use the **standalone square symbol** in compact spaces such as favicons and avatars.

## Clear space and minimum size

- **Clear space:** Leave at least one-quarter of the square symbol’s width on every side of the symbol or the full lockup. Measure from the edge of the asset, not from the blue bars. A 64 px symbol needs 16 px of clear space on each side. Keep text, graphics, and container edges outside that space.
- **Standalone symbol:** Use at 16 × 16 px or larger.
- **Horizontal lockup:** Use at 24 px high or larger (68 px wide at the minimum). If the lockup won’t fit and the name is already visible nearby, use the standalone symbol instead.
- **Horizontal lockup on a plate:** Use at 36 px high or larger (80 px wide at the minimum) so the lockup inside is at least 24 px high.

## Choose the right colour version

- **Full colour** is the default for documentation, websites, and slides. On light backgrounds, use Ink with Stream Blue. On dark backgrounds, use Warm Paper with Light Stream Blue.
- **One colour** is for single-ink printing or other colour-limited uses. Use Ink on light backgrounds and Warm Paper on dark backgrounds.
- **Reversed** is for a solid, contrasting area when the background is too busy for the logo to sit directly on it. Use the Warm Paper mark on an Ink plate, or the Ink mark on a Warm Paper plate. Keep the minimum clear space inside the plate. For `lockup-reversed-*` and `square-symbol-reversed-*`, supply the plate yourself. Use `reversed-light` (Warm Paper) on Ink and `reversed-dark` (Ink) on Warm Paper. The reversed 128 × 128 symbol and banner already sit on Ink.
- **On a plate:** Use the lockup on a plate where the page’s background cannot be known, such as a README that GitHub shows in light and dark themes.

Palette: Ink **#181D25** · Stream Blue **#2A78D6** · Light Stream Blue **#79B7FF** · Warm Paper **#FAF8F2**.

## Keep the original artwork intact

Scale the logo uniformly. Don’t stretch, squash, or retype the wordmark, or change the gap between the symbol and the wordmark. The approved wordmark uses IBM Plex Sans SemiBold. If the mark is hard to see, change the background or switch to the approved higher-contrast version rather than recolouring it.

## Pick an export

- **SVG:** Use for scalable symbols and lockups.
- **PNG, 128 × 128:** Use the square symbol for avatars or other square placements.
- **PNG, 1280 × 640:** Use the horizontal banner for a 2:1 placement, such as a link preview.
- The **16, 24, 32, and 48 px** PNGs are for small square placements. In Figma, select the approved asset and use **Design → Export**. Export PNGs at **1×** to keep their exact dimensions.

## Reference sheets

![Logo usage guide: clear space, minimum sizes and colour versions](logo-usage-guide.png)

![Logo dos and don'ts: clear space, contrast and proportions](logo-dos-and-donts.png)

## Files

In the file names, `dark` and `light` name the background an asset is for, and the style is `full-colour`, `one-colour` or `reversed`. In `reversed` names, `dark` and `light` name the mark’s colour instead: `reversed-dark` is the Ink mark, for a Warm Paper plate.

| Asset | Files |
|---|---|
| Horizontal lockup | `lockup-<style>-<dark or light>.svg` |
| Horizontal lockup, full colour, on a plate | `lockup-plated-<dark or light>.svg` |
| Square symbol | `square-symbol-<style>-<dark or light>.svg` and `.png` |
| Symbol at 16, 24, 32 and 48 px | `symbol-<size>px-<dark or light>.svg` and `.png` |
| Symbol, 128 × 128 PNG | `symbol-<style>-128x128.png` |
| Banner, 1280 × 640 PNG | `banner-<style>-1280x640.png` |
| Sheets | `brand-sheet.png`, `symbols-and-banners-sheet.png`, `logo-usage-guide.png`, `logo-dos-and-donts.png` |

## Copyright and licence

The Trill logo and the other images in this folder are copyright © 2026 Peter Shrosbree. All rights reserved. The MIT licence in the repository's LICENSE file covers the code and its documentation. It does not cover these images.

You may use the images unchanged, as this guide describes, to refer to this project. Please ask before any other use.

This section is about the artwork only. It makes no claim to the name "Trill".
