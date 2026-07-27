# GaiaCatalogExtensions contract

## Scope

StarSky consumes the preprocessed multi-dataset layout produced for GaiaCatalogExtensions. The source repository does not contain the catalog, its source shards, or a builder. Catalog generation, scientific validation, source licensing, and provenance management belong to the external data pipeline.

StarSky does not use Stellarium's shallow `.cat` catalogs and does not accept the former single-manifest StarSky catalog layout.

## Root directory selection

Provide the absolute path to the GaiaCatalogExtensions root through one of these mechanisms:

1. `StarSkyRenderer.gaiaCatalogExtensionsPath` in the scene Inspector; or
2. the `STARSKY_GAIA_CATALOG_EXTENSIONS_PATH` environment variable.

The Inspector value takes precedence over the environment variable. When neither is configured, an Editor project also checks for a sibling `GaiaCatalogExtensions` directory next to the StarSky project. Keep deployment paths outside committed Unity scenes when the project must run on multiple machines.

## Required layout

The configured root uses this fixed runtime layout:

```text
GaiaCatalogExtensions/
└── runtime/
    ├── unified_j2000/
    │   ├── gaiaRuntimeCatalog.json
    │   └── *.sgc
    ├── gaia_g_lt_18_color_supplement/
    │   ├── gaiaRuntimeCatalog.json
    │   └── *.sgc
    └── gaia_g_18_20/
        ├── gaiaRuntimeCatalog.json
        └── *.sgc
```

`runtime/unified_j2000` is the required mixed Hipparcos–Gaia primary dataset and must declare `datasetId` `gaia-g-lt-18-primary-mixed`.

The other two directories are optional at deployment and are controlled by `StarSkyRenderer.enableGaiaG18ColorSupplement` and `StarSkyRenderer.enableGaiaG18To20Extension`:

| Runtime directory | Required `datasetId` | Purpose |
| --- | --- | --- |
| `gaia_g_lt_18_color_supplement` | `gaia-g-lt-18-color-supplement` | Gaia G<18 sources omitted from the primary dataset because their colour input was missing or outside the supported transform range |
| `gaia_g_18_20` | `gaia-g-18-to-20` | Gaia sources selected by 18<=G<=20 for ultra-deep views |

When an optional dataset is enabled but its manifest is absent, StarSky logs a warning and continues with the available datasets. A present manifest must declare the expected `datasetId`; mismatched datasets are rejected.

## Manifest contract

Every dataset directory contains its own `gaiaRuntimeCatalog.json` and all `.sgc` files referenced by that manifest. The manifest version must be `1`.

Minimal shape:

```json
{
  "version": 1,
  "datasetId": "gaia-g-lt-18-primary-mixed",
  "catalogs": [
    {
      "fileName": "unified_j2000_layer_0.sgc",
      "magRange": [-2.0, 6.0]
    }
  ]
}
```

Manifest entries may reference only `.sgc` files within their own dataset directory. StarSky rejects absolute paths, traversal outside the configured directory, missing files, unsupported manifest versions, and unexpected dataset identifiers.

## `.sgc` runtime format

The reader expects format major version `1`, little-endian encoding, and J2000 epoch `2451545.0`.

Each file contains:

1. a fixed header with version, geodesic level, record stride, zone count, epoch, magnitude range, counts, offsets, and flags;
2. a fixed-size zone index containing byte offsets, record counts, and per-zone magnitude bounds; and
3. fixed-size star records grouped by geodesic zone and sorted by magnitude within each zone.

The version-1 star record is 12 bytes:

| Field | Type | Meaning |
| --- | --- | --- |
| right ascension | `uint32` | One full turn mapped to the unsigned 32-bit range |
| sine of declination | `int32` | `sin(dec)` mapped to the signed 32-bit range |
| Gaia G magnitude | `int16` | Gaia G in millimagnitudes |
| B−V index | `uint8` | Prequantized StarSky colour-table index |
| flags | `uint8` | Astrometry, source, colour, and magnitude provenance bits; informational at runtime |

The renderer requires the magnitude-sorted flag, validates header and index consistency, and rejects unsupported versions, epochs, strides, zone counts, offsets, or truncated data.

## Runtime composition and visibility

StarSky indexes the primary dataset first, then appends each enabled optional dataset. Dataset layers remain independent, so no runtime merge or file rewrite is required.

The G<18 colour supplement follows the normal point-layer visibility and unresolved-background handoff.

The Gaia G=18–20 dataset is marked separately in generated meshes and supports two visibility modes:

- **FOV-Gated Tier** prefetches the ultra-deep zones below the configured prefetch FOV, draws them only below the visibility FOV, and uses a fixed screen-space radius and luminance.
- **Effective G** streams and culls the dataset using the current effective Gaia G limit while retaining the same fixed ultra-deep appearance.

Target Depth mode always uses Effective G behavior. The loaded magnitude cap must be `20` to index the complete ultra-deep dataset.

## Scientific conventions

The external producer is responsible for defining and documenting:

- Hipparcos–Gaia cross-match and duplicate resolution;
- selected astrometric source and quality filters;
- propagation or normalization to J2000 directions;
- Gaia G selection and synthetic-G fallback behavior;
- B−V derivation and fallback behavior;
- inclusion limits and completeness;
- source release versions and citations; and
- deterministic build identifiers and checksums.

StarSky treats the processed positions, Gaia G magnitudes, colour indexes, and provenance flags as authoritative runtime inputs.

## Release and deployment recommendations

- Publish a package version, per-dataset `datasetId`, creation date, source-release list, processing-code revision, file checksums, and known limitations alongside each data release.
- Keep GaiaCatalogExtensions packages outside the application source repository.
- Verify every manifest reference and checksum before deploying a player.
- Do not silently replace a dataset under an existing `datasetId`.
- Confirm that the intended distribution is permitted by every source dataset's terms and attribution requirements.
