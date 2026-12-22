### GlyphFallback Unit Verification Design

This document describes the unit-level verification strategy for the `GlyphFallback` class (and its result type,
`GlyphResolution`).

#### Verification Approach

The classification of characters (`NeedsGlyph`, `IsIgnorable`) is verified with tables of code points that are
invisible, visible, white space, and invalid, and with a sweep of every code point from -2 to 0x110002 against an
independent definition: the Unicode category definition, built from `System.Text.Rune` where the runtime has it (.NET 8
and later) and from `CharUnicodeInfo` on .NET Framework. The resolution (`Resolve`, `FindMissing`) is verified over the
synthetic standard chain of `SelectionTestFonts`: one synthetic face for each standard family that covers exactly the
characters that the test names, so the expected face of each character is a fact of the test and not of a font. The real
fonts are verified by the system tests (see *System Verification Design*).

Unit tests reside in `GlyphFallbackTests.cs` within the `DemaConsulting.Fonts.Tests` project, in the folder
`FontSelection/`.

#### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on .NET Framework 4.8.1 (Windows) and .NET 8
  to 11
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

#### Requirements Coverage

- **`Fonts-GlyphFallback-Classification`**: five tests above
- **`Fonts-GlyphFallback-Resolve`**: ten tests above
- **`Fonts-GlyphFallback-FindMissing`**: three tests above

#### Intentional Differences From The Source

The classification tests are ported with their cases and with the sweep, whose oracle is built from `Rune` only where
the runtime has it. The tests of the bundled fonts of the source (the chain of three Noto fonts and its read-only
wrapper, the glyph index and the outline of the fallback glyph) are not ported: there is no static chain and no glyph
index in this unit. They are replaced by the resolution tests over the synthetic standard chain, by the
supplementary-character and lone-surrogate cases, and by the system tests with the real fonts.
