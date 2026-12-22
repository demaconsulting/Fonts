## Noto Sans Symbols

### Purpose

The Noto Sans Symbols (version 2.003) and Noto Sans Symbols 2 (version 2.008) fonts are the typefaces that the Fonts
Noto Symbols package embeds and ships. They are part of the Noto font family of the Noto Project, which aims at
covering all of Unicode, and are licensed under the SIL Open Font License 1.1, which allows bundling and redistribution
with software provided that the copyright notice and the license text accompany the fonts and that the fonts are not
sold by themselves. DEMA's libraries (PrintMark and CanvasNet) bundle the same fonts; this package is the single source
of them.

### Features Used

- **Two faces**: Noto Sans Symbols and Noto Sans Symbols 2, each in the Regular style only, as TrueType fonts with
  TrueType (`glyf`) outlines, whose embedding permission (`fsType`) is 0
- **Identity and style data**: the family and style names (`name` table), the weight class (`OS/2`), and the bold and
  italic flags (`head` and `OS/2`), which must agree with the face that the package declares
- **Character coverage**: together the two fonts map the check marks U+2713, U+2714, U+2717, and U+2718, the warning
  sign U+26A0, and the ballot boxes U+2610, U+2611, and U+2612; only Noto Sans Symbols 2 has them, and Noto Sans Symbols
  has none of them, so the verification tests assert the set for the collection and other characters that a face
  happens to cover are not relied on
- **Unmodified content**: the SHA-256 checksum of each file, recorded in the provenance document
- **License text and attribution**: `OFL.txt` (the SIL Open Font License 1.1 with the copyright notice of the Noto
  Project Authors; no Reserved Font Name)

### Integration Pattern

The files are shipped unmodified. They live under `thirdparty/` in the project folder
`src/DemaConsulting.Fonts.NotoSymbols/`, next to `thirdparty/OFL.txt` and `thirdparty/PROVENANCE.md` (source, version,
release archive checksum, and the checksum of every file). The project file embeds the two fonts, the license, and the
provenance as manifest resources with fixed names, so loading never touches the file system or the installed fonts, and
packs the license and the provenance as plain files under `licenses/`. The `NotoSymbolsFonts` unit wraps each font in a
`FontFace` and both of them in a `FontCollection`; a face is immutable and shared. The embedded SBOM records the fonts
as data components with the license `OFL-1.1-no-RFN` (`sbom-decoration.yaml`). Updating the fonts means replacing the
files, updating the provenance document and the font table in `NotoSymbolsFonts.cs`, and re-running the verification
tests (`test/OtsSoftwareTests/NotoSansSymbolsTests.cs`), which read the very files that ship.
