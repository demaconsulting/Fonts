### GlyphFallback

![FontSelection Structure](FontSelectionView.svg)

The `GlyphFallback` static class finds the face that draws a character that the face a caller chose lacks, by consulting
a `FontFallbackChain`; `GlyphResolution` is the result. It is a software unit of the FontSelection subsystem and is
public.

#### Purpose

`GlyphFallback` answers "which face draws this character" and "which characters of this text has no face". Its single
responsibility is that decision per character; the order of the faces is the chain's. It is a unit of its own because
the classification of invisible characters is shared with the text layouts of the consumers, and the resolution is the
operation that a renderer repeats for every character.

#### Data Model

`GlyphFallback` has no state. `GlyphResolution` is a `readonly record struct` of a `FontFace Face` and a `bool
IsCovered`. `IsCovered` reports one thing: that `Face` maps the code point. It is deliberately not "the character is
drawn": step 1 of `Resolve` (below) is coverage first, so a primary face that maps an invisible character (a variation
selector, a joiner) gives `IsCovered` true; the caller decides whether a character is drawn with `NeedsGlyph`.

#### Key Methods

##### IsIgnorable(int codePoint)

True for a value outside 0 to 0x10FFFF, a surrogate, a variation selector (U+FE00 to U+FE0F, U+E0100 to U+E01EF), a
non-character (U+FDD0 to U+FDEF and the last two code points of each plane), a character of the Unicode category Format
(joiners, bidirectional marks, the soft hyphen, U+FEFF), and a control character that is not white space. White space is
not ignorable.

##### NeedsGlyph(int codePoint)

True when the code point is not ignorable and not white space (white space is a Unicode White_Space character, all of
which lie in the Basic Multilingual Plane). Private use and unassigned code points need a glyph.

The Unicode category comes from `CharUnicodeInfo` (`System.Text.Rune` does not exist on .NET Standard 2.0), so the
classification follows the Unicode data of the runtime: a character that a newer Unicode version added can be classified
differently on .NET Framework than on .NET 11.

##### Resolve(FontFace primary, int codePoint, FontFallbackChain chain)

1. If `primary.Covers(codePoint)`, the primary face, covered.
2. If the code point does not need a glyph, the primary face, not covered.
3. Otherwise the first face of the best faces of the chain for the design and style of the primary (the stage of the
   primary itself skipped) that covers the code point, covered.
4. Otherwise the primary face, not covered.

##### FindMissing(FontFace primary, string text, FontFallbackChain chain)

Walks the text by code point (a valid surrogate pair is one code point, a lone surrogate is U+FFFD), skips the code
points that need no glyph and those already reported, resolves each, and returns the distinct code points that are not
covered, ascending.

#### Error Handling

A null argument is `ArgumentNullException` (named). Nothing else is thrown for any code point or text; an unreadable
character map is "not covered" (see `FontFace.Covers`).

#### Dependencies

`FontFace` (coverage and identity), `FontFallbackChain` (the candidates). The .NET base class library
(`CharUnicodeInfo`, `SortedSet<T>`).

#### Callers

Renderers (PrintMark, CanvasNet, and applications) through the public API; the system tests with the real fonts.

#### Origin and Intentional Differences

The unit is a port of the glyph fallback of CanvasNet. The classification of invisible characters (`IsIgnorable`,
`NeedsGlyph`) keeps its definition and its sweep test. The differences are:

- `Resolve` and `FindMissing` take a `FontFallbackChain` and a `FontFace` and return a `GlyphResolution` (the face and
  whether it covers the character) instead of a font and a glyph index; there is no static chain and no
  `BundledFonts` property. A glyph index belongs to a renderer, which builds its own font from the face.
- `System.Text.Rune` is replaced by `CharUnicodeInfo` (see above) and a manual surrogate walk; the sweep test uses
  `Rune` as an independent oracle where the runtime has it.
- The fallback face matches the design and the style of the primary face.
- New tests: the face for each character of the ordering table with synthetic fonts, the empty chain, a supplementary
  character read from a surrogate pair, and the lone surrogate with and without a face that covers U+FFFD.
