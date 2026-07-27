# Notices and attribution

StarSky contains implementations and assets derived in part from Stellarium 26.2. The combined source distribution is licensed under GNU General Public License version 2 or, at your option, any later version. The full GPL version 2 text is provided in `LICENSE`.

## Stellarium

Upstream project: <https://github.com/Stellarium/stellarium>

The Unity implementation was informed by, translated from, or adapted from the following Stellarium areas:

- `src/core/modules/StarMgr.cpp`
- `src/core/modules/ZoneArray.cpp`
- `src/core/modules/Star.hpp`
- `src/core/StelGeodesicGrid.cpp`
- `src/core/StelProjector.cpp`
- `src/core/StelProjectorClasses.cpp`
- `src/core/StelSkyDrawer.cpp` and `src/core/StelSkyDrawer.hpp`
- `src/core/StelToneReproducer.cpp` and `src/core/StelToneReproducer.hpp`
- `src/core/modules/MilkyWay.cpp`

Relevant upstream notices include contributions by Fabien Chéreau, Johannes Gajdosik, Matthew Gates, the Stellarium Developers, Georg Zotti, Ruslan Kabatsayev, and other contributors recorded in the Stellarium source history and file headers.

The following StarSky assets are renamed byte-for-byte copies from Stellarium 26.2:

- `Assets/Resources/StarSkyMilkyWay.png`, from Stellarium `textures/milkyway.png`.
- `Assets/Resources/StarSkyStarHalo.png`, from Stellarium `textures/star16x16.png`.

`Assets/Resources/StarSkyUnresolvedStarRadiance.exr` is a generated visual asset derived from astronomical catalog processing and the StarSky rendering workflow. No ownership is claimed over underlying astronomical facts.

Do not remove or obscure applicable upstream copyright and attribution notices when redistributing StarSky or modified versions.

## External astronomical catalog

StarSky expects an external, preprocessed GaiaCatalogExtensions package containing a mixed Hipparcos–Gaia primary dataset and optional Gaia supplement datasets. No catalog file, catalog source shard, or catalog builder is distributed in this repository. Catalog providers and redistributors remain responsible for the provenance, citation, license, and distribution requirements of their data products.

## StarSky contributions

Original Unity integration, documentation, and subsequent modifications are copyright their respective contributors and are offered under `GPL-2.0-or-later` as part of the combined work.

## Names and endorsement

The names Stellarium, Gaia, ESA, DPAC, Hipparcos, and Unity are used for descriptive attribution and interoperability. No affiliation, sponsorship, or endorsement is implied.
