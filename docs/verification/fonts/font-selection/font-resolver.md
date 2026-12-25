### FontResolver Unit Verification Design

This document describes the unit-level verification strategy for the `FontResolver` class (with `FontResolverOptions`,
`ResolvedFont`, and `FontSource`).

#### Verification Approach

`FontResolver` is verified through its public API over the synthetic standard chain of `SelectionTestFonts` (the three
Liberation designs in four styles and one face for each other family) with fonts that are written to temporary
directories for the additional-directory step. The installed-font step is exercised through the internal constructor
that takes the installed faces as an argument, so no test depends on the machine: the tests give it synthetic faces, and
one test gives it a function that fails if it is ever called (the proof that the installed fonts are not read unless the
options enable them). The real chain is verified by the system tests (see *System Verification Design*).

Unit tests reside in `FontResolverTests.cs` within the `DemaConsulting.Fonts.Tests` project, in the folder
`FontSelection/`. The internal constructor is reached through the internal visibility of the library to the test
assembly.

#### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on .NET Framework 4.8.1 (Windows) and
  .NET 10 and 11
- **Dependencies**: the file system, for a temporary directory in each test that needs one, deleted with its content
- **Mocking**: None; the installed fonts are replaced by a list that the test passes in
- **Isolation**: Each test creates its own directories and resolvers

#### Acceptance Criteria

A unit test run passes when all scenarios below pass without an unexpected exception.

#### Test Scenarios

##### Fonts-FontResolver-Order: The Order Of The Sources

**Tests**: `FontResolver_Resolve_DefaultAndGenericKeywords_UseTheChain`,
`FontResolver_Resolve_CommonAliases_AreMappedBeforeDirectoriesOnlyWhenRequested`,
`FontResolver_Resolve_NamedFamily_SearchesDirectoriesThenSystemThenTheChain`,
`FontResolver_Resolve_FamilyOfALaterStage_IsFoundInTheChainWithItsActualStyle`,
`FontResolver_Resolve_AdditionalDirectories_AreScannedWithTheLimitsAndSkipUnusableInput`,
`FontResolver_Resolve_PrependedFace_BecomesTheDefault`,
`FontResolver_Resolve_AdditionalFaces_AreSearchedBeforeDirectoriesSystemAndChain`,
`FontResolver_Resolve_AdditionalFaceNamedLikeAnAlias_WinsOverTheAliasMap`,
`FontResolver_Resolve_ChainFaceNamedLikeAnAlias_WinsOverTheAliasMap`

No list, an empty list, a blank list, and the sans-serif keywords give the default Liberation Sans face without a
failure; `ui-serif` and a missing family followed by `'monospace'` give the serif and monospace faces; with the aliases
enabled `Liberation Serif` and `Times New Roman` give the chain's face before a directory holding a font of that name is
looked at, and without them the directory's face is used; with a directory, the installed faces, and the chain, a family
is found in the directories first (in the order given), then among the installed faces, then in the chain, a family that
only the chain has is found there, and the family of a later stage (Noto Sans Math) is found in the chain with its own
style; a missing directory and a file that is not a font are skipped and a bound of one font file keeps only the first
file; a face prepended to the chain becomes the default face, and a chain of one face is enough; an additional face wins
over a directory face, an installed face, and a face of the chain with the same family name, and the keyword `serif` is
still the face of the chain. With the aliases on, a `Segoe UI` among the additional faces wins over the alias (source
`AdditionalFace`) while `Arial` still maps to Liberation Sans, a face that is called `monospace` is never the keyword's
face, and the alias applies when no such face is supplied; a regular and a bold `Segoe UI` appended to the chain are
found (source `Bundled`, the closest style) for `Segoe UI` and `segoe ui`, `Helvetica` still maps to Liberation Sans,
the alias applies without the appended faces, and without the alias map the appended faces are found by their name.

##### Fonts-FontResolver-NamedFaces: Named Faces That Are Never The Default

**Tests**: `FontResolver_Resolve_AdditionalFaces_AreFoundByNameAndNeverTheDefault`,
`FontResolver_Resolve_AdditionalFaces_AreSearchedBeforeDirectoriesSystemAndChain`,
`FontResolver_Resolve_AdditionalFaces_TakePartInGlyphFallbackOnlyAsThePrimaryFaceOrWhenAppended`,
`FontResolver_Resolve_AdditionalFaces_AreNotFilteredByEmbeddableOnly`,
`FontResolver_Resolve_AdditionalFacesWithSameFamilyAndStyle_FirstWins`,
`FontResolver_Resolve_AdditionalFacesWithStyleOverride_AreMatchedByTheOverride`

