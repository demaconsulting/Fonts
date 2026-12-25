## Noto Sans Verification

This document provides the verification evidence for the Noto Sans runtime OTS software item. Requirements for this OTS
item are defined in the Noto Sans OTS Software Requirements document (`docs/reqstream/ots/noto-sans.yaml`).

### Verification Approach

The fonts are verified by integration tests in `test/OtsSoftwareTests/NotoSansTests.cs`. The test project references the
`DemaConsulting.Fonts.NotoSans` package project, so the tests read the very font files, license text, and provenance
document that ship, through the public API, and never depend on the working directory or installed fonts. The tests
parse every face with a minimal TrueType reader written for the tests (`TrueTypeReader.cs`: table directory, `name`,
`head`, and `OS/2` tables, and the `cmap` table in formats 4 and 12) and assert the properties that the package
promises. The files are the unmodified static files of the upstream release, so the contract is the checksums that the
provenance document records, and the provenance document is tested to disclose the upstream release, the checksum of
the release archive, and the path of every file in it. Vendor evidence is not used.

### Test Environment

No setup beyond the standard test runner; the tests use only the embedded data and run on every target framework of the
test project.

### Acceptance Criteria

All scenarios below pass on every target framework. A face that is not a valid TrueType font, that has variation
tables, whose family or style names do not match the face, whose embedding permission forbids embedding, that lacks a
required table or a printable ASCII glyph, whose weight or style flags do not match its name, whose SHA-256 differs from
the provenance document, a provenance document that does not disclose the upstream origin, a license text that is not
the SIL Open Font License, a font whose copyright notice is not that of the license text, or a license file whose bytes
differ from the recorded checksum is a failure.

### Test Scenarios

- `NotoSans_Load_EachFace_ParsesAsEmbeddableTrueType` (`Fonts-OTS-NotoSans-Faces`, `Fonts-OTS-NotoSans-Names`,
  `Fonts-OTS-NotoSans-Embedding`, and `Fonts-OTS-NotoSans-Static`): each of the four faces parses as a TrueType font
  with the nine required tables (`cmap`, `glyf`, `head`, `hhea`, `hmtx`, `loca`, `maxp`, `name`, `OS/2`) and a positive
  units-per-em (the faces requirement), the family name of the face and the style name of the face (Regular, Bold,
  Italic, or Bold Italic; the names requirement), the embedding permission 0, installable embedding (the embedding
  requirement), and none of the variation tables (`fvar`, `gvar`, `avar`, `HVAR`; the static requirement).
- `NotoSans_Load_EachFace_StyleMatchesFaceFlags` (`Fonts-OTS-NotoSans-Style` and `Fonts-OTS-NotoSans-Static`): the
  weight class equals the weight of the face (400 for Regular and Italic, 700 for Bold and Bold Italic), and the `head`
  macStyle and `OS/2` selection bold and italic bits equal the flags of the face. The weight class is also the weight of
  the static font.
- `NotoSans_Coverage_Face_CoversPrintableAscii` (`Fonts-OTS-NotoSans-Coverage`): each font maps all 95 printable ASCII
  characters (U+0020 to U+007E) to a glyph; as a negative control, it does not map the emoji U+1F600, which proves that
  the reader reports a missing character as missing.
- `NotoSans_Provenance_EachFace_Sha256MatchesRecordedChecksum` (`Fonts-OTS-NotoSans-Checksum`): the provenance document
  records four checksums and the SHA-256 of each embedded face equals its recorded value.
- `NotoSans_Provenance_Document_DisclosesUnmodifiedUpstreamFiles` (`Fonts-OTS-NotoSans-Origin`): the provenance
  document contains the download URL of the release archive `NotoSans-v2.015.zip` and its SHA-256 checksum, states that
  the files are unmodified, and names the path in the archive (`NotoSans/full/ttf/<file name>`) of every face.
- `NotoSans_License_Text_IsOpenFontLicenseWithCopyrightNotice` (`Fonts-OTS-NotoSans-License`): the license text contains
  the SIL Open Font License 1.1 header and conditions and the copyright notice of the Noto Project Authors, and the
  copyright notice (name ID 0) of every font is that line.
- `NotoSans_License_Bytes_MatchRecordedChecksum` (`Fonts-OTS-NotoSans-LicenseUnmodified`): the bytes of the embedded
  license resource (read without text decoding, so the line endings count) are 4,396 bytes, their SHA-256 checksum is
  that of the `OFL.txt` file of the Noto Sans project (`cee9892f...2c061a`), and the provenance document records the
  same checksum. The same file is packed under `licenses/`; the FileAssert package assertion checks the packed copy for
  the exact size and content (FileAssert has no checksum rule).

The packed `licenses/` files and the absence of loose font files are checked by the FileAssert package assertion
(`FontsNotoSansPackage_NuGetPackageContents`), not by these tests.
