### SystemFontCatalog Unit Verification Design

This document describes the unit-level verification strategy for the `SystemFontCatalog` class.

#### Verification Approach

`SystemFontCatalog` is verified in four ways, so that no test depends on what is installed on the machine that runs it
except the two that are written to hold whatever is installed:

- The **matching** is exercised over a synthetic candidate list through the internal matching method, with faces built
  in memory (`DiscoveryTestFonts.Face`, over the shared `SyntheticFontBuilder`) and identified by their file names, and
  the public `FindInFamily` is called directly.
- The **scan** is exercised through the internal build over controlled temporary directories (a missing root, a garbage
  file, truncated and inconsistent fonts, a link cycle, restricted faces, collections), and its metadata is compared
  with the same files read directly through `FontFace.FromFile` and, for every bundled font written to a directory, with
  the bundled face that the font package declares.
- The **opt-in and the once-per-process build** are exercised in a fresh copy of the library, loaded a second time (a
  new assembly load context on .NET, a second load from bytes on .NET Framework), because the catalog of the test
  process is built by whichever test reads it first. The test initializes the catalog type of the fresh copy through
  reflection and checks that the backing `Lazy<T>` has no value (initializing the type does not scan), then reads
  `Faces` from eight threads that start together and checks that the value now exists and that every thread got the same
  list.
- The **real file system** is exercised by two tests that assert properties that hold whatever is installed (see below).

The class is `static` and its build and matching members are `internal`, reached through the internal visibility of the
library to the test assembly.

Unit tests reside in `SystemFontCatalogTests.cs` and `SystemFontCatalogRealDiscoveryTests.cs` within the
`DemaConsulting.Fonts.Tests` project, in the folder `FontDiscovery/`.

#### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on .NET Framework 4.8.1 (Windows) and
  .NET 10 and 11
- **Mocking**: None required; the injectable list and the injectable roots replace the machine
- **Isolation**: Each test creates and deletes its own temporary directory; only the real-discovery tests read the real
  system fonts, and they hold on every machine, including one without fonts

#### Acceptance Criteria

A unit test run passes when all scenarios below pass without an unexpected exception. No scan may throw, and no matching
call may fail for anything but a null argument.

#### Test Scenarios

##### Fonts-SystemFontCatalog-Discovery: Scan, Tolerance, And Once Per Process

**Tests**: `SystemFontCatalog_Faces_LinkCycleInScanDirectory_DoesNotHangAndSiblingFontStillFound`,
`SystemFontCatalog_Faces_MissingScanDirectory_SkippedWithoutThrowing`,
`SystemFontCatalog_Faces_MalformedCandidateFile_SkippedWithoutThrowing`,
`SystemFontCatalog_Faces_TruncatedAndInconsistentHeaders_AreSkipped`,
`SystemFontCatalog_Faces_HeaderOnlyScan_MatchesDirectReadForSyntheticFacesAndCollections`,
`SystemFontCatalog_Faces_HeaderOnlyScan_MatchesBundledFonts`,
`SystemFontCatalog_Faces_IsLazilyBuiltOnceAndCachedForProcessLifetime`,
`SystemFontCatalog_Faces_FreshCopy_IsNotScannedUntilReadAndScansOnce`

A folder with a font and a link back to itself is scanned and the font is found (where a link can be created); a missing
root does not hide the real root; a garbage file is skipped next to a valid font; a truncated font, a truncated
collection header, an empty file, and a font whose version says CFF without a CFF table are skipped; the faces of a
single font and of a collection of two faces have the metadata that a direct read of the same file gives; the 17 bundled
fonts written to a folder are all found, each with the family, subfamily, style, weight, serif class, embedding bits,
and SHA-256 that the font package declares; two reads of `Faces` give the same list instance; and in a fresh copy of the
library the type initializer does not scan, and eight threads reading `Faces` at the same moment get one list.

##### Fonts-SystemFontCatalog-RealDiscovery: Real File System

**Tests**: `SystemFontCatalog_RealFilesystem_ScanKnownOsDirectories_DiscoversFontsOrIsGracefullyEmpty`,
`SystemFontCatalog_RealFilesystem_KnownPlatformFontFamily_ResolvesToRealFontWhenInstalled`

The real scan completes, and every face it lists has a path that exists, a non-empty family, a non-negative face index,
and a font extension. If a platform-typical sans-serif family (Arial, Helvetica, Liberation Sans, DejaVu Sans, Nimbus
Sans, or Segoe UI) is installed, the best match for it is a face of that family and the embeddable-only match is absent
or embeddable; if none is installed, the match for a made-up family is absent.

