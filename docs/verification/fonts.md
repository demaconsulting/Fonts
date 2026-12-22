# System Verification Design

This document describes the system-level verification strategy for Fonts, the core library (package
`DemaConsulting.Fonts`).

## Verification Approach

The Fonts system is verified through system-level integration tests that exercise the library as a whole from the
perspective of a font package and its consumers. The tests build a collection over embedded resources of the test
assembly (three tiny sample files that stand in for fonts, with a license text and a provenance document), use the
public API to open faces, read their length and checksum, find faces, and read the texts, and assert on observable
outputs, without relying on knowledge of internal implementation details. No mocking or stubbing is required at the
system level. The package-level requirement (no font data) is verified by a FileAssert assertion on the `.nupkg`
archive.

System tests reside in `FontsTests.cs` within the `DemaConsulting.Fonts.Tests` project; the sample data is in the
`TestData/` folder of that project.

## Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on Windows, Linux, and macOS, and on
  .NET Framework 4.8.1 (Windows only) and .NET 8 to 11
- **Dependencies**: No external services, databases, or network access required; the sample data is embedded in the test
  assembly, and the readers of font files are also tested with synthetic fonts that the shared test support
  (`test/TestSupport/SyntheticFontBuilder.cs`) builds in memory, so no third-party font file is needed for the unit and
  system tests. The test project references the five font packages as a source of real fonts for one purpose only: the
  robustness tests of the SfntReading subsystem damage the bundled fonts (see *SfntReading Verification Design*); the
  discovery tests use synthetic fonts in temporary directories and never depend on the fonts that are installed on the
  machine (see *FontDiscovery Verification Design*)
- **Isolation**: Each test method builds its own collection and faces; no shared state between tests
- **Package assertion**: FileAssert (`.fileassert.yaml`, tag `package`) inspects the `.nupkg` archive after
  `dotnet pack`

## External Interface Simulation

The system has no external interfaces requiring simulation. It is a pure in-process .NET library whose only inputs are
embedded assembly resources. System tests call the public API directly with the embedded sample resources and verify
returned values and thrown exceptions.

## System-Level Test Scenarios

### Integration: Collection Exposes Faces and Metadata

**Test**: `Fonts_SystemIntegration_SampleCollection_ExposesFacesAndMetadata`

Builds a collection of the three sample faces and asserts the collection name, the number of faces, and the family, file
name, license identifier, and bold and italic flags of each face in the supplied order. Also serves as the platform
evidence for every operating system and runtime (the platform requirements link it with source filters).

### Integration: Open Returns Read-Only Stream of Embedded Bytes

**Test**: `Fonts_SystemIntegration_OpenFace_ReturnsReadOnlyStreamOfEmbeddedBytes`

Opens a face twice, asserts that the stream is seekable and cannot be written, that the two streams are different
objects, and that the bytes equal the embedded sample content.

### Integration: Face Digest Describes Embedded Bytes

**Test**: `Fonts_SystemIntegration_FaceDigest_DescribesEmbeddedBytes`

Asserts that `Length` equals the number of embedded bytes, that `Sha256` equals the known checksum of the sample file,
and that `Length` equals the length of `ReadAllBytes()`.

### Integration: Find Returns Exact Style Match

**Test**: `Fonts_SystemIntegration_FindFace_ReturnsExactStyleMatch`

Finds a bold face with the family name in a different case, then asserts that an unavailable style (italic, not bold)
and an unknown family both give `null`, so no face is synthesized.

### Integration: License and Provenance

**Test**: `Fonts_SystemIntegration_LicenseAndProvenance_ReturnEmbeddedText`

Reads the license text and the provenance document of the collection and asserts that they start with the embedded text.

### Integration: Concurrent Access

**Test**: `Fonts_SystemIntegration_ConcurrentAccess_ReturnsConsistentResults`

Runs sixteen tasks that each find a face, read its checksum, and read the license text of one collection; asserts that
all see the same face instance, the same checksum, and the same complete license text (equal text; the identity of the
string is not part of the contract).

### Integration: Missing Resource

**Test**: `Fonts_SystemIntegration_MissingResource_ThrowsInvalidOperationException`

Builds a face and a collection that name resources that do not exist and asserts that opening the face, reading its
length, and reading the license text and the provenance throw `InvalidOperationException`, and that each message
contains the name of the missing resource.

### Validation: Null Arguments

**Test**: `Fonts_SystemValidation_NullArguments_AreRejected`

Asserts that the `FontFace` constructor, the `FontCollection` constructor, and `Find` reject null arguments with
`ArgumentNullException`.

### Validation: Empty and Invalid Arguments

**Test**: `Fonts_SystemValidation_EmptyAndInvalidArguments_AreRejected`

