# Provenance of the Noto Sans Fonts

This document records where the font files embedded in the `DemaConsulting.Fonts.NotoSans` package came from. It is
embedded in the assembly (read it with `NotoSansFonts.Collection.Provenance`) and packed in the NuGet package as
`licenses/thirdparty/PROVENANCE.md`. The folder is named `thirdparty` so that the spelling and Markdown checks of the
repository skip the vendored files.

## Noto Sans 2.015 (unmodified upstream static files)

- **Fonts**: four TrueType faces of the family "Noto Sans": Regular (weight 400), Bold (700), Italic (400, italic), and
  Bold Italic (700, italic)
- **Project**: <https://github.com/notofonts/latin-greek-cyrillic> (release tag `NotoSans-v2.015`, tag object
  `0aabc14885f9edaf467f05a2499a1a00c09f0b56`, tag commit `c4a321e123e4d4ff315f57f4e0adf294fe3a95be`, released
  2024-11-20)
- **Version**: 2.015 (`Version 2.015; ttfautohint (v1.8.4.7-5d5b)` in the `name` table)
- **Source**: the release asset `NotoSans-v2.015.zip`,
  `https://github.com/notofonts/latin-greek-cyrillic/releases/download/NotoSans-v2.015/NotoSans-v2.015.zip` (the only
  asset of the release, 117,491,253 bytes)
- **Archive SHA-256**: `0C34DF072A3FA7EFBB7CBF34950E1F971A4447CFFE365D3A359E2D4089B958F5` (computed after the download;
  GitHub publishes no digest for the asset)
- **Build**: the `full` build, folder `NotoSans/full/ttf/` of the archive (the files are hinted with ttfautohint). The
  archive has two more static builds, `hinted` and `unhinted`; they are not used, because they lack 129 Devanagari
  characters that the `full` build maps. The `full` build maps the same 3,094 characters as the Noto Sans Regular that
  earlier versions of this package shipped (Italic and Bold Italic map 3,091; upstream designed them without three of
  them).
- **Files** (path inside the archive, size in bytes):

  | File | Path in the archive | Bytes |
  | --- | --- | --- |
  | `NotoSans-Regular.ttf` | `NotoSans/full/ttf/NotoSans-Regular.ttf` | 825628 |
  | `NotoSans-Bold.ttf` | `NotoSans/full/ttf/NotoSans-Bold.ttf` | 838072 |
  | `NotoSans-Italic.ttf` | `NotoSans/full/ttf/NotoSans-Italic.ttf` | 845312 |
  | `NotoSans-BoldItalic.ttf` | `NotoSans/full/ttf/NotoSans-BoldItalic.ttf` | 853344 |

- **Retrieved**: 2026-12-25
- **Modification**: none; the files are the unmodified files of the archive, byte for byte, and everyone can reproduce
  them by downloading the archive, checking its SHA-256 above, and extracting the four files from the path above; the
  checksums below are those of the extracted files
- **License**: SIL Open Font License, Version 1.1 (`OFL.txt`), SPDX identifier `OFL-1.1-no-RFN`. Copyright 2022 The
  Noto Project Authors (<https://github.com/notofonts/latin-greek-cyrillic>); this is the copyright line in the `name`
  table of each of the four fonts, and the fonts state no Reserved Font Name.
- **Verified**: the SHA-256 of every extracted file was computed and compared with the values below; the `name` table,
  the weight class (`OS/2`), the style bits (`head.macStyle`), and the absence of the variation tables were read with
  fontTools and by the tests of the package, and the tests compare the embedded files with the checksums below.

### Earlier Regular file (replaced)

Earlier versions of this package shipped only Noto Sans Regular, and that file was derived, not downloaded: a static
instance (weight 400, width 100) that was cut from the upstream variable font `NotoSans[wdth,wght].ttf` with the
fontTools instancer (SHA-256 `a418a363d888a62fdee997e89cd0b237d911ec154be340ee75a5da2ca4e97ef7`, 646,160 bytes). It was
replaced by the unmodified upstream `NotoSans-Regular.ttf` of the same version, so that all four faces come from the
same upstream build and every file can be reproduced bit for bit from the release archive. The bytes and the checksum of
`NotoSans-Regular.ttf` changed (the file is hinted and about 180,000 bytes larger). The version, the family and
style names, the character set (3,094 characters), the advance widths, and the vertical metrics are the same.

## License text

`OFL.txt` is the license file of the project repository (`OFL.txt` at the root of
`https://github.com/notofonts/latin-greek-cyrillic`, identical at the tag `NotoSans-v2.015`, on the main branch, and in
the release archive, 4396 bytes, SHA-256 `CEE9892F9F0CC8FE882C9E9537EE6A89621D86EE7CEAF70B02E2B2B1C25C061A`), shipped
unmodified. Its copyright line, "Copyright 2022 The Noto Project Authors
(https://github.com/notofonts/latin-greek-cyrillic)", is the copyright line of the fonts. The license allows bundling,
embedding, modifying, and redistributing the fonts with software, provided that the copyright notice and the license
text accompany them and that the fonts are not sold by themselves. This package satisfies the condition by shipping
`OFL.txt` and this document in the NuGet package under `licenses/thirdparty/`, and by returning the license text from
`NotoSansFonts.Collection.LicenseText`.

## Coverage

Each font maps all 95 printable ASCII characters (U+0020 to U+007E), the basic Latin range. The tests assert that
range.

## SHA-256 of the files

The checksums below are the contract that the tests verify: every embedded font must hash to the value recorded here.
Each line holds the lowercase SHA-256 checksum, two spaces, and the file name.

```text
3a08a47daa00cade516425c15c57615aef2fd418ec9811a7b9f465088f92cc05  NotoSans-Bold.ttf
2e34b41a4b9c234b1be7dff6d06cba18811ecb694b41350873edf0ec16a0f0fa  NotoSans-BoldItalic.ttf
126522ae1bb9cd92120287fc47dfc74ef981e73931d93e52c565fb7e09b2d74a  NotoSans-Italic.ttf
f5f552c8c5edb61fe6efb824baf4d4de47b1a8689ab4925ff43f7bd6a4ebece5  NotoSans-Regular.ttf
```

Sizes in bytes: NotoSans-Bold 838072, NotoSans-BoldItalic 853344, NotoSans-Italic 845312, NotoSans-Regular 825628;
`OFL.txt` 4396.

## Updating

Download the new release archive, record its SHA-256, extract the four files of the `full/ttf` folder, and replace the
files here; update the release, the tag, the archive checksum, the sizes, and the file checksums in this document, the
version in `NotoSansFonts.cs` and the SBOM decoration, and the test expectations that name the version, and run the tests
of the package and the OTS tests, which embed the very files that ship. If the new release does not map the same
characters (check Devanagari), the coverage statements in the documentation change too.
