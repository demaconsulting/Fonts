## FontSelection Subsystem Verification Design

This document describes the subsystem-level verification strategy for the FontSelection subsystem, the choice of fonts
(family lists, the fallback chain, glyph fallback, and the resolver), in the Fonts system.

### Verification Approach

The subsystem is verified by integration tests that let its four units work together the way a renderer uses them: a
family list is resolved to a primary face, and every character of a text is then resolved to the face that draws it. The
fonts are built in memory by the shared test support (`test/TestSupport/SyntheticFontBuilder.cs`, through the helper
`SelectionTestFonts` of the test project): a synthetic version of every family of the standard chain that covers only
the characters that the tests name, so that the tests state exactly which face covers which character and no third-party
font is needed. The font collections are real `FontCollection` objects over those faces. Nothing is mocked: the chain,
the resolver, and the directory scan use the real code and the real file system for the one test that writes a font
file. No test depends on what is installed on the machine that runs it. The real fonts of the five packages are verified
by the system tests (see *System Verification Design*).

The subsystem tests reside in `FontSelectionTests.cs` within the `DemaConsulting.Fonts.Tests` project, in the folder
`FontSelection/`, next to the unit tests. The internal constructor of the resolver (for the installed faces) is reached
through the internal visibility of the library to the test assembly in the unit tests; the subsystem tests use the
public API only.

### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on .NET Framework 4.8.1 (Windows) and
  .NET 10 and 11
- **Dependencies**: the file system for one temporary directory with one synthetic font file; no network
- **Isolation**: each test builds its own chain and resolver; the chains are immutable, so tests may share one

### Acceptance Criteria

A subsystem test run passes when all scenarios below pass without an unexpected exception. A valid call never throws
except for the documented argument exceptions, and the same inputs always give the same faces.

### Test Scenarios

#### Fonts-FontSelection-FamilyList, -Resolve, and -ResolveCancel: Hostile Family Lists

**Test**: `FontSelection_HostileFamilyList_ResolvesToTheDefault`

Resolves a list that is only a backslash, an unterminated quote, an invalid escape outside a string, a thousand
backslashes, a numeric escape beyond Unicode, and lone surrogates: no call throws and every result is the default face
of the chain from the `Bundled` source (these lookups never reach a scan, so the cancellation exception, which the unit
tests of the resolver verify, is not involved).

#### Fonts-FontSelection-Resolve, -ResolveOrder, -ResolveReport, and -FallbackCandidates: Resolve, Then Fallback

**Test**: `FontSelection_ResolveThenFallback_TextIsDrawnWithTheFirstCoveringFace`

Resolves `"Helvetica Neue", Arial, sans-serif` with aliases enabled to Liberation Sans, then resolves each character of
a text that holds a letter, a math symbol, a dingbat, an emoji, and an ideograph with that face as the primary: the
letter is drawn by the primary face and the others by Noto Sans Math, Noto Sans Symbols 2, and Noto Emoji; the ideograph
is not covered and `FindMissing` lists exactly it.

#### Fonts-FontSelection-ResolveWeight: Resolve By Weight, Then Fallback

**Test**: `FontSelection_ResolveWeightThenFallback_TheFallbackFaceHasTheNearestWeight`

Registers a theme family of a light (300) and an extra bold (800) face as additional faces, appends a family of the
weights 300, 400, and 800 with ideograph coverage to the standard chain, and resolves the theme family for 300 and 900:
the weights of the result are 300 and 800; the glyph fallback for an ideograph that the theme faces lack then gives the
light face of the appended family for the light primary and its extra bold face for the extra bold primary, so the text
keeps its weight where the font changes.

#### Fonts-FontSelection-FallbackChain, -FallbackExtend, and -GlyphFallback: Added Faces

**Test**: `FontSelection_AppendedFace_ExtendsTheFallbackAfterTheStandardStages`

Appends a face read from a font file (with ideograph coverage that also covers a math character) to the standard chain:
the ideograph resolves to the appended face, the math character still resolves to Noto Sans Math (the standard stage is
first), the original chain still leaves the ideograph unresolved and still has six stages.

#### Fonts-FontSelection-FallbackChain, -FallbackExtend, -ResolveOrder, and -ResolveOptions: Directory Fonts

**Test**: `FontSelection_DirectoryFonts_AreUsedByTheResolverAndTheChainAlike`

Scans a directory with `FontDirectoryScanner` and resolves a family of the directory with a resolver whose options name
the directory: the resolver reports the `AdditionalDirectory` source and the file of the scan; the scanned faces
appended to a chain make a chain with one more stage whose last face is that family.

