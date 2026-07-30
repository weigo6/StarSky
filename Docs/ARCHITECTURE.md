# StarSky architecture

## Overview

StarSky is a compact Unity runtime that separates external astronomical data from rendering code. The release repository contains the scene, runtime loaders, spatial indexing logic, rendering shaders, and user controls. It does not contain catalog source data or a catalog builder.

The runtime data flow is:

```text
external GaiaCatalogExtensions root
        │
        └── runtime
            ├── unified_j2000
            ├── gaia_g_lt_18_color_supplement
            └── gaia_g_18_20
                    │
                    └── per-dataset manifests and .sgc layers
                    │
                    ▼
             StarCatalog index reader
                    │
                    ▼
          visible geodesic-zone selection
                    │
                    ▼
       asynchronous zone decoding and cache
                    │
                    ▼
       structured GPU buffers and command buffer
                    │
          ┌─────────┼─────────┐
          ▼         ▼         ▼
       point     Milky Way  unresolved-star
       stars     background background
```

## Runtime components

### `StarSkyRenderer`

The main scene component coordinates catalog indexing, view-dependent zone selection, worker-thread decoding and packed-record preparation, memory-bounded CPU/GPU caching, shader state, and command-buffer drawing.

It accepts the GaiaCatalogExtensions root from either:

- the absolute `gaiaCatalogExtensionsPath` Inspector value; or
- the `STARSKY_GAIA_CATALOG_EXTENSIONS_PATH` environment variable.

In the development workspace it can also discover a sibling `GaiaCatalogExtensions` directory. The renderer always indexes the mixed primary dataset, optionally appends the G<18 colour supplement and Gaia G=18–20 tier, and records the ultra-deep layer identity for dedicated streaming and shader behavior.

### `StarCatalog`

This module validates each dataset manifest, required `datasetId`, and `.sgc` header; builds per-layer zone indexes; and decodes magnitude-sorted star records. The runtime reads only the visible portion of each zone up to the active per-dataset magnitude limit.

### `GeodesicGrid`

This module implements the spherical geodesic grid used to organize and query catalog zones. The renderer chooses a search level from the current field of view and requests intersecting zones with configurable angular padding.

### `ToneAndColor`

This module supplies the B−V colour lookup, perceptual limiting-magnitude logic, and tone-reproduction parameters used by the point-star and background rendering passes.

### `StarSkyCameraController`

This component maps mouse and Unity input-axis events to right ascension, declination, and field of view while respecting pointer interaction with the control panel.

### `StarSkyControlPanel`

The immediate-mode runtime panel exposes visibility, star appearance, background, environment, data, and streaming diagnostics. It is hidden or shown with `F2`, can be moved from its title bar, and can be resized from its lower-right corner.

### `StarSkyDisplayBootstrap`

The standalone-only bootstrap applies a release-safe windowed resolution once per user profile unless Unity screen command-line arguments are present. It prevents stored fullscreen or low-resolution state from causing desktop-compositor scaling while leaving later user window choices intact. ProjectSettings also enable a resizable window and framebuffer-resolution updates when the native window size changes.

## Rendering passes

StarSky uses the Unity built-in rendering pipeline and a camera command buffer.

1. The Milky Way pass draws an additive J2000 equirectangular background.
2. The unresolved-star pass draws a wide-field radiance texture when enabled.
3. Visible logical zone ranges are compute-culled from one global star source buffer into bright, medium, and faint screen-star buckets. A second Compute kernel builds three indirect argument records, and `StarSky/Star Indirect` draws the buckets from faint to bright. Unsupported devices and configured capacity overflow fall back to `StarSky/Star Billboard` and `DrawProcedural`.

The two background passes share one mesh and offer two user-selectable projection paths. **Fullscreen** preserves the legacy exact per-pixel inverse projection. **Tessellated** retains the serialized `CubeFaces` value for scene compatibility but uses a screen-local projection grid instead of forward-projecting a world-space cube. Each grid vertex performs inverse projection and computes its equirectangular texture coordinate; the geometry stage unwraps the longitude seam per small screen triangle, and the fragment stage only samples and shades the background. Keeping triangles local to the viewport prevents nonlinear projection curves from becoming screen-crossing raster chords.

