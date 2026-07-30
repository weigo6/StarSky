# StarSky User Manual

This manual applies to StarSky `1.1.0`. It covers Windows Player deployment, camera navigation, every runtime control-panel parameter, status diagnostics, and troubleshooting.

简体中文版本见 [USER_MANUAL.zh-CN.md](USER_MANUAL.zh-CN.md)。

## 1. Preparing the Catalog

StarSky does not distribute its stellar catalog with the application. Before starting the Player, prepare a compatible `GaiaCatalogExtensions` root with at least the following layout:

```text
GaiaCatalogExtensions/
└─ runtime/
   ├─ unified_j2000/
   ├─ gaia_g_lt_18_color_supplement/
   └─ gaia_g_18_20/
```

The recommended deployment method is the environment variable:

```powershell
$env:STARSKY_GAIA_CATALOG_EXTENSIONS_PATH = 'D:\Astronomy\GaiaCatalogExtensions'
.\StarSky.exe
```

In the Unity development environment, an absolute root can also be assigned to `StarSkyRenderer.gaiaCatalogExtensionsPath` in the Inspector.

The configured root must contain `runtime/unified_j2000/gaiaRuntimeCatalog.json`. The optional color-supplement and G=18–20 datasets are enabled by default and therefore should also be present in the standard release package.

## 2. Windows Windowing and Image Clarity

### 2.1 Default Behavior

On the first run of StarSky `1.1.0`, the Windows Player uses:

- windowed mode;
- a preferred 1600×900 client area;
- a window no larger than 88% of the current display width and height;
- a normal resizable system frame;
- render-resolution updates when the native window size changes;
- `Alt+Enter` for switching between windowed and fullscreen modes.

These defaults prevent a low-resolution fullscreen frame from being stretched across the desktop, which would blur both the sky and the IMGUI control panel.

StarSky applies the safe window default once per current-user profile. Subsequent launches allow Unity and the user to retain their chosen display state.

### 2.2 Command-Line Overrides

Explicit Unity screen arguments take precedence over the ordinary StarSky first-run default:

```powershell
.\StarSky.exe -screen-width 1920 -screen-height 1080 -screen-fullscreen 0
```

Common arguments:

| Argument | Effect |
| --- | --- |
| `-screen-width N` | Sets the startup render width |
| `-screen-height N` | Sets the startup render height |
| `-screen-fullscreen 0` | Starts in windowed mode |
| `-screen-fullscreen 1` | Starts in fullscreen mode |
| `-starsky-reset-display` | Ignores the recorded StarSky first-run marker and reapplies the safe window default |

If an older Player saved an incorrect fullscreen or low-resolution state, run:

```powershell
.\StarSky.exe -starsky-reset-display
```

When `-starsky-reset-display` is combined with Unity screen arguments, the StarSky reset intentionally wins and restores the safe windowed default.

### 2.3 Control-Panel Size

- `F2`: shows or hides the full control panel.
- Panel title bar: drags the panel to another position.
- Lower-right `↘`: resizes the panel.
- `Reset panel size`: restores the recommended 420×720 panel size.
- `Hide (F2)`: collapses the full panel.
- `Controls V2 (F2)`: reopens the panel while it is collapsed.

The panel is constrained to the current render window. In a small window, StarSky reduces the panel to the largest safe size and keeps all remaining content accessible through the scroll bar.

## 3. Camera Navigation

| Input | Action |
| --- | --- |
| Hold the left mouse button and drag | Changes the right-ascension and declination center to browse the celestial sphere |
| Mouse wheel | Continuously changes the field of view |
| Arrow keys or the configured Horizontal/Vertical input axes | Continuously pans the view |
| `F2` | Shows or hides the control panel |
| `Alt+Enter` | Switches the Windows Player between windowed and fullscreen modes |

When the pointer is over the control panel or the collapsed control button, mouse dragging and wheel input are not forwarded to the sky camera.

## 4. Control-Panel Header