Brand faces that were given the alias `Brand` with `WithFamily` are found by `Brand` and `bRAND` (ignoring case), in the
closest style (regular, bold), with the source `AdditionalFace` and the alias as family; the name that the font itself
declares is not found (the alias replaces it); a list that starts with `Brand` and ends with `serif` gives the brand
face; the keywords `serif`, `sans-serif`, `monospace`, the alias `Times New Roman` (mapped), the empty list, and an
unknown family still give the faces of the chain, and a registered face that is itself called `serif` is not the
keyword's face. For the glyph fallback, the requested brand face is the primary face and covers its own character, the
chain supplies a character that the brand face lacks (Noto Sans Math), a character that only the brand face covers is
not covered for another primary face, and is covered once the face is also appended to the chain. With `EmbeddableOnly`
a face that forbids embedding is used all the same when it is an additional face (the result says it is not embeddable)
and a locked face of a directory is skipped; of two different fonts of one family and style (in either order, and the
same face twice) the first in the list wins, without an exception; two regular files that were restyled as the bold and
the italic slot of one family are found for those styles and report them.

##### Fonts-FontResolver-Cancellation: The Scan, Its Cancellation, And The Only Exception

**Tests**: `FontResolver_Resolve_CanceledToken_StopsTheScanOnlyWhenThereIsOneToDo`,
`FontResolver_Resolve_AdditionalDirectories_AreScannedWithTheLimitsAndSkipUnusableInput`,
`FontResolver_Resolve_UnknownFamily_FallsBackToSansAndReportsWhyOnlyWhenNothingWasMet`

A canceled token throws `OperationCanceledException` from a lookup that needs the scan of the additional directories
(every time: the canceled scan is not kept) and not from a keyword, from a family of the chain, or from a resolver
without directories; the directories are scanned once with the bounds of the options; and a family text that names no
known family gives the default face and the reason without any exception. A malformed family text (a lone backslash, an
unterminated quote, lone surrogates) is verified at subsystem level by
`FontSelection_HostileFamilyList_ResolvesToTheDefault`. This is the complete list of the exceptions that `Resolve`
throws for a valid call: the cancellation, and nothing else.

##### Fonts-FontResolver-Style: The Closest Style

**Tests**: `FontResolver_Resolve_BoldAndItalic_SelectTheStyleVariant`,
`FontResolver_Resolve_FamilyOfALaterStage_IsFoundInTheChainWithItsActualStyle`,
`ResolvedFont_Equality_ComparesAllMembers`

The bold and italic requests select the style variant and the result reports it; the same request returns an equal
result (the same object while the cache holds it); a family that lacks the style is used with the style it has, and the
result says so; and the result record compares by all members.

##### Fonts-FontResolver-Weight: The Weight Overload

**Tests**: `FontResolver_Resolve_Weight_ChoosesTheNearestWeightOfTheFamily`,
`FontResolver_Resolve_Weight_ReportsTheWeightOfTheChosenFace`,
`FontResolver_Resolve_WeightAndBoldFlag_GiveTheSameResultsForSingleWeightFamilies`,
`FontResolver_Resolve_BoldFlagAndEquivalentWeight_ShareOneCacheEntry`,
`FontResolver_Resolve_InvalidWeight_ThrowsArgumentOutOfRangeException`

A theme family of the weights 300, 400, 700, 800, and an italic 400 is resolved as additional faces, as installed faces
(through the internal seam), and as a family appended to the chain, for the weights 300, 400, 500, 600, 900, and 100,
with the weight that the matching order gives (500 gives 400, 600 gives 700, 900 gives 800, 100 gives 300), and for an
italic request with the only italic face; a directory with fonts of the weight classes 300 and 800 gives the weight that
the fonts declare (400 gives 300, 700 gives 800) with the source `AdditionalDirectory`; the keywords and an alias
resolve to the weight of the chain (300 gives 400 and 900 gives 700 for Liberation); the result carries the weight and
the bold flag of the face that was chosen (a request for 650 gives 700, bold) and no failure; for the keywords, an
alias, a family of the chain, an unknown family, and the empty list, in the four combinations of bold and italic, the
call with the bold flag and the call with the weight 700 or 400 give equal results and equal failure reasons; the call
with `bold: true` and the call with 700 leave one entry in the request cache, `false` and 400 one more, and 300 and 301
one each; and the weights 0, 1001, and -1 are refused with `ArgumentOutOfRangeException` before anything is cached (also
with the cache disabled), while 1 and 1000 are accepted.

##### Fonts-FontResolver-Options: Opt-In, Embeddable Only, Arguments

