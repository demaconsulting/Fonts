## Noto Emoji Verification

This document provides the verification evidence for the Noto Emoji runtime OTS software item. Requirements for this OTS
item are defined in the Noto Emoji OTS Software Requirements document (`docs/reqstream/ots/noto-emoji.yaml`).

### Verification Approach

The font is verified by integration tests in `test/OtsSoftwareTests/NotoEmojiTests.cs`. The test project references the
`DemaConsulting.Fonts.NotoEmoji` package project, so the tests read the very font file, license text, and provenance
document that ship, through the public API, and never depend on the working directory or installed fonts. The tests
parse the face with a minimal TrueType reader written for the tests (`TrueTypeReader.cs`: table directory, `name`,
`head`, and `OS/2` tables, and the `cmap` table in formats 4 and 12) and assert the properties that the package
promises. Vendor evidence is not used.

### Test Environment

No setup beyond the standard test runner; the tests use only the embedded data and run on every target framework of the
test project.

### Acceptance Criteria

All scenarios below pass on every target framework. A face that is not a valid TrueType font, that has a color table,
whose family or style names do not match the face, whose embedding permission forbids embedding, that lacks a required
table or a promised character, whose weight or style flags do not match its name, whose SHA-256 differs from the
provenance document, a license text that is not the SIL Open Font License, or a license file whose bytes differ from the
upstream checksum is a failure.

### Test Scenarios

- `NotoEmoji_Load_EachFace_ParsesAsEmbeddableTrueType` (`Fonts-OTS-NotoEmoji-Faces`, `Fonts-OTS-NotoEmoji-Names`, and
  `Fonts-OTS-NotoEmoji-Embedding`): the face parses as a TrueType font with the nine required tables (`cmap`, `glyf`,
  `head`, `hhea`, `hmtx`, `loca`, `maxp`, `name`, `OS/2`) and a positive units-per-em (the faces requirement), the
  family name of the face and the style name Regular (the names requirement), and the embedding permission 0,
  installable embedding (the embedding requirement).
- `NotoEmoji_Load_EachFace_StyleMatchesFaceFlags` (`Fonts-OTS-NotoEmoji-Style`): weight class 400, and the `head`
  macStyle and `OS/2` selection bold and italic bits are clear.
- `NotoEmoji_Load_EachFace_HasNoColorTables` (`Fonts-OTS-NotoEmoji-Monochrome`): the table directory lists the `glyf`
  outlines and none of the tables `COLR`, `CPAL`, `CBDT`, `CBLC`, `sbix`, and `SVG ` (the tag has a trailing space).
- `NotoEmoji_Coverage_Face_CoversCrossCheckAndCommonEmoji` (`Fonts-OTS-NotoEmoji-Coverage`): the font maps U+274C,
  U+2705, U+1F600, U+1F44D, U+2764, and U+1F525 to a glyph; as a negative control, it does not map the letter U+0041,
  which proves that the reader reports a missing character as missing.
- `NotoEmoji_Provenance_EachFace_Sha256MatchesRecordedChecksum` (`Fonts-OTS-NotoEmoji-Unmodified`): the provenance
  document records one checksum and the SHA-256 of the embedded face equals its recorded value.
- `NotoEmoji_License_Text_IsOpenFontLicenseWithCopyrightNotice` (`Fonts-OTS-NotoEmoji-License`): the license text
  contains the SIL Open Font License 1.1 header and conditions and the copyright notice of Google LLC.
- `NotoEmoji_License_Bytes_MatchRecordedChecksum` (`Fonts-OTS-NotoEmoji-LicenseUnmodified`): the bytes of the embedded
  license resource (read without text decoding, so the line endings count) are 4,423 bytes, their SHA-256 checksum is
  that of the upstream `OFL.txt` file (`ab2dcc4d...a992281`), and the provenance document records the same checksum. The
  same file is packed under `licenses/`; the FileAssert package assertion checks the packed copies for the exact
  upstream size and content (FileAssert has no checksum rule).

The packed `licenses/` files and the absence of loose font files are checked by the FileAssert package assertion
(`FontsNotoEmojiPackage_NuGetPackageContents`), not by these tests.
