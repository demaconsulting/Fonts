# Fonts Montserrat System Verification Design

This document describes the system-level verification strategy for Fonts Montserrat, the Montserrat font package
(package `DemaConsulting.Fonts.Montserrat`).

## Verification Approach

The Fonts Montserrat system is verified through system-level integration tests that use the public API of the package as
a consumer does: they read the collection, the named faces, the font bytes, the license text, and the provenance
document of the real embedded Montserrat fonts, without relying on internal implementation details. No mocking or
stubbing is required. The system tests also prove the contract of the package themselves: they parse every face with the
minimal TrueType reader of the tests, check the printable ASCII, Latin, Vietnamese, and Cyrillic coverage and the
absence of variation tables, compute the checksums of the font bytes and of the license text independently, and choose
faces by weight with a font resolver and a fallback chain of the core library over the package. The font files
themselves (the runtime OTS item) are additionally verified by the OTS tests described in *Montserrat OTS
Verification*. The package-level requirements (the contents of the `.nupkg` archive) are verified by a FileAssert
assertion.

System tests reside in `FontsMontserratTests.cs` within the `DemaConsulting.Fonts.Montserrat.Tests` project; the helpers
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

### Integration: Collection Exposes the Six Faces

**Test**: `FontsMontserrat_SystemIntegration_Collection_ExposesSixFaces` (`Fonts-Montserrat-Faces`)

Asserts that the collection holds six faces of the family Montserrat, in the order Light, Regular, Bold, ExtraBold,
Italic, Bold Italic, with the weights 300, 400, 700, 800, 400, and 700, the italic flags false, false, false, false,
true, and true, and the bold flags false, false, true, true, false, and true (ExtraBold is bold and Light is not). Also
serves as the platform evidence for every operating system and runtime (the platform requirements link it with source
filters).

### Integration: Named Faces Are the Faces of the Collection

**Test**: `FontsMontserrat_SystemIntegration_NamedFaces_AreFacesOfTheCollection` (`Fonts-Montserrat-NamedFaces`)

Asserts that the six named face properties are the very instances in the collection, in the documented order.

### Integration: Find by Weight Returns the Matching Face

**Test**: `FontsMontserrat_SystemIntegration_FindWeight_ReturnsMatchingFace` (`Fonts-Montserrat-Find`)

Finds each face by family (also with a family in a different case), exact weight, and italic flag, and asserts that the
named face is returned, including Light (300) and ExtraBold (800), and that another family, or a weight that the
package does not have (600, or 900 italic), gives `null`.

### Integration: Find by the Bold and Italic Flags Returns the Matching Face

**Test**: `FontsMontserrat_SystemIntegration_Find_ReturnsMatchingFace` (`Fonts-Montserrat-Find`)

Finds each face by family (also with a family in a different case) and the bold and italic flags, and asserts that the
named face is returned for each of the four combinations (Regular, Bold, Italic, and Bold Italic, although ExtraBold
also has the bold flag and Light does not) and that another family gives `null`.

### Integration: A Resolver Chooses the Face by Weight

**Test**: `FontsMontserrat_SystemIntegration_Resolver_ResolvesFamilyByWeightAndStyle`
(`Fonts-Montserrat-WeightSelection`)

Creates a `FontResolver` over a fallback chain of the collection and resolves the family list "Montserrat" (and the
list "MONTSERRAT, sans-serif" for 800) for the weights 300, 400, 700, and 800 upright and 400 and 700 italic, which
must give the named faces; then for the weights that the family does not have, 600, 500, 900, and 200, which must give
Bold, Regular, ExtraBold, and Light. Each result must report no failure, the face, the weight of the face, and the
family "Montserrat". The overload with the bold flag must give Bold for true and Regular for false.

### Integration: The Default Face of a Chain Follows the Weight

**Test**: `FontsMontserrat_SystemIntegration_FallbackChain_FindDefaultFollowsWeight`
(`Fonts-Montserrat-WeightSelection`)

Asserts that the sans-serif default face of a fallback chain over the collection is Light for the weight 300,
ExtraBold for 800, and Bold Italic for 800 with italic (the nearest italic weight).

### Integration: Open Streams a Valid TrueType Font File

**Test**: `FontsMontserrat_SystemIntegration_OpenFace_StreamsTrueTypeFontFile` (`Fonts-Montserrat-FontData`)

Opens every face, reads the whole stream, and parses the bytes with the minimal TrueType reader of the tests
(`test/TestSupport/TrueTypeReader.cs`). Asserts that the first four bytes are the sfnt version 1.0 (`00 01 00 00`) of a
TrueType font, that the stream holds as many bytes as the reported `Length`, that the nine required tables (`cmap`,
`glyf`, `head`, `hhea`, `hmtx`, `loca`, `maxp`, `name`, `OS/2`) are present, that the units per em are positive, that
the family name of the font (the typographic family name, name ID 16, where the font has one, as Light and ExtraBold
do) equals the family of the face, that its weight class equals the weight of the face, and that its italic bit is the
italic flag of the face. A face whose file is missing, empty, or not a valid TrueType font of that family and weight
fails.

### Integration: Coverage of Printable ASCII

**Test**: `FontsMontserrat_SystemIntegration_Coverage_EveryFaceCoversPrintableAscii` (`Fonts-Montserrat-Coverage`)

