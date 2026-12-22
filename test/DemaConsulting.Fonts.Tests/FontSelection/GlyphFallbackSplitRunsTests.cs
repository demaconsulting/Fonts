using DemaConsulting.Fonts.Liberation;
using DemaConsulting.Fonts.NotoEmoji;
using DemaConsulting.Fonts.NotoMath;
using DemaConsulting.Fonts.NotoSans;
using DemaConsulting.Fonts.NotoSymbols;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for <see cref="GlyphFallback.SplitRuns"/> and <see cref="GlyphRun"/>: the split of a text into runs
///     of one face, over synthetic faces (the synthetic standard chain covers <c>A</c>, <c>a</c>, U+00FC, and U+2211 with
///     Liberation, U+221D with Noto Sans Math, and so on) and, for the characters outside the Basic Multilingual Plane,
///     over the real bundled fonts.
/// </summary>
public class GlyphFallbackSplitRunsTests
{
    /// <summary>The synthetic standard chain: immutable, so shared.</summary>
    private static readonly FontFallbackChain Chain = SelectionTestFonts.StandardChain();

    /// <summary>
    ///     The primary face of most tests: it covers <c>a</c>, <c>b</c>, the space, and the combining acute accent, but not
    ///     <c>A</c>, the zero width joiner, or any other character.
    /// </summary>
    private static readonly FontFace Primary = SelectionTestFonts.Face(
        "Primary", name: "primary.ttf", codePoints: ['a', 'b', ' ', 0x0301]);

    /// <summary>
    ///     Gets the runs of a text in a form that an assertion can read: the text of the run, the family of its face, and
    ///     the coverage flag.
    /// </summary>
    /// <param name="runs">The runs.</param>
    /// <param name="text">The text that was split.</param>
    /// <returns>The description of every run.</returns>
    private static List<(string Text, string Family, bool IsCovered)> Describe(IReadOnlyList<GlyphRun> runs, string text) =>
        runs.Select(run => (text.Substring(run.Start, run.Length), run.Face.Family, run.IsCovered)).ToList();

    /// <summary>
    ///     Checks the properties that every result has: runs that follow each other without a gap, that cover the whole
    ///     text, that are not empty, and that never start or end inside a surrogate pair.
    /// </summary>
    /// <param name="runs">The runs.</param>
    /// <param name="text">The text that was split.</param>
    private static void AssertWellFormed(IReadOnlyList<GlyphRun> runs, string text)
    {
        var next = 0;
        foreach (var run in runs)
        {
            Assert.Equal(next, run.Start);
            Assert.True(run.Length > 0);
            next += run.Length;
            if (run.Start > 0 && run.Start < text.Length)
            {
                Assert.False(char.IsHighSurrogate(text[run.Start - 1]) && char.IsLowSurrogate(text[run.Start]));
            }
        }

        Assert.Equal(text.Length, next);
    }

    /// <summary>
    ///     Proves that a text in the Basic Multilingual Plane is split where the face changes, and that adjacent characters
    ///     of the same face and coverage are one run.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_BmpText_SplitsWhereTheFaceChanges()
    {
        // Arrange: a text with characters of the primary face, of Liberation Sans, and of Noto Sans Math
        const string text = "abAAb\u221D\u226Bb";

        // Act
        var runs = GlyphFallback.SplitRuns(Primary, text, Chain);

        // Assert
        Assert.Equal(
            [
                ("ab", "Primary", true), ("AA", "Liberation Sans", true), ("b", "Primary", true),
                ("\u221D\u226B", "Noto Sans Math", true), ("b", "Primary", true),
            ],
            Describe(runs, text));
        Assert.Equal(new GlyphRun(Primary, 0, 2, true), runs[0]);
        AssertWellFormed(runs, text);
    }

    /// <summary>
    ///     Proves that a character that no face covers is a run of the primary face that is not covered, and that it
    ///     is merged with the characters around it that are not covered either.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_UnresolvedCjk_IsAnUncoveredRunOfThePrimaryFace()
    {
        // Arrange: two CJK characters, which no face of the chain covers
        const string text = "a\u4E2D\u6587b";

        // Act
        var runs = GlyphFallback.SplitRuns(Primary, text, Chain);

        // Assert
        Assert.Equal([("a", "Primary", true), ("\u4E2D\u6587", "Primary", false), ("b", "Primary", true)], Describe(runs, text));
        Assert.All(runs, run => Assert.Equal(Primary, run.Face));
        AssertWellFormed(runs, text);
    }

