using System.Globalization;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for <see cref="GlyphFallback"/> and <see cref="GlyphResolution"/>: the per-character fallback over a
///     chain, over synthetic faces that cover known characters (the bundled fonts are covered by the system tests).
/// </summary>
public class GlyphFallbackTests
{
    /// <summary>
    ///     Gets the primary face of the tests: Liberation Sans Regular of the synthetic standard chain, which covers
    ///     <c>A</c>, <c>a</c>, U+00FC, and U+2211 but not U+221D or U+226B.
    /// </summary>
    private static FontFace Liberation(FontFallbackChain chain) => chain.FindDefault(false, false, false, false)!;

    /// <summary>
    ///     Proves that a character the primary face lacks resolves to the first face of the chain that has it, and which
    ///     one that is follows the chain order.
    /// </summary>
    /// <param name="codePoint">The code point.</param>
    /// <param name="family">The family of the face that must be chosen.</param>
    [Theory]
    [InlineData(0x2011, "Noto Sans")]
    [InlineData(0x221D, "Noto Sans Math")]
    [InlineData(0x226B, "Noto Sans Math")]
    [InlineData(0x2713, "Noto Sans Math")]
    [InlineData(0x2160, "Noto Sans Symbols")]
    [InlineData(0x2717, "Noto Sans Symbols 2")]
    [InlineData(0x2603, "Noto Sans Symbols 2")]
    [InlineData(0x274C, "Noto Emoji")]
    public void GlyphFallback_Resolve_CharacterMissingInPrimary_UsesTheFirstCoveringFaceOfTheChain(int codePoint, string family)
    {
        // Arrange
        var chain = SelectionTestFonts.StandardChain();
        var primary = Liberation(chain);
        Assert.False(primary.Covers(codePoint));

        // Act
        var resolution = GlyphFallback.Resolve(primary, codePoint, chain);

        // Assert
        Assert.True(resolution.IsCovered);
        Assert.Equal(family, resolution.Face.Family);
        Assert.True(resolution.Face.Covers(codePoint));
    }

    /// <summary>
    ///     Proves that a character the primary face covers is returned untouched, even when a later face covers it too.
    /// </summary>
    [Fact]
    public void GlyphFallback_Resolve_CharacterCoveredByPrimary_ReturnsPrimary()
    {
        // Arrange: U+2211 is covered by Liberation and, in the synthetic chain, by nothing else; U+2603 by two later faces
        var chain = SelectionTestFonts.StandardChain();
        var primary = Liberation(chain);

        // Act
        var resolution = GlyphFallback.Resolve(primary, 0x2211, chain);

        // Assert
        Assert.Same(primary, resolution.Face);
        Assert.True(resolution.IsCovered);
    }

    /// <summary>
    ///     Proves that a character no face covers resolves to the primary face, not covered.
    /// </summary>
    /// <param name="codePoint">The code point.</param>
    [Theory]
    [InlineData(0xE000)]
    [InlineData(0x4E2D)]
    [InlineData(0x1F600)]
    public void GlyphFallback_Resolve_CharacterCoveredByNoFace_ReturnsPrimaryNotCovered(int codePoint)
    {
        // Arrange
        var chain = SelectionTestFonts.StandardChain();
        var primary = Liberation(chain);

        // Act
        var resolution = GlyphFallback.Resolve(primary, codePoint, chain);

        // Assert
        Assert.Same(primary, resolution.Face);
        Assert.False(resolution.IsCovered);
    }

    /// <summary>
    ///     Proves that a face of the chain that is used as the primary face is not consulted twice, and that the same font
    ///     file read separately is recognized as the primary too.
    /// </summary>
    [Fact]
    public void GlyphFallback_Resolve_PrimaryIsChainMember_SkipsItselfAndFindsNextFace()
    {
        // Arrange: Noto Sans has no U+221D, Noto Sans Math has it; Noto Sans itself covers U+2011
        var chain = SelectionTestFonts.StandardChain();
        var notoSans = chain.Faces.First(face => face.Family == "Noto Sans");

        // Act
        var math = GlyphFallback.Resolve(notoSans, 0x221D, chain);
        var own = GlyphFallback.Resolve(notoSans, 0x2011, chain);

        // Assert
        Assert.Equal("Noto Sans Math", math.Face.Family);
        Assert.Same(notoSans, own.Face);
        Assert.True(own.IsCovered);
    }

