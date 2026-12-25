# Provenance of the Montserrat Fonts

This document records where the font files embedded in the `DemaConsulting.Fonts.Montserrat` package came from. It is
embedded in the assembly (read it with `MontserratFonts.Collection.Provenance`) and packed in the NuGet package as
`licenses/thirdparty/PROVENANCE.md`. The folder is named `thirdparty` so that the spelling and Markdown checks of the
repository skip the vendored files.

## Montserrat 7.222 (unmodified upstream static files)

- **Fonts**: six TrueType faces of the family "Montserrat": Light (weight 300), Regular (400), Bold (700), ExtraBold
  (800), Italic (400, italic), and Bold Italic (700, italic)
- **Project**: <https://github.com/JulietaUla/Montserrat> (tag `v7.222`, commit
  `5dae7a4ef9c0bf9fe48dc54fd1076eefaa0a8c7e`, committed and released 2021-08-11; the tag points directly at the commit)
- **Version**: 7.222 (`Version 7.222` in the `name` table of every font)
- **Source**: the folder `fonts/ttf` of the tag, one URL per file:
  `https://raw.githubusercontent.com/JulietaUla/Montserrat/v7.222/fonts/ttf/{file name}`. The folder holds 36 static
  TrueType files (the 18 faces of Montserrat and the 18 of Montserrat Alternates); only the six files below are used,
  the other 30 are not shipped.
- **Files** (size in bytes; the git blob SHA-1 is the object id of the file in the upstream repository, which GitHub
  reports for the tag, and was compared with the id that `git hash-object` computes for the downloaded file):

  | File | Bytes | Git blob SHA-1 |
  | --- | --- | --- |
  | `Montserrat-Light.ttf` | 279656 | `76bb21cc36d15ff8309e6829927b5d20448295dd` |
  | `Montserrat-Regular.ttf` | 280388 | `83276de86167016870876bb78e2f1688b3aaa957` |
  | `Montserrat-Bold.ttf` | 280640 | `6fb32171a159c78ad3d2b95c93f562574a47a856` |
  | `Montserrat-ExtraBold.ttf` | 281920 | `fc3fa95239c408c02c489ae0c7e6cef60913076f` |
  | `Montserrat-Italic.ttf` | 287016 | `6b14e7d3c2caba0ce802187740d5b7eff3fe37d1` |
  | `Montserrat-BoldItalic.ttf` | 288132 | `7c58b15fe767b1b1b9ebf663b995bcfb2a205dff` |

- **Retrieved**: 2026-12-25
- **Modification**: none; the files are the unmodified files of the tag, byte for byte, and everyone can reproduce them
  by downloading them from the URLs above and comparing the checksums below
- **Faces and weights**: the files are static (TrueType outlines, no variation tables). The weight class (`OS/2`) of the
  files is 300, 400, 700, 800, 400, and 700, in the order of the table. Light and ExtraBold are not part of the
  Regular and Bold style pairs of the classic four-face families: their name ID 1 is "Montserrat Light" and
  "Montserrat ExtraBold", and the family "Montserrat" is in the typographic family name (name ID 16), so a user of the
  package selects them by weight, not by the bold flag.
- **License**: SIL Open Font License, Version 1.1 (`OFL.txt`), SPDX identifier `OFL-1.1-no-RFN`. Copyright 2011 The
  Montserrat Project Authors (<https://github.com/JulietaUla/Montserrat>); this is the copyright line in the `name`
  table of each of the six fonts, and `OFL.txt` states no Reserved Font Name.
- **Verified**: the SHA-256 of every file was computed and compared with the values below, the git blob SHA-1 of every
  file was compared with the id of the upstream repository, and the `name` table, the weight class (`OS/2`), the style
  bits (`head.macStyle`), the license fields (`fsType` 0, embedding allowed), and the absence of the variation tables
  were read with fontTools and by the tests of the package; the tests compare the embedded files with the checksums
  below.

## License text

`OFL.txt` is the license file of the project repository (`OFL.txt` at the root of
`https://github.com/JulietaUla/Montserrat`, tag `v7.222`, 4392 bytes with line feeds only, git blob SHA-1
`f435ed8b5e8e747333eee3a0382b35621430ef2b`, SHA-256
`41F82BB4D24B304F30F7136BC47ABDD083782E4265C984160F5649D1E78EA49C`), shipped unmodified. Its copyright line,
"Copyright 2011 The Montserrat Project Authors (https://github.com/JulietaUla/Montserrat)", is the copyright line of the
fonts. The license allows bundling, embedding, modifying, and redistributing the fonts with software, provided that the
copyright notice and the license text accompany them and that the fonts are not sold by themselves. This package
satisfies the condition by shipping `OFL.txt` and this document in the NuGet package under `licenses/thirdparty/`, and
by returning the license text from `MontserratFonts.Collection.LicenseText`.

## Coverage

All six fonts map the same 970 characters. Each maps all 95 printable ASCII characters (U+0020 to U+007E), the basic
Latin text range; the tests assert that range. The fonts also map all of Latin-1 Supplement, Latin Extended-A, the 102
characters of the Vietnamese alphabet (with its tone marks), the basic Cyrillic letters of Russian, Ukrainian,
Belarusian, Bulgarian, Serbian, and Macedonian (U+0400 to U+045F), and common punctuation and currency symbols (for
example the euro sign and the ruble sign). They do not map Greek letters (only four symbols that are also Greek
letters: U+0394, U+03A9, U+03BC, and U+03C0), Arabic, Hebrew, Thai, CJK, or emoji.

## SHA-256 of the files

The checksums below are the contract that the tests verify: every embedded font must hash to the value recorded here.
Each line holds the lowercase SHA-256 checksum, two spaces, and the file name.

```text
4e6d93bc38122c371acb8dc0dbefbf2649c235191e1be136bb5720546d719808  Montserrat-Bold.ttf
9a2f1e3179e3a9254cb09c0cb2f7fccab0ad00863ddcb5cb5abf89c036125dda  Montserrat-BoldItalic.ttf
1b364c3400bf7b1cc2c47a25dd0d3edd8331da451412aa5539080f78f8f70b63  Montserrat-ExtraBold.ttf
928e6fc816a1502dc21514f38ae5f9e6d59ca6a857fa96eeb1e63756aa3e6233  Montserrat-Italic.ttf
558059a690df85c773135e5f58582897238d595cdec7f86765e6db10df368937  Montserrat-Light.ttf
6eabd0fb8e3066b6155bac338ef5a6c35b9963ab3f39be7c67edc4a99d870699  Montserrat-Regular.ttf
```

Sizes in bytes: Montserrat-Bold 280640, Montserrat-BoldItalic 288132, Montserrat-ExtraBold 281920, Montserrat-Italic
287016, Montserrat-Light 279656, Montserrat-Regular 280388; `OFL.txt` 4392.

## Updating

Download the six files of the new tag from `fonts/ttf` (and `OFL.txt` from the root), compare the git blob SHA-1 of each
file with the id that GitHub reports for the tag, record the SHA-256, and replace the files here; update the tag, the
commit, the sizes, the blob ids, and the file checksums in this document, the version in `MontserratFonts.cs` and the
SBOM decoration, and the test expectations that name the version, and run the tests of the package and the OTS tests,
which embed the very files that ship. If the new release maps other characters, the coverage statements in the
documentation change too. Other faces of the family (for example Medium or Semi Bold) can be added the same way with the
weight constructor of `FontFace`.
