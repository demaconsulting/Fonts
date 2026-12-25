## FontDiscovery Subsystem Verification Design

This document describes the subsystem-level verification strategy for the FontDiscovery subsystem, the discovery of
fonts in directories and, opt-in, on the operating system, in the Fonts system.

### Verification Approach

The subsystem is verified by integration tests that let its two units work together on real files in temporary
directories. The font files are built in memory by the shared test support (`test/TestSupport/SyntheticFontBuilder.cs`,
through the helper `DiscoveryTestFonts` of the test project), so no third-party font is needed and the tests state
exactly which bytes are valid, restricted, or damaged. Nothing is mocked: the scanner and the catalog use the real file
system and the real font readers. No test depends on what is installed on the machine that runs it: the catalog is
exercised through its internal build over given roots and its internal matching over a given list; the only tests that
touch the real system fonts are the real-discovery tests of the catalog unit, which assert properties that hold whatever
is installed.

The subsystem tests reside in `FontDiscoveryTests.cs` within the `DemaConsulting.Fonts.Tests` project, in the folder
`FontDiscovery/`, next to the unit tests. The catalog's internal members are reached through the internal visibility of
the library to the test assembly; everything else uses the public API.

### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on .NET Framework 4.8.1 (Windows) and
  .NET 10 and 11
- **Dependencies**: the file system (a temporary directory for each test, deleted with its links first); a directory
  link where the platform permits creating one without administrator privileges (a symbolic link on Unix, a junction on
  Windows), otherwise the link scenarios return early
- **Isolation**: each test creates its own directory and its own fonts; there is no shared state, except that the system
  catalog of the process is built once by the first test that reads it

### Acceptance Criteria

A subsystem test run passes when all scenarios below pass without an unexpected exception. A scan must never throw for
anything but a canceled token or a null argument, and the same tree must always give the same faces in the same order.

### Test Scenarios

#### Fonts-FontDiscovery-Directories: Scan, Then Find In Family

**Test**: `FontDiscovery_Directories_ScanThenFindInFamily_ChoosesTheClosestStyleOfTheScannedFaces`

Scans two folders (a regular face in the first; a bold face and a second regular face of the same family in the second)
and looks the family up: the exact style is found, a bold italic request finds the bold face (the family has no italic
face, so the whole family is used and the bold face is the nearest to 700), and a regular request finds the first of the
two equal regular faces, the one in the earlier root.

#### Fonts-FontDiscovery-Directories: Hostile Tree

**Test**: `FontDiscovery_Directories_HostileTree_IsBoundedAndNeverFails`

Scans a folder that holds a good font, a collection header that declares millions of faces, a garbage file with a font
extension, five more fonts, and (where it can be created) a link back to the folder. The scan terminates, reports the
six readable faces with the good font first, and, with a bound of three font files, keeps only the first three files in
path order (so only the good font, because the other two are damaged).

#### Fonts-FontDiscovery-Directories: Oversized File

**Test**: `FontDiscovery_Directories_OversizedFile_IsSkippedAndTheScanGoesOn`

Scans a folder with an oversized font of one family (sorted first) and an ordinary font of another family, with a size
bound that only the second fits: the matching finds the second family and not the first, so the scan skipped the
oversized file and went on.

#### Fonts-FontDiscovery-SystemFonts: Catalog Build, Then Match

**Test**: `FontDiscovery_SystemFonts_CatalogBuildThenMatch_UsesTheScannerAndBothTiers`

Builds a catalog from a missing root and a folder with a unique family, a well-known generic family, and a damaged file,
and matches over it: the exact family wins, a family that is not installed falls to the generic sans-serif family that
is, and a monospace request finds nothing because no monospace family is present.

#### Fonts-FontDiscovery-Matching: Scan, Then Match

**Tests**: `FontDiscovery_Directories_ScanThenFindInFamily_ChoosesTheClosestStyleOfTheScannedFaces`,
`FontDiscovery_SystemFonts_CatalogBuildThenMatch_UsesTheScannerAndBothTiers`

The two scenarios above are also the evidence that the matching works on what the scanner produces: the exact search
with the tie rule, and the generic tier.

#### Fonts-FontDiscovery-WeightMatching: Scan, Then Match By Weight

**Test**: `FontDiscovery_Directories_ScanThenFindInFamilyByWeight_ChoosesTheNearestWeightOfTheScannedFaces`

Scans a folder with four fonts of one family whose weight classes are 300 (Light), 400 (Regular), 600 (Semibold), and
900 (Black), and looks the family up by weight: the scan has read the weight classes (the faces have the weights 300,
400, 600, and 900), 600 finds the Semibold face, 700 and 1000 find the Black face (a request from 700 goes to the
heavier weights first, and from 1000 down to 900), 100 finds the Light face, and the flags give Regular and, as 700 is
the weight that bold stands for, Black and not Semibold.

#### Fonts-FontDiscovery-EmbeddableOnly: Restricted Faces In A Collection

**Test**: `FontDiscovery_SystemFonts_EmbeddableOnly_ScannedFacesThatForbidEmbeddingAreSkipped`

Builds a catalog from a collection of a restricted bold face and an open regular face of one family: both are listed,
the restricted face (member 0) is the exact match for a bold request, and with the embeddable-only option the open face
(member 1) is chosen and is embeddable.
