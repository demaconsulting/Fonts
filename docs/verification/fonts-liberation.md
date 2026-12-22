# Fonts Liberation System Verification Design

This document describes the system-level verification strategy for Fonts Liberation, the Liberation font package
(package `DemaConsulting.Fonts.Liberation`).

## Verification Approach

The Fonts Liberation system is verified through system-level integration tests that use the public API of the package as
a consumer does: they read the collection, the named faces, the font bytes, the license text, and the provenance
document of the real embedded Liberation fonts, without relying on internal implementation details. No mocking or
stubbing is required. The system tests also prove the contract of the package themselves: they parse every face with the
minimal TrueType reader of the tests, check the printable ASCII coverage, and compute the checksums of the font bytes
and of the license text independently. The font files themselves (the runtime OTS item) are additionally verified by the
OTS tests described in *Liberation Fonts OTS Verification*. The package-level requirements (the contents of the `.nupkg`
archive) are verified by a FileAssert assertion.

System tests reside in `FontsLiberationTests.cs` within the `DemaConsulting.Fonts.Liberation.Tests` project; the helpers
(`TrueTypeReader`, `FontTestSupport`, and `FirstAccessProbe`) are shared test support in `test/TestSupport/`.

## Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on Windows, Linux, and macOS, and on
  .NET Framework 4.8.1 (Windows only) and .NET 10 and 11; the test host runs the `netstandard2.0` assembly
- **Dependencies**: No external services, databases, or network access required; the fonts are embedded in the package
  assembly
- **Isolation**: The package state is immutable; tests read it and never change it
- **Package assertion**: FileAssert (`.fileassert.yaml`, tag `package`) inspects the `.nupkg` archive after
  `dotnet pack`

## External Interface Simulation

The system has no external interfaces requiring simulation. It is a pure in-process .NET library whose only inputs are
its own embedded resources.

## System-Level Test Scenarios

### Integration: Collection Exposes Twelve Faces

**Test**: `FontsLiberation_SystemIntegration_Collection_ExposesTwelveFaces` (`Fonts-Liberation-Faces`)

Asserts that the collection holds twelve faces of the three families Liberation Sans, Liberation Serif, and Liberation
Mono, each in the four styles Regular, Bold, Italic, and Bold Italic. Also serves as the platform evidence for every
operating system and runtime (the platform requirements link it with source filters).

### Integration: Named Faces Are the Faces of the Collection

**Test**: `FontsLiberation_SystemIntegration_NamedFaces_AreFacesOfTheCollection` (`Fonts-Liberation-NamedFaces`)

Asserts that the twelve named face properties are, in order, the very instances in the collection.

### Integration: Find Returns Matching Styles

**Test**: `FontsLiberation_SystemIntegration_Find_ReturnsMatchingStyles` (`Fonts-Liberation-Find`)

Finds faces by family and style (with a family in a different case) and asserts that the named faces are returned and
that another family gives `null`.

### Integration: Open Streams a Valid TrueType Font File

**Test**: `FontsLiberation_SystemIntegration_OpenFace_StreamsTrueTypeFontFile`
(`Fonts-Liberation-FontData`)

Opens every face, reads the whole stream, and parses the bytes with the minimal TrueType reader of the tests
(`test/TestSupport/TrueTypeReader.cs`). Asserts that the first four bytes are the sfnt version 1.0 (`00 01 00 00`) of a
TrueType font, that the stream holds as many bytes as the reported `Length`, that the nine required tables (`cmap`,
`glyf`, `head`, `hhea`, `hmtx`, `loca`, `maxp`, `name`, `OS/2`) are present, that the units per em are positive, and
that the family name and the style name of the font equal the family and the style of the face. A face whose file is
missing, empty, or not a valid TrueType font of that family and style fails.

### Integration: Coverage of Printable ASCII

**Test**: `FontsLiberation_SystemIntegration_Coverage_EveryFaceCoversPrintableAscii`
(`Fonts-Liberation-Coverage`)

