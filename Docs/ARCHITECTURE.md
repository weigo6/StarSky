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
          Unity meshes and command buffer
                    │
          ┌─────────┼─────────┐
          ▼         ▼         ▼
       point     Milky Way  unresolved-star
       stars     background background
```

## Runtime components

### `StarSkyRenderer`

The main scene component coordinates catalog indexing, view-dependent zone selection, worker-thread decoding, mesh creation, memory-bounded caching, shader state, and command-buffer drawing.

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

The immediate-mode runtime panel exposes projection, visibility, star appearance, background, environment, and streaming diagnostics. It is hidden or shown with `F2` by default.

## Rendering passes

StarSky uses the Unity built-in rendering pipeline and a camera command buffer.

1. The Milky Way pass draws an additive J2000 equirectangular background.
2. The unresolved-star pass draws a wide-field radiance texture when enabled.
3. Visible zone meshes draw billboarded point stars through `StarSky/Star Billboard`.

All three passes share the active sky projection and view rotation. Primary and colour-supplement point visibility follows the selected depth mode and loaded catalog limit. The Gaia G=18–20 layer additionally supports FOV-gated prefetch/visibility or effective-G streaming and carries a mesh marker for its fixed-radius, fixed-luminance shader branch.

## Threading and lifetime

Catalog indexing and Unity object creation occur on the main thread. In Play mode, zone file decoding may run on worker tasks. Completed star payloads return to the main thread, where Unity meshes are created under a per-frame completion budget.

Panning, zooming, reloads, disabling the component, or destroying it cancel obsolete requests. Invisible zones remain resident for a configurable retention period and may be evicted sooner to satisfy the mesh-cache memory budget.

## Data boundary

The GaiaCatalogExtensions root is an external deployment dependency. It must not be copied into the public repository. Runtime code assumes the catalog producer has already completed source merging, deduplication, astrometric normalization, photometric conversion, spatial partitioning, dataset separation, and provenance recording.
