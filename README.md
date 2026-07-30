# StarSky

StarSky is a Unity 6 real-time star-sky renderer designed for the externally supplied GaiaCatalogExtensions runtime package. It combines the mixed Hipparcos–Gaia primary dataset with optional Gaia colour-completion and ultra-deep datasets, streams visible geodesic zones from disk, and renders point stars, Milky Way texture detail, and unresolved stellar radiance across wide-field and deep-field views.

A Chinese README is available at [README.zh-CN.md](README.zh-CN.md).

![image](Docs/README.assets/image.png)

## Features

- GaiaCatalogExtensions primary, colour-supplement, and Gaia G=18–20 runtime datasets with magnitude-sorted geodesic zones.
- Asynchronous, view-dependent zone loading with worker-packed star records, one global GPU source buffer, masked range pages, and bounded CPU/GPU caching.
- GPU-driven point-star culling/projection with a compact range table, stable GPU LOD, brightness buckets, and three layered indirect instanced draws, plus an automatic Geometry Shader compatibility fallback.
- Perspective, equal-area, stereographic, fisheye, and Hammer–Aitoff projections.
- B−V-based stellar colour, magnitude-aware point rendering, and tone adaptation.
- Wide-field Milky Way and unresolved-star backgrounds with selectable exact fullscreen or tessellated vertex-projection paths.
- Resizable high-DPI-friendly Windows Player defaults and a movable/resizable runtime control panel.
- Runtime camera navigation, GPU diagnostics, and complete release/user documentation.

## Requirements

- Unity `6000.0.58f2`.
- A compatible GaiaCatalogExtensions root containing `runtime/unified_j2000`, `runtime/gaia_g_lt_18_color_supplement`, and `runtime/gaia_g_18_20`.
- A graphics platform supported by the Unity built-in rendering pipeline, structured graphics buffers, and geometry shaders. The optimized point and background shaders require geometry-shader support.

## Dataset download

The required `GaiaCatalogExtensions` runtime dataset can be downloaded from Baidu Netdisk:

- Link: `https://pan.baidu.com/s/1K-y_CPnaBd5JVYU_482wNw?pwd=s212`
- Extraction code: `s212`

## Quick start

1. Make the GaiaCatalogExtensions runtime package available on the local machine.
2. Set `STARSKY_GAIA_CATALOG_EXTENSIONS_PATH` to its root directory, or assign the absolute root to `StarSkyRenderer.gaiaCatalogExtensionsPath` in the scene Inspector. When developing in this workspace, StarSky also discovers the sibling `GaiaCatalogExtensions` directory automatically.
3. Open `Assets/StarSky.unity` with Unity `6000.0.58f2`.
4. Enter Play mode.
5. Press `F2` to show or hide the runtime control panel.

Packaged Windows players start in a resizable 1600×900 window on first launch. Drag the panel's lower-right corner to resize it, and use `Alt+Enter` to switch between windowed and fullscreen modes.

PowerShell example:

```powershell
$env:STARSKY_GAIA_CATALOG_EXTENSIONS_PATH = 'D:\Astronomy\GaiaCatalogExtensions'
```

macOS or Linux example:

```bash
export STARSKY_GAIA_CATALOG_EXTENSIONS_PATH=/data/astronomy/GaiaCatalogExtensions
```

The catalog location is deployment configuration. Do not commit catalog files, source shards, credentials, or machine-specific absolute paths to the repository.

## Controls

- Hold the left mouse button and drag to pan across the celestial sphere.
- Use the mouse wheel to change the field of view.
- Use the arrow keys or the configured Unity horizontal/vertical axes to pan.
- Press `F2` to toggle the control panel.

See the [complete English user manual](Docs/USER_MANUAL.en.md) for every control-panel parameter, display option, diagnostic, and troubleshooting procedure. A [Simplified Chinese edition](Docs/USER_MANUAL.zh-CN.md) is also available. [Docs/CONTROLS.md](Docs/CONTROLS.md) remains the concise runtime-control reference.

## Documentation

- [Architecture](Docs/ARCHITECTURE.md)
- [External catalog contract](Docs/CATALOG.md)
- [Runtime controls](Docs/CONTROLS.md)
- [English user manual](Docs/USER_MANUAL.en.md)
- [Simplified Chinese user manual](Docs/USER_MANUAL.zh-CN.md)
- [Chinese release and deployment guide](Docs/RELEASE_GUIDE.zh-CN.md)
- [GPU-driven star pipeline](Docs/GPU_DRIVEN_STAR_PIPELINE.md)
- [Licensing and distribution](Docs/LICENSING.md)
- [Contributing](CONTRIBUTING.md)
- [Security policy](SECURITY.md)
- [Notices and attribution](NOTICE.md)
- [Third-party notices](THIRD_PARTY_NOTICES.md)
- [Changelog](CHANGELOG.md)

## License

StarSky is distributed under the GNU General Public License, version 2 or, at your option, any later version (`GPL-2.0-or-later`). See [LICENSE](LICENSE), [NOTICE.md](NOTICE.md), and [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

The Unity Editor, Unity runtime, external astronomical catalogs, and other separately obtained components are not relicensed by this repository. Review [Docs/LICENSING.md](Docs/LICENSING.md) before distributing source or compiled players.
