## Noto Sans Math

### Purpose

The Noto Sans Math font (version 3.000) is the typeface that the Fonts Noto Math package embeds and ships. It is part of
the Noto font family of the Noto Project, which aims at covering all of Unicode, and covers the mathematical operators,
symbols, and alphanumerics, with an OpenType MATH table for math layout. It is licensed under the SIL Open Font License
1.1, which allows bundling and redistribution with software provided that the copyright notice and the license text
accompany the font and that the font is not sold by itself. DEMA's libraries (PrintMark and CanvasNet) bundle the same
font; this package is the single source of it.

### Features Used

- **One face**: Noto Sans Math in the Regular style only, as a TrueType font with TrueType (`glyf`) outlines, whose
  embedding permission (`fsType`) is 0, and with an OpenType `MATH` table
- **Identity and style data**: the family and style names (`name` table), the weight class (`OS/2`), and the bold and
  italic flags (`head` and `OS/2`), which must agree with the face that the package declares
- **Character coverage**: the font maps the summation sign U+2211, the integral U+222B, and the comparisons U+2264 and
  U+2265; this is the exact set that the verification tests assert, other characters that the font happens to cover are
  not relied on
- **Unmodified content**: the SHA-256 checksum of the file, recorded in the provenance document
- **License text and attribution**: `OFL.txt` (the SIL Open Font License 1.1 with the copyright notice of the Noto
  Project Authors; no Reserved Font Name)

### Integration Pattern

The file is shipped unmodified. It is the file that Google Fonts publishes for version 3.000, which is a later build
than the one in the release archive of the project; the provenance document records the exact source and the reason. It
lives under `thirdparty/` in the project folder `src/DemaConsulting.Fonts.NotoMath/`, next to `thirdparty/OFL.txt` and
`thirdparty/PROVENANCE.md` (source, version, and the checksum of the file). The project file embeds the font, the
license, and the provenance as manifest resources with fixed names, so loading never touches the file system or the
installed fonts, and packs the license and the provenance as plain files under `licenses/`. The `NotoMathFonts` unit
wraps the font in a `FontFace` and a `FontCollection`; a face is immutable and shared. The embedded SBOM records the
font as a data component with the license `OFL-1.1-no-RFN` (`sbom-decoration.yaml`). Updating the font means replacing
the file, updating the provenance document and the font table in `NotoMathFonts.cs`, and re-running the verification
tests (`test/OtsSoftwareTests/NotoSansMathTests.cs`), which read the very file that ships.