Reads every face of the collection with the minimal TrueType reader and asserts that the font maps each printable ASCII
character (U+0020 to U+007E) to a glyph. As a negative control it asserts that no face maps the emoji U+1F600, which
proves that the reader reports a missing character as missing.

### Integration: Fonts Are Unmodified

**Test**: `FontsLiberation_SystemIntegration_Unmodified_EveryFaceMatchesProvenanceChecksum`
(`Fonts-Liberation-Unmodified`)

Parses the checksum lines of the provenance document, asserts that there are twelve, and asserts for every face that the
SHA-256 checksum that the test computes itself from `ReadAllBytes()` equals the recorded checksum of the file name of
the face.

### Integration: License Text

**Test**: `FontsLiberation_SystemIntegration_LicenseText_IsOpenFontLicense`
(`Fonts-Liberation-LicenseText`)

Asserts that the license text of the collection contains "SIL OPEN FONT LICENSE" and that the SHA-256 checksum of its
UTF-8 bytes equals the checksum of the upstream `LICENSE` file (4,414 bytes) that the provenance document records, so
the text is the upstream text and not merely similar to it.

### Integration: Provenance Lists Every Font File

**Test**: `FontsLiberation_SystemIntegration_Provenance_ListsEveryFontFile`
(`Fonts-Liberation-Provenance`, `Fonts-Liberation-Unmodified`)

Asserts that the provenance document contains, for every face, a line with the checksum of the face and its file name.

### Integration: Concurrent Access

**Test**: `FontsLiberation_SystemIntegration_ConcurrentAccess_ReturnsConsistentResults`
(`Fonts-Liberation-ThreadSafe`)

Runs sixteen tasks that each find a face, read its checksum, and read the license text; asserts that all see the same
face instance, the same checksum, and the same license text. The type is usually initialized by earlier tests, so this
scenario shows consistent use of an initialized package; the next scenario covers the first use.

### Integration: First Access From Several Threads

**Test**: `FontsLiberation_SystemIntegration_FirstAccess_ConcurrentThreadsSeeSameCollection`
(`Fonts-Liberation-ThreadSafe`)

Loads a fresh copy of the package assembly (a new assembly load context on .NET, a second load from the bytes on
.NET Framework), whose static members are not yet initialized, releases sixteen threads at the same moment to read its
`Collection`, and asserts that the copy is not the already initialized type of the test run, that every thread got the
same collection instance, and that the collection holds the twelve faces in the documented order. The helper is
`test/TestSupport/FirstAccessProbe.cs`.

### Package: Contents

**Test**: `FontsLiberationPackage_NuGetPackageContents` (FileAssert; `Fonts-Liberation-PackageEmbedded`,
`Fonts-Liberation-PackageNoLooseFonts`, `Fonts-Liberation-PackageLicenseFiles`,
`Fonts-Liberation-PackageLicenseExpression`, `Fonts-Liberation-PackageDependency`)

Asserts on the `DemaConsulting.Fonts.Liberation` `.nupkg` archive that the `netstandard2.0` assembly is at least as
large as the twelve fonts together (they are embedded) and is the only assembly, that the archive contains no `.ttf` or
`.otf` file, that `licenses/` holds exactly the license, the author list, and the provenance document under
`licenses/thirdparty/` (with the sizes and content of the upstream files), that the top-level files are the nuspec, the
content types, the icon, and the README, that the nuspec declares the license expression `OFL-1.1-RFN`, and that the
nuspec depends on `DemaConsulting.Fonts` in exactly the version of the package itself. The entry names are asserted with
forward slashes and exact case, so the assertion fails when a build on Linux or macOS packs a file at another path.

## Acceptance Criteria

A system-level test run passes when all of the scenarios above pass without error or exception beyond those explicitly
asserted, and the package assertion passes. Any unexpected exception, wrong exception type, or wrong return value
constitutes a failure.
