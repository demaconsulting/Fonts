## NotoSansFonts Unit Verification Design

This document describes the unit-level verification strategy for the `NotoSansFonts` class.

### Verification Approach

The `NotoSansFonts` unit is verified through unit tests that exercise its static members in isolation. Its
collaborators, `FontFace` and `FontCollection` of the core library, and the embedded Noto font files are used for real:
the unit is a table over embedded resources, so a mock would prove nothing. The tests assert the table (which file is
which family, weight, and style), the collection, the texts, that the embedded resources exist, and, with the minimal
TrueType reader of the tests (`test/TestSupport/`), the printable ASCII coverage, the absence of variation tables, the
copyright line, and the checksums of the embedded font files. The deeper properties of the font files themselves
(required tables, names, weight and style flags, embedding permission) are verified by the OTS tests (see *Noto Sans OTS
Verification*).

Unit tests reside in `NotoSansFontsTests.cs` within the `DemaConsulting.Fonts.NotoSans.Tests` project.

### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline
- **Mocking**: None; the real embedded fonts are used
- **Isolation**: The static members are immutable; tests read them and never change them

### Unit-Level Test Scenarios

#### Fonts-NotoSansFonts-Faces and Fonts-NotoSansFonts-NamedFaces: Collection Holds the Four Faces

**Test**: `NotoSansFonts_Collection_Faces_AreTheFourFacesInOrder`

Asserts the collection name, that it has four faces, that their file names are the documented file names in the order
Regular, Bold, Italic, Bold Italic, and that they are the very instances of the named properties.

#### Fonts-NotoSansFonts-Style and Fonts-NotoSansFonts-NamedFaces: Family, Weight, and Style

**Test**: `NotoSansFonts_NamedFaces_FamilyWeightAndStyle_MatchTheirNames`

Asserts for each named face that the family equals "Noto Sans", that the weight is 400 (Regular, Italic) or 700 (Bold,
Bold Italic), that the bold flag is set exactly for the 700 faces, and that the italic flag is set exactly for Italic
and Bold Italic.

#### Fonts-NotoSansFonts-FileNames and Fonts-NotoSansFonts-NamedFaces: File Name, License, and Constant

**Test**: `NotoSansFonts_NamedFaces_FileNameAndLicense_AreDocumentedValues`

Asserts that each file name is the documented file name, that the license identifier is `OFL-1.1-no-RFN`, and that the
family constant has the documented value.

#### Fonts-NotoSansFonts-Find: Find by Weight Returns the Named Faces

**Test**: `NotoSansFonts_Collection_FindWeight_Family_ReturnsEachNamedFace`

Asserts that `Find(family, weight, italic)` returns the very instance of each named property, also for a family in a
different case.

#### Fonts-NotoSansFonts-Find: Find by Flags Returns the Named Faces

**Test**: `NotoSansFonts_Collection_FindFlags_Family_ReturnsEachNamedFace`

Asserts that `Find(family, bold, italic)` returns the very instance of each named property, with the bold flag set
exactly for the 700 faces.

#### Fonts-NotoSansFonts-Find: Other Family or Weight

**Test**: `NotoSansFonts_Collection_Find_OtherFamilyOrWeight_ReturnsNull`

Asserts that a family that is not in the package, and the weights 100, 300, 500, 600, 800, and 900 (upright and
italic), which the package does not have, give `null`; the weight lookup does not substitute a near weight.

#### Fonts-NotoSansFonts-Coverage: Printable ASCII

**Test**: `NotoSansFonts_Faces_Coverage_EveryFaceCoversPrintableAscii`

Reads the font file of every face with the minimal TrueType reader of the tests and asserts that it maps each printable
ASCII character (U+0020 to U+007E) to a glyph; as a negative control the emoji U+1F600 must be reported as missing.

#### Fonts-NotoSansFonts-Checksum: Checksums Match the Provenance