##### Fonts-SystemFontCatalog-Matching: Tiers

**Tests**: `SystemFontCatalog_FindBestMatch_ExactFamilyNameCaseInsensitive_ReturnsMatch`,
`SystemFontCatalog_FindBestMatch_ExactFamilyStyleMismatch_PrefersClosestStyleVariant`,
`SystemFontCatalog_FindBestMatch_NoExactFamily_FallsBackToGenericSansBucket`,
`SystemFontCatalog_FindBestMatch_NoExactFamily_FallsBackToGenericSerifBucket`,
`SystemFontCatalog_FindBestMatch_NoExactFamily_FallsBackToGenericFixedPitchBucket`,
`SystemFontCatalog_FindBestMatch_EmptyCandidateList_ReturnsNull`,
`SystemFontCatalog_FindBestMatch_NullFamilyHint_FallsThroughToGenericBucket`,
`SystemFontCatalog_FindBestMatch_NullFamilyHint_BehavesLikeUnknownFamily`,
`SystemFontCatalog_FindBestMatch_NoFamilyAndNoBucketMatch_ReturnsNull`

An exact family is found in any case; of a regular and a bold face, a bold italic request gets the bold face; with no
exact family, the generic sans-serif family list is searched in its own order (Arial before DejaVu Sans whatever the
order of the candidates), the serif list for a serif request, and the monospace list for a fixed-pitch request (which
also wins over a serif request); an empty list, a list with no exact and no generic family, and a null hint all end
without a face and without an exception (a null hint still reaches the generic tier). The family hint of the public
`FindBestMatch` is declared nullable (`string?`), and a call with a null hint gives the same face as a call with a
family that no system has.

##### Fonts-SystemFontCatalog-FindInFamily: Exact Family

**Tests**: `SystemFontCatalog_FindInFamily_ExactFamilyClosestStyle_FirstWinsTie`,
`SystemFontCatalog_FindInFamily_UnknownFamilyOrEmptyList_ReturnsNullAndNullArgumentsThrow`

Faces of the family `Alpha` in different cases and styles: the exact style wins, the closest style wins when the
requested one is absent, and of two faces equally far (bold, italic) for a regular request the first in the list wins;
another family is never returned, an empty list gives nothing, and a null list or family is `ArgumentNullException`.

##### Fonts-SystemFontCatalog-EmbeddableOnly: Embedding Permission

**Tests**: `SystemFontCatalog_FindInFamily_EmbeddableOnly_SkipsFacesThatForbidEmbedding`,
`SystemFontCatalog_FindBestMatch_EmbeddableOnly_AppliesToBothTiers`,
`SystemFontCatalog_Faces_FaceThatForbidsEmbedding_IsListedAndReportsIt`

A bold face with the restricted-license bit and a face with the bitmap-only bit: without the option the exact style is
found (restricted or not); with it the closest embeddable face of the family is found, and a family whose faces all
forbid embedding is not found; in the best match, a restricted exact family is passed over for the generic tier and a
restricted generic family for the next one (Arial restricted, Helvetica open), and a list with only restricted faces
gives nothing; the build lists a restricted face and an open face and reports each one's embedding permission, so the
scan itself never filters.

##### Intentional Differences From The Source

The tests of the source are ported with the same scenarios and expectations; the candidates are faces built in memory
instead of records of a path and flags, so a face is identified by its file name and not by a made-up path. The tests of
the header reader that the source kept in this class (bytes read for a large font, a huge declared `name` table, and
inconsistent headers) are not repeated: they belong to the SfntHeaderReader unit and are verified there
(`SfntHeaderReader_ReadFace_ValidFace_ReturnsNamesAndStyle`,
`SfntHeaderReader_ReadFace_NameTableAtAndBeyondBound_AcceptedAndRejected`,
`SfntHeaderReader_ReadFace_MissingRequiredTable_ThrowsInvalidDataException`, and the subsystem test
`SfntReading_HeaderRead_LargeGlyphData_IsNotRead`); the scan-level consequence (inconsistent fonts are skipped) is kept
here. The tests of `Load` and of the bundled fallback are not ported because those members do not exist in the core
library. New tests cover the embeddable-only option, the comparison with the bundled fonts, the opt-in and the
once-per-process build in a fresh copy of the library, and the real-file-system properties for faces.