Point-star zones are grouped into consecutive logical pages of up to 32 zones. A page owns a range inside one global structured source buffer plus a 32-bit visibility mask; it no longer owns a separate GPU buffer. Every source star occupies one 32-byte record. The global buffer uses power-of-two page capacities, a best-fit free-range list, a high-water mark, and exponential whole-buffer growth. Growth requeues immutable CPU record chunks through the existing upload budget instead of keeping a second GPU mirror.

Each frame, visible uploaded pages become compact 16-byte range-table records: source offset, uploaded count, visibility mask, and base zone index. `CullProjectRanges` uses a two-dimensional dispatch where X covers the largest range and Y selects the range-table row. Projection, magnitude rejection, unresolved-background handoff, photometry, exact screen-rectangle culling, stable LOD selection, and brightness classification therefore execute in one Compute dispatch for all ranges instead of one dispatch per page.

Surviving stars are compacted into 16-byte screen records containing NDC center, half-packed radius/luminance, and packed RGB. Three raw atomic counters allocate records into bright, medium, and faint structured buffers. Bright stars are always retained. Medium and faint stars use a deterministic source-index hash when candidate pressure exceeds the configured thresholds, preventing frame-to-frame sparkling. Small bright and medium buffers spill overflow downward; the faint buffer is sized for the complete candidate set, so bucket skew cannot lose stars beyond intentional LOD.

`BuildIndirectArgs` clamps the three counters to their capacities and writes three 16-byte procedural commands into a raw UAV staging buffer. Unity's D3D11 backend does not accept a buffer combining `IndirectArguments` and `Raw`, so the command buffer performs one GPU-side `CopyBuffer` into a dedicated indirect-argument destination before drawing. This adds no Compute dispatch and no CPU readback. The renderer submits faint, medium, and bright layers in that order. Each indirect shader instance expands six lightweight triangle-list vertices, so the expensive per-star work is still performed once. The shared `StarSkyStarMath.cginc` keeps Compute and Geometry fallback formulas identical, and the fallback reads the same global source buffer with a per-page source offset.

If the candidate count exceeds `maxGpuDrivenVisibleStars`, a dispatch-axis limit is exceeded, or Compute/Indirect/instancing support is unavailable, the frame uses the Geometry Shader path. This iteration deliberately does not merge the Milky Way or unresolved-star backgrounds and does not introduce a true Cubemap. See `Docs/GPU_DRIVEN_STAR_PIPELINE.md` for resource invariants, tuning, and later milestones.

All three passes share the active sky projection and view rotation. Primary and colour-supplement point visibility follows the selected depth mode and loaded catalog limit. The Gaia G=18–20 layer additionally supports FOV-gated prefetch/visibility or effective-G streaming and carries a per-record marker for its fixed-radius, fixed-luminance shader branch.

## Threading and lifetime

Catalog indexing and Unity object creation occur on the main thread. In Play mode, worker tasks decode zone files, perform B−V colour lookup, and pack immutable `StarDrawRecord` arrays. The main thread only registers completed arrays with their zone page. Buffer transfers are recorded on the camera command buffer under a configurable MiB-per-frame budget instead of constructing and immediately uploading Unity meshes.

Incremental magnitude loads append to an existing global-buffer page range when capacity permits. Page growth allocates a replacement range and frees the previous range; zone eviction returns its range to the best-fit allocator. Whole-buffer growth requeues all resident immutable chunks because Unity does not expose a general GPU-to-GPU structured-buffer resize. Replaced graphics buffers are retired for two frames before release so queued camera work cannot reference disposed resources.

Panning, zooming, reloads, disabling the component, or destroying it cancel obsolete requests. Invisible zones remain resident for a configurable retention period and may be evicted sooner to satisfy the combined packed-record and GPU-buffer cache budget.

## Data boundary

The GaiaCatalogExtensions root is an external deployment dependency. It must not be copied into the public repository. Runtime code assumes the catalog producer has already completed source merging, deduplication, astrometric normalization, photometric conversion, spatial partitioning, dataset separation, and provenance recording.
