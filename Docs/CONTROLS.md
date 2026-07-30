# Runtime controls

## View navigation

| Input | Action |
| --- | --- |
| Hold left mouse button and drag | Change right ascension and declination |
| Mouse wheel | Narrow or widen the field of view |
| Left/right arrow keys | Change right ascension |
| Up/down arrow keys | Change declination |
| `F2` | Show or hide the StarSky control panel |
| `Alt+Enter` | Toggle the packaged Windows Player between windowed and fullscreen modes |

Mouse navigation is suspended while the pointer is over the control panel so that sliders and buttons can be used without moving the sky view.

Packaged Windows players default to a resizable 1600×900 window on first launch. The panel can be moved from its title bar and resized from its lower-right corner. `Reset panel size` restores the recommended 420×720 size. Use `-starsky-reset-display` to restore the release display defaults if an older build left a fullscreen or low-resolution preference behind.

## Control-panel groups

### View navigation

Adjust the field of view and use camera input to change right ascension and declination. The scene defaults to a fisheye projection; projection and roll remain scene/Inspector configuration rather than runtime-panel parameters.

### Visible depth

- **Perceptual Auto** derives the limiting magnitude from field of view and adaptation settings.
- **Manual Cap** applies the lower of the requested cap, perceptual limit, and loaded catalog limit.
- **Target Depth** requests the selected magnitude directly, limited by the loaded catalog range.

`maxLoadedMagnitude` remains the hard upper bound for catalog indexing and runtime loading.

### Star appearance

The bounded mode provides stable screen-space radii with configurable bright and faint limits. The legacy mode retains the derived RCMag radius behavior for comparison. Point scale, deep-field adaptation, luminance hierarchy, and target-depth floors control the visual balance of bright and faint stars.

### Background

The Milky Way pass and unresolved-star radiance pass can be enabled independently. Their intensity, saturation, tint, and field-of-view transitions affect background rendering without replacing catalog point data outside the configured blend. **Background rendering** selects either the exact legacy Fullscreen inverse-projection path or the faster Tessellated path. The tessellated setting is serialized internally as `CubeFaces` for compatibility. **Projection grid rows** controls vertical grid density, with twice as many horizontal columns. The optimized background shaders require geometry-shader support to unwrap equirectangular longitude seams per screen-local triangle.

### Environment and tone

Atmosphere, Bortle index, adaptation luminance, display luminance, gamma, and star-scale settings affect perceptual limiting magnitude and display tone reproduction.

### Streaming and diagnostics

Streaming controls expose the point-star backend (`Auto`, `GPU Indirect`, or `Geometry`), zone padding, worker concurrency, completed-zone budgets, zones per logical range, command-buffer upload MiB per frame, GPU LOD pressure thresholds, minimum faint-star retention, brightness-bucket thresholds, cache retention, and the combined packed-record/GPU-buffer cache limit. `Auto` prefers the GPU-driven path and falls back safely. Bright stars are never intentionally thinned; medium and faint stars use stable GPU-side retention only after the candidate-pressure threshold is crossed.

Diagnostics report the active backend, star submissions, source candidates, range-table rows, Compute dispatches, global source capacity, bright/medium/faint output capacities, active LOD retention, resident zones and stars, pending disk loads, pending GPU upload bytes, cache use, and the active background projection path.

### Gaia datasets

The Data page controls the two optional GaiaCatalogExtensions datasets:

- **Complete G<18 sources** enables the colour-completion supplement.
- **Ultra-deep G=18–20 tier** enables the deep Gaia dataset. Set the loaded Gaia G cap to `20` to index the complete tier.

The ultra-deep tier can use **FOV-Gated Tier** or **Effective G** visibility. FOV-Gated Tier prefetches below the configured outer FOV and draws below the configured visibility FOV. Effective G follows the current effective magnitude limit. Both modes use the configured fixed radius and luminance. Target Depth forces Effective G behavior.

## Catalog reload

Changing the GaiaCatalogExtensions root, optional-dataset switches, or loaded magnitude cap requires a catalog reload. The control panel can apply dataset and cap changes and reload the catalogs. The `StarSkyRenderer` component also exposes **Reload StarSky Catalog** in its context menu.

For a parameter-by-parameter description of all View, Advanced, Data, and Status entries, see the [English user manual](USER_MANUAL.en.md) or the [Simplified Chinese user manual](USER_MANUAL.zh-CN.md).
