# Fonts Noto Sans System Verification Design

This document describes the system-level verification strategy for Fonts Noto Sans, the Noto Sans font package (package
`DemaConsulting.Fonts.NotoSans`).

## Verification Approach

The Fonts Noto Sans system is verified through system-level integration tests that use the public API of the package as
a consumer does: they read the collection, the named face, the font bytes, the license text, and the provenance document
of the real embedded Noto Sans font, without relying on internal implementation details. No mocking or stubbing is
required. The system tests also prove the contract of the package themselves: they parse the face with the minimal
TrueType reader of the tests, check the printable ASCII coverage and the absence of variation tables, and compute the
checksums of the font bytes and of the license text independently. The font file itself (the runtime OTS item) is
additionally verified by the OTS tests described in *Noto Sans OTS Verification*. The package-level requirements (the
contents of the `.nupkg` archive) are verified by a FileAssert assertion.

System tests reside in `FontsNotoSansTests.cs` within the `DemaConsulting.Fonts.NotoSans.Tests` project; the helpers
(`TrueTypeReader`, `FontTestSupport`, and `FirstAccessProbe`) are shared test support in `test/TestSupport/`.

## Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on Windows, Linux, and macOS, and on
  .NET Framework 4.8.1 (Windows only) and .NET 10 and 11; the test host runs the `netstandard2.0` assembly
- **Dependencies**: No external services, databases, or network access required; the font is embedded in the package
  assembly
- **Isolation**: The package state is immutable; tests read it and never change it
- **Package assertion**: FileAssert (`.fileassert.yaml`, tag `package`) inspects the `.nupkg` archive after
  `dotnet pack`

## External Interface Simulation

The system has no external interfaces requiring simulation. It is a pure in-process .NET library whose only inputs are
its own embedded resources.

## System-Level Test Scenarios

### Integration: Collection Exposes the Regular Face

**Test**: `FontsNotoSans_SystemIntegration_Collection_ExposesRegularFace` (`Fonts-NotoSans-Faces`)

Asserts that the collection holds one face, Noto Sans, in the Regular style. Also serves as the platform evidence for
every operating system and runtime (the platform requirements link it with source filters).

### Integration: Named Face Is the Face of the Collection

**Test**: `FontsNotoSans_SystemIntegration_NamedFace_IsFaceOfTheCollection` (`Fonts-NotoSans-NamedFaces`)

Asserts that the named face property is the very instance in the collection.

### Integration: Find Returns the Matching Face

**Test**: `FontsNotoSans_SystemIntegration_Find_ReturnsMatchingFace` (`Fonts-NotoSans-Find`)

Finds the face by family (with a family in a different case) and asserts that the named face is returned and that
another family or a style that the package does not have gives `null`.

### Integration: Open Streams a Valid TrueType Font File

**Test**: `FontsNotoSans_SystemIntegration_OpenFace_StreamsTrueTypeFontFile` (`Fonts-NotoSans-FontData`)

Opens the face, reads the whole stream, and parses the bytes with the minimal TrueType reader of the tests
(`test/TestSupport/TrueTypeReader.cs`). Asserts that the first four bytes are the sfnt version 1.0 (`00 01 00 00`) of a
TrueType font, that the stream holds as many bytes as the reported `Length`, that the nine required tables (`cmap`,
`glyf`, `head`, `hhea`, `hmtx`, `loca`, `maxp`, `name`, `OS/2`) are present, that the units per em are positive, and
that the family name of the font equals the family of the face and its style name is Regular. A face whose file is
missing, empty, or not a valid TrueType font of that family and style fails.

### Integration: Coverage of Printable ASCII

**Test**: `FontsNotoSans_SystemIntegration_Coverage_TheFaceCoversPrintableAscii` (`Fonts-NotoSans-Coverage`)

Reads the face of the collection with the minimal TrueType reader and asserts that the font maps each printable ASCII
character (U+0020 to U+007E) to a glyph. As a negative control it asserts that the face does not map the emoji U+1F600,
which proves that the reader reports a missing character as missing.

### Integration: Font Matches the Recorded Checksum

