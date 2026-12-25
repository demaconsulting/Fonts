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

System tests reside in `FontsTests.cs` and `FontsFallbackChainTests.cs` within the `DemaConsulting.Fonts.Tests` project;
the sample data is in the `TestData/` folder of that project.

## Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on Windows, Linux, and macOS, and on
  .NET Framework 4.8.1 (Windows only) and .NET 10 and 11
- **Dependencies**: No external services, databases, or network access required; the sample data is embedded in the test
  assembly, and the readers of font files are also tested with synthetic fonts that the shared test support
  (`test/TestSupport/SyntheticFontBuilder.cs`) builds in memory, so no third-party font file is needed for the unit and
  system tests. The test project references the five font packages as a source of real fonts for one purpose only: the
  robustness tests of the SfntReading subsystem damage the bundled fonts (see *SfntReading Verification Design*), and
  the system tests of the font selection use the real fonts of all five packages (the standard fallback chain, the glyph
  fallback, and the resolver); the discovery tests use synthetic fonts in temporary directories and never depend on the
  fonts that are installed on the machine (see *FontDiscovery Verification Design*), and the unit tests of the
  FontSelection subsystem use synthetic fonts (see *FontSelection Verification Design*)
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
and an unknown family both give `null`, so no face is synthesized, and the same by weight: the faces of the weights 700
(bold) and 400 are found exactly, and a weight that the sample family lacks (300), and an italic regular, give `null`.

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
and that every truncated copy fails with `InvalidDataException` and with no other exception type (this one test is the
system evidence of both `Fonts-Core-MalformedFontData` and `Fonts-Core-MalformedFontOnlyInvalidData`; the bounded
allocation and the in-range reads by which the reader achieves this are design measures that the SfntReading tests
verify, for example `SfntReading_HeaderRead_LargeGlyphData_IsNotRead` and the robustness tests). The test drives the
public API only.

### Integration: Font Identity

**Test**: `Fonts_SystemIntegration_FontIdentity_SyntheticFace_ReportsNamesAndStyle`

Builds a synthetic bold serif face with names, an `OS/2` table, and a `post` table, describes it with
`FontFace.FromBytes`, and asserts that the family and subfamily names, the bold, italic, and fixed-pitch flags, the
weight class, the embedding permission, and the serif class are read from its tables. It drives the public API only.
That only the header tables are read (never the glyph data) is a design measure of `Fonts-Core-FontIdentity`, verified
at subsystem level by `SfntReading_HeaderRead_LargeGlyphData_IsNotRead`.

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

### Integration: Face Identity and Family Alias

**Tests**: `Fonts_SystemIntegration_FaceIdentity_SameFace_IsOneCacheEntry`,
`Fonts_SystemIntegration_FaceFamilyAlias_GivesTheFontTheNameOfTheDocument`

The identity test builds a cache keyed by face and offers it a face from bytes, a face from a copy of the same bytes
(equal), the same two made with the same alias (`WithFamily`, equal to each other but not to the faces without the
alias), a file read twice, and the bundled Liberation Sans Regular found two ways and Sans Bold: the bytes are one
entry, the alias one, the file one (a file and bytes are different faces), and each Liberation face one, five entries in
all. The alias test gives a face from bytes the family `Brand` and the style italic, and asserts that the family that
the font declares is still `OriginalFamily`, that the original face is unchanged, that the bytes and the coverage are
those of the font, that the copy is the same font data but not equal to the original, and that a white-space name is
refused. They are the evidence of `Fonts-Core-FaceIdentity` and `Fonts-Core-FaceFamilyAlias`.

### Integration: Selection By Weight

**Tests**: `Fonts_SystemIntegration_WeightSelection_ThemeFamily_ResolvesTheNearestWeight`,
`Fonts_SystemIntegration_WeightSelection_BoldFlagCalls_EqualTheWeightCalls`