| Display item | Meaning |
| --- | --- |
| `STAR VIEW` | Current-view summary |
| Large angle value | Current Field of View |
| `DEEPEST VISIBLE` | Deepest Gaia G magnitude that is currently visible |
| `PERCEPTUAL AUTO / MANUAL CAP / TARGET DEPTH` | Active visibility-depth mode |
| `BOUNDED STARS / LEGACY STARS` | Active star-size model |

The header items are read-only status summaries rather than independent parameters.

## 5. View Page

### 5.1 Quick View

| Parameter | Range/options | Default | Description |
| --- | --- | --- | --- |
| `Field of view` | 0.1°–180° | 70° | Camera field of view. Smaller values produce deeper magnification and generally require more deep-catalog data |
| `Wide 70°` | Button | — | Wide-field preset |
| `Mid 10°` | Button | — | Medium-field preset |
| `Deep 2°` | Button | — | Deep-field preset |
| `Ultra 1°` | Button | — | Ultra-deep preset with substantially higher streaming and GPU pressure |

### 5.2 Visibility

| Parameter | Range/options | Default | Description |
| --- | --- | --- | --- |
| `Depth mode` | Perceptual Auto / Manual Cap / Target Depth | Perceptual Auto | Selects how the final visible Gaia G limit is calculated |
| `Perceptual Auto` | Mode | Default | Computes a perceptual magnitude limit from FOV, adaptation, and display inputs |
| `Manual Cap` | Mode | — | Adds a user-defined shallower cap to the perceptual limit; it cannot expose stars deeper than the perceptual result |
| `Target Depth` | Mode | — | Directly uses the requested Gaia G cutoff and enables target-depth radius/luminance floors |
| `Manual Gaia G cap` | −2 to Loaded Gaia G cap | 20 | Appears only in Manual Cap mode |
| `Target Gaia G` | −2 to Loaded Gaia G cap | 20 | Appears only in Target Depth mode |
| `Current effective` | Read-only | — | Final magnitude limit actually used by visibility tests |
| `Perceptual reference` | Read-only | — | Reference limit computed by the perceptual model |

A larger Gaia G value represents a fainter star and therefore a deeper visible catalog.

### 5.3 Quick Appearance

| Parameter | Range/options | Default | Description |
| --- | --- | --- | --- |
| `Star appearance` | Legacy / Bounded | Bounded | Selects the screen-space star-size model |
| `Legacy` | Mode | — | Uses the historical RCMag-derived radius and is useful for visual comparison with the old renderer |
| `Bounded` | Mode | Default | Maps stars between configurable minimum and maximum pixel radii for more stable appearance and workload |
| `Final star size` | 0.25×–2.00× | 1.00× | Uniform multiplier applied to the final star radius |
| `Milky Way` | On/off | On | Enables or disables the Milky Way background pass |
| `Unresolved star radiance` | On/off | On | Enables or disables the unresolved-star radiance background |
| `Enable Bortle response` | On/off | Off | Allows environmental brightness and the Bortle class to affect perceptual depth and brightness |
| `Bortle index` | 1–9 | 3 | 1 represents a dark sky and 9 represents heavy light pollution; active only when Bortle response is enabled |

### 5.4 Background Details

| Parameter | Range/options | Default | Description |
| --- | --- | --- | --- |
| `Background rendering` | Fullscreen / Tessellated | Tessellated | Selects the background projection-sampling path |
| `Fullscreen` | Mode | — | Retains the exact legacy per-pixel inverse-projection path; accurate but more expensive |
| `Tessellated` | Mode | Default | Evaluates inverse projection at screen-local grid vertices. Its serialized compatibility name is `CubeFaces`, but it is not a true Cubemap |
| `Projection grid rows` | 4–64 | 24 | Vertical row count for the Tessellated grid; the horizontal column count is twice this value. Higher values improve interpolation at a larger vertex cost |
| `Milky Way brightness` | 0–5× | 1× | Milky Way background intensity |
| `Radiance strength` | 0–4× | 0.1× | Unresolved-star background intensity |
| `Fade with FOV` | On/off | On | Enables FOV-dependent fading of the unresolved background |
| `Fade starts at FOV` | 10°–170° | 45° | Unresolved-background weight starts increasing above this FOV |
| `Full strength at FOV` | 10°–180° | 75° | Unresolved background reaches full strength at this FOV; it must remain above Fade starts |
| `Current unresolved weight` | Read-only | — | Final unresolved-background weight at the current FOV |

