## MontserratFonts Unit Verification Design

This document describes the unit-level verification strategy for the `MontserratFonts` class.

### Verification Approach

The `MontserratFonts` unit is verified through unit tests that exercise its static members in isolation. Its
collaborators, `FontFace` and `FontCollection` of the core library, and the embedded Montserrat font files are used for
real: the unit is a table over embedded resources, so a mock would prove nothing. The tests assert the table (which
file is which family, weight, and style), the collection, the weight lookups (exact, by flags, and nearest), the texts,
that the embedded resources exist, and, with the minimal TrueType reader of the tests (`test/TestSupport/`), the
printable ASCII, Latin, Vietnamese, and Cyrillic coverage, the absence of variation tables, the copyright line, and
the checksums of the embedded font files. The deeper properties of the font files themselves (required tables, names,
weight and style flags, embedding permission) are verified by the OTS tests (see *Montserrat OTS Verification*).

Unit tests reside in `MontserratFontsTests.cs` within the `DemaConsulting.Fonts.Montserrat.Tests` project.

### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline
- **Mocking**: None; the real embedded fonts are used
- **Isolation**: The static members are immutable; tests read them and never change them

### Unit-Level Test Scenarios

#### Fonts-MontserratFonts-Faces and Fonts-MontserratFonts-NamedFaces: Collection Holds the Six Faces

**Test**: `MontserratFonts_Collection_Faces_AreTheSixFacesInOrder`

Asserts the collection name, that it has six faces, that their file names are the documented file names in the order
Light, Regular, Bold, ExtraBold, Italic, Bold Italic, and that they are the very instances of the named properties.

#### Fonts-MontserratFonts-Style and Fonts-MontserratFonts-NamedFaces: Family, Weight, and Style

**Test**: `MontserratFonts_NamedFaces_FamilyWeightAndStyle_MatchTheirNames`

Asserts for each named face that the family equals "Montserrat", that the weight is 300 (Light), 400 (Regular, Italic),
700 (Bold, Bold Italic), or 800 (ExtraBold), that the bold flag is set exactly for the faces of weight 600 or more
(so for ExtraBold and not for Light), and that the italic flag is set exactly for Italic and Bold Italic.

#### Fonts-MontserratFonts-FileNames and Fonts-MontserratFonts-NamedFaces: File Name, License, and Constant

**Test**: `MontserratFonts_NamedFaces_FileNameAndLicense_AreDocumentedValues`

Asserts that each file name is the documented file name, that the license identifier is `OFL-1.1-no-RFN`, and that the
family constant has the documented value.

#### Fonts-MontserratFonts-Find: Find by Weight Returns the Named Faces

**Test**: `MontserratFonts_Collection_FindWeight_Family_ReturnsEachNamedFace`

Asserts that `Find(family, weight, italic)` returns the very instance of each named property, also for a family in a
different case.

#### Fonts-MontserratFonts-Find: Find by Flags Returns Bold and Regular

**Test**: `MontserratFonts_Collection_FindFlags_Family_ReturnsBoldAndRegularNotExtremes`

Asserts that `Find(family, bold, italic)` returns Regular, Bold, Italic, and Bold Italic for the four combinations and
never ExtraBold or Light, although ExtraBold has the bold flag and Light does not.

#### Fonts-MontserratFonts-Find: Other Family or Weight

**Test**: `MontserratFonts_Collection_Find_OtherFamilyOrWeight_ReturnsNull`

Asserts that a family that is not in the package, the weights 100, 200, 500, 600, and 900 (upright and italic), and the
weights 300 and 800 as italic, which the package does not have, give `null`; the weight lookup does not substitute a
near weight.

#### Fonts-MontserratFonts-NearestWeight: Nearest Weight

**Test**: `MontserratFonts_Faces_NearestWeight_FollowsTheCssRules`

Asks `SystemFontCatalog.FindInFamily` over the faces of the collection for the weights 100 to 1000 and asserts the face
of the CSS matching rules: Light for 100, 200, and 300, Regular for 400 and 500, Bold for 600 and 700, and ExtraBold
for 800, 900, and 1000; for italic requests only the italic faces are candidates (Italic for 300 and 500, Bold Italic
for 600 and 900).

#### Fonts-MontserratFonts-Coverage: Printable ASCII

**Test**: `MontserratFonts_Faces_Coverage_EveryFaceCoversPrintableAscii`

Reads the font file of every face with the minimal TrueType reader of the tests and asserts that it maps each printable
ASCII character (U+0020 to U+007E) to a glyph; as a negative control the emoji U+1F600 must be reported as missing.

