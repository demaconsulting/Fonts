## NotoMathFonts Unit Verification Design

This document describes the unit-level verification strategy for the `NotoMathFonts` class.

### Verification Approach

The `NotoMathFonts` unit is verified through unit tests that exercise its static members in isolation. Its
collaborators, `FontFace` and `FontCollection` of the core library, and the embedded Noto font file are used for real:
the unit is a table over an embedded resource, so a mock would prove nothing. The tests assert the table (which file is
which family and style), the collection, the texts, and that the embedded resource exists. The properties of the font
file itself are verified by the OTS tests (see *Noto Sans Math OTS Verification*).

Unit tests reside in `NotoMathFontsTests.cs` within the `DemaConsulting.Fonts.NotoMath.Tests` project.

### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline
- **Mocking**: None; the real embedded font is used
- **Isolation**: The static members are immutable; tests read them and never change them

### Unit-Level Test Scenarios

#### Fonts-NotoMathFonts-Faces: Collection Holds the One Face

**Test**: `NotoMathFonts_Collection_Faces_IsTheOneFace`

Asserts the collection name and that its one face has the documented file name.

#### Fonts-NotoMathFonts-Faces: Family and Style Flags

**Test**: `NotoMathFonts_NamedFace_FamilyAndStyleFlags_MatchItsName`

Asserts that the family of the named face equals "Noto Sans Math" and that the face is neither bold nor italic.

#### Fonts-NotoMathFonts-Faces: File Name and License

**Test**: `NotoMathFonts_NamedFace_FileNameAndLicense_AreUpstreamValues`

Asserts that the file name is the upstream file name, that the license identifier is `OFL-1.1-no-RFN`, and that the
family constant has the documented value.

#### Fonts-NotoMathFonts-NamedFaces: Find Returns the Named Face

**Test**: `NotoMathFonts_Collection_Find_Family_ReturnsNamedFace`

Asserts that `Find` returns the very instance of the named property.

#### Fonts-NotoMathFonts-NamedFaces: Other Family or Style

**Test**: `NotoMathFonts_Collection_Find_OtherFamilyOrStyle_ReturnsNull`

Asserts that a family that is not in the package, and a bold or italic style that the package does not have, give
`null`.

#### Fonts-NotoMathFonts-Collection: License Text

**Test**: `NotoMathFonts_Collection_LicenseText_ContainsOpenFontLicenseAndCopyright`

Asserts that the license text contains the SIL Open Font License header and the copyright line of the Noto Project
Authors.

#### Fonts-NotoMathFonts-Collection: Provenance

**Test**: `NotoMathFonts_Collection_Provenance_ContainsVersionAndTheFontFile`

Asserts that the provenance names the version 3.000 and has one checksum line for the file.

#### Fonts-NotoMathFonts-Embedded: The Face Opens

**Test**: `NotoMathFonts_Faces_Open_TheFace_ReturnsNonEmptyReadOnlyStream`

Opens the face and asserts that the stream is read-only, larger than 500,000 bytes, and as long as the reported
`Length`.

#### Fonts-NotoMathFonts-Initialization: Concurrent Access

**Test**: `NotoMathFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread`

Reads the collection, the face, and the license text from sixteen tasks at once and asserts that every task sees the
same instances.

### Acceptance Criteria

A unit test run passes when all nine scenarios above pass without error or unexpected exception; any unexpected
exception type or wrong return value constitutes a failure.
