## SfntReading Subsystem Verification Design

This document describes the subsystem-level verification strategy for the SfntReading subsystem, the internal reader of
font files of the Fonts system.

### Verification Approach

The subsystem is verified by integration tests that let its units work together on synthetic fonts. The fonts are built
in memory by the shared test support (`test/TestSupport/SyntheticFontBuilder.cs`), so no third-party font file is needed
and the tests state exactly which bytes are valid or damaged. Nothing is mocked: the units are small, stateless parsers
with no collaborators outside the subsystem. The subsystem is `internal`, so the tests use it through the internal
visibility of the library to the test assembly; the public face API (verified in its own unit and in the system tests)
reaches the same code.

The subsystem tests reside in `SfntReadingTests.cs` within the `DemaConsulting.Fonts.Tests` project, in the folder
`SfntReading/` next to the unit tests of the subsystem.

### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on .NET Framework 4.8.1 (Windows) and .NET 8
  to 11
- **Dependencies**: none beyond the test assembly; the data is generated in memory
- **Isolation**: each test builds its own font; there is no shared state

### Acceptance Criteria

A subsystem test run passes when all scenarios below pass without an unexpected exception: in particular, every
malformed input must fail with `InvalidDataException` and with no other exception type.

### Test Scenarios

#### Fonts-SfntReading-Structure: Collection Faces Are Located Independently

**Test**: `SfntReading_Structure_CollectionFaces_AreLocatedIndependently`

Wraps three synthetic faces (one with a `name` table, one with CFF outlines) in a collection, reads the collection
header, parses every face through its own offset, and asserts that each face reports its own tables and that every table
range lies inside the file.

#### Fonts-SfntReading-HeaderRead: Count, Names, Style, And Coverage From A Stream

**Test**: `SfntReading_HeaderRead_CollectionFaces_ReportCountNamesStyleAndCoverage`

Wraps a regular sans face that covers A and a bold serif face that covers B in a collection, and reads the face count,
the identity and style, and the coverage of each face from a stream with the stream reader; asserts that each face has
its own names, style, serif class, and coverage.

#### Fonts-SfntReading-HeaderRead: Glyph Data Is Not Read

**Test**: `SfntReading_HeaderRead_LargeGlyphData_IsNotRead`

Builds a face with 300 000 bytes of glyph data and 100 000 bytes of metrics data, reads its identity and style through a
stream that records every read, and asserts that the names are right, that less than 4096 bytes were read in total, and
that no read touched the glyph table or the metrics table.

#### Fonts-SfntReading-Coverage: Coverage Of Collection Faces

**Test**: `SfntReading_Coverage_CollectionFaces_CoverageIsReadFromEachFace`

Wraps a face with a BMP `cmap`, a face with a full repertoire `cmap`, and a face with a Windows Symbol `cmap` in a
collection, reads each face's `cmap` through its offset, and asserts that each face covers its own characters (a check
mark, an emoji, a symbol through its plain code and its private use code) and none of the characters of the others.

#### Fonts-SfntReading-Coverage: Face Without A Usable cmap Covers Nothing

**Test**: `SfntReading_Coverage_FaceWithoutUsableCmap_CoversNothing`

Reads a face with no `cmap` table, a face whose `cmap` table is 2 bytes long, and a face whose only subtable is
truncated, and asserts that none of them covers a character and that none of them is an error.

#### Fonts-SfntReading-Identity: Names And Style Of Collection Faces

**Test**: `SfntReading_Identity_CollectionFaces_NamesAndStyleAreResolved`

Builds three faces (a regular sans face, a bold serif face with a typographic family, and an italic fixed-pitch face
that must not be embedded and that has Macintosh-only names), wraps them in a collection, reads every face through its
offset with the container, the name table, and the style table, and asserts the names, the bold, italic, and fixed-pitch
flags, the weight class, the serif class (serif, sans serif, unknown), and the embedding permission of each.

#### Fonts-SfntReading-Identity: Missing Optional Tables Are Absent Information

**Test**: `SfntReading_Identity_MissingOptionalTables_AreAbsentInformation`

Reads a face with no `name`, `OS/2`, or `post` table (its style comes from `head.macStyle` only, with weight 700, no
embedding restriction, and an unknown serif class) and a face whose three tables are too short (it is accepted and
yields no names and the default style).

#### Fonts-SfntReading-Structure: Malformed Structure Is Reported As Invalid Data

**Test**: `SfntReading_Structure_MalformedStructure_IsReportedAsInvalidData`

Takes a valid font and a collection and damages them in ten ways (empty data, truncation inside the offset table, inside
the directory, and inside the last table, a truncated collection header and offset table, an unknown version, a table
offset near `uint.MaxValue`, a huge face count, and a face offset beyond the file) and asserts that each variant fails
with `InvalidDataException`.
