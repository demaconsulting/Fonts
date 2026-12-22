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
    ///     Proves that white space the primary face maps belongs to the primary face (and not to the previous run), and
    ///     that white space the primary face lacks (a tab and a line break here) follows the previous run, whatever its face.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_WhiteSpace_BelongsToThePrimaryFaceWhenItCoversIt()
    {
        // Arrange: a space after a character of another face (which the primary face covers), a tab and a line break
        // (which it lacks), and the next character after each
        const string text = "A b\tA\nb";

        // Act
        var runs = GlyphFallback.SplitRuns(Primary, text, Chain);

        // Assert: the space opens the primary run, the tab and the line break follow the run before them
        Assert.Equal(
            [("A", "Liberation Sans", true), (" b\t", "Primary", true), ("A\n", "Liberation Sans", true), ("b", "Primary", true)],
            Describe(runs, text));
        AssertWellFormed(runs, text);
    }

    /// <summary>
    ///     Proves that a space between and after fallback glyphs goes to the primary face when the primary face covers it:
    ///     a cross mark that is followed by a space and a letter, a text with a symbol between two spaces, and a symbol
    ///     between two symbols of the same face.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_SpaceAroundFallbackGlyphs_GoesToThePrimaryFace()
    {
        // Arrange / Act
        var cross = GlyphFallback.SplitRuns(Primary, "\u274C b", Chain);
        var between = GlyphFallback.SplitRuns(Primary, "a \u274C b", Chain);
        var checks = GlyphFallback.SplitRuns(Primary, "\u2713 \u2713", Chain);
        var trailing = GlyphFallback.SplitRuns(Primary, "\u274C ", Chain);

        // Assert
        Assert.Equal([("\u274C", "Noto Emoji", true), (" b", "Primary", true)], Describe(cross, "\u274C b"));
        Assert.Equal(
            [("a ", "Primary", true), ("\u274C", "Noto Emoji", true), (" b", "Primary", true)],
            Describe(between, "a \u274C b"));
        Assert.Equal(
            [("\u2713", "Noto Sans Math", true), (" ", "Primary", true), ("\u2713", "Noto Sans Math", true)],
            Describe(checks, "\u2713 \u2713"));
        Assert.Equal([("\u274C", "Noto Emoji", true), (" ", "Primary", true)], Describe(trailing, "\u274C "));
    }

    /// <summary>
    ///     Proves that white space the primary face does not map follows the previous run with its coverage flag
    ///     unchanged, over a primary face that has no space, and that the other kinds of white space (a tab, the
    ///     no-break space, the em space) follow the same rule: the primary face when it maps them, else the previous run.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_WhiteSpaceThePrimaryLacks_FollowsThePreviousRun()
    {
        // Arrange: a primary face without a space, and one that maps the no-break space and the em space only
        var noSpace = SelectionTestFonts.Face("NoSpace", name: "nospace.ttf", codePoints: ['a', 'b']);
        var wide = SelectionTestFonts.Face("Wide", name: "wide.ttf", codePoints: ['a', 0x00A0, 0x2003]);
        const string text = "a \u274C \u4E2D \tb";
        const string spaces = "a \u00A0\u2003\tA\u00A0\u2003\t";

        // Act
        var runs = GlyphFallback.SplitRuns(noSpace, text, Chain);
        var wideRuns = GlyphFallback.SplitRuns(wide, spaces, Chain);

        // Assert: the white space that the primary face lacks follows the run before it, also an uncovered run, and does
        // not change the flag; the no-break space and the em space that the second primary face maps are its own runs
        Assert.Equal(
            [("a ", "NoSpace", true), ("\u274C ", "Noto Emoji", true), ("\u4E2D \t", "NoSpace", false), ("b", "NoSpace", true)],
            Describe(runs, text));
        Assert.Equal(
            [("a \u00A0\u2003\t", "Wide", true), ("A", "Liberation Sans", true), ("\u00A0\u2003\t", "Wide", true)],
            Describe(wideRuns, spaces));
        AssertWellFormed(runs, text);
        AssertWellFormed(wideRuns, spaces);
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
    ///     Proves the white space at the start and at the end of a text, and a text of white space only: white space the
    ///     primary face maps is a covered run of the primary face; white space it lacks, with no run before it, starts an
    ///     uncovered run of the primary face and is followed by the later white space.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_LeadingTrailingAndOnlyWhiteSpace_UsesThePrimaryFace()
    {
        // Arrange
        var noSpace = SelectionTestFonts.Face("NoSpace", name: "nospace.ttf", codePoints: ['a', 'b']);

        // Act
        var leading = GlyphFallback.SplitRuns(Primary, " \u274C", Chain);
        var trailing = GlyphFallback.SplitRuns(Primary, "A  ", Chain);
        var only = GlyphFallback.SplitRuns(Primary, "  \t ", Chain);
        var onlyWithoutSpace = GlyphFallback.SplitRuns(noSpace, "  \t ", Chain);
        var leadingWithoutSpace = GlyphFallback.SplitRuns(noSpace, " a", Chain);

        // Assert
        Assert.Equal([(" ", "Primary", true), ("\u274C", "Noto Emoji", true)], Describe(leading, " \u274C"));
        Assert.Equal([("A", "Liberation Sans", true), ("  ", "Primary", true)], Describe(trailing, "A  "));
        Assert.Equal([("  \t ", "Primary", true)], Describe(only, "  \t "));
        Assert.Equal([("  \t ", "NoSpace", false)], Describe(onlyWithoutSpace, "  \t "));
        Assert.Equal([(" ", "NoSpace", false), ("a", "NoSpace", true)], Describe(leadingWithoutSpace, " a"));
    }

    /// <summary>
    ///     Proves that a variation selector stays with the glyph before it, whatever its face: after a cross mark of the
    ///     fallback face, after a character of the first face of the chain (which is not the primary face), and after a
    ///     character of the primary face.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_VariationSelector_StaysWithTheGlyphBefore()
    {
        // Arrange
        const string text = "\u274C\uFE0F A\uFE0F b\uFE0F\U000E0100";

        // Act
        var runs = GlyphFallback.SplitRuns(Primary, text, Chain);

        // Assert: the spaces belong to the primary face and take nothing from the glyph before them
        Assert.Equal(
            [
                ("\u274C\uFE0F", "Noto Emoji", true), (" ", "Primary", true), ("A\uFE0F", "Liberation Sans", true),
                (" b\uFE0F\U000E0100", "Primary", true),
            ],
            Describe(runs, text));
        AssertWellFormed(runs, text);
    }

    /// <summary>
    ///     Proves that a combining mark stays with the fallback glyph before it, also when the primary face covers the
    ///     mark, and that an emoji modifier and the tag characters stay with the glyph before them.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_MarksModifiersAndTags_StayWithTheGlyphBefore()
    {
        // Arrange: a mark after a character of Liberation and after one of Noto Sans Math, a modifier after the cross mark and after
        // a primary character, and a tag sequence after the cross mark
        const string text = "\u2211\u0301\u2713\u0301\u274C\U0001F3FDa\U0001F3FD\u274C\U000E0067\U000E007F";

        // Act
        var runs = GlyphFallback.SplitRuns(Primary, text, Chain);

        // Assert
        Assert.Equal(
            [
                ("\u2211\u0301", "Liberation Sans", true), ("\u2713\u0301", "Noto Sans Math", true),
                ("\u274C\U0001F3FD", "Noto Emoji", true), ("a\U0001F3FD", "Primary", true),
                ("\u274C\U000E0067\U000E007F", "Noto Emoji", true),
            ],
            Describe(runs, text));
        AssertWellFormed(runs, text);
    }

    /// <summary>
    ///     Proves that a character after a zero width joiner is an ordinary code point that is resolved on its own: the
    ///     joiner stays with the glyph before it, and the glyph after it starts a run when its face is another one.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_CharacterAfterAJoiner_IsResolvedOnItsOwn()
    {
        // Arrange: a joiner between two glyphs of different faces, and between two glyphs of the same face
        const string text = "\u274C\u200D\u2713\u2713\u200D\u2713";

        // Act
        var runs = GlyphFallback.SplitRuns(Primary, text, Chain);

        // Assert
        Assert.Equal(
            [("\u274C\u200D", "Noto Emoji", true), ("\u2713\u2713\u200D\u2713", "Noto Sans Math", true)],
            Describe(runs, text));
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

        // Assert: the two emoji (four UTF-16 characters) are one run of Noto Emoji, and the spaces around it belong to the primary face
        Assert.Equal(
            [("ab ", "Liberation Sans", true), ("\U0001F600\U0001F601", "Noto Emoji", true), (" cd", "Liberation Sans", true)],
            Describe(runs, text));
        Assert.Equal((3, 4), (runs[1].Start, runs[1].Length));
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
            [("x", "Liberation Sans", true), ("\U0001F468\u200D\U0001F469\uFE0F", "Noto Emoji", true), (" y", "Liberation Sans", true)],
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
                ("Status ", "Liberation Sans", true), ("\u2713", "Noto Sans Math", true), (" ", "Liberation Sans", true),
                ("\u274C", "Noto Emoji", true), (" ", "Liberation Sans", true), ("\u26A0", "Noto Sans Symbols 2", true),
                (" \u2211 ", "Liberation Sans", true), ("\u4E2D", "Liberation Sans", false), (" end", "Liberation Sans", true),
            ],
            Describe(runs, text));
        AssertWellFormed(runs, text);
    }

    /// <summary>
    ///     Proves over the real bundled fonts that the space after a fallback glyph belongs to the primary face and is not
    ///     measured with the space of the fallback font, and that emoji sequences (a zero width joiner sequence of a
    ///     family, and a cross mark with the emoji variation selector) stay in one run of the face of their first glyph,
    ///     while a sequence whose last glyph another face of the chain covers first is split at the joiner.
    /// </summary>
    [Fact]
    public void GlyphFallback_SplitRuns_BundledFonts_SpaceBelongsToThePrimaryAndEmojiSequencesStayTogether()
    {
        // Arrange
        var chain = BundledChain();
        var primary = LiberationFonts.SansRegular;
        const string cross = "\u274C ";
        const string around = "a \u274C b";
        const string person = "\U0001F469\u200D\U0001F4BB";
        const string family = "\U0001F468\u200D\U0001F469\u200D\U0001F467";
        const string variation = "\u274C\uFE0F";
        const string latinWithVariation = "a\uFE0F";

        // Act
        var crossRuns = GlyphFallback.SplitRuns(primary, cross, chain);
        var aroundRuns = GlyphFallback.SplitRuns(primary, around, chain);
        var personRuns = GlyphFallback.SplitRuns(primary, person, chain);
        var familyRuns = GlyphFallback.SplitRuns(primary, family, chain);
        var variationRuns = GlyphFallback.SplitRuns(primary, variation, chain);
        var latinRuns = GlyphFallback.SplitRuns(primary, latinWithVariation, chain);

        // Assert
        Assert.Equal([("\u274C", "Noto Emoji", true), (" ", "Liberation Sans", true)], Describe(crossRuns, cross));
        Assert.Equal(
            [("a ", "Liberation Sans", true), ("\u274C", "Noto Emoji", true), (" b", "Liberation Sans", true)],
            Describe(aroundRuns, around));
        // The laptop is covered by Noto Sans Symbols 2, which comes before Noto Emoji in the chain: the glyph after the joiner is
        // resolved on its own, so the sequence splits there (sequence-aware shaping is the job of the consumer)
        Assert.Equal([("\U0001F469\u200D", "Noto Emoji", true), ("\U0001F4BB", "Noto Sans Symbols 2", true)], Describe(personRuns, person));
        Assert.Equal([(family, "Noto Emoji", true)], Describe(familyRuns, family));
        Assert.Equal([(variation, "Noto Emoji", true)], Describe(variationRuns, variation));
        Assert.Equal([(latinWithVariation, "Liberation Sans", true)], Describe(latinRuns, latinWithVariation));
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
