## Noto Emoji

### Purpose

The Noto Emoji font (monochrome, version 3.006) is the typeface that the Fonts Noto Emoji package embeds and ships. It
is the black and white sibling of the Noto Color Emoji font of Google's Noto project: it covers the emoji as
single-color outlines that take the text color, so emoji can be drawn in print and with renderers that have no color
glyph support. It is licensed under the SIL Open Font License 1.1, which allows bundling and redistribution with
software provided that the copyright notice and the license text accompany the font and that the font is not sold by
itself. DEMA's libraries (PrintMark and CanvasNet) draw emoji such as the cross mark and the check mark button with it;
this package is the single source of the font.

### Features Used

- **One face**: Noto Emoji in the Regular style only, as a TrueType font with TrueType (`glyf`) outlines, whose
  embedding permission (`fsType`) is 0
- **Monochrome content**: the font has none of the color tables (`COLR`, `CPAL`, `CBDT`, `CBLC`, `sbix`, and `SVG `), so
  every glyph is a plain outline
- **Identity and style data**: the family and style names (`name` table), the weight class (`OS/2`), and the bold and
  italic flags (`head` and `OS/2`), which must agree with the face that the package declares
- **Character coverage**: the font maps the cross mark U+274C, the check mark button U+2705, and the common emoji
  U+1F600, U+1F44D, U+2764, and U+1F525; this is the exact set that the verification tests assert, other characters that
  the font happens to cover are not relied on
- **Unmodified content**: the SHA-256 checksum of the file, recorded in the provenance document
- **License text and attribution**: `OFL.txt` (the SIL Open Font License 1.1 with the copyright notice of Google LLC; no
  Reserved Font Name)

### Integration Pattern

The file is shipped unmodified. It is the static `NotoEmoji-Regular.ttf` of the Google Fonts "Download family" archive;
the `googlefonts/noto-emoji` repository holds only the color fonts, and the repository of the monochrome project was not
reachable, so the provenance document records the exact source, the version, and the reason. It lives under
`thirdparty/` in the project folder `src/DemaConsulting.Fonts.NotoEmoji/`, next to `thirdparty/OFL.txt` and
`thirdparty/PROVENANCE.md` (source, version, and the checksum of the file). The project file embeds the font, the
license, and the provenance as manifest resources with fixed names, so loading never touches the file system or the
installed fonts, and packs the license and the provenance as plain files under `licenses/`. The `NotoEmojiFonts` unit
wraps the font in a `FontFace` and a `FontCollection`; a face is immutable and shared. The embedded SBOM records the
font as a data component with the license `OFL-1.1-no-RFN` (`sbom-decoration.yaml`). Updating the font means replacing
the file, updating the provenance document and the font table in `NotoEmojiFonts.cs`, and re-running the verification
tests (`test/OtsSoftwareTests/NotoEmojiTests.cs`), which read the very file that ships.