The first test builds a theme family `Theme` from the Real Liberation Sans Regular and Bold files, labeled by
`WithFamily` and `WithStyle` as the weights 300, 400, 700, and 900, registers it as additional faces of a resolver over
the Liberation chain, and resolves the list `Missing, Theme, serif` for the weights 1, 200, 300, 399, 400, 500, 600,
700, 800, 900, and 1000: the result is always the theme family from `AdditionalFace`, without a failure, with the weight
that the matching order of CSS Fonts Level 4 gives (1 to 399 give 300, 400 and 500 give 400, 600 and 700 give 700, 800
to 1000 give 900). A bundled family has the weights 400 and 700 only, so 300 and 500 give Liberation Sans Regular, 600
and 900 give Liberation Sans Bold, and the keyword `serif` with the weight 800 and italic gives Liberation Serif Bold
Italic; a weight of 0 is refused. The second test finds each of the twelve Liberation faces by its flags and by the
weight 700 or 400 in the collection and through the resolver, and asserts that all four give the face itself (and the
resolver an equal result), that the weight of a bundled face is 700 or 400, and that the default faces of the chain
agree for the flags and the weights. They are the evidence of `Fonts-Core-WeightSelection`: the new calls are the weight
calls, and the calls with the flags keep their results.

### Integration: Embeddable

**Test**: `Fonts_SystemIntegration_Embeddable_RestrictedLicenseFont_IsNotEmbeddable`

Describes fonts whose `OS/2` table sets the restricted-license embedding bit alone (`fsType` 2), sets it together with
the preview-and-print and editable bits (`fsType` 14, the case of Engravers MT), sets the bitmap-only bit, and sets no
bit, and asserts the raw `FsType` and that only the restricted-alone font and the bitmap-only font are reported as not
embeddable.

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

### Integration: Standard Fallback Chain with the Real Font Packages

**Tests**: `Fonts_SystemIntegration_StandardChain_FamilyNamesMatchTheStandardOrder`,
`Fonts_SystemIntegration_StandardChain_ArgumentOrderAndMissingPackages`

Builds the standard chain from the collections of all five font packages and asserts that it has six stages and 17 faces
and that the family names of the packages are exactly the names of `FontFallbackChain.StandardFamilyOrder` (so a rename
in a data package fails here); then builds it in the reverse order and without the math package, and from two packages
only, and asserts that the order of the arguments does not change the chain and that a package that is not given is
absent. The two tests are the evidence of `Fonts-Core-FallbackChain` (the order) and `Fonts-Core-FallbackChainPackages`
(the absent package).

### Integration: Fallback Candidates for a Design and Style, and Runs of a Text

**Tests**: `Fonts_SystemIntegration_FallbackCandidates_DesignAndStyle_AreTheBestFacesOfTheStages`,
`Fonts_SystemIntegration_GlyphRuns_ThemeFontAndBundledFonts_AreSplitIntoRunsOfOneFace`,
`Fonts_SystemIntegration_GlyphRuns_SpaceAfterEmoji_BelongsToThePrimaryFace`

The candidates test asks the real chain for the fallback of a bold serif font and of an italic monospace font by flags
only: six faces, the first the Liberation Serif Bold and Liberation Mono Italic faces, the same list that a face with
those traits gets, and the five stages of the Noto fonts after it (`Fonts-Core-FallbackCandidatesByTraits`). The runs
test is the flow of a renderer with a theme font read as bytes: the text `x`, U+2713, U+274C, U+4E2D, `x` (each of the
three symbols between spaces) is split with the theme face (named `Brand`, which covers `x` and the space) as the
primary face and the real chain into runs of the theme font (where it covers the character, with every space), Noto Sans
Math (U+2713), Noto Emoji (U+274C), and the theme font again with the coverage flag false for the ideograph that no font
has; the same split for a second face that was made from a copy of the same bytes is equal run by run, and a cache that
is keyed by the face has three entries (`Fonts-Core-GlyphRuns`). The space test splits U+274C followed by a space and
`ok`, a space, U+274C, a space, `done` with Liberation Sans Regular as the primary face and the real chain and asserts
that the space is in the run of Liberation Sans, never in the run of Noto Emoji (whose space is much wider).

### Integration: Glyph Fallback with the Real Fonts

