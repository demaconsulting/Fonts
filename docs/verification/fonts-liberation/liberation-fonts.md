## LiberationFonts Unit Verification Design

This document describes the unit-level verification strategy for the `LiberationFonts` class.

### Verification Approach

The `LiberationFonts` unit is verified through unit tests that exercise its static members in isolation. Its
collaborators, `FontFace` and `FontCollection` of the core library, and the embedded Liberation font files are used for
real: the unit is a table over embedded resources, so a mock would prove nothing. The tests assert the table (which file
is which family and style), the collection, the texts, and that every embedded resource exists. The properties of the
font files themselves are verified by the OTS tests (see *Liberation Fonts OTS Verification*).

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

#### Fonts-LiberationFonts-Faces: Family and Style Flags

**Test**: `LiberationFonts_NamedFaces_FamilyAndStyleFlags_MatchTheirNames`

Asserts for each named face that the family and the bold and italic flags equal the expectation for its name.

#### Fonts-LiberationFonts-Faces: File Names and License

**Test**: `LiberationFonts_NamedFaces_FileNamesAndLicense_AreUpstreamNames`

Asserts that the file names are the upstream file names, that every license identifier is `OFL-1.1-RFN`, and that the
family constants have the documented values.

#### Fonts-LiberationFonts-NamedFaces: Find Returns the Named Face

**Test**: `LiberationFonts_Collection_Find_EachStyleOfEachFamily_ReturnsNamedFace`

Asserts for every style of every family that `Find` returns the very instance of the named property.

#### Fonts-LiberationFonts-NamedFaces: Other Family

**Test**: `LiberationFonts_Collection_Find_OtherFamily_ReturnsNull`

Asserts that a family that is not in the package gives `null`.

#### Fonts-LiberationFonts-Collection: License Text

**Test**: `LiberationFonts_Collection_LicenseText_ContainsOpenFontLicenseAndReservedNames`

Asserts that the license text contains the SIL Open Font License header, the Google copyright line, and the Reserved
Font Name Liberation.

#### Fonts-LiberationFonts-Collection: Provenance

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
instances.

### Acceptance Criteria

A unit test run passes when all nine scenarios above pass without error or unexpected exception; any unexpected
exception type or wrong return value constitutes a failure.
