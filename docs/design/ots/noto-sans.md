## Noto Sans

### Purpose

The Noto Sans fonts (version 2.015) are the typeface that the Fonts Noto Sans package embeds and ships. They are part of
the Noto font family of the Noto Project, which aims at covering all of Unicode; Noto Sans covers Latin, Greek, and
Cyrillic text. They are licensed under the SIL Open Font License 1.1, which allows bundling, modifying, and
redistributing with software provided that the copyright notice and the license text accompany the fonts and that the
fonts are not sold by themselves. DEMA's libraries (PrintMark and CanvasNet) bundle the same fonts; this package is the
single source of them.

### Features Used

- **Four faces**: Noto Sans Regular (weight 400), Bold (700), Italic (400, italic), and Bold Italic (700, italic), each
  a TrueType font with TrueType (`glyf`) outlines, whose embedding permission (`fsType`) is 0, and without variation
  tables (they are static fonts)
- **Identity and style data**: the family and style names (`name` table), the weight class (`OS/2`), and the bold and
  italic flags (`head` and `OS/2`), which must agree with the faces that the package declares
- **Character coverage**: each font maps all 95 printable ASCII characters (U+0020 to U+007E); this is the exact set
  that the verification tests assert, other characters that the fonts happen to cover are not relied on
- **Recorded checksums**: the SHA-256 checksum of every file, recorded in the provenance document
- **Disclosed origin**: the provenance document states that the files are the unmodified static files of the upstream
  release, with the archive checksum and the path of every file in the archive
- **License text and attribution**: `OFL.txt` (the SIL Open Font License 1.1 with the copyright notice of the Noto
  Project Authors; no Reserved Font Name), whose copyright line is also the copyright line in the `name` table of every
  font

### Integration Pattern

The files are unmodified upstream files: the static `full/ttf` files `NotoSans-Regular.ttf`, `NotoSans-Bold.ttf`,
`NotoSans-Italic.ttf`, and `NotoSans-BoldItalic.ttf` of the release asset `NotoSans-v2.015.zip` of the Noto Sans project
(the repository is named in the provenance document). The `full` build is used because it maps the same 3,094 characters
(Italic and Bold Italic: 3,091) as the Regular instance that earlier versions of the package shipped; the other two
builds of the release lack the Devanagari characters. The package replaced that derived Regular instance (cut from the
variable font with the
fontTools instancer, which cannot be reproduced bit for bit) by the upstream file, so that all four faces come from the
same upstream build and can be reproduced from the release archive; the bytes and the checksum of the Regular file
changed, its character set, advance widths, and metrics did not. The provenance document records the release, the
archive and its SHA-256 checksum, the path and the checksum of every file, and this replacement. The files live under
`thirdparty/` in the project folder `src/DemaConsulting.Fonts.NotoSans/`, next to `thirdparty/OFL.txt` and
`thirdparty/PROVENANCE.md`. The project file embeds the fonts, the license, and the provenance as manifest resources
with fixed names, so loading never touches the file system or the installed fonts, and packs the license and the
provenance as plain files under `licenses/`. The `NotoSansFonts` unit wraps each font in a `FontFace` and the four in a
`FontCollection`; a face is immutable and shared. The embedded SBOM records the fonts as a data component with the
license `OFL-1.1-no-RFN` (`sbom-decoration.yaml`). Updating the fonts means downloading the new release archive,
replacing the files, updating the provenance document and the version in `NotoSansFonts.cs`, and re-running the
verification tests (`test/OtsSoftwareTests/NotoSansTests.cs`), which read the very files that ship.
