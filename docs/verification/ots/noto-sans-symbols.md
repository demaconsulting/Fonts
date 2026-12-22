## Noto Sans Symbols Verification

This document provides the verification evidence for the Noto Sans Symbols runtime OTS software item. Requirements for
this OTS item are defined in the Noto Sans Symbols OTS Software Requirements document
(`docs/reqstream/ots/noto-sans-symbols.yaml`).

### Verification Approach

The fonts are verified by integration tests in `test/OtsSoftwareTests/NotoSansSymbolsTests.cs`. The test project
references the `DemaConsulting.Fonts.NotoSymbols` package project, so the tests read the very font files, license text,
and provenance document that ship, through the public API, and never depend on the working directory or installed
fonts. The tests parse every face with a minimal TrueType reader written for the tests (`TrueTypeReader.cs`: table
directory, `name`, `head`, and `OS/2` tables, and the `cmap` table in formats 4 and 12) and assert the properties that
the package promises. Vendor evidence is not used.

### Test Environment

No setup beyond the standard test runner; the tests use only the embedded data and run on every target framework of the
test project.

### Acceptance Criteria

All scenarios below pass on every target framework. A face that is not a valid TrueType font, whose family or style
names do not match the face, whose embedding permission forbids embedding, that lacks a required table, whose weight or
style flags do not match its name, a promised symbol that no face of the collection has, a SHA-256 that differs from the
provenance document, or a license text that is not the SIL Open Font License is a failure.

### Test Scenarios

- `NotoSansSymbols_Load_EachFace_ParsesAsEmbeddableTrueType` (`Fonts-OTS-NotoSansSymbols-Faces`): both faces parse as
  TrueType fonts with the nine required tables (`cmap`, `glyf`, `head`, `hhea`, `hmtx`, `loca`, `maxp`, `name`,
  `OS/2`), a positive units-per-em, the family name of the face and the style name Regular, and the embedding
  permission 0 (installable embedding).
- `NotoSansSymbols_Load_EachFace_StyleMatchesFaceFlags` (`Fonts-OTS-NotoSansSymbols-Style`): weight class 400, and the
  `head` macStyle and `OS/2` selection bold and italic bits are clear.
- `NotoSansSymbols_Coverage_Collection_CoversCheckMarksWarningAndBallotBoxes` (`Fonts-OTS-NotoSansSymbols-Coverage`):
  across the two fonts each of U+2713, U+2714, U+2717, U+2718, U+26A0, U+2610, U+2611, and U+2612 maps to a glyph; as a
  negative control, neither font maps the emoji U+1F600, which proves that the reader reports a missing character as
  missing.
- `NotoSansSymbols_Provenance_EachFace_Sha256MatchesRecordedChecksum` (`Fonts-OTS-NotoSansSymbols-Unmodified`): the
  provenance document records two checksums and the SHA-256 of every embedded face equals its recorded value.
- `NotoSansSymbols_License_Text_IsOpenFontLicenseWithCopyrightNotice` (`Fonts-OTS-NotoSansSymbols-License`): the license
  text contains the SIL Open Font License 1.1 header and conditions and the copyright notice of the Noto Project
  Authors.

The packed `licenses/` files and the absence of loose font files are checked by the FileAssert package assertion
(`FontsNotoSymbolsPackage_NuGetPackageContents`), not by these tests.
