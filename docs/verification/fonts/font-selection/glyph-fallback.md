### GlyphFallback Unit Verification Design

This document describes the unit-level verification strategy for the `GlyphFallback` class (and its result type,
`GlyphResolution` and `GlyphRun`).

#### Verification Approach

The classification of characters (`NeedsGlyph`, `IsIgnorable`) is verified with tables of code points that are
invisible, visible, white space, and invalid, and with a sweep of every code point from -2 to 0x110002 against an
independent definition: the Unicode category definition, built from `System.Text.Rune` where the runtime has it (.NET 10
and 11) and from `CharUnicodeInfo` on .NET Framework. The resolution (`Resolve`, `FindMissing`) is verified over the
synthetic standard chain of `SelectionTestFonts`: one synthetic face for each standard family that covers exactly the
characters that the test names, so the expected face of each character is a fact of the test and not of a font. The real
fonts are verified by the system tests (see *System Verification Design*).

Unit tests reside in `GlyphFallbackTests.cs` within the `DemaConsulting.Fonts.Tests` project, in the folder
`FontSelection/`.

#### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on .NET Framework 4.8.1 (Windows) and
  .NET 10 and 11
- **Mocking**: None required; the faces are real faces over synthetic font data
- **Isolation**: No shared state that changes; the chain is immutable

#### Acceptance Criteria

A unit test run passes when all scenarios below pass without an unexpected exception.

#### Test Scenarios

##### Fonts-GlyphFallback-Classification: Invisible, Visible, And Invalid Characters

**Tests**: `GlyphFallback_NeedsGlyph_InvisibleCharacter_ReturnsFalse`,
`GlyphFallback_NeedsGlyph_VisibleAndPrivateUse_ReturnsTrueAndInvalidReturnsFalse`,
`GlyphFallback_IsIgnorable_InvisibleOrInvalidCharacter_ReturnsTrue`,
`GlyphFallback_IsIgnorable_VisibleCharacterOrWhiteSpace_ReturnsFalse`,
`GlyphFallback_NeedsGlyph_EveryCodePoint_MatchesUnicodeCategoryDefinition`

Controls, white space, joiners, bidirectional marks, variation selectors, non-characters, and the last two code points
of a plane need no glyph; a letter, a math symbol, an emoji, and a private use character do; a surrogate, a negative
value, and a value beyond U+10FFFF are ignorable and need no glyph; white space and visible characters are not
ignorable; and for every code point of the whole range the answer equals the category definition, and an ignorable code
point never needs a glyph. The test uses only the data of the runtime it runs on, so the stability of the answer across
Unicode versions is not asserted.

##### Fonts-GlyphFallback-Resolve: The Face For A Character

**Tests**: `GlyphFallback_Resolve_CharacterMissingInPrimary_UsesTheFirstCoveringFaceOfTheChain`,
`GlyphFallback_Resolve_CharacterCoveredByPrimary_ReturnsPrimary`,
`GlyphFallback_Resolve_CharacterCoveredByNoFace_ReturnsPrimaryNotCovered`,
`GlyphFallback_Resolve_PrimaryIsChainMember_SkipsItselfAndFindsNextFace`,
`GlyphFallback_Resolve_FirstStage_MatchesDesignAndStyleOfPrimary`,
`GlyphFallback_Resolve_EmptyChain_OffersNoFallback`,
`GlyphFallback_Resolve_InvisibleCharacterMissingInPrimary_ReturnsPrimaryNotCovered`,
`GlyphFallback_Resolve_InvisibleCharacterMappedByPrimary_ReturnsPrimaryCoveredButNeedsNoGlyph`,
`GlyphFallback_Resolve_ConcurrentCalls_AreDeterministic`, `GlyphFallback_NullArguments_ThrowArgumentNullException`,
`GlyphResolution_Equality_ComparesFaceAndFlag`