    /// <summary>
    ///     Proves that the code point resolution of the runs is exactly <see cref="GlyphFallback.Resolve"/>: for every
    ///     character that needs a glyph, the face and the flag of its run are those that Resolve gives, and an empty chain
    ///     offers no fallback.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_EveryCharacter_IsResolvedLikeResolve()
    {
        // Arrange: the characters that the synthetic chain and the primary face cover, and some that nobody covers
        const string text = "aA\u00FC\u2211\u221D\u2713\u2160\u2717\u274C\u2603\u4E2Db";

        // Act
        var runs = GlyphFallback.SplitRuns(Primary, text, Chain);
        var withoutChain = GlyphFallback.SplitRuns(Primary, text, FontFallbackChain.Empty);

        // Assert: each character is in a run whose face and flag are the resolution of the character
        foreach (var run in runs)
        {
            for (var index = run.Start; index < run.Start + run.Length; index++)
            {
                var resolution = GlyphFallback.Resolve(Primary, text[index], Chain);
                Assert.Equal((resolution.Face, resolution.IsCovered), (run.Face, run.IsCovered));
            }
        }

        // Assert: without a chain the primary face is the face of every run, and only the character that it covers is covered
        Assert.Equal(
            [("a", "Primary", true), ("A\u00FC\u2211\u221D\u2713\u2160\u2717\u274C\u2603\u4E2D", "Primary", false), ("b", "Primary", true)],
            Describe(withoutChain, text));
    }

    /// <summary>
    ///     Proves that white space stays with the previous run, whatever its face, and that the next character starts a new
    ///     run when its face is another one.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_WhiteSpace_StaysWithThePreviousRun()
    {
        // Arrange: a space after a character of another face, a tab (which the primary face lacks), and a line break
        const string text = "A b\tA\nb";

        // Act
        var runs = GlyphFallback.SplitRuns(Primary, text, Chain);

        // Assert
        Assert.Equal(
            [("A ", "Liberation Sans", true), ("b\t", "Primary", true), ("A\n", "Liberation Sans", true), ("b", "Primary", true)],
            Describe(runs, text));
        AssertWellFormed(runs, text);
    }

    /// <summary>
    ///     Proves that a combining mark and an invisible character (a zero width joiner, a variation selector, a control
    ///     character) attach to the previous run even when the previous run is for another face and the primary face
    ///     covers the mark, and that they do not change the coverage of the run.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_CombiningMarksAndInvisibleCharacters_AttachToThePreviousRun()
    {
        // Arrange: marks and invisible characters after a character of Liberation Sans, after a primary character, and
        // after a character that nobody covers
        const string text = "A\u0301\u200D\uFE0F\u0001b\u0301\u200D\u4E2D\u200D\u0301";

        // Act
        var runs = GlyphFallback.SplitRuns(Primary, text, Chain);

        // Assert
        Assert.Equal(
            [
                ("A\u0301\u200D\uFE0F\u0001", "Liberation Sans", true),
                ("b\u0301\u200D", "Primary", true),
                ("\u4E2D\u200D\u0301", "Primary", false),
            ],
            Describe(runs, text));
        AssertWellFormed(runs, text);
    }

    /// <summary>
    ///     Proves that an invisible character or a mark at the very start of the text starts a run of the primary face,
    ///     whose flag says whether the primary face maps that character, and that the next character joins it only when it
    ///     resolves to the same face with the same flag.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_AttachedCharacterAtTheStart_UsesThePrimaryFace()
    {
        // Arrange / Act: a mark that the primary face covers, a joiner that it does not, a space, and a mark before another face
        var coveredMark = GlyphFallback.SplitRuns(Primary, "\u0301a", Chain);
        var joiner = GlyphFallback.SplitRuns(Primary, "\u200Da", Chain);
        var space = GlyphFallback.SplitRuns(Primary, " A", Chain);
        var markBeforeOtherFace = GlyphFallback.SplitRuns(Primary, "\u0301A", Chain);

        // Assert
        Assert.Equal([("\u0301a", "Primary", true)], Describe(coveredMark, "\u0301a"));
        Assert.Equal([("\u200D", "Primary", false), ("a", "Primary", true)], Describe(joiner, "\u200Da"));
        Assert.Equal([(" ", "Primary", true), ("A", "Liberation Sans", true)], Describe(space, " A"));
        Assert.Equal([("\u0301", "Primary", true), ("A", "Liberation Sans", true)], Describe(markBeforeOtherFace, "\u0301A"));
    }

