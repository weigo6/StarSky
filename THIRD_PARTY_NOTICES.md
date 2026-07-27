# Third-party notices

This document summarizes important third-party software, assets, and data-provenance considerations. It does not replace the corresponding license, terms, or official attribution instructions.

## Stellarium 26.2

StarSky contains translated or adapted algorithms and two texture assets from Stellarium. Those portions are licensed under GNU General Public License version 2 or any later version. StarSky is therefore distributed under `GPL-2.0-or-later`.

- Project: <https://github.com/Stellarium/stellarium>
- Repository license text: `LICENSE`
- Detailed attribution: `NOTICE.md`

No Stellarium shallow star catalog is included or used by the release project.

## Gaia, Hipparcos, and external astronomical data

The required GaiaCatalogExtensions runtime package, including its mixed Hipparcos–Gaia primary dataset and optional Gaia supplement datasets, is supplied separately and is not part of this repository. Software licensing does not replace scientific-data provenance and citation requirements.

Catalog producers and redistributors should review the terms and citation guidance for every source dataset used in their processed product. Relevant Gaia resources include:

- Gaia DR3 credit and citation instructions: <https://gea.esac.esa.int/archive/documentation/GDR3/Miscellaneous/sec_credit_and_citation_instructions/>
- Gaia Archive: <https://gea.esac.esa.int/archive/>
- Common Gaia credit: ESA/Gaia/DPAC

This repository does not grant rights to redistribute any separately supplied catalog.

## Unity

Unity Editor, the Unity runtime, and Unity built-in packages are acquired separately and remain governed by Unity's applicable licenses and terms. They are not relicensed under the StarSky GPL license.

Publishing project source and distributing a compiled Unity Player are distinct compliance questions. A compiled player combines GPL-derived StarSky code with the Unity runtime. Distributors should obtain qualified legal advice and verify that they have all permissions required for their intended distribution model.

- Unity legal information: <https://unity.com/legal>
- Unity Companion License: <https://unity.com/legal/licenses/unity-companion-license>
- GNU GPL compatibility FAQ: <https://www.gnu.org/licenses/gpl-faq.en.html#GPLIncompatibleLibs>
