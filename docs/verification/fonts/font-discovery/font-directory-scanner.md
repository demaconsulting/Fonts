### FontDirectoryScanner Unit Verification Design

This document describes the unit-level verification strategy for the `FontDirectoryScanner` class and the
`FontScanLimits` record.

#### Verification Approach

`FontDirectoryScanner` is verified by unit tests that call `Scan` on controlled temporary directories. Every test builds
its own directory and writes synthetic fonts into it (`DiscoveryTestFonts.Font`, over the shared
`SyntheticFontBuilder`), so the tests state exactly what is valid, restricted, or damaged, and none depends on the
machine. Nothing is mocked: the scanner is verified against the real file system and the real header reader, because the
behaviors under test (listing order, links, vanishing files) are those of the file system. The link scenarios create
their links without administrator privileges where the platform allows it (a symbolic link where the runtime can create
one, a junction on Windows) and return early where it does not, so they never fail for a privilege reason; the scenario
with a linked file needs `File.CreateSymbolicLink` and therefore exists only on .NET 6 and later. The collection headers
that declare absurd face counts are written byte by byte in the test.

The unit tests reside in `FontDirectoryScannerTests.cs` (the traversal, links, and bounds) and
`FontDirectoryScannerHardeningTests.cs` (the size bound and the alternate spellings of a root) within the
`DemaConsulting.Fonts.Tests` project, in the folder `FontDiscovery/`.

#### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on .NET Framework 4.8.1 (Windows) and
  .NET 10 and 11
- **Mocking**: None required
- **Isolation**: Each test creates and deletes its own temporary directory; no shared state between tests

#### Acceptance Criteria

A unit test run passes when all scenarios below pass without an unexpected exception. A scan must not throw for anything
but a canceled token or a null list of roots.

#### Test Scenarios

##### Fonts-FontDirectoryScanner-Faces: What A Face Reports

**Tests**: `FontDirectoryScanner_Scan_SyntheticFonts_ReportsFamilyStyleAndAbsolutePath`,
`FontDirectoryScanner_Scan_Collection_ReportsEveryReadableFaceWithItsIndex`,
`FontDirectoryScanner_Scan_FaceWithoutNameTable_UsesTheFileNameAsFamily`,
`FontDirectoryScanner_Scan_ScannedFace_IsFileBackedAndNotHeldOpen`

A bold sans face and an italic serif face report family, bold, italic, fixed pitch, subfamily, weight, absolute path,
file name, face index, and the license `NOASSERTION`; a collection of a regular face, a face with no `hmtx` table, and a
bold italic fixed-pitch face reports the two readable faces with the indices 0 and 2 over the one file; a font with no
name table takes the file name without its extension as its family (`Nameless.Regular`) and an empty subfamily; a face
with the restricted-license bit is listed and reports that it is not embeddable, its coverage and data are read from the
file on demand, and after the file is deleted the face reports its data as unavailable, which also shows that the scan
does not hold the file open.

##### Fonts-FontDirectoryScanner-Order: Traversal Order

**Tests**: `FontDirectoryScanner_Scan_NestedDirectories_ResultIsDeterministicallyOrdered`,
`FontDirectoryScanner_Scan_SeveralRoots_RootOrderKeptAndDuplicatesReportedOnce`,
`FontDirectoryScanner_Scan_RootFileAndChildFile_RootFileComesFirstAndCountsFirst`

Files created in an arbitrary order in a nested tree come back as a directory's files in case-insensitive path order,
then its subdirectories in the same order, depth first (an ordinal order would put `B.ttf` and `Another` first); two
scans give the same paths; two roots keep their order and a root given again, or reached through a path with a `.`
segment, contributes nothing new; a file in the root precedes a file in a subdirectory, also for the font-file bound.