Each character of the ordering table resolves to the family that is first in the chain among those that cover it (a
character that two families cover goes to the earlier one); a character that the primary covers is returned untouched; a
character that no face covers, including one outside the Basic Multilingual Plane, returns the primary face, not
covered; a member of the chain used as the primary skips its own stage and finds the next; a bold serif primary gets
Liberation Serif Bold and a monospace primary gets Liberation Mono; the empty chain offers nothing; a variation selector
that a chain face maps is never used; a primary face that maps a variation selector or a zero width joiner gives the
primary face, covered (the flag reports coverage only), while `NeedsGlyph` is false and `FindMissing` does not list it;
sixty-four concurrent calls agree; null arguments are refused with their names;
and the resolution compares by face and flag.

##### Fonts-GlyphFallback-FindMissing: The Characters No Face Covers

**Tests**: `GlyphFallback_FindMissing_ReportsOnlyUncoveredCharactersDistinctAndAscending`,
`GlyphFallback_FindMissing_LoneSurrogate_IsTreatedAsReplacementCharacter`,
`GlyphFallback_FindMissing_EmptyText_IsEmpty`

Covered text reports nothing; an ideograph, a private use character, and an emoji that is written as a surrogate pair
are listed once each, ascending, while a joiner and a tab are not listed; a lone high surrogate, a lone low surrogate,
and a high surrogate at the end of the text are judged as U+FFFD (and not reported when a face covers it); an empty text
has nothing missing.

##### Fonts-GlyphFallback-SplitRuns: The Runs Of A Text

**Tests**: `GlyphFallback_SplitRuns_BmpText_SplitsWhereTheFaceChanges`,
`GlyphFallback_SplitRuns_UnresolvedCjk_IsAnUncoveredRunOfThePrimaryFace`,
`GlyphFallback_SplitRuns_EveryCharacter_IsResolvedLikeResolve`,
`GlyphFallback_SplitRuns_WhiteSpace_BelongsToThePrimaryFaceWhenItCoversIt`,
`GlyphFallback_SplitRuns_SpaceAroundFallbackGlyphs_GoesToThePrimaryFace`,
`GlyphFallback_SplitRuns_WhiteSpaceThePrimaryLacks_FollowsThePreviousRun`,
`GlyphFallback_SplitRuns_LeadingTrailingAndOnlyWhiteSpace_UsesThePrimaryFace`,
`GlyphFallback_SplitRuns_CombiningMarksAndInvisibleCharacters_AttachToThePreviousRun`,
`GlyphFallback_SplitRuns_VariationSelector_StaysWithTheGlyphBefore`,
`GlyphFallback_SplitRuns_MarksModifiersAndTags_StayWithTheGlyphBefore`,
`GlyphFallback_SplitRuns_CharacterAfterAJoiner_IsResolvedOnItsOwn`,
`GlyphFallback_SplitRuns_AttachedCharacterAtTheStart_UsesThePrimaryFace`,
`GlyphFallback_SplitRuns_LoneSurrogates_AreReplacementCharacters`,
`GlyphFallback_SplitRuns_LoneSurrogate_ResolvesAsTheReplacementCharacter`,
`GlyphFallback_SplitRuns_SurrogatePairs_AreNeverSplit`,
`GlyphFallback_SplitRuns_EmojiAfterText_AndJoinerSequences_FormRuns`,
`GlyphFallback_SplitRuns_SymbolsAndCjkOverBundledFonts_UseTheFontsOfTheChain`,
`GlyphFallback_SplitRuns_BundledFonts_SpaceBelongsToThePrimaryAndEmojiSequencesStayTogether`,
`GlyphFallback_SplitRuns_FacesOfEqualPrimaries_AreEqualAndKeyACache`,
`GlyphFallback_SplitRuns_EmptyTextAndNullArguments_GiveEmptyListAndExceptions`,
`GlyphFallback_SplitRuns_EveryCharacter_NeverThrowsAndIsWellFormed`

