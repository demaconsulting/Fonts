## Liberation Fonts

### Purpose

The Liberation Fonts (version 2.1.5) are the typefaces that the Fonts Liberation package embeds and ships. They are
metric-compatible with Arial, Times New Roman, and Courier New, cover Latin, Greek, and Cyrillic text, and are licensed
under the SIL Open Font License 1.1, which allows bundling and redistribution with software provided that the copyright
notice and the license text accompany the fonts and that the fonts are not sold by themselves. DEMA's libraries
(PrintMark and CanvasNet) bundle the same fonts; this package is the single source of them.

### Features Used

- **Twelve faces**: Liberation Sans, Liberation Serif, and Liberation Mono, each in Regular, Bold, Italic, and Bold
  Italic, as TrueType fonts with TrueType (`glyf`) outlines, whose embedding permission (`fsType`) is 0
- **Identity and style data**: the family and style names (`name` table), the weight class (`OS/2`), and the bold and
  italic flags (`head` and `OS/2`), which must agree with the face that the package declares
- **Character coverage**: every face maps all 95 printable ASCII characters (U+0020 to U+007E); this is the exact set
  that the verification tests assert, other characters that a face happens to cover are not relied on
- **Unmodified content**: the SHA-256 checksum of every file, recorded in the provenance document
- **License text and attribution**: `LICENSE` (the SIL Open Font License 1.1 with the copyright notices and the Reserved
  Font Names Liberation, Arimo, Tinos, and Cousine) and `AUTHORS`

### Integration Pattern

The files are shipped unmodified. They live under `thirdparty/liberation-fonts-2.1.5/` in the project folder
`src/DemaConsulting.Fonts.Liberation/`, next to `thirdparty/PROVENANCE.md` (source, version, archive checksum, and the
checksum of every file). The project file embeds the twelve fonts, the license, and the provenance as manifest resources
with fixed names, so loading never touches the file system or the installed fonts, and packs the license, the authors,
and the provenance as plain files under `licenses/`. The `LiberationFonts` unit wraps each font in a `FontFace` and all
of them in a `FontCollection`; a face is immutable and shared. The embedded SBOM records the fonts as data components
with the license `OFL-1.1-RFN` (`sbom-decoration.yaml`). Updating the fonts means replacing the files in a new versioned
folder, updating the provenance document, the project file entries, and the font table in `LiberationFonts.cs`, and
re-running the verification tests (`test/OtsSoftwareTests/LiberationFontsTests.cs`), which read the very files that
ship.
