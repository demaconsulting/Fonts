# Fonts Liberation System Verification Design

This document describes the system-level verification strategy for Fonts Liberation, the Liberation font package
(package `DemaConsulting.Fonts.Liberation`).

## Verification Approach

The Fonts Liberation system is verified through system-level integration tests that use the public API of the package as
a consumer does: they read the collection, the named faces, the font bytes, the license text, and the provenance
document of the real embedded Liberation fonts, without relying on internal implementation details. No mocking or
stubbing is required. The font files themselves (the runtime OTS item) are verified by the OTS tests described in
*Liberation Fonts OTS Verification*. The package-level requirements (the contents of the `.nupkg` archive) are verified
by a FileAssert assertion.

System tests reside in `FontsLiberationTests.cs` within the `DemaConsulting.Fonts.Liberation.Tests` project.

## Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on Windows, Linux, and macOS, and on
  .NET Framework 4.8.1 (Windows only) and .NET 8 to 11; the test host runs the `netstandard2.0` assembly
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

**Test**: `FontsLiberation_SystemIntegration_Collection_ExposesTwelveFaces`

Asserts that the collection holds twelve faces of the three families Liberation Sans, Liberation Serif, and Liberation
Mono, each in the four styles Regular, Bold, Italic, and Bold Italic. Also serves as the platform evidence for every
operating system and runtime (the platform requirements link it with source filters).

### Integration: Named Faces Are the Faces of the Collection

**Test**: `FontsLiberation_SystemIntegration_NamedFaces_AreFacesOfTheCollection`

Asserts that the twelve named face properties are, in order, the very instances in the collection.

### Integration: Find Returns Matching Styles

**Test**: `FontsLiberation_SystemIntegration_Find_ReturnsMatchingStyles`

Finds faces by family and style (with a family in a different case) and asserts that the named faces are returned and
that another family gives `null`.

### Integration: Open Streams a TrueType Font File

**Test**: `FontsLiberation_SystemIntegration_OpenFace_StreamsTrueTypeFontFile`

Opens every face and asserts that the first four bytes are the sfnt version 1.0 (`00 01 00 00`) of a TrueType font.

### Integration: License Text

**Test**: `FontsLiberation_SystemIntegration_LicenseText_IsOpenFontLicense`

Asserts that the license text of the collection contains "SIL OPEN FONT LICENSE".

### Integration: Provenance Lists Every Font File

**Test**: `FontsLiberation_SystemIntegration_Provenance_ListsEveryFontFile`

Asserts that the provenance document contains, for every face, a line with the checksum of the face and its file name.

### Integration: Concurrent Access

**Test**: `FontsLiberation_SystemIntegration_ConcurrentAccess_ReturnsConsistentResults`

Runs sixteen tasks that each find a face, read its checksum, and read the license text; asserts that all see the same
face instance, the same checksum, and the same license string instance.

### Package: Contents

**Test**: `FontsLiberationPackage_NuGetPackageContents` (FileAssert)

Asserts on the `DemaConsulting.Fonts.Liberation` `.nupkg` archive that the `netstandard2.0` assembly is at least as
large as the twelve fonts together (they are embedded), that it is the only assembly, that the archive contains no
`.ttf` or `.otf` file, that `licenses/` holds exactly the license, the author list, and the provenance document with the
expected content, that the top-level files are the nuspec, the content types, the icon, and the README, and that the
nuspec declares the license expression `OFL-1.1-RFN` and the dependency on `DemaConsulting.Fonts`.

## Acceptance Criteria

A system-level test run passes when all seven scenarios above pass without error or exception beyond those explicitly
asserted, and the package assertion passes. Any unexpected exception, wrong exception type, or wrong return value
constitutes a failure.