#### Fonts-MontserratFonts-Scripts: Latin, Vietnamese, and Cyrillic

**Test**: `MontserratFonts_Faces_Coverage_EveryFaceCoversLatinVietnameseAndCyrillic`

Reads the font file of every face and asserts that it maps each character of Latin-1 Supplement, Latin Extended-A,
the basic Cyrillic letters (U+0400 to U+045F), and the Vietnamese alphabet (U+1EA0 to U+1EF9 and the horn letters),
the euro and ruble signs, and that it maps no alpha, beta, Alpha, Arabic alef, Hebrew alef, or CJK character; the
`Covers` method of the face agrees for a sample.

#### Fonts-MontserratFonts-Checksum: Checksums Match the Provenance

**Test**: `MontserratFonts_Faces_Checksum_EveryFaceMatchesProvenanceChecksum`

Parses the checksum lines of the provenance document, asserts that there are six, and asserts for every face that the
SHA-256 checksum that the test computes from `ReadAllBytes()` and the `Sha256` property of the face both equal the
recorded checksum.

#### Fonts-MontserratFonts-Static: No Variation Tables

**Test**: `MontserratFonts_Faces_Static_EveryFaceHasNoVariationTables`

Reads the font file of every face with the minimal TrueType reader of the tests and asserts that it has none of the
variation tables `fvar`, `gvar`, `avar`, and `HVAR`, that its weight class is the weight of the face, that the `head`
bold bit is set exactly for the faces of weight 700 and the italic bit for the italic faces, and that its family name
(name ID 16 where present) is "Montserrat" and its style name (name ID 17 where present) is the style of the face.

#### Fonts-MontserratFonts-Origin: Provenance Discloses the Upstream Origin

**Test**: `MontserratFonts_Collection_Provenance_DisclosesUpstreamOrigin`

Asserts that the provenance names the project, the tag `v7.222` and its commit, the source folder `fonts/ttf`, states
that the files are unmodified, and names every font file.

#### Fonts-MontserratFonts-LicenseText: License Text

**Test**: `MontserratFonts_Collection_LicenseText_ContainsOpenFontLicenseAndCopyright`

Asserts that the license text contains the SIL Open Font License header and the copyright line of the Montserrat
Project Authors.

#### Fonts-MontserratFonts-LicenseText: Copyright Line of the Fonts

**Test**: `MontserratFonts_Faces_Copyright_MatchesTheLicenseTextCopyrightLine`

Asserts that the copyright line of the license text is also the copyright notice (name ID 0) in the `name` table of
every font, so that the license text applies to the files.

#### Fonts-MontserratFonts-LicenseText: Upstream License File

**Test**: `MontserratFonts_Collection_LicenseText_IsUpstreamLicenseFile`

Reads the bytes of the embedded license resource without text decoding and asserts that they are 4,392 bytes, that their
SHA-256 checksum is the checksum of the upstream `OFL.txt` file, and that the provenance document records the same
checksum.

#### Fonts-MontserratFonts-Provenance: Provenance

**Test**: `MontserratFonts_Collection_Provenance_ContainsVersionAndEveryFontFile`

Asserts that the provenance names the version 7.222 and the project, and has exactly one checksum line for each of the
six font files.

#### Fonts-MontserratFonts-Embedded: The Faces Open

**Test**: `MontserratFonts_Faces_Open_EveryFace_ReturnsNonEmptyReadOnlyStream`

Opens every face and asserts that the stream is read-only, larger than 200,000 bytes, and as long as the reported
`Length`.

#### Fonts-MontserratFonts-Initialization: Concurrent Access

**Test**: `MontserratFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread`

Reads the collection, two faces, and the license text from sixteen tasks at once and asserts that every task sees the
same instances (and the same license text). The type is usually initialized by earlier tests, so this scenario shows
consistent use of an initialized class; the next scenario covers the first access.

#### Fonts-MontserratFonts-Initialization: First Access From Several Threads

**Test**: `MontserratFonts_Collection_FirstAccess_ConcurrentThreadsShareInstances`

Loads a fresh copy of the package assembly, whose `MontserratFonts` class is not initialized yet (a new assembly load
context on .NET, a second load from the bytes on .NET Framework), releases sixteen threads at the same moment to read
its `Collection`, and asserts that the copy is not the type of the test run, that every thread got the same collection
with the six faces, and that each named property of the copy is the face of that collection. The helper is
`test/TestSupport/FirstAccessProbe.cs`.

### Acceptance Criteria

A unit test run passes when all nineteen scenarios above pass without error or unexpected exception; any unexpected
exception type or wrong return value constitutes a failure.