### 5.5 Restore Recommended Appearance

`Restore recommended appearance` restores the recommended star-size, deep-field enhancement, Milky Way, unresolved-background, background-projection, GPU LOD, and Gaia G=18–20 appearance settings.

It does not change the catalog root and does not automatically reload catalog-dataset switches that have pending changes.

## 6. Advanced Page

### 6.1 Bounded Star Mapping

These parameters are active only when `Bounded` star appearance is selected.

| Parameter | Range | Default | Description |
| --- | --- | --- | --- |
| `Bright mapping Gaia G` | −3–2 | −1.5 | Bright-magnitude reference mapped toward the maximum radius |
| `Faint mapping Gaia G` | 4–20 | 9.5 | Faint-magnitude reference mapped toward the minimum radius |
| `Minimum radius` | 0.25–1.5 px | 0.65 px | Minimum screen radius for ordinary faint stars |
| `Maximum radius` | 1–8 px | 4 px | Maximum base radius for bright stars |

### 6.2 Target Depth Appearance

These parameters are editable only in `Target Depth` mode.

| Parameter | Range | Default | Description |
| --- | --- | --- | --- |
| `Target radius floor` | 0.25–2 px | 0.65 px | Minimum radius of any visible point star in Target Depth mode |
| `Target luminance floor` | 0.001–0.2 | 0.05 | Minimum peak luminance of any visible point star in Target Depth mode |

These floors change appearance but do not own magnitude visibility.

### 6.3 Adaptive Deep Stars

Adaptive deep-star controls apply only to the Bounded model.

| Parameter | Range | Default | Description |
| --- | --- | --- | --- |
| `Enable enhancement` | On/off | On | Enables deep-field point-star enhancement based on FOV and magnitude |
| `Start FOV` | 2°–90° | 20° | Enhancement begins below this FOV |
| `Full FOV` | 0.1°–20° | 2° | Enhancement reaches full strength below this FOV; it must remain below Start FOV |
| `Size starts at G` | 4–19.9 | 8 | Magnitude at which the deep-size envelope begins |
| `Size full at G` | 4–20 | 12 | Magnitude at which the deep-size envelope reaches full strength |
| `Deep minimum radius` | 0.5–2 px | 1 px | Radius floor for the faintest deep-field stars |
| `Deep start radius` | 0.5–2.5 px | 1.25 px | Target radius at the beginning of deep enhancement |
| `Exposure starts at G` | 8–19.9 | 15.5 | Magnitude at which additional deep exposure begins |
| `Exposure full at G` | 8.1–20 | 18 | Magnitude at which the full exposure increase is reached |
| `Deep exposure` | 0–4 stops | 2 stops | Maximum exposure gain at full deep-field strength |
| `Preserve hierarchy` | On/off | On | Limits faint-star luminance so a dense faint population does not overpower bright-star hierarchy |
| `Hierarchy starts at G` | 4–19.9 | 8 | Magnitude at which the hierarchy cap begins |
| `Hierarchy full at G` | 4–20 | 18 | Magnitude at which the full hierarchy cap is reached |
| `Faint luminance cap` | 0.02–1 | 0.16 | Maximum peak luminance allowed for the faintest hierarchy |

### 6.4 Background Calibration

| Parameter | Range | Default | Description |
| --- | --- | --- | --- |
| `Milky Way saturation` | 0–2 | 1 | Color saturation of the Milky Way texture |
| `Milky Way hidden below` | 0.1°–5° | 0.25° | Hides the Milky Way below this FOV to avoid overmagnifying the background in ultra-deep views |
| `Milky Way full at` | 0.2°–20° | 2.5° | Milky Way reaches full FOV weight at this value |
| `Unresolved point cutoff G` | 6–14 | 9 | Magnitude center of the handoff from point stars to unresolved radiance |
| `Magnitude handoff width` | 0.05–3 mag | 1 mag | Smooth transition width between point stars and the unresolved background |