**Tests**: `FontResolver_Resolve_SystemFontsDisabled_NeverAsksForTheInstalledFaces`,
`FontResolver_Resolve_EmbeddableOnly_SkipsFacesThatForbidEmbedding`,
`FontResolver_Resolve_AdditionalFaces_AreNotFilteredByEmbeddableOnly`,
`FontResolver_Constructor_CopiesDirectoriesAndRejectsInvalidArguments`,
`FontResolver_Constructor_AdditionalFaces_AreValidatedAndCopied`,
`FontResolver_Resolve_DirectoryFaces_AreScannedPerResolver`,
`FontResolver_Resolve_ConcurrentRequests_ShareOneResultFace`

With the installed fonts disabled, or for a keyword, the function that supplies them is never called; with
`EmbeddableOnly` a directory face with the restricted-license bit, an installed face with it, and one with the
bitmap-only bit are skipped, the next family of the list that may be embedded is used, and a list of only restricted
faces gives the default with the reason, while without the option the restricted directory face is used; an additional
face that forbids embedding is used with and without the option (the option does not filter it); a directory
list or additional-face list that is changed after the resolver was made does not change it; a null chain, a chain
without a face, options with a null list or a null limit, a null list of additional faces, and a null additional face
are refused (the first two with the name of the argument), several styles of one family and one font under two family
names are accepted, and the options have the documented defaults; the requests of one
resolver share the faces of one scan and another resolver has its own; sixty-four concurrent requests share one face.

##### Fonts-FontResolver-Failure: The Reason

**Test**: `FontResolver_Resolve_UnknownFamily_FallsBackToSansAndReportsWhyOnlyWhenNothingWasMet`

A family that is found nowhere gives the default face and the reason `no such font family was found`; a later family in
the list that is met clears the reason; a common alias is an ordinary unknown name unless the aliases are mapped.

##### Fonts-FontResolver-RequestCache: The Bounded Cache

**Tests**: `FontResolver_Resolve_ManyDistinctRequests_KeepTheCacheWithinItsCapacity`,
`FontResolver_Resolve_FullCache_DropsTheLeastRecentlyUsedRequest`,
`FontResolver_Resolve_AnyCacheSize_GivesTheSameResultsAsNoCache`,
`FontResolver_Resolve_VeryLongFamilyList_IsResolvedButNotCached`,
`FontResolver_Resolve_ConcurrentRequestsOverASmallCache_AreCorrectAndBounded`,
`FontResolver_Constructor_MaxCachedRequests_IsValidated`

The count of cached requests is read through the internal `CachedRequestCount`. Three thousand distinct lists leave a
cache of 16 with exactly 16 entries (and never more, checked after every request) and a default cache with exactly
1,024, and the default size is 1,024. With a cache of two requests, a request that is used again stays (the same result
object is returned) while the one that was not used again is dropped and is resolved afresh to an equal result.
Resolvers with a cache of 0, 1, 2, and 1,024 entries answer twelve lists (keywords, an alias, a named face, unknown
families, a quoted family, and a malformed list) in the four styles, in two passes that make the small caches turn over,
with equal results and equal failure reasons; the disabled cache holds nothing and returns a new result object every
time. A list of exactly 4,096 characters is cached, a list of 4,097 is resolved but not cached (the count does not
change, a repeat is a new object), and a long list that ends with `serif` resolves to the serif face. Four thousand
concurrent requests over a hundred lists and a cache of eight entries all get the answer of an uncached resolver, and
the cache holds exactly eight afterwards. A negative size (also `int.MinValue`) is refused with
`ArgumentOutOfRangeException` naming `options` and the value, and 0 and 1 are accepted.

#### Requirements Coverage

- **`Fonts-FontResolver-Order`**: nine tests above
- **`Fonts-FontResolver-NamedFaces`**: six tests above
- **`Fonts-FontResolver-Cancellation`**: three tests above
- **`Fonts-FontResolver-Style`**: three tests above
- **`Fonts-FontResolver-Weight`**: five tests above
- **`Fonts-FontResolver-Options`**: seven tests above
- **`Fonts-FontResolver-Failure`**: one test above
- **`Fonts-FontResolver-RequestCache`**: six tests above

#### Intentional Differences From The Source

The tests of the source are ported with their scenarios, with the bundled Liberation faces replaced by the synthetic
chain and the copies of the bundled fonts in the directories replaced by synthetic font files. The test of a face that
is found but whose file cannot be loaded is not ported: the resolver selects and never opens a file. The test of the the
cache of loaded fonts by path is replaced by the test that the faces of a scan are shared by the requests of one
resolver and not by two. The bounded request cache has tests of its own (the unit has no such cache in the source). New
tests cover the embeddable-only option, the lookup of a family of a later stage of the chain, the default face of a
chain with a prepended face, a chain of one face, and the refusal of a null or empty chain.