**Tests**: `Fonts_SystemIntegration_GlyphFallback_Character_ResolvesToTheDocumentedFace`,
`Fonts_SystemIntegration_GlyphFallback_Coverage_OfTheRealFonts_IsAsDocumented`,
`Fonts_SystemIntegration_GlyphFallback_CjkCharacter_IsUnresolvedWithTheBundledChain`,
`Fonts_SystemIntegration_GlyphFallback_NonCoveringPrimary_GetsLiberationOfItsDesignAndStyle`,
`Fonts_SystemIntegration_GlyphFallback_LiberationPrimary_IsNotItsOwnCandidate`,
`Fonts_SystemIntegration_FallbackChain_AppendedFontFile_ResolvesWhatTheBundledFontsLack`

With the Liberation Sans Regular face as the primary face and the standard chain, asserts which face draws each
character of the ordering table and, separately, which families of the 17 real fonts cover it. The expectations were
verified against the fonts themselves, and they differ from what one might expect, so the observations are recorded
here:

| Character | Covered by (in chain order) | Drawn by |
| --- | --- | --- |
| `A` U+0041 | Liberation, Noto Sans, Math, Symbols, Symbols 2 | Liberation Sans (primary) |
| U+2211 summation | Liberation, Math | Liberation Sans (primary) |
| U+2011 non-breaking hyphen | Noto Sans | Noto Sans |
| U+221D, U+226B (proportional, much greater) | Math | Noto Sans Math |
| U+2713 check mark | Math, Symbols 2 | Noto Sans Math (first) |
| U+2160 Roman numeral one | Symbols | Noto Sans Symbols |
| U+2717 ballot X | Symbols 2 | Noto Sans Symbols 2 |
| U+2603 snowman | Symbols 2, Emoji | Noto Sans Symbols 2 (first) |
| U+274C cross mark, U+1F600 grinning face | Emoji | Noto Emoji |
| U+4E2D a CJK ideograph | none | unresolved, listed as missing |

In the table, Liberation means all three Liberation families, and Math, Symbols, Symbols 2, and Emoji are the Noto Sans
Math, Noto Sans Symbols, Noto Sans Symbols 2, and Noto Emoji families.

The original examples assumed U+2211 resolves to Noto Sans Math and U+2713 to Noto Sans Symbols 2; the data contradicts
both (Liberation covers U+2211 and precedes Math; Math covers U+2713 and precedes Symbols 2), so the tests use U+221D
and U+2717 for those two stages and assert U+2211 and U+2713 as ordering examples. The other scenarios assert that a
primary face that is not a Liberation face and lacks `A` gets the Liberation face of its design and style (a bold serif
face gets Liberation Serif Bold, a monospace face gets Liberation Mono, an italic face gets Liberation Sans Italic),
that a Liberation face used as the primary face leaves its own stage out (five candidates, the first one Noto Sans), and
that a font file of the caller that is appended to the chain resolves the ideograph while the characters of the standard
stages still resolve to the standard stages. The appended-font-file test is the evidence of
`Fonts-Core-FallbackChainExtend`, and the Liberation-primary test is the evidence of `Fonts-Core-FallbackChainSelf` (a
chosen face is never its own fallback).

### Integration: Font Resolver with the Real Font Packages

**Tests**: `Fonts_SystemIntegration_FontResolver_RealChain_ResolvesFamilyLists`,
`Fonts_SystemIntegration_FontResolver_RealChain_TextIsDrawnWithTheCoveringFaces`,
`Fonts_SystemIntegration_FontResolver_Options_DirectoryAndSystemFontsRespectEmbeddableOnly`,
`Fonts_SystemIntegration_FontResolver_NamedFaces_AreFoundByNameAndNeverTheDefault`,
`Fonts_SystemIntegration_FontResolver_ExplicitFaces_WinOverTheAliasMap`,
`Fonts_SystemIntegration_FontResolver_RealChain_ManyDistinctLists_KeepTheRequestCacheBounded`

