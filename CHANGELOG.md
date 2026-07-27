# Changelog

All notable changes to StarSky are documented in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and releases use semantic versioning where practical.

## [Unreleased]

### Added

- Initial public-source release structure and release documentation.
- Restored GaiaCatalogExtensions multi-dataset loading for the mixed primary catalog, G<18 colour supplement, and Gaia G=18–20 ultra-deep tier.
- Restored optional-dataset controls, per-dataset indexing diagnostics, ultra-deep FOV prefetch/visibility, and fixed ultra-deep point appearance.

### Changed

- Replaced the single-manifest catalog path with a GaiaCatalogExtensions root configured by `gaiaCatalogExtensionsPath` or `STARSKY_GAIA_CATALOG_EXTENSIONS_PATH`.

## [1.0.0] - 2026-07-27

### Added

- Unity 6 real-time star rendering for an externally supplied Hipparcos–Gaia unified catalog.
- Geodesic-zone streaming, asynchronous loading, mesh-cache controls, and multiple sky projections.
- Stellar colour, magnitude, tone-adaptation, Milky Way, and unresolved-background rendering.
- Runtime camera navigation and `F2` control panel.

### Security

- External catalog data, local paths, generated Unity caches, and credentials are excluded from source control.