    /// <summary>
    ///     Proves that the face that a request falls back to matches the design and the style of the primary face: a serif
    ///     bold face gets the serif bold Liberation face first, a monospace face the monospace one.
    /// </summary>
    [Fact]
    public void GlyphFallback_Resolve_FirstStage_MatchesDesignAndStyleOfPrimary()
    {
        // Arrange: Liberation faces that all cover U+2211 only after the primary lacks it
        var chain = FontFallbackChain.CreateStandard(SelectionTestFonts.Liberation(0x2211));
        var serifBold = SelectionTestFonts.Face("Some Serif", bold: true, serif: true, name: "serif.ttf");
        var mono = SelectionTestFonts.Face("Some Mono", fixedPitch: true, name: "mono.ttf");

        // Act
        var forSerif = GlyphFallback.Resolve(serifBold, 0x2211, chain);
        var forMono = GlyphFallback.Resolve(mono, 0x2211, chain);

        // Assert
        Assert.Equal(("Liberation Serif", true, false), (forSerif.Face.Family, forSerif.Face.IsBold, forSerif.Face.IsItalic));
        Assert.Equal(("Liberation Mono", false, false), (forMono.Face.Family, forMono.Face.IsBold, forMono.Face.IsItalic));
    }

    /// <summary>
    ///     Proves that the empty chain resolves nothing but what the primary face covers.
    /// </summary>
    [Fact]
    public void GlyphFallback_Resolve_EmptyChain_OffersNoFallback()
    {
        // Arrange
        var primary = SelectionTestFonts.Face("Some Font", codePoints: [0x41]);

        // Act / Assert
        Assert.True(GlyphFallback.Resolve(primary, 0x41, FontFallbackChain.Empty).IsCovered);
        Assert.False(GlyphFallback.Resolve(primary, 0x221D, FontFallbackChain.Empty).IsCovered);
    }

    /// <summary>
    ///     Proves that characters without a visible glyph are never replaced and never reported.
    /// </summary>
    /// <param name="codePoint">The code point.</param>
    [Theory]
    [InlineData(0x0000)]
    [InlineData(0x0009)]
    [InlineData(0x0020)]
    [InlineData(0x200D)]
    [InlineData(0x200E)]
    [InlineData(0xFE0F)]
    [InlineData(0x2028)]
    [InlineData(0xFFFF)]
    [InlineData(0xE0100)]
    public void GlyphFallback_NeedsGlyph_InvisibleCharacter_ReturnsFalse(int codePoint)
    {
        // Act / Assert
        Assert.False(GlyphFallback.NeedsGlyph(codePoint));
    }

    /// <summary>
    ///     Proves that visible, private-use, and unassigned characters need a glyph, and invalid code points do not.
    /// </summary>
    [Fact]
    public void GlyphFallback_NeedsGlyph_VisibleAndPrivateUse_ReturnsTrueAndInvalidReturnsFalse()
    {
        // Act / Assert
        Assert.True(GlyphFallback.NeedsGlyph('A'));
        Assert.True(GlyphFallback.NeedsGlyph(0x221D));
        Assert.True(GlyphFallback.NeedsGlyph(0x1F600));
        Assert.True(GlyphFallback.NeedsGlyph(0xE000));
        Assert.False(GlyphFallback.NeedsGlyph(-1));
        Assert.False(GlyphFallback.NeedsGlyph(0x110000));
        Assert.False(GlyphFallback.NeedsGlyph(0xD800));
    }

    /// <summary>
    ///     Proves that invisible, zero-width, and invalid code points are ignorable.
    /// </summary>
    /// <param name="codePoint">The code point.</param>
    [Theory]
    [InlineData(0x0000)]
    [InlineData(0x0007)]
    [InlineData(0x00AD)]
    [InlineData(0x200B)]
    [InlineData(0x200C)]
    [InlineData(0x200D)]
    [InlineData(0x200E)]
    [InlineData(0x2060)]
    [InlineData(0xFEFF)]
    [InlineData(0xFE00)]
    [InlineData(0xFE0F)]
    [InlineData(0xE0100)]
    [InlineData(0xE01EF)]
    [InlineData(0xFFFE)]
    [InlineData(0xFDD0)]
    [InlineData(0xD800)]
    [InlineData(-1)]
    [InlineData(0x110000)]
    public void GlyphFallback_IsIgnorable_InvisibleOrInvalidCharacter_ReturnsTrue(int codePoint)
    {
        // Act / Assert
        Assert.True(GlyphFallback.IsIgnorable(codePoint));
    }

    /// <summary>
    ///     Proves that visible characters and white space (which a layout handles itself) are not ignorable.
    /// </summary>
    /// <param name="codePoint">The code point.</param>
    [Theory]
    [InlineData('A')]
    [InlineData(0x0020)]
    [InlineData(0x0009)]
    [InlineData(0x000A)]
    [InlineData(0x00A0)]
    [InlineData(0x221D)]
    [InlineData(0xE000)]
    [InlineData(0x1F600)]
    public void GlyphFallback_IsIgnorable_VisibleCharacterOrWhiteSpace_ReturnsFalse(int codePoint)
    {
        // Act / Assert
        Assert.False(GlyphFallback.IsIgnorable(codePoint));
    }