    /// <summary>
    ///     Proves that a lone surrogate counts as U+FFFD, as it does in <see cref="GlyphFallback.FindMissing"/>, is one
    ///     UTF-16 character long, and never takes part in a pair with a character that is not its partner.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_LoneSurrogates_AreReplacementCharacters()
    {
        // Arrange: a lone high surrogate between characters, a lone low surrogate, a high surrogate at the end, and
        // two high surrogates in a row
        var texts = new[] { "a\uD800b", "\uDC00a", "a\uD800", "a\uD800\uD800b", "\uDC00\uD800" };

        foreach (var text in texts)
        {
            // Act
            var runs = GlyphFallback.SplitRuns(Primary, text, Chain);

            // Assert: a run that holds a lone surrogate is not covered, because nothing covers U+FFFD
            AssertWellFormed(runs, text);
            Assert.All(
                runs.Where(run => text.Substring(run.Start, run.Length).Any(char.IsSurrogate)),
                run => Assert.False(run.IsCovered));
        }

        Assert.Equal(
            [("a", "Primary", true), ("\uD800", "Primary", false), ("b", "Primary", true)],
            Describe(GlyphFallback.SplitRuns(Primary, "a\uD800b", Chain), "a\uD800b"));
        Assert.Equal(
            [("a", "Primary", true), ("\uD800", "Primary", false)],
            Describe(GlyphFallback.SplitRuns(Primary, "a\uD800", Chain), "a\uD800"));
    }

    /// <summary>
    ///     Proves that a lone surrogate takes the face that covers U+FFFD when a face does, like every other character.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_LoneSurrogate_ResolvesAsTheReplacementCharacter()
    {
        // Arrange: a chain whose face covers U+FFFD only
        var replacement = SelectionTestFonts.Face("Replacement", name: "replacement.ttf", codePoints: [0xFFFD]);
        var chain = FontFallbackChain.Empty.Append([replacement]);
        const string text = "a\uD800b";

        // Act
        var runs = GlyphFallback.SplitRuns(Primary, text, chain);

        // Assert
        Assert.Equal([("a", "Primary", true), ("\uD800", "Replacement", true), ("b", "Primary", true)], Describe(runs, text));
        AssertWellFormed(runs, text);
    }

    /// <summary>
    ///     Proves that a surrogate pair is one code point that is never split: a character outside the Basic Multilingual
    ///     Plane is resolved as one, and <c>Start</c> and <c>Length</c> count UTF-16 characters.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_SurrogatePairs_AreNeverSplit()
    {
        // Arrange: the real bundled fonts, a primary face that does not cover emoji, and an emoji after and between text
        var chain = BundledChain();
        var primary = LiberationFonts.SansRegular;
        const string text = "ab \U0001F600\U0001F601 cd";

        // Act
        var runs = GlyphFallback.SplitRuns(primary, text, chain);

        // Assert: the two emoji (four UTF-16 characters) are one run of Noto Emoji, and the space after it stays with it
        Assert.Equal(
            [("ab ", "Liberation Sans", true), ("\U0001F600\U0001F601 ", "Noto Emoji", true), ("cd", "Liberation Sans", true)],
            Describe(runs, text));
        Assert.Equal((3, 5), (runs[1].Start, runs[1].Length));
        AssertWellFormed(runs, text);
    }

    /// <summary>
    ///     Proves that an emoji after a text is a run of its own, that a zero width joiner sequence of emoji is one run,
    ///     and that a variation selector stays with its emoji.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_EmojiAfterText_AndJoinerSequences_FormRuns()
    {
        // Arrange: the real bundled fonts
        var chain = BundledChain();
        var primary = LiberationFonts.SansBold;
        const string text = "Status \U0001F600";
        const string sequence = "x\U0001F468\u200D\U0001F469\uFE0F y";

        // Act
        var runs = GlyphFallback.SplitRuns(primary, text, chain);
        var joined = GlyphFallback.SplitRuns(primary, sequence, chain);

        // Assert: the emoji is a run of Noto Emoji after the text, and the sequence is one run with the joiner and selector
        Assert.Equal([("Status ", "Liberation Sans", true), ("\U0001F600", "Noto Emoji", true)], Describe(runs, text));
        Assert.Equal(
            [("x", "Liberation Sans", true), ("\U0001F468\u200D\U0001F469\uFE0F ", "Noto Emoji", true), ("y", "Liberation Sans", true)],
            Describe(joined, sequence));
        AssertWellFormed(runs, text);
        AssertWellFormed(joined, sequence);
    }