**Test**: `NotoSansFonts_Faces_Checksum_EveryFaceMatchesProvenanceChecksum`

Parses the checksum lines of the provenance document, asserts that there are four, and asserts for every face that the
SHA-256 checksum that the test computes from `ReadAllBytes()` and the `Sha256` property of the face both equal the
recorded checksum.

#### Fonts-NotoSansFonts-Static: No Variation Tables

**Test**: `NotoSansFonts_Faces_Static_EveryFaceHasNoVariationTables`

Reads the font file of every face with the minimal TrueType reader of the tests and asserts that it has none of the
variation tables `fvar`, `gvar`, `avar`, and `HVAR`, that its weight class and the `head` bold and italic bits are
those of the face, and that its family and style names are "Noto Sans" and the style of the face.

#### Fonts-NotoSansFonts-Origin: Provenance Discloses the Upstream Origin

**Test**: `NotoSansFonts_Collection_Provenance_DisclosesUpstreamOrigin`

Asserts that the provenance names the release `NotoSans-v2.015` and its archive `NotoSans-v2.015.zip`, records the
SHA-256 checksum of the archive, names the build folder `NotoSans/full/ttf/`, states that the files are unmodified, and
names the path of every font file in the archive.

#### Fonts-NotoSansFonts-LicenseText: License Text

**Test**: `NotoSansFonts_Collection_LicenseText_ContainsOpenFontLicenseAndCopyright`

Asserts that the license text contains the SIL Open Font License header and the copyright line of the Noto Project
Authors.

#### Fonts-NotoSansFonts-LicenseText: Copyright Line of the Fonts

**Test**: `NotoSansFonts_Faces_Copyright_MatchesTheLicenseTextCopyrightLine`

Asserts that the copyright line of the license text is also the copyright notice (name ID 0) in the `name` table of
every font, so that the license text applies to the files.

#### Fonts-NotoSansFonts-LicenseText: Upstream License File

**Test**: `NotoSansFonts_Collection_LicenseText_IsUpstreamLicenseFile`

Reads the bytes of the embedded license resource without text decoding and asserts that they are 4,396 bytes, that their
SHA-256 checksum is the checksum of the upstream `OFL.txt` file, and that the provenance document records the same
checksum.

#### Fonts-NotoSansFonts-Provenance: Provenance

**Test**: `NotoSansFonts_Collection_Provenance_ContainsVersionAndEveryFontFile`

Asserts that the provenance names the version 2.015 and the project, and has exactly one checksum line for each of the
four font files.

#### Fonts-NotoSansFonts-Embedded: The Faces Open

**Test**: `NotoSansFonts_Faces_Open_EveryFace_ReturnsNonEmptyReadOnlyStream`

Opens every face and asserts that the stream is read-only, larger than 300,000 bytes, and as long as the reported
`Length`.

#### Fonts-NotoSansFonts-Initialization: Concurrent Access

**Test**: `NotoSansFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread`

Reads the collection, two faces, and the license text from sixteen tasks at once and asserts that every task sees the
same instances (and the same license text). The type is usually initialized by earlier tests, so this scenario shows
consistent use of an initialized class; the next scenario covers the first access.

#### Fonts-NotoSansFonts-Initialization: First Access From Several Threads

**Test**: `NotoSansFonts_Collection_FirstAccess_ConcurrentThreadsShareInstances`

Loads a fresh copy of the package assembly, whose `NotoSansFonts` class is not initialized yet (a new assembly load
context on .NET, a second load from the bytes on .NET Framework), releases sixteen threads at the same moment to read
its `Collection`, and asserts that the copy is not the type of the test run, that every thread got the same collection
with the four faces, and that each named property of the copy is the face of that collection. The helper is
`test/TestSupport/FirstAccessProbe.cs`.

### Acceptance Criteria

A unit test run passes when all seventeen scenarios above pass without error or unexpected exception; any unexpected
exception type or wrong return value constitutes a failure.
