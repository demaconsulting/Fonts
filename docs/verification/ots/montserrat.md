## Montserrat Verification

This document provides the verification evidence for the Montserrat runtime OTS software item. Requirements for this OTS
item are defined in the Montserrat OTS Software Requirements document (`docs/reqstream/ots/montserrat.yaml`).

### Verification Approach

The fonts are verified by integration tests in `test/OtsSoftwareTests/MontserratTests.cs`. The test project references
the `DemaConsulting.Fonts.Montserrat` package project, so the tests read the very font files, license text, and
provenance document that ship, through the public API, and never depend on the working directory or installed fonts.
The tests parse every face with a minimal TrueType reader written for the tests (`TrueTypeReader.cs`: table directory,
`name`, `head`, and `OS/2` tables, and the `cmap` table in formats 4 and 12) and assert the properties that the package
promises. The files are the unmodified static files of the upstream tag, so the contract is the checksums that the
provenance document records, and the provenance document is tested to disclose the upstream project, the tag, the
commit, and the source of every file. Vendor evidence is not used.

### Test Environment

No setup beyond the standard test runner; the tests use only the embedded data and run on every target framework of the
test project.

### Acceptance Criteria

All scenarios below pass on every target framework. A face that is not a valid TrueType font, that has variation
tables, whose family or style names do not match the face, whose embedding permission forbids embedding, that lacks a
required table or a printable ASCII glyph, a Latin, Vietnamese, or basic Cyrillic character that the package promises,
or has a glyph for a script that it is documented not to cover, whose weight or style flags do not match its name,
whose SHA-256 differs from the provenance document, a provenance document that does not disclose the upstream origin, a
license text that is not the SIL Open Font License, a font whose copyright notice is not that of the license text, or a
license file whose bytes differ from the recorded checksum is a failure.

### Test Scenarios

- `Montserrat_Load_EachFace_ParsesAsEmbeddableTrueType` (`Fonts-OTS-Montserrat-Faces`, `Fonts-OTS-Montserrat-Names`,
  `Fonts-OTS-Montserrat-Embedding`, and `Fonts-OTS-Montserrat-Static`): each of the six faces parses as a TrueType
  font with the nine required tables (`cmap`, `glyf`, `head`, `hhea`, `hmtx`, `loca`, `maxp`, `name`, `OS/2`) and a
  positive units-per-em (the faces requirement), the family name of the face and the style name of the face (Light,
  Regular, Bold, ExtraBold, Italic, or Bold Italic; the names requirement; for Light and ExtraBold the typographic
  names in name ID 16 and 17, because their name ID 1 holds "Montserrat Light" or "Montserrat ExtraBold" and their name
  ID 2 holds "Regular"), the
  embedding permission 0, installable embedding (the embedding requirement), and none of the variation tables (`fvar`,
  `gvar`, `avar`, `HVAR`; the static requirement).
- `Montserrat_Load_EachFace_WeightAndStyleMatchFaceValues` (`Fonts-OTS-Montserrat-Style` and
  `Fonts-OTS-Montserrat-Static`): the weight class equals the weight of the face (300 for Light, 400 for Regular and
  Italic, 700 for Bold and Bold Italic, 800 for ExtraBold), the `head` macStyle and `OS/2` selection italic bits equal
  the italic flag of the face, and the bold bits are set exactly for the faces of weight 700 (ExtraBold is bold through
  its weight class only). The weight class is also the weight of the static font.
- `Montserrat_Coverage_Face_CoversPrintableAscii` (`Fonts-OTS-Montserrat-Coverage`): each font maps all 95 printable
  ASCII characters (U+0020 to U+007E) to a glyph; as a negative control, it does not map the emoji U+1F600, which proves
  that the reader reports a missing character as missing.
- `Montserrat_Coverage_Face_CoversLatinVietnameseAndCyrillicOnly` (`Fonts-OTS-Montserrat-Scripts`): each font maps every
  character of Latin-1 Supplement, Latin Extended-A, the basic Cyrillic letters (U+0400 to U+045F), and the Vietnamese
  alphabet, the euro and ruble signs, and maps none of the Greek letters alpha, beta, and Alpha, an Arabic, a Hebrew, a
  Thai, a CJK, or a dingbat character (U+2713).
- `Montserrat_Provenance_EachFace_Sha256MatchesRecordedChecksum` (`Fonts-OTS-Montserrat-Checksum`): the provenance
  document records six checksums and the SHA-256 of each embedded face equals its recorded value.
- `Montserrat_Provenance_Document_DisclosesUnmodifiedUpstreamFiles` (`Fonts-OTS-Montserrat-Origin`): the provenance
  document contains the project URL, the commit of the tag, the source URL of the folder `fonts/ttf` of the tag
  `v7.222`, states that the files are unmodified, and names every face file.
- `Montserrat_License_Text_IsOpenFontLicenseWithCopyrightNotice` (`Fonts-OTS-Montserrat-License`): the license text
  contains the SIL Open Font License 1.1 header and conditions and the copyright notice of the Montserrat Project
  Authors, and the copyright notice (name ID 0) of every font is that line.
- `Montserrat_License_Bytes_MatchRecordedChecksum` (`Fonts-OTS-Montserrat-LicenseUnmodified`): the bytes of the embedded
  license resource (read without text decoding, so the line endings count) are 4,392 bytes, their SHA-256 checksum is
  that of the `OFL.txt` file of the Montserrat project (`41f82bb4...ea49c`), and the provenance document records the
  same checksum. The same file is packed under `licenses/`; the FileAssert package assertion checks the packed copy for
  the exact size and content (FileAssert has no checksum rule).

The packed `licenses/` files and the absence of loose font files are checked by the FileAssert package assertion
(`FontsMontserratPackage_NuGetPackageContents`), not by these tests.