    /// <summary>
    ///     Proves the example of a status text with symbols and a CJK character over the real bundled fonts: the check
    ///     mark, the cross mark, and the warning sign come from the fonts of the chain, and the CJK character is not covered.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_SymbolsAndCjkOverBundledFonts_UseTheFontsOfTheChain()
    {
        // Arrange
        var chain = BundledChain();
        const string text = "Status \u2713 \u274C \u26A0 \u2211 \u4E2D end";

        // Act
        var runs = GlyphFallback.SplitRuns(LiberationFonts.SansBold, text, chain);

        // Assert
        Assert.Equal(
            [
                ("Status ", "Liberation Sans", true), ("\u2713 ", "Noto Sans Math", true), ("\u274C ", "Noto Emoji", true),
                ("\u26A0 ", "Noto Sans Symbols 2", true), ("\u2211 ", "Liberation Sans", true),
                ("\u4E2D ", "Liberation Sans", false), ("end", "Liberation Sans", true),
            ],
            Describe(runs, text));
        AssertWellFormed(runs, text);
    }

    /// <summary>
    ///     Proves that the faces of the runs are compared by <see cref="FontFace.Equals(FontFace)"/>: the runs of a text
    ///     for a primary face and for an equal copy of it are equal, and a cache keyed by the face has one entry for each
    ///     face of the runs.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_FacesOfEqualPrimaries_AreEqualAndKeyACache()
    {
        // Arrange: a primary face and a copy of it made from the same bytes
        var content = SelectionTestFonts.Font("Primary", codePoints: ['a', 'b', ' ']);
        var first = FontFace.FromBytes(content, "primary.ttf");
        var copy = FontFace.FromBytes((byte[])content.Clone(), "copy.ttf");
        const string text = "ab A ab \u221D";

        // Act
        var firstRuns = GlyphFallback.SplitRuns(first, text, Chain);
        var copyRuns = GlyphFallback.SplitRuns(copy, text, Chain);
        var cache = new Dictionary<FontFace, int>();
        foreach (var run in firstRuns.Concat(copyRuns))
        {
            cache[run.Face] = cache.GetValueOrDefault(run.Face) + 1;
        }

        // Assert: the runs are equal, and the cache holds the primary face once and each fallback face once
        Assert.Equal(firstRuns, copyRuns);
        Assert.NotSame(first, copy);
        Assert.Equal(3, cache.Count);
        Assert.Equal(4, cache[first]);
    }

    /// <summary>
    ///     Proves that an empty text gives an empty list, and that a null argument is refused.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_EmptyTextAndNullArguments_GiveEmptyListAndExceptions()
    {
        // Arrange / Act / Assert
        Assert.Empty(GlyphFallback.SplitRuns(Primary, string.Empty, Chain));
        Assert.Throws<ArgumentNullException>("primary", () => GlyphFallback.SplitRuns(null!, "a", Chain));
        Assert.Throws<ArgumentNullException>("text", () => GlyphFallback.SplitRuns(Primary, null!, Chain));
        Assert.Throws<ArgumentNullException>("chain", () => GlyphFallback.SplitRuns(Primary, "a", null!));
    }

    /// <summary>
    ///     Proves that no text makes the split throw and that the result is well formed for every character of the Basic
    ///     Multilingual Plane (including every surrogate, in every combination that a text can hold) and for
    ///     the characters outside it.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_EveryCharacter_NeverThrowsAndIsWellFormed()
    {
        // Arrange: every UTF-16 code unit in order, then a reversed text (low surrogates before high ones), then astral characters
        var every = new string(Enumerable.Range(0, 0x10000).Select(value => (char)value).ToArray());
        var reversed = new string(every.Reverse().ToArray());
        var astral = string.Concat(Enumerable.Range(0x1F000, 0x600).Select(char.ConvertFromUtf32));

        foreach (var text in new[] { every, reversed, astral, "\uD83D", "\uDE00", "\uD83D\uDE00\uDE00", "\uD83D\uD83D\uDE00" })
        {
            // Act
            var runs = GlyphFallback.SplitRuns(Primary, text, Chain);

            // Assert
            AssertWellFormed(runs, text);
        }
    }

    /// <summary>
    ///     Builds the chain of the real bundled fonts.
    /// </summary>
    /// <returns>The standard chain of the five font packages.</returns>
    private static FontFallbackChain BundledChain() =>
        FontFallbackChain.CreateStandard(
            LiberationFonts.Collection,
            NotoSansFonts.Collection,
            NotoMathFonts.Collection,
            NotoSymbolsFonts.Collection,
            NotoEmojiFonts.Collection);
}
