# Runtime controls

## View navigation

| Input | Action |
| --- | --- |
| Hold left mouse button and drag | Change right ascension and declination |
| Mouse wheel | Narrow or widen the field of view |
| Left/right arrow keys | Change right ascension |
| Up/down arrow keys | Change declination |
| `F2` | Show or hide the StarSky control panel |

Mouse navigation is suspended while the pointer is over the control panel so that sliders and buttons can be used without moving the sky view.

## Control-panel groups

### View and projection

Select the sky projection and adjust field of view, right ascension, declination, and roll. The scene defaults to a fisheye projection.

### Visible depth

- **Perceptual Auto** derives the limiting magnitude from field of view and adaptation settings.
- **Manual Cap** applies the lower of the requested cap, perceptual limit, and loaded catalog limit.
- **Target Depth** requests the selected magnitude directly, limited by the loaded catalog range.

`maxLoadedMagnitude` remains the hard upper bound for catalog indexing and runtime loading.

### Star appearance

The bounded mode provides stable screen-space radii with configurable bright and faint limits. The legacy mode retains the derived RCMag radius behavior for comparison. Point scale, deep-field adaptation, luminance hierarchy, and target-depth floors control the visual balance of bright and faint stars.

### Background

The Milky Way pass and unresolved-star radiance pass can be enabled independently. Their intensity, saturation, tint, and field-of-view transitions affect background rendering without replacing catalog point data outside the configured blend.

### Environment and tone

Atmosphere, Bortle index, adaptation luminance, display luminance, gamma, and star-scale settings affect perceptual limiting magnitude and display tone reproduction.

### Streaming and diagnostics

Streaming controls expose zone padding, per-frame loading budgets, worker concurrency, completion budgets, magnitude bucket size, cache retention, and estimated mesh-memory limits. Diagnostics report indexed layers, visible depth, resident zones, pending requests, star counts, and active background state.

### Gaia datasets

The Data page controls the two optional GaiaCatalogExtensions datasets:

- **Complete G<18 sources** enables the colour-completion supplement.
- **Ultra-deep G=18–20 tier** enables the deep Gaia dataset. Set the loaded Gaia G cap to `20` to index the complete tier.

The ultra-deep tier can use **FOV-Gated Tier** or **Effective G** visibility. FOV-Gated Tier prefetches below the configured outer FOV and draws below the configured visibility FOV. Effective G follows the current effective magnitude limit. Both modes use the configured fixed radius and luminance. Target Depth forces Effective G behavior.

## Catalog reload

Changing the GaiaCatalogExtensions root, optional-dataset switches, or loaded magnitude cap requires a catalog reload. The control panel can apply dataset and cap changes and reload the catalogs. The `StarSkyRenderer` component also exposes **Reload StarSky Catalog** in its context menu.