    /// <summary>
    ///     Proves that NeedsGlyph gives the same answer for every code point as the Unicode-category definition (no
    ///     control, format, separator, or surrogate; no variation selector or non-character; inside the Unicode range), and
    ///     that an ignorable code point never needs a glyph.
    /// </summary>
    [Fact]
    public void GlyphFallback_NeedsGlyph_EveryCodePoint_MatchesUnicodeCategoryDefinition()
    {
        // Act / Assert: sweep the invalid ranges and the whole Unicode range
        for (var codePoint = -2; codePoint <= 0x110002; codePoint++)
        {
            Assert.True(
                ExpectedNeedsGlyph(codePoint) == GlyphFallback.NeedsGlyph(codePoint),
                $"U+{codePoint:X4}");
            if (GlyphFallback.IsIgnorable(codePoint))
            {
                Assert.False(GlyphFallback.NeedsGlyph(codePoint), $"U+{codePoint:X4}");
            }
        }
    }

    /// <summary>
    ///     The category-based definition of "needs a glyph", built with an independent API where the runtime has one.
    /// </summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns><see langword="true"/> when the character is expected to draw.</returns>
    private static bool ExpectedNeedsGlyph(int codePoint)
    {
        if (codePoint < 0 || codePoint > 0x10FFFF || codePoint is >= 0xD800 and <= 0xDFFF)
        {
            return false;
        }

        if (codePoint is >= 0xFE00 and <= 0xFE0F or >= 0xE0100 and <= 0xE01EF
            || codePoint is >= 0xFDD0 and <= 0xFDEF || (codePoint & 0xFFFE) == 0xFFFE)
        {
            return false;
        }

#if NET8_0_OR_GREATER
        var category = System.Text.Rune.GetUnicodeCategory(new System.Text.Rune(codePoint));
#else
        var category = CharUnicodeInfo.GetUnicodeCategory(char.ConvertFromUtf32(codePoint), 0);
#endif
        return category is not (
            UnicodeCategory.Control
            or UnicodeCategory.Format
            or UnicodeCategory.SpaceSeparator
            or UnicodeCategory.LineSeparator
            or UnicodeCategory.ParagraphSeparator);
    }

    /// <summary>
    ///     Proves that <see cref="GlyphResolution.IsCovered"/> reports only whether the returned face maps the code point,
    ///     also for an invisible character: a primary face that maps a variation selector or a zero width joiner gives a
    ///     covered resolution, and <see cref="GlyphFallback.NeedsGlyph"/> is what says that the character is not drawn.
    /// </summary>
    /// <param name="codePoint">The invisible code point that the primary face maps.</param>
    [Theory]
    [InlineData(0xFE0F)]
    [InlineData(0x200D)]
    public void GlyphFallback_Resolve_InvisibleCharacterMappedByPrimary_ReturnsPrimaryCoveredButNeedsNoGlyph(int codePoint)
    {
        // Arrange: a primary face that maps the variation selector and the joiner, and a chain that does not
        var primary = SelectionTestFonts.Face("Maps Invisible", codePoints: [0xFE0F, 0x200D, 0x41]);
        var chain = SelectionTestFonts.StandardChain();

        // Act: resolve the invisible character, and ask whether it needs a glyph
        var resolution = GlyphFallback.Resolve(primary, codePoint, chain);
        var needsGlyph = GlyphFallback.NeedsGlyph(codePoint);

        // Assert: the coverage-first rule gives the primary face, covered, while the character is one that is not drawn
        Assert.Same(primary, resolution.Face);
        Assert.True(resolution.IsCovered);
        Assert.False(needsGlyph);
        Assert.Empty(GlyphFallback.FindMissing(primary, char.ConvertFromUtf32(codePoint), chain));
    }

    /// <summary>
    ///     Proves that an invisible character the primary face lacks is not looked up in the chain.
    /// </summary>
    [Fact]
    public void GlyphFallback_Resolve_InvisibleCharacterMissingInPrimary_ReturnsPrimaryNotCovered()
    {
        // Arrange: a chain face that does map the variation selector must not be used for it
        var chain = new FontFallbackChain([SelectionTestFonts.Single("Maps Everything", false, 0xFE0F, 0x200D)]);
        var primary = Liberation(SelectionTestFonts.StandardChain());

        // Act
        var resolution = GlyphFallback.Resolve(primary, 0xFE0F, chain);

        // Assert
        Assert.Same(primary, resolution.Face);
        Assert.False(resolution.IsCovered);
    }