The cutoff and handoff width should match the configuration used when generating the unresolved-radiance texture.

### 6.5 Tone and Star Scale

Target Depth preserves these values but uses neutralized runtime inputs.

| Parameter | Range | Default | Description |
| --- | --- | --- | --- |
| `World adaptation` | 0.0001–10 | 1 | World-adaptation luminance; it may affect the Perceptual Auto magnitude limit |
| `Relative star scale` | 0.2×–3× | 1× | Relative star-scale input used by the perceptual model |
| `Absolute star scale` | 0.2×–3× | 1× | Absolute star-scale input used by the perceptual model |

## 7. Data Page

### 7.1 Gaia Catalog Extensions

| Parameter | Range/options | Default | Description |
| --- | --- | --- | --- |
| `Complete G<18 sources` | On/off | On | Loads the supplement containing Gaia G<18 sources with missing or unsupported BP/RP color information |
| `Ultra-deep G=18-20 tier` | On/off | On | Loads the independently packaged Gaia G=18–20 ultra-deep tier |
| `Loaded Gaia G cap` | −2–20 | 20 | Maximum Gaia G indexed and loaded from disk. Reducing it lowers indexing, I/O, CPU, and GPU pressure |

After changing a dataset switch or Loaded Gaia G cap, click `Apply changes and reload catalogs`.

### 7.2 G=18-20 Appearance

| Parameter | Range/options | Default | Description |
| --- | --- | --- | --- |
| `Ultra-deep visibility mode` | FOV-Gated Tier / Effective G | FOV-Gated Tier | Controls loading and visibility behavior for the G=18–20 tier |
| `FOV-Gated Tier` | Mode | Default | Prefetches and exposes the complete ultra-deep tier only near the configured deep FOV |
| `Effective G` | Mode | — | Streams and culls the tier according to the current effective Gaia G limit |
| `Fixed radius` | 0.25–2 px | 1 px | Fixed base radius of G=18–20 stars |
| `Fixed luminance` | 0.001–0.2 | 0.16 | Fixed peak luminance of G=18–20 stars |
| `Prefetch FOV` | 0.2°–10° | 2° | Outer FOV at which FOV-Gated mode starts background prefetch |
| `Visible at FOV` | 0.1°–5° | 1° | FOV threshold at which the tier becomes visible; it cannot exceed Prefetch FOV |

Target Depth forces this tier to use Effective G behavior.

### 7.3 Streaming Performance

| Parameter | Range/options | Default | Description |
| --- | --- | --- | --- |
| `Point-star rendering` | Auto / GPU Indirect / Geometry | Auto | Selects the point-star rendering backend |
| `Auto` | Mode | Default | Prefers GPU-driven rendering and falls back to Geometry when support or capacity is insufficient |
| `GPU Indirect` | Mode | — | Requests GPU Range Table processing, GPU LOD, and layered indirect draws; failures still use the safe Geometry fallback |
| `Geometry` | Mode | — | Forces the compatibility Geometry Shader path |
| `Background loaders` | 1–16 | 2 | Maximum simultaneous background Zone decode tasks |
| `Completed zones/frame` | 0–64 | 4 | Maximum completed Zones registered per frame; 0 disables this limit |
| `Zones per draw batch` | 1–32 | 16 | Number of contiguous Zones grouped into one logical Range |
| `GPU upload budget` | 0–256 MiB/frame | 16 | Maximum global-source-buffer upload per frame; 0 disables this limit |
| `GPU star LOD` | On/off | On | Stably thins Medium/Faint stars under candidate pressure. Bright stars are never intentionally removed |
| `LOD starts at` | 0–2,000,000 | 350,000 | Candidate count at which Medium/Faint retention starts decreasing |
| `LOD full at` | 1–4,194,304 | 1,800,000 | Candidate count at which the minimum Faint retention is reached |
| `Minimum faint retention` | 0.05–1 | 0.28 | Minimum Faint-layer retention under full LOD pressure |
| `Bright bucket threshold` | 0.05–1 | 0.35 | Stars above this final peak-luminance threshold enter Bright |
| `Medium bucket threshold` | 0.001–0.35 | 0.05 | Stars above this value and below Bright enter Medium |
| `Star cache budget` | 0–2048 MiB | 256 | Combined CPU Record Chunk and logical GPU Range cache budget; 0 disables budget-based eviction |
| `Zone edge prefetch` | 0°–10° | 1° | Additional angular prefetch outside the visible boundary |
| `Cache retention` | 0–3600 frames | 360 | Normal number of frames an invisible Zone remains resident; budget pressure may evict it sooner |