The alternate spellings of one root (the path with a trailing separator, with a `.` segment, with a `x/..` segment, and
the path again) report each of two files once, under the first spelling, and a font-file bound of two is not used up by
the repeats. Where the platform's file system is case-insensitive by default (Windows and macOS), a root spelled in
upper case reports each file once under the path of the first spelling that reached it (also for a bound of one); where
it is case-sensitive, `font.ttf` and `FONT.ttf` are two files and both are reported. The two case scenarios skip the
platform that they do not apply to and therefore are not linked to a requirement. Not tested, and documented as not
guaranteed: a hard link, a bind mount, a trusted link, or a Windows short name that reaches a file by another path (no
portable file identity exists, so it would be reported once per path), and a trusted link in particular, whose creation
needs a privilege on some platforms.

##### Fonts-FontDirectoryScanner-FileSize: Size Bound

**Tests**: `FontScanLimits_MaxFileBytes_HasDocumentedDefaultAndRejectsLessThanOne`,
`FontDirectoryScanner_Scan_FileSizeBound_AcceptsTheBoundAndSkipsLargerFiles`,
`FontDirectoryScanner_Scan_OversizedFile_DoesNotConsumeTheFontFileBound`,
`FontDirectoryScanner_Scan_CollectionFile_IsBoundedByTheLengthOfTheWholeFile`,
`FontDirectoryScanner_Scan_ScannedFace_ReadAllBytesRefusesAFileThatGrewPastTheBound`,
`FontDirectoryScanner_Scan_OrdinaryFontOnTheDefaultLimits_IsAccepted`

The default is 268,435,456 bytes, a value of one is accepted, and zero and a negative value are rejected. Three fonts of
exactly n bytes, n + 1 bytes, and n bytes under a bound of n give the first and the third (the boundary is inclusive and
the oversized file does not end the scan); an oversized file that sorts first does not use up a font-file bound of one;
a collection file is bounded by the length of the whole file (skipped one byte below it, both faces at it); a face that
was scanned within the bound reads its bytes, and after the file grows one byte past the bound `ReadAllBytes` throws
`IOException` (the message names the bound) while `Open` still gives a stream of the new length; an ordinary font is
accepted on the default bound. A file of more than 2 GiB is not created by a test: the check is on the length of the
opened stream, before the array is allocated, so the boundary test at a small bound exercises the same code, and the
`Array.MaxLength` limit of a face that was not scanned is not tested for the same reason.

##### Fonts-FontDirectoryScanner-Limits: Bounds

**Tests**: `FontDirectoryScanner_Scan_BoundReached_RemainingRootsAreNotEnumerated`,
`FontDirectoryScanner_Scan_RepeatedRoot_DuplicatesDoNotConsumeTheFontFileBound`,
`FontDirectoryScanner_Scan_CraftedCollectionHeaders_AreBoundedByTheFileAndTheFaceLimit`,
`FontDirectoryScanner_Scan_FontFileLimit_KeepsTheFirstFilesInPathOrder`,
`FontDirectoryScanner_Scan_FaceLimit_KeepsTheFirstFaces`, `FontDirectoryScanner_Scan_DirectoryLimit_StopsTheDescent`,
`FontDirectoryScanner_Scan_EntryLimit_StopsTheExamination`,
`FontScanLimits_Properties_RejectLessThanOneAndHaveDocumentedDefaults`

Each of the four bounds, set to exactly what one directory with one font needs, ends the scan before the second root is
requested from the list of roots (which throws if it is asked), and the item that reaches the bound is still used; a
root given twice does not use the font-file bound twice; a header declaring `uint.MaxValue` faces is rejected without a
face being counted and one declaring 10,000 faces (with a table of 10,000 entries) uses up a face bound of two but is
passed by a bound of 10,003; the file, face, and directory bounds keep the first items in traversal order; a directory
of three entries does not fit an entry bound of one and is not used at all, a root with a font and a subdirectory of
three fonts keeps only the font at a bound of two and reads everything at a bound of five; each bound rejects zero and a
negative value, and the defaults are 10,000, 200,000, 5,000, and 20,000.

