# Fonts Noto Symbols System Verification Design

This document describes the system-level verification strategy for Fonts Noto Symbols, the Noto Symbols font package
(package `DemaConsulting.Fonts.NotoSymbols`).

## Verification Approach

The Fonts Noto Symbols system is verified through system-level integration tests that use the public API of the package
as a consumer does: they read the collection, the named faces, the font bytes, the license text, and the provenance
document of the real embedded Noto symbol fonts, without relying on internal implementation details. No mocking or
stubbing is required. The font files themselves (the runtime OTS item) are verified by the OTS tests described in
*Noto Sans Symbols OTS Verification*. The package-level requirements (the contents of the `.nupkg` archive) are verified
by a FileAssert assertion.

System tests reside in `FontsNotoSymbolsTests.cs` within the `DemaConsulting.Fonts.NotoSymbols.Tests` project.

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

### Integration: Collection Exposes Two Regular Faces

**Test**: `FontsNotoSymbols_SystemIntegration_Collection_ExposesTwoRegularFaces`

Asserts that the collection holds two faces, Noto Sans Symbols and Noto Sans Symbols 2, both in the Regular style. Also
serves as the platform evidence for every operating system and runtime (the platform requirements link it with source
filters).

### Integration: Named Faces Are the Faces of the Collection

**Test**: `FontsNotoSymbols_SystemIntegration_NamedFaces_AreFacesOfTheCollection`

Asserts that the two named face properties are, in order, the very instances in the collection.

### Integration: Find Returns the Matching Face

**Test**: `FontsNotoSymbols_SystemIntegration_Find_ReturnsMatchingFace`

Finds faces by family (with a family in a different case) and asserts that the named faces are returned and that another
family or a style that the package does not have gives `null`.

### Integration: Open Streams a TrueType Font File

**Test**: `FontsNotoSymbols_SystemIntegration_OpenFace_StreamsTrueTypeFontFile`

Opens every face and asserts that the first four bytes are the sfnt version 1.0 (`00 01 00 00`) of a TrueType font.

### Integration: License Text

**Test**: `FontsNotoSymbols_SystemIntegration_LicenseText_IsOpenFontLicense`

Asserts that the license text of the collection contains "SIL OPEN FONT LICENSE".

### Integration: Provenance Lists Every Font File

**Test**: `FontsNotoSymbols_SystemIntegration_Provenance_ListsEveryFontFile`

Asserts that the provenance document contains, for every face, a line with the checksum of the face and its file name.

### Integration: Concurrent Access

**Test**: `FontsNotoSymbols_SystemIntegration_ConcurrentAccess_ReturnsConsistentResults`

Runs sixteen tasks that each find a face, read its checksum, and read the license text; asserts that all see the same
face instance, the same checksum, and the same license string instance.

### Package: Contents

**Test**: `FontsNotoSymbolsPackage_NuGetPackageContents` (FileAssert)

Asserts on the `DemaConsulting.Fonts.NotoSymbols` `.nupkg` archive that the `netstandard2.0` assembly is at least as
large as the two fonts together (they are embedded), that it is the only assembly, that the archive contains no `.ttf`
or `.otf` file, that `licenses/` holds exactly the license and the provenance document with the expected content, that
the top-level files are the nuspec, the content types, the icon, and the README, and that the nuspec declares the
license expression `OFL-1.1-no-RFN` and the dependency on `DemaConsulting.Fonts`.

## Acceptance Criteria

A system-level test run passes when all seven scenarios above pass without error or exception beyond those explicitly
asserted, and the package assertion passes. Any unexpected exception, wrong exception type, or wrong return value
constitutes a failure.
