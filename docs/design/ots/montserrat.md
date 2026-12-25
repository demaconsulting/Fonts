## Montserrat

### Purpose

The Montserrat fonts (version 7.222) are the typeface that the Fonts Montserrat package embeds and ships. Montserrat is
a geometric sans-serif family of the Montserrat Project Authors with a wide weight range that covers Latin
(including Vietnamese) and Cyrillic text. The fonts are licensed under the SIL Open Font License 1.1, which allows
bundling, modifying, and redistributing with software provided that the copyright notice and the license text
accompany the fonts and that the fonts are not sold by themselves. DEMA's libraries (PrintMark and CanvasNet) can offer
the family for documents and diagrams in a light, regular, bold, and extra bold weight; this package is the single
source of it.

### Features Used

- **Six faces**: Montserrat Light (weight 300), Regular (400), Bold (700), ExtraBold (800), Italic (400, italic), and
  Bold Italic (700, italic), each a TrueType font with TrueType (`glyf`) outlines, whose embedding permission
  (`fsType`) is 0, and without variation tables (they are static fonts)
- **Identity and style data**: the family and style names (`name` table; Light and ExtraBold state the family
  "Montserrat" in the typographic family name, name ID 16, and the style in name ID 17), the weight class (`OS/2`),
  and the italic flags (`head` and `OS/2`), which must agree with the faces that the package declares
- **Character coverage**: each font maps the same 970 characters; the verification tests assert all 95 printable ASCII
  characters (U+0020 to U+007E), Latin-1 Supplement, Latin Extended-A, the Vietnamese alphabet, and the basic Cyrillic
  letters (U+0400 to U+045F), and that there are no Greek letters, Arabic, Hebrew, Thai, or CJK characters; other
  characters that the fonts happen to cover are not relied on
- **Recorded checksums**: the SHA-256 checksum of every file, recorded in the provenance document
- **Disclosed origin**: the provenance document states that the files are the unmodified static files of the upstream
  tag, with the project, the tag, the commit, and the source and git blob id of every file
- **License text and attribution**: `OFL.txt` (the SIL Open Font License 1.1 with the copyright notice of the Montserrat
  Project Authors; no Reserved Font Name), whose copyright line is also the copyright line in the `name` table of every
  font

### Integration Pattern

The files are unmodified upstream files: `Montserrat-Light.ttf`, `Montserrat-Regular.ttf`, `Montserrat-Bold.ttf`,
`Montserrat-ExtraBold.ttf`, `Montserrat-Italic.ttf`, and `Montserrat-BoldItalic.ttf` from the folder `fonts/ttf` of the
tag `v7.222` of the Montserrat project (the repository, the tag, and the commit are named in the provenance document).
The upstream repository publishes the static files in its git tree, so no archive and no derived instance is involved:
the git blob id of each file equals the id that GitHub reports for the tag. The provenance document records the source,
the path, the git blob id, and the SHA-256 checksum of every file. The files live under `thirdparty/` in the project
folder `src/DemaConsulting.Fonts.Montserrat/`, next to `thirdparty/OFL.txt` and `thirdparty/PROVENANCE.md`. The project
file embeds the fonts, the license, and the provenance as manifest resources with fixed names, so loading never touches
the file system or the installed fonts, and packs the license and the provenance as plain files under `licenses/`. The
`MontserratFonts` unit wraps each font in a `FontFace` with the weight of the file and the six in a `FontCollection`; a
face is immutable and shared. The embedded SBOM records the fonts as a data component with the license
`OFL-1.1-no-RFN` (`sbom-decoration.yaml`). Updating the fonts means downloading the files of the new tag, comparing
their git blob ids with the ids of the tag, replacing the files, updating the provenance document and the version in
`MontserratFonts.cs`, and re-running the verification tests (`test/OtsSoftwareTests/MontserratTests.cs`), which read the
very files that ship.