### 7.4 Current Catalog

The following items are read-only diagnostics:

| Display item | Meaning |
| --- | --- |
| `Primary dataset` | Indexed-star count in the mixed primary dataset |
| `G<18 supplement` | Indexed-star count in the color-completion supplement |
| `G=18-20 tier` | Indexed-star count in the ultra-deep tier |
| `Indexed layers` | Number of indexed spatial catalog layers |
| `Indexed stars` | Total indexed-star count across all enabled datasets |
| `Ultra-deep mode` | Active ultra-deep visibility mode |

## 8. Status Page

The Status page does not change parameters. It is intended for diagnosing visibility, streaming, display, and GPU-performance behavior.

### 8.1 Display

| Display item | Meaning |
| --- | --- |
| `Render resolution` | Current Unity client-area render resolution in pixels |
| `Window mode` | Windowed, Fullscreen Window, Maximized Window, or Exclusive Fullscreen |
| `Desktop resolution` | System resolution reported for the primary display |
| `Panel size` | Current control-panel size in IMGUI/render coordinates |
| `Reported DPI` | Display DPI reported by Unity/the operating system, or Unavailable |

If Render resolution is substantially lower than the physical client area, the final frame may be scaled by the fullscreen or operating-system presentation path.

### 8.2 Visibility

| Display item | Meaning |
| --- | --- |
| `Magnitude system` | Gaia G |
| `Depth mode` | Active visibility-depth mode |
| `Requested value` | User-requested Manual/Target value |
| `Perceptual cap` | Magnitude cap computed by the perceptual model |
| `Effective cap` | Final magnitude cap used for point-star culling |
| `World adaptation` | Whether world adaptation participates in the current mode |
| `Search level` | Current Geodesic Grid search level |
| `Search FOV` | Zone-search FOV including edge prefetch |

### 8.3 Streaming

| Display item | Meaning |
| --- | --- |
| `Resident zones` | Number of currently resident Zones |
| `Resident stars` | Number of currently resident point-star records |
| `Draw batches` | Number of current logical Ranges/Batches |
| `Star backend` | Actual GPU Indirect or Geometry backend |
| `Star submissions` | Number of point-star draw submissions in the current frame; normally 3 for GPU-driven frames with candidates |
| `GPU candidates` | Uploaded candidate records referenced by the current GPU Range Table |
| `GPU ranges` | Number of Range Table rows in the current frame |
| `Compute dispatches` | Normally 2 in a steady GPU-driven frame |
| `Global source capacity` | Number of records that fit in the global star-source buffer |
| `Bucket capacity B/M/F` | Bright/Medium/Faint output capacities |
| `LOD retention M/F` | Current Medium/Faint retention ratios |
| `Pending loads` | Background Zone-load tasks waiting to complete |
| `Pending GPU upload` | Data waiting to be written into the global source buffer |
| `Star cache` | Estimated combined CPU Record and logical GPU Range cache use |

### 8.4 Background Passes

| Display item | Meaning |
| --- | --- |
| `Bortle response` | Whether Bortle response is active |
| `Bortle index` | Current Bortle class |
| `Milky Way` | Whether the Milky Way pass is currently submitted |
| `Projection path` | Fullscreen or Tessellated |
| `Milky Way brightness` | Current Milky Way intensity after FOV weighting |
| `Unresolved FOV fade` | Whether unresolved-background FOV fading is active |
| `Unresolved weight` | Current unresolved-background weight |

