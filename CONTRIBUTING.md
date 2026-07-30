# Contributing to StarSky

Contributions are welcome when they preserve catalog provenance, numerical intent, runtime compatibility, and the repository's licensing obligations.

## Development environment

- Use Unity `6000.0.58f2` when modifying serialized Unity assets. Propose editor upgrades as dedicated changes.
- Open `Assets/StarSky.unity` for runtime verification.
- Supply a compatible GaiaCatalogExtensions root through `STARSKY_GAIA_CATALOG_EXTENSIONS_PATH` or the `StarSkyRenderer.gaiaCatalogExtensionsPath` Inspector field.
- Keep `Library`, `Temp`, `Logs`, `UserSettings`, build output, IDE state, and local catalogs out of commits.

## Change requirements

- Preserve matching `.meta` files when moving or renaming Unity assets.
- Keep the public project name, scene names, UI labels, and documentation consistently branded as StarSky.
- Do not introduce a bundled shallow catalog or an in-repository catalog-building pipeline.
- Do not commit Gaia or Hipparcos source data, processed `.sgc` files, credentials, or machine-specific paths.
- Document any binary-format compatibility change in `Docs/CATALOG.md` and bump the relevant format version.
- Retain Stellarium-derived-code and asset attribution in source headers, `NOTICE.md`, and `THIRD_PARTY_NOTICES.md`.
- Update user-facing documentation when controls, configuration, requirements, or supported behavior change.

## Validation

Before submitting a change:

1. Open the project with the pinned Unity version and confirm that all scripts and shaders compile.
2. Run `Assets/StarSky.unity` against a compatible GaiaCatalogExtensions package with all enabled datasets present.
3. Exercise catalog reload, panning, zooming, projection selection, and the `F2` control panel.
4. Confirm that no generated cache, local data, secrets, absolute paths, or unrelated binary output is included.
5. Review `git diff` for accidental Unity serialization churn.
6. Build the Windows x86_64 Player and confirm that it starts windowed, can be resized without a blurred stretched framebuffer, and can switch fullscreen with `Alt+Enter`.
7. Verify the control panel at 1280×720, 1600×900, 1920×1080, and a high-DPI desktop scale; test panel move, resize, reset, scroll, and F2 collapse.
8. Follow `Docs/RELEASE_GUIDE.zh-CN.md` for tagged releases.

## Licensing of contributions

By submitting a contribution, you confirm that you have the right to provide it under `GPL-2.0-or-later` as part of StarSky. Do not submit code, data, media, or other material whose license is incompatible with this repository or whose provenance cannot be documented.