These tests live in `GlyphFallbackSplitRunsTests.cs`, over a synthetic primary face (it covers `a`, `b`, the space, and
the combining acute accent), the synthetic standard chain, and, for characters outside the Basic Multilingual Plane (the
synthetic cmap is BMP only), the real bundled fonts. The rule under test **refines the earlier rule** that kept all
white space with the previous run (the tests that encoded it were replaced): white space goes to the primary face when
the primary face maps it, and the characters that are part of the glyph before them stay with it. A text of the primary
face, Liberation Sans, and Noto Sans Math characters is split where the face changes and adjacent characters of one face
are one run (with the `GlyphRun` value checked field by field); two ideographs between letters are one uncovered run of
the primary face; every character of a run has the face and the flag that `Resolve` gives, and with the empty chain
there is one uncovered run for the characters that nobody covers; a space that the primary face maps is a run of the
primary face on both sides of a fallback glyph (the text `a`, space, U+274C, space, `b` is `a `, the cross mark, ` b`;
U+2713, space, U+2713 is the mark, a space of the primary face, the mark; a cross mark and a space at the end gives the
space to the primary face), while a tab and a line break, which the primary face lacks, follow the previous run; over a
primary face without a space, and over one that maps only the no-break space and the em space, every kind of white space
follows the rule (the primary face when it maps it, else the previous run, also an uncovered run, with the flag
unchanged); leading, trailing, and only white space give runs of the primary face (an uncovered run when the primary
face has no space); a combining mark (also after a fallback glyph that the primary face could draw the mark of), a zero
width joiner, a variation selector (also after the cross mark and after a Liberation character), an emoji modifier, tag
characters, and a control character attach to the previous run, also when it is another face's and when the primary face
covers the mark, and a joiner after an uncovered character joins that uncovered run; a glyph after a joiner is resolved
on its own, so a joiner between two glyphs of different faces splits the run there (and, with the real fonts, so does a
woman with a laptop, whose laptop is in Noto Sans Symbols 2), while a family sequence and a cross mark with the emoji
variation selector stay in one run of Noto Emoji; a leading mark, joiner, or space starts a run of the primary face
whose flag says whether the primary maps it, and the next character joins it only for the same face and flag; a lone
high or low surrogate, alone, doubled, reversed, or at the end, is one UTF-16 character judged as U+FFFD (a face that
covers U+FFFD draws it); an emoji pair is one code point of two characters in a run of Noto Emoji after a text (the
spaces around it belong to Liberation Sans), a pair of emoji with a joiner and a variation selector is one run, and the
status text of the consumer example (a check mark, a cross mark, a warning sign, a summation sign, and an ideograph)
gives the faces of the spike (Noto Sans Math, Noto Emoji, Noto Sans Symbols 2, the primary, and the primary uncovered,
with the spaces in runs of the primary); the runs for a face and for an equal copy of it are equal and a dictionary
keyed by the face has one entry for each face; an empty text gives an empty list and a null argument is refused with its
name; and a text of all 65,536 UTF-16 characters in order and in reverse, of 1,536 astral characters, and of broken
pairs gives well-formed runs (contiguous, none empty, none starting inside a pair, lengths adding up) without an
exception.

#### Requirements Coverage

- **`Fonts-GlyphFallback-Classification`**: five tests above
- **`Fonts-GlyphFallback-Resolve`**: ten tests above
- **`Fonts-GlyphFallback-FindMissing`**: three tests above
- **`Fonts-GlyphFallback-SplitRuns`**: twenty-one tests above

#### Intentional Differences From The Source

The classification tests are ported with their cases and with the sweep, whose oracle is built from `Rune` only where
the runtime has it. The tests of the bundled fonts of the source (the chain of three Noto fonts and its read-only
wrapper, the glyph index and the outline of the fallback glyph) are not ported: there is no static chain and no glyph
index in this unit. They are replaced by the resolution tests over the synthetic standard chain, by the
supplementary-character and lone-surrogate cases, and by the system tests with the real fonts.
