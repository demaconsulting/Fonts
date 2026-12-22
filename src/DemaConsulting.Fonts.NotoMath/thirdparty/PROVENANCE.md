# Provenance of the Noto Math Font

This document records where the font file embedded in the `DemaConsulting.Fonts.NotoMath` package came from. It is
embedded in the assembly (read it with `NotoMathFonts.Collection.Provenance`) and packed in the NuGet package as
`licenses/thirdparty/PROVENANCE.md`. The folder is named `thirdparty` so that the spelling and Markdown checks of the
repository skip the vendored files.

## Noto Sans Math Regular 3.000

- **Font**: `NotoSansMath-Regular.ttf`, family "Noto Sans Math", Regular, TrueType outlines, with an OpenType `MATH`
  table
- **Project**: <https://github.com/notofonts/math>
- **Version**: 3.000 (`Version 3.000; ttfautohint (v1.8.4.7-5d5b)` in the `name` table)
- **Source**: the file that Google Fonts publishes,
  `https://github.com/google/fonts/raw/dbd1ab6e65dc59bcda3ca8de9fd372f58f98e0af/ofl/notosansmath/NotoSansMath-Regular.ttf`
  (google/fonts commit `dbd1ab6e65dc59bcda3ca8de9fd372f58f98e0af`, 2024-06-27, "Remove unwanted glyph"; the file is
  unchanged on the main branch)
- **Not the project release archive**: the release `NotoSansMath-v3.000` of the project (published 2024-06-05; tag
  `NotoSansMath-v3.000`, tag commit `480fb49a4a43189ad0f8f27415e76fd1317ecab9`) contains an earlier build of the same
  version string (`googlefonts/ttf/NotoSansMath-Regular.ttf`, 1,015,684 bytes, SHA-256
  `FE380412E05C2CCA4B712644C58ED38ED7B1E3153BC483A8B38725FA487B8830`, not used). The Google Fonts file is the later
  build and is the one that CanvasNet 0.3.0 bundles
- **Retrieved**: 2026-12-21 (the file is byte-identical to the Google Fonts file at the commit above and to the copy
  that CanvasNet 0.3.0 bundles)
- **Modification**: none; the file is the unmodified upstream file
- **License**: SIL Open Font License, Version 1.1 (`OFL.txt`), SPDX identifier `OFL-1.1-no-RFN`. Copyright 2022 The
  Noto Project Authors (<https://github.com/notofonts/math>); the font states no Reserved Font Name.

## License text

`OFL.txt` is the license file of the project release archive (`OFL.txt` of `NotoSansMath-v3.000.zip`, 4380 bytes,
SHA-256 `C9C63B8ED6CF76B2CE0C58B241ACFC1195C2C928334C989C7047CBDAC58773D9`), shipped unmodified. The license allows
bundling, embedding, and redistributing the font with software, provided that the copyright notice and the license
text accompany it and that the font is not sold by itself. This package satisfies the condition by shipping `OFL.txt`
and this document in the NuGet package under `licenses/thirdparty/`, and by returning the license text from
`NotoMathFonts.Collection.LicenseText`.

## Coverage

The font maps ∑ U+2211, ∫ U+222B, ≤ U+2264, and ≥ U+2265, and all printable ASCII characters. The tests assert the four
mathematical characters.

## SHA-256 of the files

The checksum below is the contract that the tests verify: the embedded font must hash to the value recorded here. The
line holds the lowercase SHA-256 checksum, two spaces, and the file name.

```text
3f495fe933c06786e4d5f6d86b8ee70b6753a68ee3b9d87528726de0f6e2c47d  NotoSansMath-Regular.ttf
```

Size in bytes: NotoSansMath-Regular 1015396.

## Updating

Download the new file, verify its SHA-256, replace it, update this document (version, source, and the checksum above),
the font table in `NotoMathFonts.cs`, and the test expectations that name the version, then run the tests of the package
and the OTS tests, which embed the very file that ships.
