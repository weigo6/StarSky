# Licensing and distribution

This document is a practical project summary, not legal advice.

## StarSky source

StarSky contains code and assets derived in part from Stellarium 26.2 and is distributed under GNU General Public License version 2 or, at your option, any later version (`GPL-2.0-or-later`). The complete GPL version 2 text is in `LICENSE`.

Redistributions and modified versions must preserve the applicable GPL terms, source availability obligations, copyright notices, and attribution described in:

- `LICENSE`
- `NOTICE.md`
- `THIRD_PARTY_NOTICES.md`

Source files that contain derived algorithms include SPDX identifiers and attribution comments.

## External catalog

The GaiaCatalogExtensions package, including its mixed Hipparcos–Gaia primary dataset and optional Gaia supplement datasets, is not included in this repository and is not automatically licensed under the StarSky software license. The catalog provider or distributor must determine the rights, citations, notices, and conditions applicable to every processed data product and all of its sources.

Relevant Gaia credit guidance is linked from `THIRD_PARTY_NOTICES.md`. Equivalent provenance and rights review is required for Hipparcos and any additional inputs.

## Unity

Unity Editor, the Unity runtime, and Unity built-in packages are separately obtained proprietary components. The StarSky GPL license does not relicense Unity software.

A public source release and a compiled Unity Player distribution present different compliance questions. Before distributing a compiled player, verify that the intended combination and delivery model is permitted by the licenses and permissions applicable to StarSky, Stellarium-derived material, Unity, included media, and external data.

Because StarSky includes GPL-derived work, do not assume that possession of a Unity license alone resolves open-source compatibility. Obtain qualified legal advice for commercial distribution, closed distribution, app-store delivery, or any other release that combines StarSky with the Unity runtime.

## Contributor checklist

Before adding code, assets, or data:

1. Confirm that the contributor has the right to provide the material.
2. Confirm that its license is compatible with `GPL-2.0-or-later` for repository inclusion.
3. Add source, author, copyright, and license notices where required.
4. Update `NOTICE.md` or `THIRD_PARTY_NOTICES.md` for material third-party additions.
5. Keep external catalog packages outside the source repository.

For authoritative terms, consult the original licenses and official legal documentation linked in the repository notices.
