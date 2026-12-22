## LiberationFonts Unit Verification Design

This document describes the unit-level verification strategy for the `LiberationFonts` class.

### Verification Approach

The `LiberationFonts` unit is verified through unit tests that exercise its static members in isolation. Its
collaborators, `FontFace` and `FontCollection` of the core library, and the embedded Liberation font files are used for
real: the unit is a table over embedded resources, so a mock would prove nothing. The tests assert the table (which file
is which family and style), the collection, the texts, that every embedded resource exists, and, with the minimal
TrueType reader of the tests (`test/TestSupport/`), the printable ASCII coverage and the checksums of the embedded font
files. The deeper properties of the font files themselves (required tables, names, weight and style flags, embedding
permission) are verified by the OTS tests (see *Liberation Fonts OTS Verification*).

Unit tests reside in `LiberationFontsTests.cs` within the `DemaConsulting.Fonts.Liberation.Tests` project.

### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline
- **Mocking**: None; the real embedded fonts are used
- **Isolation**: The static members are immutable; tests read them and never change them

### Unit-Level Test Scenarios

#### Fonts-LiberationFonts-Faces: Collection Faces in Documented Order

**Test**: `LiberationFonts_Collection_Faces_AreTwelveInDocumentedOrder`

Asserts the collection name and that its twelve faces have the file names of the documented order (Sans, Serif, Mono;
each Regular, Bold, Italic, Bold Italic).

#### Fonts-LiberationFonts-Style and Fonts-LiberationFonts-NamedFaces: Family and Style Flags

**Test**: `LiberationFonts_NamedFaces_FamilyAndStyleFlags_MatchTheirNames`

Asserts for each named face that the family and the bold and italic flags equal the expectation for its name.

#### Fonts-LiberationFonts-FileNames and Fonts-LiberationFonts-NamedFaces: File Names, License, and Constants

**Test**: `LiberationFonts_NamedFaces_FileNamesAndLicense_AreUpstreamNames`

Asserts that the file names are the upstream file names, that every license identifier is `OFL-1.1-RFN`, and that the
family constants have the documented values.

#### Fonts-LiberationFonts-Find: Find Returns the Named Face

**Test**: `LiberationFonts_Collection_Find_EachStyleOfEachFamily_ReturnsNamedFace`

Asserts for every style of every family that `Find` returns the very instance of the named property.

#### Fonts-LiberationFonts-Find: Other Family

**Test**: `LiberationFonts_Collection_Find_OtherFamily_ReturnsNull`

Asserts that a family that is not in the package gives `null`.

#### Fonts-LiberationFonts-Coverage: Printable ASCII

**Test**: `LiberationFonts_Faces_Coverage_EveryNamedFaceCoversPrintableAscii`

Reads the font file of every named face with the minimal TrueType reader of the tests and asserts that it maps each
printable ASCII character (U+0020 to U+007E) to a glyph; as a negative control the emoji U+1F600 must be reported as
missing.

#### Fonts-LiberationFonts-Unmodified: Checksums Match the Provenance

**Test**: `LiberationFonts_Faces_Unmodified_EveryNamedFaceMatchesProvenanceChecksum`

Parses the checksum lines of the provenance document, asserts that there are twelve, and asserts for every named face
that the SHA-256 checksum that the test computes from `ReadAllBytes()` and the `Sha256` property of the face both equal
the recorded checksum.

#### Fonts-LiberationFonts-LicenseText: License Text

**Test**: `LiberationFonts_Collection_LicenseText_ContainsOpenFontLicenseAndReservedNames`

Asserts that the license text contains the SIL Open Font License header, the Google copyright line, and the Reserved
Font Name Liberation.

#### Fonts-LiberationFonts-LicenseText: Upstream License File

**Test**: `LiberationFonts_Collection_LicenseText_IsUpstreamLicenseFile`

Reads the bytes of the embedded license resource without text decoding and asserts that they are 4,414 bytes, that their
SHA-256 checksum is the checksum of the upstream `LICENSE` file, and that the provenance document records the same
checksum.

#### Fonts-LiberationFonts-Provenance: Provenance

**Test**: `LiberationFonts_Collection_Provenance_ContainsVersionAndEveryFontFile`

Asserts that the provenance names the version 2.1.5 and the upstream archive checksum and has one checksum line for each
of the twelve files.

#### Fonts-LiberationFonts-Embedded: Every Face Opens

**Test**: `LiberationFonts_Faces_Open_EveryFace_ReturnsNonEmptyReadOnlyStream`

Opens every face and asserts that the stream is read-only, larger than 200,000 bytes, and as long as the reported
`Length`.

#### Fonts-LiberationFonts-Initialization: Concurrent Access

**Test**: `LiberationFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread`

Reads the collection, a face, and the license text from sixteen tasks at once and asserts that every task sees the same
instances (and the same license text). The type is usually initialized by earlier tests, so this scenario shows
consistent use of an initialized class; the next scenario covers the first access.

#### Fonts-LiberationFonts-Initialization: First Access From Several Threads

**Test**: `LiberationFonts_Collection_FirstAccess_ConcurrentThreadsCreateOnceAndShareInstances`

Loads a fresh copy of the package assembly, whose `LiberationFonts` class is not initialized yet (a new assembly load
context on .NET, a second load from the bytes on .NET Framework), releases sixteen threads at the same moment to read
its `Collection`, and asserts that the copy is not the type of the test run, that every thread got the same collection
with the twelve faces in the documented order, and that the `SansBold` property of the copy is the second face of that
collection (the faces were created once). The helper is `test/TestSupport/FirstAccessProbe.cs`.

### Acceptance Criteria

A unit test run passes when all thirteen scenarios above pass without error or unexpected exception; any unexpected
exception type or wrong return value constitutes a failure.
