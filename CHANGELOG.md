# Changelog

All notable changes to StarSky are documented in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and releases use semantic versioning where practical.

## [Unreleased]

## [1.1.0] - 2026-07-30

### Added

- Initial public-source release structure and release documentation.
- Restored GaiaCatalogExtensions multi-dataset loading for the mixed primary catalog, G<18 colour supplement, and Gaia G=18–20 ultra-deep tier.
- Restored optional-dataset controls, per-dataset indexing diagnostics, ultra-deep FOV prefetch/visibility, and fixed ultra-deep point appearance.
- Added a user-selectable tessellated background path, serialized as `CubeFaces` for compatibility, while retaining the legacy fullscreen inverse-projection path.
- Added runtime controls and diagnostics for zones per draw batch and command-buffer upload budgets.
- Added an `Auto` / `GPU Indirect` / `Geometry` point-star backend selector with runtime backend, candidate-count, capacity, and submission diagnostics.
- Added GPU LOD controls, brightness-bucket thresholds, and diagnostics for the global source buffer, range table, Compute dispatch count, layered capacities, and active retention.
- Added release/deployment documentation plus complete English and Simplified Chinese user manuals covering every runtime control-panel parameter.
- Added release-friendly desktop display initialization that respects explicit Unity screen command-line arguments.
- Added a draggable lower-right resize handle and responsive row widths to the runtime control panel.

### Changed

- Replaced the single-manifest catalog path with a GaiaCatalogExtensions root configured by `gaiaCatalogExtensionsPath` or `STARSKY_GAIA_CATALOG_EXTENSIONS_PATH`.
- Replaced per-zone star meshes with 32-zone masked draw pages backed by structured GPU buffers.
- Moved star colour lookup and packed draw-record construction to worker tasks; GPU transfers are now queued and budgeted through the camera command buffer.
- Reduced point-star input from four duplicated vertices per star to one point record expanded once by the geometry shader.
- Replaced per-page GPU source buffers with one global structured star source plus reusable range allocation. Geometry fallback and Compute now consume the same source data.
- Reworked the GPU-driven point-star path around a compact range table, one two-dimensional cull/project dispatch, stable pressure-based GPU LOD, bright/medium/faint output buckets with safe downward spill, one GPU indirect-argument build dispatch, and three ordered indirect instanced draws.
- Kept the existing Geometry Shader renderer as an automatic compatibility and capacity fallback. Milky Way and unresolved-background passes remain independent and unchanged by the point-star backend.
- Changed the Windows Player default from a fixed fullscreen window to a 1600×900 resizable window and enabled render-resolution updates when the native window size changes.
- Reduced the default control-panel size from 438×780 to 420×720 while retaining scrolling for small windows.

### Fixed

- Replaced forward-projected world-space background faces with a screen-local tessellated projection grid. This removes projection-induced screen-crossing triangles that remained possible near nonlinear projection singularities even after explicit seam culling.
- Fixed blurred packaged-Player output caused by fullscreen resolution scaling on displays whose native resolution did not match the stored application resolution.
- Fixed the inability to resize the Windows Player and runtime control panel.
- Fixed Direct3D 11 UAV creation for layered indirect arguments by writing to a raw staging buffer and copying on the GPU into a dedicated indirect-argument buffer.

## [1.0.0] - 2026-07-27

### Added

- Unity 6 real-time star rendering for an externally supplied Hipparcos–Gaia unified catalog.
- Geodesic-zone streaming, asynchronous loading, mesh-cache controls, and multiple sky projections.
- Stellar colour, magnitude, tone-adaptation, Milky Way, and unresolved-background rendering.
- Runtime camera navigation and `F2` control panel.

### Security

- External catalog data, local paths, generated Unity caches, and credentials are excluded from source control.
