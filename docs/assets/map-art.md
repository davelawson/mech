# Map art

Offline asset preparation and provenance.

## Inner Sphere map

- Original reference: a 7000 × 6000 JPEG rendering of the one-page official PDF. This superseded JPEG was removed; `docs/sources/inner-sphere-3025.pdf` remains the input to the active starscape renderer.

- Source: [Inner Sphere at War: 3025](https://battletech.com/wp-content/uploads/sites/6/2025/03/BattleTech-Inner-Spher-at-War-3025.pdf), linked from the [official BattleTech downloads page](https://battletech.com/downloads/).

- Retrieved October 24, 2026. The original copyright and attribution remain visible in the image; the map screen also links to the original PDF.

- Third-party BattleTech map artwork retains its original rights; this project does not assert ownership or a new license over it. Download availability does not establish a redistribution license.

- Godot imports the active chart losslessly with mipmaps for smooth downscaling, without reducing its source resolution. The complete chart is retained, including title, legend, and copyright notice. It is a reference image rather than the future playable system/route dataset.

To render the original PDF for comparison with Poppler, keep the temporary reference outside the runtime assets:

```sh
mkdir -p TestResults
pdftoppm -singlefile -jpeg -jpegopt quality=94 -scale-to 7000 docs/sources/inner-sphere-3025.pdf TestResults/inner-sphere-3025-reference
```

## Starscape edit (October 25, 2026)

The active shared chart is `Assets/inner-sphere-3025-starscape.jpg` (7000 × 6000). It removes the printed grid cell outlines, 2,256 coordinate numbers (including the legend example), the legend's grid cell symbol, and its interstellar grid scale explanation. A static near-black navy background carries 1,100 faint decorative stars, smaller and dimmer than named systems. Muted faction fills, lighter borders, labels and compass details retain the original map geometry and lettering. The office wall and opened chart share the new texture, with lossless Godot import and mipmaps.

The final artwork is rendered from the original vector PDF, pinned in `docs/sources/inner-sphere-3025.pdf` with SHA-256 `40966bc3a317e7c7cc071b4c34ed6638a78eac8a659b237ef110393deaedb238`. This allows clean removal of the grid and coordinate forms without reconstructing any systems or labels. The source's capital symbols, title, compass, distance scale, remaining legend, logo and attribution are retained. Poppler text-and-position comparison confirmed that all 2,528 remaining words have exactly their original text and coordinates; the only omitted words are the grid coordinates and six words in the removed explanation.

Regenerate offline from the pinned source with Node.js and Poppler installed:

```sh
node scripts/render-star-map.cjs
```

The script checks the source hash, removes the original grid forms, adjusts vector colors, and adds fixed-seed background stars before rendering the JPEG at its original resolution. Its intermediate PDF is saved under ignored `TestResults/star-map-work/`.

A built-in `image_gen.imagegen` edit was tried first. The full-resolution input was rejected; a smaller reference generated an edit that altered names and positions, so that generated output is **not used by the game**. The final asset uses the original vector drawing commands instead. The attempted prompt asked for the printed grid, its coordinate numbers and its legend entry to be removed, a near-black navy starscape with subdued faction fills, and exact preservation of every system, name, border, legend and attribution, with no grid lines anywhere.