##### Fonts-FontDirectoryScanner-Tolerance: What Is Skipped

**Tests**: `FontDirectoryScanner_Scan_MissingEmptyAndNullRoots_AreSkipped`,
`FontDirectoryScanner_Scan_ExtensionsAndMalformedFiles_OnlyWellFormedFontsReported`,
`FontDirectoryScanner_Scan_Collection_ReportsEveryReadableFaceWithItsIndex`,
`FontDirectoryScanner_Scan_CraftedCollectionHeaders_AreBoundedByTheFileAndTheFaceLimit`

A missing root, an empty string, `null`, and a root with a NUL character are skipped and the real root after them is
still scanned; `.ttf`, `.OTF`, `.ttc`, and `.OtC` files are read, while `.woff`, `.txt`, and a file without an extension
are ignored, and a five-byte file and an empty file with a font extension are skipped without hiding their siblings; a
damaged member of a collection is skipped and the others are reported.

##### Fonts-FontDirectoryScanner-Links: Link Handling

**Tests**: `FontDirectoryScanner_Scan_LinkedSubdirectory_IsNeverFollowed`,
`FontDirectoryScanner_Scan_LinkBackToParent_TerminatesAndFindsTheFont`,
`FontDirectoryScanner_Scan_LinkedRoot_IsRefusedUnlessTrusted`,
`FontDirectoryScanner_Scan_LinkedFile_IsSkippedUnlessTrusted`

A subdirectory that links to another folder with a font is never followed, whether or not links are trusted; a
subdirectory that links back to its parent neither hangs the scan nor hides the real font; a root that is a link gives
nothing unless links are trusted; a font file that is a link is skipped unless links are trusted.

**Security acceptance criteria (replacement race).** The scan repeats the link check right before it lists a directory
or opens a file, which narrows the window of a replacement but cannot close it: .NET has no portable open without
following links and no portable inspection of the opened object. The criterion is therefore stated and not tested: a
link that exists when the scan examines it is not followed (tested above), a font file above the size bound is not read
into an array (tested in the size scenario above), and the scan is *not* a security boundary against a process that can
write to the scanned directories while the scan runs (see *Security acceptance criteria* of the design of this unit,
which lists what is guaranteed, what is only narrowed, and what is not guaranteed). A test that tries to win the race
would be non-deterministic and would prove nothing about the cases where it loses, so there is none; acceptance of the
residual risk is by this criterion and by the review of the design.

**Accepted residual risks.** Two weaknesses are accepted by the owner and are not covered by a test: the link race above
(discovery is opt-in, read-only, size-capped by `MaxFileBytes`, and fuzz-hardened, so a won race can at worst make a
scan read another readable font file; the scan never writes, executes, or follows data to code), and hard links and bind
mounts (the same font is offered twice within the bounds of the scan, which is harmless; the scenario above records that
it is not recognized). The justification is in *Accepted residual risks* of the design of this unit.

##### Fonts-FontDirectoryScanner-Cancellation: Cancellation And Null

**Test**: `FontDirectoryScanner_Scan_CanceledTokenAndNullDirectories_Throw`

A canceled token ends a scan with `OperationCanceledException` and a null list of roots is `ArgumentNullException`.

##### Intentional Differences From The Source

The tests of the source are ported with the same scenarios and expectations; the assertions are over `FontFace`
properties instead of the fields of a record struct, and the order is compared by path because two scans create
different face objects. The synthetic fonts replace copies of the bundled Liberation fonts of the source (the core
library has none). The link tests use a helper that falls back to a junction on Windows and does not use `LinkTarget` (a
.NET 6 member) to remove links, so they run on .NET Framework as well; the file-link test is compiled for .NET 6 and
later only. New tests cover a collection with a damaged member and a skipped index, the file-name family, and a scanned
face that is file-backed and not held open.
