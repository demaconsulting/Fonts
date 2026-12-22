# Provenance of the Liberation Fonts

This document records where the font files embedded in the `DemaConsulting.Fonts.Liberation` package came from. It is
embedded in the assembly (read it with `LiberationFonts.Collection.Provenance`) and packed in the NuGet package as
`licenses/thirdparty/PROVENANCE.md`. The folder is named `thirdparty` so that the spelling and Markdown checks of the repository
skip the vendored files.

## Liberation Fonts 2.1.5

- **Fonts**: twelve TrueType faces: Liberation Sans, Liberation Serif, and Liberation Mono, each in Regular, Bold,
  Italic, and Bold Italic
- **Folder**: `liberation-fonts-2.1.5/` (the fonts, `LICENSE`, and `AUTHORS`)
- **Project**: <https://github.com/liberationfonts/liberation-fonts>
- **Version**: 2.1.5 (release published 2021-09-30; tag commit `4b0192046158094654e865245832c66d2104219e`)
- **Source**: `https://github.com/liberationfonts/liberation-fonts/files/7261482/liberation-fonts-ttf-2.1.5.tar.gz`
  (the binary TrueType archive linked from release 2.1.5, 2,385,008 bytes)
- **Archive SHA-256**: `7191C669BF38899F73A2094ED00F7B800553364F90E2637010A69C0E268F25D0`
- **Retrieved**: 2026-12-21 (the files are byte-identical to the archive content and to the copies that PrintMark and
  CanvasNet 0.3.0 bundle)
- **Modification**: none; the files are the unmodified upstream files
- **License**: SIL Open Font License, Version 1.1 (`liberation-fonts-2.1.5/LICENSE`), SPDX identifier `OFL-1.1-RFN`.
  Digitized data copyright (c) 2010 Google Corporation with Reserved Font Names Arimo, Tinos and Cousine; copyright
  (c) 2012 Red Hat, Inc. with Reserved Font Name Liberation. Because the fonts are not modified, the restriction on
  the use of the Reserved Font Names by modified versions does not apply.

The license allows bundling, embedding, and redistributing the fonts with software, provided that the copyright notice
and the license text accompany them and that the fonts are not sold by themselves. This package satisfies the condition
by shipping `LICENSE`, `AUTHORS`, and this document in the NuGet package under `licenses/thirdparty/`, and by returning the license
text from `LiberationFonts.Collection.LicenseText`.

## SHA-256 of the files

The checksums below are the contract that the tests verify: every embedded font must hash to the value recorded here.
Each line holds the lowercase SHA-256 checksum, two spaces, and the file name.

```text
bd62a0672d0b9b6710b01df434c80ad54fa5f0835207eb7b17b7a761463067bb  LiberationMono-Bold.ttf
79451f3c09fe25116098853b7a2ca6e2436220ccc11af022979adbcf195be130  LiberationMono-BoldItalic.ttf
605c01c711b44480a7508d349dfbf3264e81fa43d69e61cfa7d10b86e764c4d1  LiberationMono-Italic.ttf
f2b83c763e8afd21709333370bed4774337fae82267937e2b5aea7e2fbd922c1  LiberationMono-Regular.ttf
788abee4c806d660e8aee46689dd8540cd4bb98da03dcc9d171ce3efd99a9173  LiberationSans-Bold.ttf
698da70fc191cc5f33ad4d6d3fe830fe4624b898ea2e3169955928b7c491f1ee  LiberationSans-BoldItalic.ttf
e5bae5c4cde31f22142753855f4f8fb86da6ff39955ed3c0a11248b0d16948b0  LiberationSans-Italic.ttf
76d04c18ea243f426b7de1f3ad208e927008f961dc5945e5aad352d0dfde8ee8  LiberationSans-Regular.ttf
d754ba427cfe0bca54ae052384baa8f842da5bd6550ad4da024ac441e7a7d5ce  LiberationSerif-Bold.ttf
f17db8af71e24d2066b587546021d4f0b296be389512b658dec3c09affeb11a7  LiberationSerif-BoldItalic.ttf
0e3dea9f8d613e006ccfa62201f33e265d19167bd0907725c3e145368b04fc2e  LiberationSerif-Italic.ttf
058ea80864aef09a23f45cbec2bb5400bc3dfbdea01c3f10538a21fcb497fb74  LiberationSerif-Regular.ttf
```

Sizes in bytes: LiberationMono-Bold 307996, LiberationMono-BoldItalic 284068, LiberationMono-Italic 281536,
LiberationMono-Regular 319508, LiberationSans-Bold 414456, LiberationSans-BoldItalic 408996, LiberationSans-Italic
415816, LiberationSans-Regular 410712, LiberationSerif-Bold 370096, LiberationSerif-BoldItalic 376772,
LiberationSerif-Italic 375632, LiberationSerif-Regular 393576; `LICENSE` 4414 (SHA-256
`93FED46019C38BBE566B479D22148E2E8A1E85ADA614ACCB0211C37B2C61C19B`), `AUTHORS` 379 (SHA-256
`B627404917EF824675CB24C32E2FACD0B57650627955F3FC3D8A8863C5D0ADFC`).

## Updating

Download the new archive, verify its SHA-256 against the release, replace the files in a new versioned folder, update
this document (version, source, archive checksum, and the checksum block above), the project file entries that embed and
pack the files, and the font table in `LiberationFonts.cs`, then run the tests of the package and the OTS tests, which
embed the very files that ship.
