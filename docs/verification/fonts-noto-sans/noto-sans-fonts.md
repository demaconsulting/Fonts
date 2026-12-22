## NotoSansFonts Unit Verification Design

This document describes the unit-level verification strategy for the `NotoSansFonts` class.

### Verification Approach

The `NotoSansFonts` unit is verified through unit tests that exercise its static members in isolation. Its
collaborators, `FontFace` and `FontCollection` of the core library, and the embedded Noto font file are used for real:
the unit is a table over an embedded resource, so a mock would prove nothing. The tests assert the table (which file is
which family and style), the collection, the texts, that the embedded resource exists, and, with the minimal TrueType
reader of the tests (`test/TestSupport/`), the printable ASCII coverage, the absence of variation tables, and the
checksum of the embedded font file. The deeper properties of the font file itself (required tables, names, weight and
style flags, embedding permission) are verified by the OTS tests (see *Noto Sans OTS Verification*).

Unit tests reside in `NotoSansFontsTests.cs` within the `DemaConsulting.Fonts.NotoSans.Tests` project.

### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline
- **Mocking**: None; the real embedded font is used
- **Isolation**: The static members are immutable; tests read them and never change them

### Unit-Level Test Scenarios

#### Fonts-NotoSansFonts-Faces: Collection Holds the One Face

**Test**: `NotoSansFonts_Collection_Faces_IsTheOneFace`

Asserts the collection name and that its one face has the documented file name.

#### Fonts-NotoSansFonts-Style and Fonts-NotoSansFonts-NamedFaces: Family and Style Flags

**Test**: `NotoSansFonts_NamedFace_FamilyAndStyleFlags_MatchItsName`

Asserts that the family of the named face equals "Noto Sans" and that the face is neither bold nor italic.

#### Fonts-NotoSansFonts-FileNames and Fonts-NotoSansFonts-NamedFaces: File Name, License, and Constant

**Test**: `NotoSansFonts_NamedFace_FileNameAndLicense_AreDocumentedValues`

Asserts that the file name is the documented file name, that the license identifier is `OFL-1.1-no-RFN`, and that the
family constant has the documented value.

#### Fonts-NotoSansFonts-Find: Find Returns the Named Face

**Test**: `NotoSansFonts_Collection_Find_Family_ReturnsNamedFace`

Asserts that `Find` returns the very instance of the named property.

#### Fonts-NotoSansFonts-Find: Other Family or Style

**Test**: `NotoSansFonts_Collection_Find_OtherFamilyOrStyle_ReturnsNull`

Asserts that a family that is not in the package, and a bold or italic style that the package does not have, give
`null`.

#### Fonts-NotoSansFonts-Coverage: Printable ASCII

**Test**: `NotoSansFonts_Faces_Coverage_TheFaceCoversPrintableAscii`

Reads the font file of the named face with the minimal TrueType reader of the tests and asserts that it maps each
printable ASCII character (U+0020 to U+007E) to a glyph; as a negative control the emoji U+1F600 must be reported as
missing.

#### Fonts-NotoSansFonts-Checksum: Checksum Matches the Provenance

**Test**: `NotoSansFonts_Faces_Checksum_TheFaceMatchesProvenanceChecksum`

Parses the checksum lines of the provenance document, asserts that there is one, and asserts for the named face that the
SHA-256 checksum that the test computes from `ReadAllBytes()` and the `Sha256` property of the face both equal the
recorded checksum. The file is a derived instance, so the test does not compare it with an upstream file.

#### Fonts-NotoSansFonts-StaticInstance: No Variation Tables

**Test**: `NotoSansFonts_Faces_StaticInstance_TheFaceHasNoVariationTables`

Reads the font file of the named face with the minimal TrueType reader of the tests and asserts that it has none of the
variation tables `fvar`, `gvar`, `avar`, and `HVAR` and that its weight class is 400.

#### Fonts-NotoSansFonts-Derivation: Provenance Discloses the Derivation

**Test**: `NotoSansFonts_Collection_Provenance_DisclosesDerivation`

Asserts that the provenance states that the file is derived, contains the exact instancer command, names the source
commit and the checksum of the source variable font, and states that the file cannot be reproduced bit for bit.

#### Fonts-NotoSansFonts-LicenseText: License Text

**Test**: `NotoSansFonts_Collection_LicenseText_ContainsOpenFontLicenseAndCopyright`

Asserts that the license text contains the SIL Open Font License header and the copyright line of the Noto Project
Authors.

#### Fonts-NotoSansFonts-LicenseText: Upstream License File

**Test**: `NotoSansFonts_Collection_LicenseText_IsUpstreamLicenseFile`

Reads the bytes of the embedded license resource without text decoding and asserts that they are 4,396 bytes, that their
SHA-256 checksum is the checksum of the upstream `OFL.txt` file, and that the provenance document records the same
checksum.

#### Fonts-NotoSansFonts-Provenance: Provenance

**Test**: `NotoSansFonts_Collection_Provenance_ContainsVersionAndTheFontFile`

Asserts that the provenance names the version 2.015 and the project, and has one checksum line for the font file.

#### Fonts-NotoSansFonts-Embedded: The Face Opens

**Test**: `NotoSansFonts_Faces_Open_TheFace_ReturnsNonEmptyReadOnlyStream`

Opens the face and asserts that the stream is read-only, larger than 300,000 bytes, and as long as the reported
`Length`.

#### Fonts-NotoSansFonts-Initialization: Concurrent Access

**Test**: `NotoSansFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread`

Reads the collection, the face, and the license text from sixteen tasks at once and asserts that every task sees the
same instances (and the same license text). The type is usually initialized by earlier tests, so this scenario shows
consistent use of an initialized class; the next scenario covers the first access.

#### Fonts-NotoSansFonts-Initialization: First Access From Several Threads

**Test**: `NotoSansFonts_Collection_FirstAccess_ConcurrentThreadsShareInstances`

Loads a fresh copy of the package assembly, whose `NotoSansFonts` class is not initialized yet (a new assembly load
context on .NET, a second load from the bytes on .NET Framework), releases sixteen threads at the same moment to read
its `Collection`, and asserts that the copy is not the type of the test run, that every thread got the same collection
with the one face, and that the `Regular` property of the copy is the face of that collection. The helper is
`test/TestSupport/FirstAccessProbe.cs`.

### Acceptance Criteria

A unit test run passes when all fifteen scenarios above pass without error or unexpected exception; any unexpected
exception type or wrong return value constitutes a failure.
