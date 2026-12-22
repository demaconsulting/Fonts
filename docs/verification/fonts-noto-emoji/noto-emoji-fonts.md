## NotoEmojiFonts Unit Verification Design

This document describes the unit-level verification strategy for the `NotoEmojiFonts` class.

### Verification Approach

The `NotoEmojiFonts` unit is verified through unit tests that exercise its static members in isolation. Its
collaborators, `FontFace` and `FontCollection` of the core library, and the embedded Noto font file are used for real:
the unit is a table over an embedded resource, so a mock would prove nothing. The tests assert the table (which file is
which family and style), the collection, the texts, that the embedded resource exists, and, with the minimal TrueType
reader of the tests (`test/TestSupport/`), the promised characters, the absence of color tables, and the checksum of the
embedded font file. The deeper properties of the font file itself (required tables, names, weight and style flags,
embedding permission) are verified by the OTS tests (see *Noto Emoji OTS Verification*).

Unit tests reside in `NotoEmojiFontsTests.cs` within the `DemaConsulting.Fonts.NotoEmoji.Tests` project.

### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline
- **Mocking**: None; the real embedded font is used
- **Isolation**: The static members are immutable; tests read them and never change them

### Unit-Level Test Scenarios

#### Fonts-NotoEmojiFonts-Faces: Collection Holds the One Face

**Test**: `NotoEmojiFonts_Collection_Faces_IsTheOneFace`

Asserts the collection name and that its one face has the documented file name.

#### Fonts-NotoEmojiFonts-Style and Fonts-NotoEmojiFonts-NamedFaces: Family and Style Flags

**Test**: `NotoEmojiFonts_NamedFace_FamilyAndStyleFlags_MatchItsName`

Asserts that the family of the named face equals "Noto Emoji" and that the face is neither bold nor italic.

#### Fonts-NotoEmojiFonts-FileNames and Fonts-NotoEmojiFonts-NamedFaces: File Name, License, and Constant

**Test**: `NotoEmojiFonts_NamedFace_FileNameAndLicense_AreUpstreamValues`

Asserts that the file name is the upstream file name, that the license identifier is `OFL-1.1-no-RFN`, and that the
family constant has the documented value.

#### Fonts-NotoEmojiFonts-Find: Find Returns the Named Face

**Test**: `NotoEmojiFonts_Collection_Find_Family_ReturnsNamedFace`

Asserts that `Find` returns the very instance of the named property.

#### Fonts-NotoEmojiFonts-Find: Other Family or Style

**Test**: `NotoEmojiFonts_Collection_Find_OtherFamilyOrStyle_ReturnsNull`

Asserts that a family that is not in the package, and a bold or italic style that the package does not have, give
`null`.

#### Fonts-NotoEmojiFonts-Coverage: Promised Characters

**Test**: `NotoEmojiFonts_Faces_Coverage_NamedFaceCoversCrossCheckAndCommonEmoji`

Reads the font file of the named face with the minimal TrueType reader of the tests and asserts that it maps U+274C,
U+2705, U+1F600, U+1F44D, U+2764, and U+1F525 to a glyph; as a negative control the letter U+0041 must be reported as
missing.

#### Fonts-NotoEmojiFonts-Monochrome: No Color Tables

**Test**: `NotoEmojiFonts_Faces_Monochrome_NamedFaceHasOutlinesAndNoColorTables`

Reads the font file of the named face with the minimal TrueType reader of the tests and asserts that the table directory
lists the `glyf` outlines and none of the tables `COLR`, `CPAL`, `CBDT`, `CBLC`, `sbix`, and `SVG ` (the tag has a
trailing space).

#### Fonts-NotoEmojiFonts-Unmodified: Checksum Matches the Provenance

**Test**: `NotoEmojiFonts_Faces_Unmodified_NamedFaceMatchesProvenanceChecksum`

Parses the checksum lines of the provenance document, asserts that there is one, and asserts for the named face that the
SHA-256 checksum that the test computes from `ReadAllBytes()` and the `Sha256` property of the face both equal the
recorded checksum.

#### Fonts-NotoEmojiFonts-LicenseText: License Text

**Test**: `NotoEmojiFonts_Collection_LicenseText_ContainsOpenFontLicenseAndCopyright`

Asserts that the license text contains the SIL Open Font License header and the copyright line of Google LLC.

#### Fonts-NotoEmojiFonts-LicenseText: Upstream License File

**Test**: `NotoEmojiFonts_Collection_LicenseText_IsUpstreamLicenseFile`

Reads the bytes of the embedded license resource without text decoding and asserts that they are 4,423 bytes, that their
SHA-256 checksum is the checksum of the upstream `OFL.txt` file, and that the provenance document records the same
checksum.

#### Fonts-NotoEmojiFonts-Provenance: Provenance

**Test**: `NotoEmojiFonts_Collection_Provenance_ContainsVersionAndTheFontFile`

Asserts that the provenance names the version 3.006 and has one checksum line for the file.

#### Fonts-NotoEmojiFonts-Embedded: The Face Opens

**Test**: `NotoEmojiFonts_Faces_Open_TheFace_ReturnsNonEmptyReadOnlyStream`

Opens the face and asserts that the stream is read-only, larger than 500,000 bytes, and as long as the reported
`Length`.

#### Fonts-NotoEmojiFonts-Initialization: Concurrent Access

**Test**: `NotoEmojiFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread`

Reads the collection, the face, and the license text from sixteen tasks at once and asserts that every task sees the
same instances (and the same license text). The type is usually initialized by earlier tests, so this scenario shows
consistent use of an initialized class; the next scenario covers the first access.

#### Fonts-NotoEmojiFonts-Initialization: First Access From Several Threads

**Test**: `NotoEmojiFonts_Collection_FirstAccess_ConcurrentThreadsCreateOnceAndShareInstances`

Loads a fresh copy of the package assembly, whose `NotoEmojiFonts` class is not initialized yet (a new assembly load
context on .NET, a second load from the bytes on .NET Framework), releases sixteen threads at the same moment to read
its `Collection`, and asserts that the copy is not the type of the test run, that every thread got the same collection
with the face of the documented file name, and that the `Regular` property of the copy is the face of that collection
(the face was created once). The helper is `test/TestSupport/FirstAccessProbe.cs`.

### Acceptance Criteria

A unit test run passes when all fourteen scenarios above pass without error or unexpected exception; any unexpected
exception type or wrong return value constitutes a failure.