Reads every face of the collection with the minimal TrueType reader and asserts that the font maps each printable ASCII
character (U+0020 to U+007E) to a glyph. As a negative control it asserts that no face maps the emoji U+1F600, which
proves that the reader reports a missing character as missing.

### Integration: Coverage of Latin, Vietnamese, and Cyrillic

**Test**: `FontsMontserrat_SystemIntegration_Coverage_EveryFaceCoversLatinVietnameseAndCyrillic`
(`Fonts-Montserrat-Scripts`)

Asks every face with `FontFace.Covers` for each character of Latin-1 Supplement (U+00A0 to U+00FF), Latin Extended-A
(U+0100 to U+017F), the basic Cyrillic letters (U+0400 to U+045F), the Vietnamese tone marks (U+1EA0 to U+1EF9), and
the four Vietnamese horn letters, and asserts that none is missing; and asserts that no Greek letter is covered other
than the four that the fonts map as symbols (U+0394, U+03A9, U+03BC, and U+03C0).

### Integration: Fonts Match the Recorded Checksums

**Test**: `FontsMontserrat_SystemIntegration_Checksum_EveryFaceMatchesProvenanceChecksum` (`Fonts-Montserrat-Checksum`)

Parses the checksum lines of the provenance document, asserts that there are six, and asserts for every face that the
SHA-256 checksum that the test computes itself from `ReadAllBytes()` equals the recorded checksum of the file name of
the face.

### Integration: Fonts Are Static

**Test**: `FontsMontserrat_SystemIntegration_Static_EveryFaceHasNoVariationTables` (`Fonts-Montserrat-Static`)

Reads every face with the minimal TrueType reader and asserts that the font has none of the variation tables `fvar`,
`gvar`, `avar`, and `HVAR` and that its weight class equals the weight of the face (300, 400, 700, or 800).

### Integration: Provenance Discloses the Upstream Files

**Test**: `FontsMontserrat_SystemIntegration_Origin_ProvenanceDisclosesUpstreamFiles` (`Fonts-Montserrat-Origin`)

Asserts that the provenance document of the collection names the tag `v7.222` and its commit, gives the source URL of
the folder `fonts/ttf` of the tag, states that the files are unmodified, and names every font file.

### Integration: License Text

**Test**: `FontsMontserrat_SystemIntegration_LicenseText_IsOpenFontLicense` (`Fonts-Montserrat-LicenseText`)

Asserts that the license text of the collection contains "SIL OPEN FONT LICENSE" and that the SHA-256 checksum of its
UTF-8 bytes equals the checksum of the upstream `OFL.txt` file (4,392 bytes) that the provenance document records, so
the text is the upstream text and not merely similar to it.

### Integration: Provenance Lists the Font Files

**Test**: `FontsMontserrat_SystemIntegration_Provenance_ListsEveryFontFile` (`Fonts-Montserrat-Provenance`,
`Fonts-Montserrat-Checksum`)

Asserts that the provenance document names the project and the version 7.222, and contains, for every face, a line
with the checksum of the face and its file name.

### Integration: Concurrent Access

**Test**: `FontsMontserrat_SystemIntegration_ConcurrentAccess_ReturnsConsistentResults` (`Fonts-Montserrat-ThreadSafe`)

Runs sixteen tasks that each find the ExtraBold face by weight and style, read its checksum, and read the license text;
asserts that all see the same face instance, the same checksum, and the same license text. The type is usually
initialized by earlier tests, so this scenario shows consistent use of an initialized package; the next scenario covers
the first use.

### Integration: First Access From Several Threads

**Test**: `FontsMontserrat_SystemIntegration_FirstAccess_ConcurrentThreadsSeeSameCollection`
(`Fonts-Montserrat-ThreadSafe`)

Loads a fresh copy of the package assembly (a new assembly load context on .NET, a second load from the bytes on
.NET Framework), whose static members are not yet initialized, releases sixteen threads at the same moment to read its
`Collection`, and asserts that the copy is not the already initialized type of the test run, that every thread got the
same collection instance, and that the collection holds the six faces. The helper is
`test/TestSupport/FirstAccessProbe.cs`.

### Package: Contents

**Test**: `FontsMontserratPackage_NuGetPackageContents` (FileAssert; `Fonts-Montserrat-PackageEmbedded`,
`Fonts-Montserrat-PackageNoLooseFonts`, `Fonts-Montserrat-PackageLicenseFiles`,
`Fonts-Montserrat-PackageLicenseExpression`, `Fonts-Montserrat-PackageDependency`)

Asserts on the `DemaConsulting.Fonts.Montserrat` `.nupkg` archive that the `netstandard2.0` assembly is at least as
large as the six fonts together (they are embedded) and is the only assembly, that the archive contains no `.ttf` or
`.otf` file, that `licenses/` holds exactly the license and the provenance document with the expected content
(including the tag, the commit, and the checksum line of every font), that the top-level files are the nuspec, the
content types, the icon, and the README, and that the nuspec declares the license expression `OFL-1.1-no-RFN` and the
dependency on `DemaConsulting.Fonts`.

## Acceptance Criteria

A system-level test run passes when all of the scenarios above pass without error or exception beyond those explicitly
asserted, and the package assertion passes. Any unexpected exception, wrong exception type, or wrong return value
constitutes a failure.
