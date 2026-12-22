# Provenance of the Noto Symbols Fonts

This document records where the font files embedded in the `DemaConsulting.Fonts.NotoSymbols` package came from. It is
embedded in the assembly (read it with `NotoSymbolsFonts.Collection.Provenance`) and packed in the NuGet package as
`licenses/thirdparty/PROVENANCE.md`. The folder is named `thirdparty` so that the spelling and Markdown checks of the
repository skip the vendored files.

## Noto Sans Symbols Regular 2.003

- **Font**: `NotoSansSymbols-Regular.ttf`, family "Noto Sans Symbols", Regular, TrueType outlines
- **Project**: <https://github.com/notofonts/symbols>
- **Version**: 2.003 (`Version 2.003` in the `name` table); release tag `NotoSansSymbols-v2.003`, tag commit
  `11e0c98fca62bbf9b0ce6516a792f4d5f332b91d`
- **Source**: `https://github.com/notofonts/symbols/releases/download/NotoSansSymbols-v2.003/NotoSansSymbols-v2.003.zip`,
  entry `NotoSansSymbols/unhinted/ttf/NotoSansSymbols-Regular.ttf` (the same bytes are published at
  `https://github.com/notofonts/notofonts.github.io/raw/main/fonts/NotoSansSymbols/unhinted/ttf/NotoSansSymbols-Regular.ttf`)
- **Release archive SHA-256**: `0C113CDCF6C31D050B80DAC39FBA2D804A6985281012E76E9220C0A00DA007F3` (6,607,022 bytes)
- **Retrieved**: 2026-12-21 (the file is byte-identical to the archive entry and to the copy that CanvasNet 0.3.0
  bundles)
- **Modification**: none; the file is the unmodified upstream file
- **License**: SIL Open Font License, Version 1.1 (`OFL.txt`), SPDX identifier `OFL-1.1-no-RFN`. Copyright 2022 The
  Noto Project Authors (<https://github.com/notofonts/symbols>); the font states no Reserved Font Name.

## Noto Sans Symbols 2 Regular 2.008

- **Font**: `NotoSansSymbols2-Regular.ttf`, family "Noto Sans Symbols 2", Regular, TrueType outlines
- **Project**: <https://github.com/notofonts/symbols>
- **Version**: 2.008 (`Version 2.008; ttfautohint (v1.8.4.7-5d5b)` in the `name` table); release tag
  `NotoSansSymbols2-v2.008`, tag commit `a7148cbc6c218439bf0676d9532175d4387e9f6f`
- **Source**: `https://github.com/notofonts/symbols/releases/download/NotoSansSymbols2-v2.008/NotoSansSymbols2-v2.008.zip`,
  entry `NotoSansSymbols2/googlefonts/ttf/NotoSansSymbols2-Regular.ttf` (the same bytes are published in Google Fonts,
  `https://github.com/google/fonts/raw/7b6724ac7ececc713e9ba93af309f7520c9a80a3/ofl/notosanssymbols2/NotoSansSymbols2-Regular.ttf`,
  commit `7b6724ac7ececc713e9ba93af309f7520c9a80a3`). The `full/ttf` variant of the same release is a different build
  (its `head.modified` time is three seconds earlier) and is not used
- **Release archive SHA-256**: `346C930BBE8EB946701A05C54E9C11A2094DEE1D93C387BF1771C0A3E335688F` (2,331,441 bytes)
- **Retrieved**: 2026-12-21 (the file is byte-identical to the archive entry and to the copy that CanvasNet 0.3.0
  bundles)
- **Modification**: none; the file is the unmodified upstream file
- **License**: SIL Open Font License, Version 1.1 (`OFL.txt`), SPDX identifier `OFL-1.1-no-RFN`. Copyright 2022 The
  Noto Project Authors (<https://github.com/notofonts/symbols>); the font states no Reserved Font Name.

## License text

`OFL.txt` is the license file of the upstream release archives (`OFL.txt`, 4383 bytes, SHA-256
`B118DD41337806A5D4797052C77CAF3BD096AED783E5EB21B4D11154351E1AC0`); both archives contain the same file, and it is
shipped unmodified. The license allows bundling, embedding, and redistributing the fonts with software, provided that the
copyright notice and the license text accompany them and that the fonts are not sold by themselves. This package
satisfies the condition by shipping `OFL.txt` and this document in the NuGet package under `licenses/thirdparty/`, and by
returning the license text from `NotoSymbolsFonts.Collection.LicenseText`.

## Coverage

The two fonts cover different symbols. Noto Sans Symbols 2 maps ✓ U+2713, ✔ U+2714, ✗ U+2717, ✘ U+2718, ⚠ U+26A0,
☐ U+2610, ☑ U+2611, and ☒ U+2612; Noto Sans Symbols maps none of them. The tests assert the coverage on the collection
as a whole.

## SHA-256 of the files

The checksums below are the contract that the tests verify: every embedded font must hash to the value recorded here.
Each line holds the lowercase SHA-256 checksum, two spaces, and the file name.

```text
6eea9cb4cd39269ea9f95ba5c2735f80ae74049dfc9e1a7c932a5cfc8f0c3030  NotoSansSymbols-Regular.ttf
7d5fb73b7ca67a6798101741f5d280a3d016a56a197afcd4199dbb57b4b82a21  NotoSansSymbols2-Regular.ttf
```

Sizes in bytes: NotoSansSymbols-Regular 145508, NotoSansSymbols2-Regular 1233128.

## Updating

Download the new release archive, verify its SHA-256, replace the files, update this document (version, source, archive
checksum, and the checksum block above), the font table in `NotoSymbolsFonts.cs`, and the test expectations that name the
versions, then run the tests of the package and the OTS tests, which embed the very files that ship.
