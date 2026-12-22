## NotoSymbolsFonts Unit Verification Design

This document describes the unit-level verification strategy for the `NotoSymbolsFonts` class.

### Verification Approach

The `NotoSymbolsFonts` unit is verified through unit tests that exercise its static members in isolation. Its
collaborators, `FontFace` and `FontCollection` of the core library, and the embedded Noto font files are used for real:
the unit is a table over embedded resources, so a mock would prove nothing. The tests assert the table (which file is
which family and style), the collection, the texts, that every embedded resource exists, and, with the minimal
TrueType reader of the tests (`test/TestSupport/`), the coverage of the promised symbols and the checksums of the
embedded font files. The deeper properties of the font files themselves (required tables, names, weight and style
flags, embedding permission) are verified by the OTS tests (see *Noto Sans Symbols OTS Verification*).

Unit tests reside in `NotoSymbolsFontsTests.cs` within the `DemaConsulting.Fonts.NotoSymbols.Tests` project.

### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline
- **Mocking**: None; the real embedded fonts are used
- **Isolation**: The static members are immutable; tests read them and never change them

### Unit-Level Test Scenarios

#### Fonts-NotoSymbolsFonts-Faces: Collection Faces in Documented Order

**Test**: `NotoSymbolsFonts_Collection_Faces_AreTwoInDocumentedOrder`

Asserts the collection name and that its two faces have the file names of the documented order (Symbols, Symbols 2).

#### Fonts-NotoSymbolsFonts-Style and Fonts-NotoSymbolsFonts-NamedFaces: Family and Style Flags

**Test**: `NotoSymbolsFonts_NamedFaces_FamilyAndStyleFlags_MatchTheirNames`

Asserts for each named face that the family equals the expectation for its name and that the face is neither bold nor
italic.

#### Fonts-NotoSymbolsFonts-FileNames and Fonts-NotoSymbolsFonts-NamedFaces: File Names, License, and Constants

**Test**: `NotoSymbolsFonts_NamedFaces_FileNamesAndLicense_AreUpstreamNames`

Asserts that the file names are the upstream file names, that every license identifier is `OFL-1.1-no-RFN`, and that
the family constants have the documented values.

#### Fonts-NotoSymbolsFonts-Find: Find Returns the Named Face

**Test**: `NotoSymbolsFonts_Collection_Find_EachFamily_ReturnsNamedFace`

Asserts for each family that `Find` returns the very instance of the named property.

#### Fonts-NotoSymbolsFonts-Find: Other Family or Style

**Test**: `NotoSymbolsFonts_Collection_Find_OtherFamilyOrStyle_ReturnsNull`

Asserts that a family that is not in the package, and a bold or italic style that the package does not have, give
`null`.

#### Fonts-NotoSymbolsFonts-Coverage: Promised Symbols

**Test**: `NotoSymbolsFonts_Faces_Coverage_NamedFacesTogetherCoverCheckMarksWarningAndBallotBoxes`

Reads the font file of every named face with the minimal TrueType reader of the tests and asserts that, across the two
faces, each of U+2713, U+2714, U+2717, U+2718, U+26A0, U+2610, U+2611, and U+2612 maps to a glyph; as a negative
control the emoji U+1F600 must be reported as missing by both faces.

#### Fonts-NotoSymbolsFonts-Unmodified: Checksums Match the Provenance

**Test**: `NotoSymbolsFonts_Faces_Unmodified_EveryNamedFaceMatchesProvenanceChecksum`

Parses the checksum lines of the provenance document, asserts that there are two, and asserts for every named face that
the SHA-256 checksum that the test computes from `ReadAllBytes()` and the `Sha256` property of the face both equal the
recorded checksum.

#### Fonts-NotoSymbolsFonts-LicenseText: License Text

**Test**: `NotoSymbolsFonts_Collection_LicenseText_ContainsOpenFontLicenseAndCopyright`

Asserts that the license text contains the SIL Open Font License header and the copyright line of the Noto Project
Authors.

#### Fonts-NotoSymbolsFonts-LicenseText: Upstream License File

**Test**: `NotoSymbolsFonts_Collection_LicenseText_IsUpstreamLicenseFile`

Reads the bytes of the embedded license resource without text decoding and asserts that they are 4,383 bytes, that their
SHA-256 checksum is the checksum of the upstream `OFL.txt` file, and that the provenance document records the same
checksum.

#### Fonts-NotoSymbolsFonts-Provenance: Provenance

**Test**: `NotoSymbolsFonts_Collection_Provenance_ContainsVersionsAndEveryFontFile`

Asserts that the provenance names the versions 2.003 and 2.008 and has one checksum line for each of the two files.

#### Fonts-NotoSymbolsFonts-Embedded: Every Face Opens

**Test**: `NotoSymbolsFonts_Faces_Open_EveryFace_ReturnsNonEmptyReadOnlyStream`

Opens every face and asserts that the stream is read-only, larger than 100,000 bytes, and as long as the reported
`Length`.

#### Fonts-NotoSymbolsFonts-Initialization: Concurrent Access

**Test**: `NotoSymbolsFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread`

Reads the collection, a face, and the license text from sixteen tasks at once and asserts that every task sees the same
instances (and the same license text). The type is usually initialized by earlier tests, so this scenario shows
consistent use of an initialized class; the next scenario covers the first access.

#### Fonts-NotoSymbolsFonts-Initialization: First Access From Several Threads

**Test**: `NotoSymbolsFonts_Collection_FirstAccess_ConcurrentThreadsShareCollectionAndFaces`

Loads a fresh copy of the package assembly, whose `NotoSymbolsFonts` class is not initialized yet (a new assembly load
context on .NET, a second load from the bytes on .NET Framework), releases sixteen threads at the same moment to read
its `Collection`, and asserts that the copy is not the type of the test run, that every thread got the same collection
with the two faces in the documented order, and that the `Symbols2` property of the copy is the second face of that
collection. The helper is `test/TestSupport/FirstAccessProbe.cs`.

### Acceptance Criteria

A unit test run passes when all thirteen scenarios above pass without error or unexpected exception; any unexpected
exception type or wrong return value constitutes a failure.