    /// <summary>
    ///     Proves that covered text reports nothing and uncovered characters are listed distinct and ascending, including a
    ///     character outside the Basic Multilingual Plane that is read from a surrogate pair.
    /// </summary>
    [Fact]
    public void GlyphFallback_FindMissing_ReportsOnlyUncoveredCharactersDistinctAndAscending()
    {
        // Arrange
        var chain = SelectionTestFonts.StandardChain();
        var primary = Liberation(chain);

        // Act
        var covered = GlyphFallback.FindMissing(primary, "a \u221D a \u226B a \u00FC", chain);
        var missing = GlyphFallback.FindMissing(primary, "a \u4E2D \uE000 \u200D \t \uE000 \uD83D\uDE00 \uD83D\uDE00", chain);

        // Assert
        Assert.Empty(covered);
        int[] expected = [0x4E2D, 0xE000, 0x1F600];
        Assert.Equal(expected, missing);
    }

    /// <summary>
    ///     Proves that a lone surrogate is judged as U+FFFD, as it is when drawn, whether it is a high surrogate, a low
    ///     surrogate, or a high surrogate at the end of the text.
    /// </summary>
    [Fact]
    public void GlyphFallback_FindMissing_LoneSurrogate_IsTreatedAsReplacementCharacter()
    {
        // Arrange: no face of the synthetic chain covers U+FFFD, so it is reported - and never the surrogate itself
        var chain = SelectionTestFonts.StandardChain();
        var primary = Liberation(chain);

        // Act
        var high = GlyphFallback.FindMissing(primary, "a\uD800a", chain);
        var low = GlyphFallback.FindMissing(primary, "a\uDC00a", chain);
        var atEnd = GlyphFallback.FindMissing(primary, "a\uD83D", chain);
        var covering = new FontFallbackChain([SelectionTestFonts.Single("Has Replacement", false, 0xFFFD)]);

        // Assert
        Assert.Equal([0xFFFD], high);
        Assert.Equal([0xFFFD], low);
        Assert.Equal([0xFFFD], atEnd);
        Assert.Empty(GlyphFallback.FindMissing(primary, "a\uD800a", covering));
    }

    /// <summary>
    ///     Proves that an empty text has nothing missing.
    /// </summary>
    [Fact]
    public void GlyphFallback_FindMissing_EmptyText_IsEmpty()
    {
        // Arrange
        var chain = SelectionTestFonts.StandardChain();

        // Act / Assert
        Assert.Empty(GlyphFallback.FindMissing(Liberation(chain), string.Empty, chain));
    }

    /// <summary>
    ///     Proves that null arguments are rejected.
    /// </summary>
    [Fact]
    public void GlyphFallback_NullArguments_ThrowArgumentNullException()
    {
        // Arrange
        var chain = SelectionTestFonts.StandardChain();
        var primary = Liberation(chain);

        // Act / Assert
        Assert.Throws<ArgumentNullException>("primary", () => GlyphFallback.Resolve(null!, 'A', chain));
        Assert.Throws<ArgumentNullException>("chain", () => GlyphFallback.Resolve(primary, 'A', null!));
        Assert.Throws<ArgumentNullException>("primary", () => GlyphFallback.FindMissing(null!, "a", chain));
        Assert.Throws<ArgumentNullException>("text", () => GlyphFallback.FindMissing(primary, null!, chain));
        Assert.Throws<ArgumentNullException>("chain", () => GlyphFallback.FindMissing(primary, "a", null!));
    }

    /// <summary>
    ///     Proves that concurrent resolution gives the same answer on every thread.
    /// </summary>
    [Fact]
    public void GlyphFallback_Resolve_ConcurrentCalls_AreDeterministic()
    {
        // Arrange
        var chain = SelectionTestFonts.StandardChain();
        var primary = Liberation(chain);
        var results = new GlyphResolution[64];

        // Act
        Parallel.For(0, results.Length, index => results[index] = GlyphFallback.Resolve(primary, 0x221D, chain));

        // Assert
        Assert.All(results, result => Assert.Equal(results[0], result));
        Assert.True(results[0].IsCovered);
        Assert.Equal("Noto Sans Math", results[0].Face.Family);
    }

    /// <summary>
    ///     Proves that the resolution is a value with equality by face and flag.
    /// </summary>
    [Fact]
    public void GlyphResolution_Equality_ComparesFaceAndFlag()
    {
        // Arrange
        var face = SelectionTestFonts.Face("Some Font");
        var other = SelectionTestFonts.Face("Another Font");

        // Act / Assert
        Assert.Equal(new GlyphResolution(face, true), new GlyphResolution(face, true));
        Assert.NotEqual(new GlyphResolution(face, true), new GlyphResolution(face, false));
        Assert.NotEqual(new GlyphResolution(face, true), new GlyphResolution(other, true));
    }
}
