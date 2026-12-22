## Liberation Fonts Verification

This document provides the verification evidence for the Liberation Fonts runtime OTS software item. Requirements for
this OTS item are defined in the Liberation Fonts OTS Software Requirements document
(`docs/reqstream/ots/liberation-fonts.yaml`).

### Verification Approach

The fonts are verified by integration tests in `test/OtsSoftwareTests/LiberationFontsTests.cs`. The test project
references the `DemaConsulting.Fonts.Liberation` package project, so the tests read the very font files, license text,
and provenance document that ship, through the public API, and never depend on the working directory or installed fonts.
The tests parse every face with a minimal TrueType reader written for the tests (`TrueTypeReader.cs`: table directory,
`name`, `head`, and `OS/2` tables, and the `cmap` table in formats 4 and 12) and assert the properties that the package
promises. Vendor evidence is not used.

### Test Environment

No setup beyond the standard test runner; the tests use only the embedded data and run on every target framework of the
test project.

### Acceptance Criteria

All scenarios below pass on every target framework. A face that is not a valid TrueType font, whose family or style
names do not match the face, whose embedding permission forbids embedding, that lacks a required table or a printable
ASCII glyph, whose weight or style flags do not match its name, whose SHA-256 differs from the provenance document, a
license text that is not the SIL Open Font License, or a license file whose bytes differ from the upstream checksum is a
failure.

### Test Scenarios

- `LiberationFonts_Load_EachFace_ParsesAsEmbeddableTrueType` (`Fonts-OTS-LiberationFonts-Faces`,
  `Fonts-OTS-LiberationFonts-Names`, and `Fonts-OTS-LiberationFonts-Embedding`): all twelve faces parse
  as TrueType fonts with the nine required tables (`cmap`, `glyf`, `head`, `hhea`, `hmtx`, `loca`, `maxp`, `name`,
  `OS/2`) and a positive units-per-em (the faces requirement), the family name and the style name (Regular, Bold,
  Italic, or Bold Italic) of the face (the names requirement), and the embedding permission 0, installable embedding
  (the embedding requirement).
- `LiberationFonts_Load_EachFace_StyleMatchesFaceFlags` (`Fonts-OTS-LiberationFonts-Style`): weight class 700 for the
  bold faces and 400 for the others; the `head` macStyle bold and italic bits and the `OS/2` selection bold and italic
  bits match the face.
- `LiberationFonts_Coverage_EachFace_CoversPrintableAscii` (`Fonts-OTS-LiberationFonts-Coverage`): every face maps all
  95 printable ASCII characters (U+0020 to U+007E) to a glyph; as a negative control, no face maps the emoji U+1F600,
  which proves that the reader reports a missing character as missing.
- `LiberationFonts_Provenance_EachFace_Sha256MatchesRecordedChecksum` (`Fonts-OTS-LiberationFonts-Unmodified`): the
  provenance document records twelve checksums and the SHA-256 of every embedded face equals its recorded value.
- `LiberationFonts_License_Text_IsOpenFontLicenseWithCopyrightNotices` (`Fonts-OTS-LiberationFonts-License`): the
  license text contains the SIL Open Font License 1.1 header and conditions and the two copyright notices.
- `LiberationFonts_License_Bytes_MatchRecordedChecksum` (`Fonts-OTS-LiberationFonts-LicenseUnmodified`): the bytes of
  the embedded license resource (read without text decoding, so the line endings count) are 4,414 bytes, their SHA-256
  checksum is that of the upstream `LICENSE` file (`93fed460...c61c19b`), and the provenance document records the same
  checksum. The same file is packed under `licenses/`; the FileAssert package assertion checks the packed copies for the
  exact upstream size and content (FileAssert has no checksum rule).

The packed `licenses/` files and the absence of loose font files are checked by the FileAssert package assertion
(`FontsLiberationPackage_NuGetPackageContents`), not by these tests.