### 8.5 Appearance Inputs

| Display item | Meaning |
| --- | --- |
| `Star size model` | Legacy or Bounded |
| `Relative star scale` | Current relative-scale input |
| `Absolute star scale` | Current absolute-scale input |
| `Target radius floor` | Target Depth radius floor |
| `Target luminance floor` | Target Depth luminance floor |

## 9. Troubleshooting

### 9.1 The Entire Player Is Blurry and the Panel Is Oversized

1. Use StarSky `1.1.0` or later.
2. Run `StarSky.exe -starsky-reset-display`.
3. Confirm that the normal title bar and resizable window frame are present.
4. If fullscreen is selected manually, use the display's native resolution.
5. In Windows EXE Compatibility → Change high DPI settings, do not force System or System (Enhanced) scaling. Allow the application to handle DPI.
6. Open Status → Display and compare Render resolution with the expected client-area pixel size.

### 9.2 The Panel Occupies Too Much Space

- Drag the lower-right `↘` inward.
- Click `Reset panel size`.
- Press `F2` to collapse the panel.
- Increase the Player window size.

### 9.3 No Stars Appear or GaiaCatalogExtensions Cannot Be Found

Confirm that the configured path points to the root containing the `runtime` directory rather than to an individual dataset directory.

The root must contain:

```text
runtime/unified_j2000/gaiaRuntimeCatalog.json
```

The current release resolves the catalog in this order:

1. absolute `StarSkyRenderer.gaiaCatalogExtensionsPath`;
2. `STARSKY_GAIA_CATALOG_EXTENSIONS_PATH`;
3. a sibling `GaiaCatalogExtensions` directory one level above the application/project directory.

Placing `GaiaCatalogExtensions` directly beside `StarSky.exe` is readable when the environment variable points to it, but the current release does not automatically discover that exact EXE-adjacent child location.

An EXE-adjacent deployment can use a `Start-StarSky.cmd` file:

```bat
@echo off
set "STARSKY_GAIA_CATALOG_EXTENSIONS_PATH=%~dp0GaiaCatalogExtensions"
start "" "%~dp0StarSky.exe"
```

### 9.4 GPU Indirect Is Not Active

Open Status → Streaming → Star backend. StarSky falls back to Geometry when:

- Compute Shaders, Indirect Arguments, or GPU Instancing are unsupported;
- a Compute kernel is unsupported by the active graphics API;
- the GPU candidate count exceeds the safe capacity;
- a graphics-buffer allocation fails;
- a dispatch-axis length exceeds the platform limit.

### 9.5 Stars Are Temporarily Missing While Zooming into Deep Fields

Inspect `Pending loads` and `Pending GPU upload`. Increasing Background loaders, Completed zones/frame, or GPU upload budget may reduce convergence time, but can raise CPU, I/O, or frame-time peaks.

### 9.6 Background Seams or Large Overlay Triangles Appear

Confirm that `Background rendering` is set to `Tessellated` and that `Projection grid rows` has not been reduced excessively. The current Tessellated path uses a screen-local projection grid and is not a true Cubemap.

If the issue occurs only with `Fullscreen`, compare against Tessellated to determine whether the artifact belongs to the exact per-pixel inverse-projection path or to another background input.

## 10. Recommended Starting Configuration

For an ordinary desktop GPU, start with:

```text
Star backend                 Auto
Zones per draw batch          16
GPU upload budget             16 MiB/frame
GPU star LOD                  On
LOD starts at                 350,000
LOD full at                 1,800,000
Minimum faint retention       0.28
Star cache budget             256 MiB
Background rendering          Tessellated
Projection grid rows          24
```

Before ultra-deep or performance testing, record the Status-page values and change one group at a time. Simultaneously changing magnitude depth, cache limits, LOD pressure, and luminance mapping makes bottlenecks difficult to identify.
