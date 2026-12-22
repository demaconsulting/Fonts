## Noto Sans Math Verification

This document provides the verification evidence for the Noto Sans Math runtime OTS software item. Requirements for this
OTS item are defined in the Noto Sans Math OTS Software Requirements document
(`docs/reqstream/ots/noto-sans-math.yaml`).

### Verification Approach

The font is verified by integration tests in `test/OtsSoftwareTests/NotoSansMathTests.cs`. The test project references
the `DemaConsulting.Fonts.NotoMath` package project, so the tests read the very font file, license text, and provenance
document that ship, through the public API, and never depend on the working directory or installed fonts. The tests
parse the face with a minimal TrueType reader written for the tests (`TrueTypeReader.cs`: table directory, `name`,
`head`, and `OS/2` tables, and the `cmap` table in formats 4 and 12) and assert the properties that the package
promises. Vendor evidence is not used.

### Test Environment

No setup beyond the standard test runner; the tests use only the embedded data and run on every target framework of the
test project.

### Acceptance Criteria

All scenarios below pass on every target framework. A face that is not a valid TrueType font, that has no `MATH` table,
whose family or style names do not match the face, whose embedding permission forbids embedding, that lacks a required
table or a promised character, whose weight or style flags do not match its name, whose SHA-256 differs from the
provenance document, a license text that is not the SIL Open Font License, or a license file whose bytes differ from the
upstream checksum is a failure.

### Test Scenarios

- `NotoSansMath_Load_EachFace_ParsesAsEmbeddableTrueType` (`Fonts-OTS-NotoSansMath-Faces`,
  `Fonts-OTS-NotoSansMath-Names`, and `Fonts-OTS-NotoSansMath-Embedding`): the face parses as a TrueType font with the
  nine required tables (`cmap`, `glyf`, `head`, `hhea`, `hmtx`, `loca`, `maxp`, `name`, `OS/2`) and the OpenType `MATH`
  table, and a positive units-per-em (the faces requirement), the family name of the face and the style name Regular
  (the names requirement), and the embedding permission 0, installable embedding (the embedding requirement).
- `NotoSansMath_Load_EachFace_StyleMatchesFaceFlags` (`Fonts-OTS-NotoSansMath-Style`): weight class 400, and the `head`
  macStyle and `OS/2` selection bold and italic bits are clear.
- `NotoSansMath_Coverage_Face_CoversSummationIntegralAndComparisons` (`Fonts-OTS-NotoSansMath-Coverage`): the font maps
  U+2211, U+222B, U+2264, and U+2265 to a glyph; as a negative control, it does not map the emoji U+1F600, which proves
  that the reader reports a missing character as missing.
- `NotoSansMath_Provenance_EachFace_Sha256MatchesRecordedChecksum` (`Fonts-OTS-NotoSansMath-Unmodified`): the provenance
  document records one checksum and the SHA-256 of the embedded face equals its recorded value.
- `NotoSansMath_License_Text_IsOpenFontLicenseWithCopyrightNotice` (`Fonts-OTS-NotoSansMath-License`): the license text
  contains the SIL Open Font License 1.1 header and conditions and the copyright notice of the Noto Project Authors.
- `NotoSansMath_License_Bytes_MatchRecordedChecksum` (`Fonts-OTS-NotoSansMath-LicenseUnmodified`): the bytes of the
  embedded license resource (read without text decoding, so the line endings count) are 4,380 bytes, their SHA-256
  checksum is that of the upstream `OFL.txt` file (`c9c63b8e...c58773d9`), and the provenance document records the same
  checksum. The same file is packed under `licenses/`; the FileAssert package assertion checks the packed copy for the
  exact upstream size (4,380 bytes) and the license and copyright lines (FileAssert has no checksum rule).

The packed `licenses/` files and the absence of loose font files are checked by the FileAssert package assertion
(`FontsNotoMathPackage_NuGetPackageContents`), not by these tests.
