## NotoSymbolsFonts Unit Verification Design

This document describes the unit-level verification strategy for the `NotoSymbolsFonts` class.

### Verification Approach

The `NotoSymbolsFonts` unit is verified through unit tests that exercise its static members in isolation. Its
collaborators, `FontFace` and `FontCollection` of the core library, and the embedded Noto font files are used for real:
the unit is a table over embedded resources, so a mock would prove nothing. The tests assert the table (which file is
which family and style), the collection, the texts, and that every embedded resource exists. The properties of the font
files themselves are verified by the OTS tests (see *Noto Sans Symbols OTS Verification*).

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

#### Fonts-NotoSymbolsFonts-Faces: Family and Style Flags

**Test**: `NotoSymbolsFonts_NamedFaces_FamilyAndStyleFlags_MatchTheirNames`

Asserts for each named face that the family equals the expectation for its name and that the face is neither bold nor
italic.

#### Fonts-NotoSymbolsFonts-Faces: File Names and License

**Test**: `NotoSymbolsFonts_NamedFaces_FileNamesAndLicense_AreUpstreamNames`

Asserts that the file names are the upstream file names, that every license identifier is `OFL-1.1-no-RFN`, and that
the family constants have the documented values.

#### Fonts-NotoSymbolsFonts-NamedFaces: Find Returns the Named Face

**Test**: `NotoSymbolsFonts_Collection_Find_EachFamily_ReturnsNamedFace`

Asserts for each family that `Find` returns the very instance of the named property.

#### Fonts-NotoSymbolsFonts-NamedFaces: Other Family or Style

**Test**: `NotoSymbolsFonts_Collection_Find_OtherFamilyOrStyle_ReturnsNull`

Asserts that a family that is not in the package, and a bold or italic style that the package does not have, give
`null`.

#### Fonts-NotoSymbolsFonts-Collection: License Text

**Test**: `NotoSymbolsFonts_Collection_LicenseText_ContainsOpenFontLicenseAndCopyright`

Asserts that the license text contains the SIL Open Font License header and the copyright line of the Noto Project
Authors.

#### Fonts-NotoSymbolsFonts-Collection: Provenance

**Test**: `NotoSymbolsFonts_Collection_Provenance_ContainsVersionsAndEveryFontFile`

Asserts that the provenance names the versions 2.003 and 2.008 and has one checksum line for each of the two files.

#### Fonts-NotoSymbolsFonts-Embedded: Every Face Opens

**Test**: `NotoSymbolsFonts_Faces_Open_EveryFace_ReturnsNonEmptyReadOnlyStream`

Opens every face and asserts that the stream is read-only, larger than 100,000 bytes, and as long as the reported
`Length`.

#### Fonts-NotoSymbolsFonts-Initialization: Concurrent Access

**Test**: `NotoSymbolsFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread`

Reads the collection, a face, and the license text from sixteen tasks at once and asserts that every task sees the same
instances.

### Acceptance Criteria

A unit test run passes when all nine scenarios above pass without error or unexpected exception; any unexpected
exception type or wrong return value constitutes a failure.