**Test**: `FontsNotoSans_SystemIntegration_Checksum_TheFaceMatchesProvenanceChecksum` (`Fonts-NotoSans-Checksum`)

Parses the checksum lines of the provenance document, asserts that there is one, and asserts for the face that the
SHA-256 checksum that the test computes itself from `ReadAllBytes()` equals the recorded checksum of the file name of
the face. The file is a derived instance, so the test does not claim that it is an unmodified upstream file.

### Integration: Font Is a Static Instance

**Test**: `FontsNotoSans_SystemIntegration_StaticInstance_TheFaceHasNoVariationTables`
(`Fonts-NotoSans-StaticInstance`)

Reads the face with the minimal TrueType reader and asserts that the font has none of the variation tables `fvar`,
`gvar`, `avar`, and `HVAR` and that its weight class is 400.

### Integration: Provenance Discloses the Derivation

**Test**: `FontsNotoSans_SystemIntegration_Derivation_ProvenanceDisclosesInstancing` (`Fonts-NotoSans-Derivation`)

Asserts that the provenance document of the collection states that the file is derived, contains the exact instancer
command, names the source commit of the variable font, and states that the file cannot be reproduced bit for bit.

### Integration: License Text

**Test**: `FontsNotoSans_SystemIntegration_LicenseText_IsOpenFontLicense` (`Fonts-NotoSans-LicenseText`)

Asserts that the license text of the collection contains "SIL OPEN FONT LICENSE" and that the SHA-256 checksum of its
UTF-8 bytes equals the checksum of the upstream `OFL.txt` file (4,396 bytes) that the provenance document records, so
the text is the upstream text and not merely similar to it.

### Integration: Provenance Lists the Font File

**Test**: `FontsNotoSans_SystemIntegration_Provenance_ListsEveryFontFile` (`Fonts-NotoSans-Provenance`,
`Fonts-NotoSans-Checksum`)

Asserts that the provenance document names the project and the version 2.015, and contains, for the face, a line with
the checksum of the face and its file name.

### Integration: Concurrent Access

**Test**: `FontsNotoSans_SystemIntegration_ConcurrentAccess_ReturnsConsistentResults` (`Fonts-NotoSans-ThreadSafe`)

Runs sixteen tasks that each find the face, read its checksum, and read the license text; asserts that all see the same
face instance, the same checksum, and the same license text. The type is usually initialized by earlier tests, so this
scenario shows consistent use of an initialized package; the next scenario covers the first use.

### Integration: First Access From Several Threads

**Test**: `FontsNotoSans_SystemIntegration_FirstAccess_ConcurrentThreadsSeeSameCollection`
(`Fonts-NotoSans-ThreadSafe`)

Loads a fresh copy of the package assembly (a new assembly load context on .NET, a second load from the bytes on
.NET Framework), whose static members are not yet initialized, releases sixteen threads at the same moment to read its
`Collection`, and asserts that the copy is not the already initialized type of the test run, that every thread got the
same collection instance, and that the collection holds the one face. The helper is
`test/TestSupport/FirstAccessProbe.cs`.

### Package: Contents

**Test**: `FontsNotoSansPackage_NuGetPackageContents` (FileAssert; `Fonts-NotoSans-PackageEmbedded`,
`Fonts-NotoSans-PackageNoLooseFonts`, `Fonts-NotoSans-PackageLicenseFiles`, `Fonts-NotoSans-PackageLicenseExpression`,
`Fonts-NotoSans-PackageDependency`)

Asserts on the `DemaConsulting.Fonts.NotoSans` `.nupkg` archive that the `netstandard2.0` assembly is at least as large
as the font (it is embedded) and is the only assembly, that the archive contains no `.ttf` or `.otf` file, that
`licenses/` holds exactly the license and the provenance document with the expected content (including the disclosure of
the derivation), that the top-level files are the nuspec, the content types, the icon, and the README, and that the
nuspec declares the license expression `OFL-1.1-no-RFN` and the dependency on `DemaConsulting.Fonts`.

## Acceptance Criteria

A system-level test run passes when all of the scenarios above pass without error or exception beyond those explicitly
asserted, and the package assertion passes. Any unexpected exception, wrong exception type, or wrong return value
constitutes a failure.
