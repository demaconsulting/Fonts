## Noto Sans

### Purpose

The Noto Sans font (version 2.015) is the typeface that the Fonts Noto Sans package embeds and ships. It is part of the
Noto font family of the Noto Project, which aims at covering all of Unicode; Noto Sans covers Latin, Greek, and Cyrillic
text. It is licensed under the SIL Open Font License 1.1, which allows bundling, modifying, and redistributing with
software provided that the copyright notice and the license text accompany the font and that the font is not sold by
itself. DEMA's libraries (PrintMark and CanvasNet) bundle the same file; this package is the single source of it.

### Features Used

- **One face**: Noto Sans in the Regular style only, as a TrueType font with TrueType (`glyf`) outlines, whose embedding
  permission (`fsType`) is 0, and without variation tables (it is a static font)
- **Identity and style data**: the family and style names (`name` table), the weight class (`OS/2`), and the bold and
  italic flags (`head` and `OS/2`), which must agree with the face that the package declares
- **Character coverage**: the font maps all 95 printable ASCII characters (U+0020 to U+007E); this is the exact set
  that the verification tests assert, other characters that the font happens to cover are not relied on
- **Recorded checksum**: the SHA-256 checksum of the file, recorded in the provenance document
- **Disclosed derivation**: the provenance document states how the file was made
- **License text and attribution**: `OFL.txt` (the SIL Open Font License 1.1 with the copyright notice of the Noto
  Project Authors; no Reserved Font Name)

### Integration Pattern

The file is a derived artifact, not an unmodified upstream file. Noto Sans is published upstream as a variable font
(`NotoSans[wdth,wght].ttf`), and CanvasNet cut the static Regular instance from it with
`python -m fontTools.varLib.instancer "NotoSans[wdth,wght].ttf" wght=400 wdth=100 -o NotoSans-Regular.ttf --update-name-table`.
Re-running the command gives a file that equals the vendored one table for table except for the `head` table (its
`modified` timestamp), so the bytes cannot be reproduced bit for bit. The package therefore keeps CanvasNet's exact
bytes, so that consumers who switch from the bundled copy change no output, and records the command, the source variable
font (a Google Fonts commit and its checksum), the upstream version, and the checksum of the vendored file in the
provenance document. The file lives under `thirdparty/` in the project folder `src/DemaConsulting.Fonts.NotoSans/`, next
to `thirdparty/OFL.txt` and `thirdparty/PROVENANCE.md`. The project file embeds the font, the license, and the
provenance as manifest resources with fixed names, so loading never touches the file system or the installed fonts, and
packs the license and the provenance as plain files under `licenses/`. The `NotoSansFonts` unit wraps the font in a
`FontFace` and a `FontCollection`; a face is immutable and shared. The embedded SBOM records the font as a data
component with the license `OFL-1.1-no-RFN` (`sbom-decoration.yaml`). Updating the font means cutting a new instance,
updating the provenance document and the font table in `NotoSansFonts.cs`, and re-running the verification tests
(`test/OtsSoftwareTests/NotoSansTests.cs`), which read the very file that ships.
