# Provenance of the Noto Sans Font

This document records where the font file embedded in the `DemaConsulting.Fonts.NotoSans` package came from. It is
embedded in the assembly (read it with `NotoSansFonts.Collection.Provenance`) and packed in the NuGet package as
`licenses/thirdparty/PROVENANCE.md`. The folder is named `thirdparty` so that the spelling and Markdown checks of the
repository skip the vendored files.

## Noto Sans Regular 2.015 (a derived static instance)

- **Font**: `NotoSans-Regular.ttf`, family "Noto Sans", Regular, TrueType outlines
- **Project**: <https://github.com/notofonts/latin-greek-cyrillic> (release tag `NotoSans-v2.015`, tag commit
  `0aabc14885f9edaf467f05a2499a1a00c09f0b56`)
- **Version**: 2.015 (`Version 2.015` in the `name` table)
- **This file is derived, not downloaded.** Noto Sans is published upstream as a variable font, and the project
  publishes no static `NotoSans-Regular.ttf` with these bytes: the static files of the project release (the `full`,
  `hinted`, and `unhinted` builds) are different builds, and none of them equals this file. The file in this package is a
  static instance that CanvasNet (the DEMA library that bundled the font first) cut from the upstream variable font with
  the fontTools instancer, and it is kept exactly as CanvasNet 0.3.0 ships it.
- **Source variable font**: `NotoSans[wdth,wght].ttf` as published in Google Fonts,
  `https://github.com/google/fonts/raw/2984c575fdce412ee02b2baaba67672b9a9434d8/ofl/notosans/NotoSans%5Bwdth,wght%5D.ttf`
  (google/fonts commit `2984c575fdce412ee02b2baaba67672b9a9434d8`, 2024-11-20, "Noto Sans: Version 2.015 added"; 2,049,096
  bytes, SHA-256 `BFB7BB691513F12E734DC346C03A03F784912432D7E3FA8E56EFCF906FE86B3D`)
- **Derivation command** (fontTools 4.66.1; this is the command that CanvasNet documents in its
  `Fonts/BundledFonts/README.md`):

  ```text
  python -m fontTools.varLib.instancer "NotoSans[wdth,wght].ttf" wght=400 wdth=100 -o NotoSans-Regular.ttf --update-name-table
  ```

- **Reproducibility**: not bit for bit. Running the command above on the source variable font gives a file of the same
  size (646,160 bytes) that is identical to the vendored file table for table, except for the `head` table, whose
  `modified` timestamp (and with it the table checksum and the checksum adjustment of the whole file) is the time of the
  run. For that reason the vendored bytes are the reference, and the SHA-256 below is the contract; whoever wants to
  verify the content can rerun the command and compare every table except `head`.
- **Retrieved**: 2026-12-21 (the file is byte-identical to the copy that CanvasNet 0.3.0 bundles)
- **Modification**: the instancing described above (weight 400, width 100, name table updated); no other change
- **License**: SIL Open Font License, Version 1.1 (`OFL.txt`), SPDX identifier `OFL-1.1-no-RFN`. Copyright 2022 The
  Noto Project Authors (<https://github.com/notofonts/latin-greek-cyrillic>); the font states no Reserved Font Name,
  so the instanced file may keep the name "Noto Sans".

## License text

`OFL.txt` is the license file of the project repository (`OFL.txt` at the root of
`https://github.com/notofonts/latin-greek-cyrillic`, identical at the tag `NotoSans-v2.015` and on the main branch, 4396
bytes, SHA-256 `CEE9892F9F0CC8FE882C9E9537EE6A89621D86EE7CEAF70B02E2B2B1C25C061A`), shipped unmodified. The license
allows bundling, embedding, modifying, and redistributing the font with software, provided that the copyright notice and
the license text accompany it and that the font is not sold by itself. This package satisfies the condition by shipping
`OFL.txt` and this document in the NuGet package under `licenses/thirdparty/`, and by returning the license text from
`NotoSansFonts.Collection.LicenseText`.

## Coverage

The font maps all 95 printable ASCII characters (U+0020 to U+007E), the basic Latin range. The tests assert that range.

## SHA-256 of the files

The checksum below is the contract that the tests verify: the embedded font must hash to the value recorded here. The
line holds the lowercase SHA-256 checksum, two spaces, and the file name.

```text
a418a363d888a62fdee997e89cd0b237d911ec154be340ee75a5da2ca4e97ef7  NotoSans-Regular.ttf
```

Size in bytes: NotoSans-Regular 646160.

## Updating

Cut a new instance from the new upstream variable font with the command above, record the new source commit, version, and
checksum in this document, update the font table in `NotoSansFonts.cs` and the test expectations that name the version,
and run the tests of the package and the OTS tests, which embed the very file that ships. A new instance has a new
checksum even when nothing else changed.