Asserts that empty string arguments of both constructors, an empty list of faces, a list that contains a null face, two
faces of the same family and style, and an empty family passed to `Find` are rejected with `ArgumentException`.

### Integration: Malformed Font Data

**Test**: `Fonts_SystemIntegration_MalformedFontData_IsReportedAsInvalidData`

Builds a valid synthetic font with the shared test support, describes it with `FontFace.FromBytes`, and then reads every
truncated copy of it with `FromBytes` and, from a temporary file, with `FromFile`; asserts that the valid font is read
and that every truncated copy fails with `InvalidDataException` and with no other exception type. The test drives the
public API only.

### Integration: Font Identity

**Test**: `Fonts_SystemIntegration_FontIdentity_SyntheticFace_ReportsNamesAndStyle`

Builds a synthetic bold serif face with names, an `OS/2` table, and a `post` table, describes it with
`FontFace.FromBytes`, and asserts that the family and subfamily names, the bold, italic, and fixed-pitch flags, the
weight class, the embedding permission, and the serif class are read from its tables. It drives the public API only.

### Integration: Font Coverage

**Test**: `Fonts_SystemIntegration_FontCoverage_SyntheticFaces_ReportCoveredCharacters`

Builds three synthetic faces (a BMP `cmap`, a full repertoire `cmap`, and no `cmap`), describes each with
`FontFace.FromBytes`, and asserts through `Covers` that each face covers its own characters and no others, that a face
without a `cmap` table covers nothing, and that a negative code point is never covered. It drives the public API only.

### Integration: Font Files and Collections

**Test**: `Fonts_SystemIntegration_FontFile_Collection_DescribesEveryFace`

Writes a collection file of a regular and a bold face to a temporary directory, reads every face with
`FontFace.ReadFaces(path)` and the second one with `FontFace.FromFile(path, 1)`, and asserts the face indexes, the
shared family, the style flags, the coverage of each member, the absolute path, and that the stream of the face is the
whole collection file.

### Integration: Embeddable

**Test**: `Fonts_SystemIntegration_Embeddable_RestrictedLicenseFont_IsNotEmbeddable`

Describes a font whose `OS/2` table sets the restricted-license embedding bit and one that sets no bit, and asserts the
raw `FsType` and that only the restricted font is reported as not embeddable.

### Integration: Font Discovery in a Folder

**Test**: `Fonts_SystemIntegration_FontDiscovery_Folder_DescribesEveryFontDeterministically`

Writes a font folder with a regular font, a damaged file, a bold font in a sub folder, and a collection of two faces,
scans it twice with `FontDirectoryScanner.Scan`, and asserts that the four readable faces are found in the traversal
order (the folder's files, then its sub folder's), each with its own file name, face index, family, and bold flag and
with the coverage of the first, that the damaged file is skipped, and that the second scan gives the same paths.

### Integration: System Fonts, Opt-In and Embeddable

**Test**: `Fonts_SystemIntegration_SystemFonts_FoundByFamilyAndRespectEmbedding`

Scans a folder with a bold face that forbids embedding and a regular face of the same family, and asserts that
`SystemFontCatalog.FindInFamily` finds the restricted bold face for a bold request, finds the regular face when only
embeddable faces are wanted, and that reading `SystemFontCatalog.Faces` (the opt-in to the fonts of the machine) returns
a list. The real system fonts are verified by the catalog unit tests, which hold on every machine.

### Package: No Font Data

**Test**: `FontsPackage_NuGetPackageContents` (FileAssert)

Asserts on the `DemaConsulting.Fonts` `.nupkg` archive that it has exactly the five target-framework assemblies and
their documentation files, that every assembly is far smaller than a font, that it contains no `.ttf` or `.otf` file and
no `licenses/` content, that the top-level files are the nuspec, the content types, the icon, and the README, and that
the nuspec declares the MIT license expression.

### Platform: Windows, Linux, macOS, .NET Framework, and .NET Runtimes

**Tests**: `windows@`, `ubuntu@`, `macos@`, `net8.0@`, `net9.0@`, `net10.0@`, `net11.0@`, and `net481@` variants of
`Fonts_SystemIntegration_SampleCollection_ExposesFacesAndMetadata` and of
`FontsLiberation_SystemIntegration_Collection_ExposesTwelveFaces`

The platform requirements link one system test of the core library and one of each font package with a source filter, so
the evidence comes from the named platform or runtime. A passing result on `net481` demonstrates .NET Standard 2.0
compatibility.

## Acceptance Criteria

A system-level test run passes when all of the scenarios above pass without error or exception beyond those explicitly
asserted, and the package assertion passes. Any unexpected exception, wrong exception type, or wrong return value
constitutes a failure.