Resolves family lists with the real chain: a list of aliases and a generic keyword resolves to Liberation Sans Regular,
`Courier New, monospace` in bold to Liberation Mono Bold, `Georgia` in bold italic to Liberation Serif Bold Italic, a
family of another package (`Noto Sans Math`) to that package's face with the source `Bundled`, and an unknown family to
the default face with the reason; then resolves a text character by character with the face that the resolver chose as
the primary face and lists the characters that no face covers. The options test checks that a font file of a user
directory that forbids embedding is used by default and skipped with `EmbeddableOnly`, and, with two injected
"installed" faces (one that forbids embedding, one that does not; the internal constructor of the resolver that takes
the system faces), that the installed fonts are not consulted without the opt-in, that a face that forbids embedding is
used with the opt-in alone and skipped (in favor of the next family of the list, or of the bundled default with the
failure reason) with `EmbeddableOnly`. The test does not depend on the host: the fonts that are really installed are
never probed by a gating test (the real catalog is exercised by the catalog's own real-file-system tests). The
named-faces test is the flow of a renderer with a theme font: two faces made with `FromBytes` (as a sandbox hands the
bytes over) are given the alias `Brand` with `WithFamily` and registered in `FontResolverOptions.AdditionalFaces`
(with `EmbeddableOnly` on, which does not filter them);
`Brand, serif` resolves to the regular face and, in bold, to the bold face, with the source `AdditionalFace`, while
`serif`, `sans-serif` in bold, `monospace` in italic, the empty list, and an unknown family resolve to the Liberation
faces of the real chain; the brand face as primary face covers its own character and the chain draws a math character
that it lacks, and a Liberation primary face does not get the brand face as a fallback. The explicit-faces test gives
the same flow a theme font that is called `Segoe UI` with the common aliases on: as a named face and as a face that is
appended to the chain it is found for `Segoe UI, Arial, sans-serif` (source `AdditionalFace` and `Bundled`), while
without it the list resolves to Liberation Sans, and `Helvetica` and `Georgia` still resolve to the bundled faces
(`Fonts-Core-FontResolveExplicitFaces`).

The resolver tests are the evidence of the split resolver requirements: the family-list test is the evidence of
`Fonts-Core-FontResolve` (a face for every list), `Fonts-Core-FontResolveOrder` (the order of the sources), and
`Fonts-Core-FontResolveReason` (the reason for the default face); the named-faces test is the evidence of
`Fonts-Core-FontResolveNamedFaces`; the options test is the evidence of
`Fonts-Core-FontResolveSystemOptIn` and `Fonts-Core-FontResolveEmbeddable` (and of the reason for a skipped face); the
bounded-cache test is the evidence of `Fonts-Core-FontResolveBounded`: a resolver with the default options and the real
chain resolves five thousand distinct lists and a list of a million characters, holds exactly 1,024 requests afterwards
(the bound, read through the internal count that the test assembly sees), and gives the same faces and reasons for a
list that was answered before the flood.
`Fonts-Core-FontResolveCancel` (the one exception, `OperationCanceledException`, only when a lookup reaches the scan of
an additional directory and the token is canceled) has no system-level test: its evidence is the children, the unit test
`FontResolver_Resolve_CanceledToken_StopsTheScanOnlyWhenThereIsOneToDo` through `Fonts-FontSelection-ResolveCancel` and
`Fonts-FontResolver-Cancellation`. The embedded-system-font test is host-dependent, so it asserts only the properties
that hold on every machine; the deterministic evidence of the opt-in is the unit test
`FontResolver_Resolve_SystemFontsDisabled_NeverAsksForTheInstalledFaces`.

### Package: No Font Data

**Test**: `FontsPackage_NuGetPackageContents` (FileAssert)

Asserts on the `DemaConsulting.Fonts` `.nupkg` archive that it has exactly the three target-framework assemblies and
their documentation files, that every assembly is far smaller than a font, that it contains no `.ttf` or `.otf` file and
no `licenses/` content, that the top-level files are the nuspec, the content types, the icon, and the README, and that
the nuspec declares the MIT license expression.

### Platform: Windows, Linux, macOS, .NET Framework, and .NET Runtimes

**Tests**: `windows@`, `ubuntu@`, `macos@`, `net10.0@`, `net11.0@`, and `net481@` variants of
`Fonts_SystemIntegration_SampleCollection_ExposesFacesAndMetadata` and of
`FontsLiberation_SystemIntegration_Collection_ExposesTwelveFaces`

The platform requirements link one system test of the core library and one of each font package with a source filter, so
the evidence comes from the named platform or runtime. A passing result on `net481` demonstrates .NET Standard 2.0
compatibility.

## Acceptance Criteria

A system-level test run passes when all of the scenarios above pass without error or exception beyond those explicitly
asserted, and the package assertion passes. Any unexpected exception, wrong exception type, or wrong return value
constitutes a failure.