#### Fonts-FontSelection-ResolveNamedFaces: Named Faces

**Test**: `FontSelection_NamedFaces_AreFoundByNameAndNeverTheDefault`

Registers a theme face under the alias `Brand` that covers an ideograph: `Brand, serif` resolves to it with the source
`AdditionalFace`, while `serif` and the empty list still resolve to the faces of the chain; as the primary face it
covers its ideograph and the chain supplies a math character that it lacks.

#### Fonts-FontSelection-ResolveOrder: Explicit Faces Win Over The Alias Map

**Test**: `FontSelection_AliasMap_ExplicitFacesWinOverTheAliases`

With the aliases on, a Segoe UI among the additional faces and a Verdana appended to the chain are found by their names
(sources `AdditionalFace` and `Bundled`) in lists that also name Arial, while `Arial` alone is Liberation Sans and
`serif` is Liberation Serif.

#### Fonts-FontSelection-GlyphFallback: Runs Of A Text

**Test**: `FontSelection_SplitRuns_TextIsSplitByTheFacesOfTheChain`

Splits a text with a letter, a math symbol with a combining mark, a dingbat, an emoji, and an ideograph, with spaces
between, over the primary face that the resolver chose for `Arial` (a synthetic Liberation face that has no space) and
the chain: one run for each face, the spaces (which the primary face does not map) and the mark with the run before
them, and the ideograph as a run of the primary face that is not covered.

#### Fonts-FontSelection-ResolveCache: A Bounded Request Cache

**Test**: `FontSelection_HostileFamilyLists_KeepTheRequestCacheBoundedAndTheResultsTheSame`

Resolves five hundred hostile or distinct family lists (unterminated quotes, stray backslashes, and a list of one
hundred thousand characters) with a resolver that caches 32 requests and with one that caches none: after every request
the answer and the failure reason equal the uncached ones and the cache holds at most 32 entries; at the end it holds
exactly 32, and the resolver without a cache holds none. The unit tests of `Fonts-FontResolver-RequestCache` verify the
eviction order, the limit on the length of a cached list, the validation of the size, and the concurrent use.

#### Evidence Of The Decomposed Resolver And Chain Requirements

Several subsystem requirements are verified mainly at the unit level, because the subsystem tests use synthetic fonts
and no host-dependent input. The records are kept here so that the trace is honest:

- `Fonts-FontSelection-ResolveCancel`: the exception that `Resolve` may throw (`OperationCanceledException`, only when
  a lookup reaches the scan of the additional directories and the token is canceled) is verified by the unit test
  `FontResolver_Resolve_CanceledToken_StopsTheScanOnlyWhenThereIsOneToDo` (`Fonts-FontResolver-Cancellation`); the
  subsystem test above verifies that no family text is a reason to throw.
- `Fonts-FontSelection-ResolveOptions`: the system-font opt-in and the embeddable-only filter (which applies to the
  directory and system faces and not to the additional faces) are verified by the unit tests of
  `Fonts-FontResolver-Options`; the subsystem test above shows that a directory is consulted only because the options
  name it.
- `Fonts-FontSelection-FallbackCandidates`: the exclusion of the chosen face by the font data
  (`Fonts-FontFace-Identity`) is verified by the unit tests
  `FontFallbackChain_GetCandidates_PrimaryFace_IsExcludedByIdentity`,
  `FontFallbackChain_GetCandidates_AliasOrCopyOfAChainFace_IsTheSameFace` (an alias, a restyled copy, and a copy of the
  bytes of a face of the chain), and `FontFace_Equals_ByObjectResourceFileMemberAndContent_IdentifiesTheSameFontFace`
  and, with the real fonts, by the system test
  `Fonts_SystemIntegration_GlyphFallback_LiberationPrimary_IsNotItsOwnCandidate`; the candidates for a font that is
  described by flags are verified by
  `FontFallbackChain_GetCandidates_DesignAndStyle_EqualThoseOfAPrimaryFaceWithThoseTraits` (all sixteen combinations,
  for the synthetic and the real chain).
- `Fonts-FontSelection-ResolveWeight`: the matching of the weight within a family and a stage, the report of the weight,
  the equivalence of the bold flag and the weights 700 and 400, the cache, and the validation of the weight are verified
  by the unit tests of `Fonts-FontResolver-Weight` and `Fonts-FontFallbackChain-Weight`; the subsystem test above shows
  that they work together.
