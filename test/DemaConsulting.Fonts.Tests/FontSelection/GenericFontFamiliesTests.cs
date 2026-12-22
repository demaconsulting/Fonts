namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for <see cref="GenericFontFamilies"/>: the classification of a family name as a generic
///     family (CSS keyword or common alias) and the splitting of a CSS <c>font-family</c> list.
/// </summary>
public class GenericFontFamiliesTests
{
    /// <summary>
    ///     Proves that the CSS generic keywords are classified, in any case, with or without the common aliases.
    /// </summary>
    /// <param name="name">The family name.</param>
    /// <param name="serif">Whether the serif design is expected.</param>
    /// <param name="fixedPitch">Whether the monospace design is expected.</param>
    [Theory]
    [InlineData("sans-serif", false, false)]
    [InlineData("system-ui", false, false)]
    [InlineData("ui-sans-serif", false, false)]
    [InlineData("cursive", false, false)]
    [InlineData("fantasy", false, false)]
    [InlineData("SANS-SERIF", false, false)]
    [InlineData("serif", true, false)]
    [InlineData("ui-serif", true, false)]
    [InlineData("Serif", true, false)]
    [InlineData("monospace", false, true)]
    [InlineData("ui-monospace", false, true)]
    [InlineData("MONOSPACE", false, true)]
    public void GenericFontFamilies_TryClassify_Keywords_AreClassifiedWithAndWithoutAliases(string name, bool serif, bool fixedPitch)
    {
        // Arrange: the name, with and without the common aliases
        foreach (var includeAliases in new[] { false, true })
        {
            // Act: classify the keyword
            var recognized = GenericFontFamilies.TryClassify(name, includeAliases, out var isSerif, out var isFixedPitch);

            // Assert: the keyword is recognized with the expected design
            Assert.True(recognized);
            Assert.Equal((serif, fixedPitch), (isSerif, isFixedPitch));
        }
    }

    /// <summary>
    ///     Proves that the common aliases (including the bundled Liberation family names) are classified only when
    ///     asked for, and that any other name, and a null or empty name, is not classified.
    /// </summary>
    /// <param name="name">The family name.</param>
    /// <param name="serif">Whether the serif design is expected.</param>
    /// <param name="fixedPitch">Whether the monospace design is expected.</param>
    [Theory]
    [InlineData("Arial", false, false)]
    [InlineData("helvetica neue", false, false)]
    [InlineData("Segoe UI", false, false)]
    [InlineData("Liberation Sans", false, false)]
    [InlineData("Times New Roman", true, false)]
    [InlineData("GEORGIA", true, false)]
    [InlineData("Liberation Serif", true, false)]
    [InlineData("Courier New", false, true)]
    [InlineData("Consolas", false, true)]
    [InlineData("Liberation Mono", false, true)]
    public void GenericFontFamilies_TryClassify_Aliases_AreClassifiedOnlyWhenRequested(string name, bool serif, bool fixedPitch)
    {
        // Arrange: the name, classified without and with the common aliases
        // Act: classify the name both ways
        var without = GenericFontFamilies.TryClassify(name, includeCommonAliases: false, out var withoutSerif, out var withoutFixed);
        var with = GenericFontFamilies.TryClassify(name, includeCommonAliases: true, out var withSerif, out var withFixed);

        // Assert: the name is recognized only when the aliases are included
        Assert.False(without);
        Assert.False(withoutSerif || withoutFixed);
        Assert.True(with);
        Assert.Equal((serif, fixedPitch), (withSerif, withFixed));
    }

    /// <summary>
    ///     Proves that the serif and monospace families that this library adds to the alias table of CanvasNet (so that
    ///     they do not fall back to the sans-serif design) are classified with the alias option only, in any case.
    /// </summary>
    /// <param name="name">The family name.</param>
    /// <param name="serif">Whether the serif design is expected.</param>
    /// <param name="fixedPitch">Whether the monospace design is expected.</param>
    [Theory]
    [InlineData("noto serif", true, false)]
    [InlineData("Noto Serif", true, false)]
    [InlineData("dejavu serif", true, false)]
    [InlineData("DejaVu Serif", true, false)]
    [InlineData("Constantia", true, false)]
    [InlineData("Baskerville", true, false)]
    [InlineData("Charter", true, false)]
    [InlineData("Source Serif Pro", true, false)]
    [InlineData("Droid Serif", true, false)]
    [InlineData("Hoefler Text", true, false)]
    [InlineData("Didot", true, false)]
    [InlineData("Century Schoolbook", true, false)]
    [InlineData("Bookman Old Style", true, false)]
    [InlineData("noto sans mono", false, true)]
    [InlineData("Noto Sans Mono", false, true)]
    [InlineData("noto mono", false, true)]
    [InlineData("Noto Mono", false, true)]
    [InlineData("Source Code Pro", false, true)]
    [InlineData("Fira Code", false, true)]
    [InlineData("Fira Mono", false, true)]
    [InlineData("Cascadia Code", false, true)]
    [InlineData("Cascadia Mono", false, true)]
    [InlineData("JetBrains Mono", false, true)]
    [InlineData("Roboto Mono", false, true)]
    [InlineData("Ubuntu Mono", false, true)]
    [InlineData("SF Mono", false, true)]
    [InlineData("Andale Mono", false, true)]
    [InlineData("Lucida Sans Typewriter", false, true)]
    public void GenericFontFamilies_TryClassify_AddedSerifAndMonospaceAliases_AreClassifiedOnlyWhenRequested(string name, bool serif, bool fixedPitch)
    {
        // Arrange: the name, classified without and with the common aliases
        // Act: classify the name both ways
        var without = GenericFontFamilies.TryClassify(name, includeCommonAliases: false, out _, out _);
        var with = GenericFontFamilies.TryClassify(name, includeCommonAliases: true, out var withSerif, out var withFixed);

        // Assert: the name is an alias of the expected design
        Assert.False(without);
        Assert.True(with);
        Assert.Equal((serif, fixedPitch), (withSerif, withFixed));
    }

    /// <summary>
    ///     Proves that <c>Noto Sans</c> is not an alias, so that a resolver finds the real bundled Noto Sans by name.
    /// </summary>
    [Fact]
    public void GenericFontFamilies_TryClassify_NotoSans_IsNotAnAlias()
    {
        // Arrange: the family names of the bundled Noto fonts
        // Act / Assert: none of the Noto Sans names is an alias (only the serif and monospace families are)
        foreach (var name in new[] { "Noto Sans", "noto sans", "Noto Sans Math", "Noto Sans Symbols", "Noto Emoji" })
        {
            Assert.False(GenericFontFamilies.TryClassify(name, includeCommonAliases: true, out _, out _), name);
        }
    }

    /// <summary>
    ///     Proves that an unknown, null, empty or padded name is not classified (nothing is trimmed or folded).
    /// </summary>
    /// <param name="name">The family name.</param>
    [Theory]
    [InlineData("No Such Family")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData(" serif")]
    [InlineData("'serif'")]
    public void GenericFontFamilies_TryClassify_OtherNames_AreNotClassified(string? name)
    {
        // Arrange: the name, taken from the theory data
        // Act: classify the name
        var recognized = GenericFontFamilies.TryClassify(name, includeCommonAliases: true, out var serif, out var fixedPitch);

        // Assert: nothing is recognized
        Assert.False(recognized);
        Assert.False(serif);
        Assert.False(fixedPitch);
    }

    /// <summary>
    ///     Proves that a family list is split at commas outside quotes, with the quotes and the surrounding white
    ///     space dropped and empty names omitted.
    /// </summary>
    [Fact]
    public void GenericFontFamilies_SplitFamilyList_HonorsQuotesAndDropsEmptyNames()
    {
        // Arrange: family lists with quotes, padding, and empty names
        // Act / Assert: the list is split at commas outside quotes, with the quotes and padding dropped
        Assert.Equal(["Helvetica Neue", "Arial", "sans-serif"], GenericFontFamilies.SplitFamilyList("\"Helvetica Neue\", Arial ,  sans-serif"));
        Assert.Equal(["A, B", "serif"], GenericFontFamilies.SplitFamilyList("'A, B', serif"));
        Assert.Equal(["Times New Roman"], GenericFontFamilies.SplitFamilyList("  Times New Roman  "));
        Assert.Equal(["a", "b"], GenericFontFamilies.SplitFamilyList("a,,b,"));
        Assert.Equal(["It's"], GenericFontFamilies.SplitFamilyList("\"It's\""));
        Assert.Empty(GenericFontFamilies.SplitFamilyList(" , ,"));
        Assert.Empty(GenericFontFamilies.SplitFamilyList(""));
        Assert.Empty(GenericFontFamilies.SplitFamilyList("   "));
        Assert.Empty(GenericFontFamilies.SplitFamilyList(null));
    }

    /// <summary>
    ///     Proves CSS backslash escapes are decoded: an escaped quote or comma neither ends a string nor splits the
    ///     list, an escaped backslash is a backslash, a hexadecimal escape (with its one optional trailing white-space
    ///     character) is that code point, an invalid code point becomes U+FFFD, and a trailing lone backslash is dropped.
    /// </summary>
    [Fact]
    public void GenericFontFamilies_SplitFamilyList_HonorsBackslashEscapes()
    {
        // Arrange: family lists with backslash escapes
        // Act / Assert: each escape is decoded as CSS defines it
        Assert.Equal(["Say \"hi\"", "serif"], GenericFontFamilies.SplitFamilyList("\"Say \\\"hi\\\"\", serif"));
        Assert.Equal(["It's"], GenericFontFamilies.SplitFamilyList("'It\\'s'"));
        Assert.Equal(["Acme, Sans", "serif"], GenericFontFamilies.SplitFamilyList("Acme\\, Sans, serif"));
        Assert.Equal(["a\\b"], GenericFontFamilies.SplitFamilyList("\"a\\\\b\""));
        Assert.Equal(["Acme"], GenericFontFamilies.SplitFamilyList("\\41 cme"));
        Assert.Equal(["Acme"], GenericFontFamilies.SplitFamilyList("\\000041cme"));
        Assert.Equal(["A\u00E9"], GenericFontFamilies.SplitFamilyList("\"A\\e9\""));
        Assert.Equal(["\uFFFD"], GenericFontFamilies.SplitFamilyList("\\110000"));
        Assert.Equal(["abc"], GenericFontFamilies.SplitFamilyList("abc\\"));
    }

    /// <summary>
    ///     Proves a backslash before a newline (line feed, carriage return, form feed or CR LF) is a line
    ///     continuation inside a quoted string - it contributes nothing - and an invalid escape outside one, which
    ///     makes the whole list empty; and that the white space a hexadecimal escape consumes is CSS white space
    ///     (CR LF as one unit), not a no-break space.
    /// </summary>
    [Fact]
    public void GenericFontFamilies_SplitFamilyList_HandlesBackslashNewline()
    {
        // Arrange: family lists with a backslash before a newline
        // Act / Assert: line continuation inside strings: every newline form joins the lines, CR LF as one
        Assert.Equal(["FooBar"], GenericFontFamilies.SplitFamilyList("\"Foo\\\nBar\""));
        Assert.Equal(["FooBar"], GenericFontFamilies.SplitFamilyList("\"Foo\\\rBar\""));
        Assert.Equal(["FooBar"], GenericFontFamilies.SplitFamilyList("\"Foo\\\fBar\""));
        Assert.Equal(["FooBar"], GenericFontFamilies.SplitFamilyList("\"Foo\\\r\nBar\""));
        Assert.Equal(["AB", "serif"], GenericFontFamilies.SplitFamilyList("'A\\\nB', serif"));

        // Not a valid escape in an identifier: the whole list is invalid
        Assert.Empty(GenericFontFamilies.SplitFamilyList("Foo\\\nBar, serif"));
        Assert.Empty(GenericFontFamilies.SplitFamilyList("serif, Foo\\\r\nBar"));

        // A hexadecimal escape consumes one CSS white space (CR LF is one), and nothing else
        Assert.Equal(["Acme"], GenericFontFamilies.SplitFamilyList("\"\\41\r\ncme\""));
        Assert.Equal(["Acme"], GenericFontFamilies.SplitFamilyList("\"\\41\tcme\""));
        Assert.Equal(["A\u00A0cme"], GenericFontFamilies.SplitFamilyList("\"\\41\u00A0cme\""));
        Assert.Equal(["A\u2028cme"], GenericFontFamilies.SplitFamilyList("\"\\41\u2028cme\""));

        // The existing trailing lone backslash behavior is unchanged
        Assert.Equal(["abc"], GenericFontFamilies.SplitFamilyList("abc\\"));
    }

    /// <summary>
    ///     Proves that no text makes the splitter throw: a sweep over the characters that the parser treats specially,
    ///     in every combination of a few lengths, ends with a list and no exception.
    /// </summary>
    [Fact]
    public void GenericFontFamilies_SplitFamilyList_HostileText_NeverThrows()
    {
        // Arrange - the characters that change the parser state, and a few that follow an escape
        var alphabet = new[] { "\\", "\"", "'", ",", " ", "\n", "\r", "\f", "a", "4", "f", "0", "\uD800", "\uFFFF" };

        // Act / Assert - every text of one to four of those characters
        var count = 0;
        foreach (var text in Combinations(alphabet, 4))
        {
            Assert.NotNull(GenericFontFamilies.SplitFamilyList(text));
            GenericFontFamilies.TryClassify(text, includeCommonAliases: true, out _, out _);
            count++;
        }

        Assert.True(count > 40_000);
    }

    /// <summary>
    ///     Builds every text of one up to a number of pieces.
    /// </summary>
    /// <param name="alphabet">The pieces.</param>
    /// <param name="maxLength">The largest number of pieces.</param>
    /// <returns>The texts.</returns>
    private static IEnumerable<string> Combinations(string[] alphabet, int maxLength)
    {
        var current = new List<string> { string.Empty };
        for (var length = 1; length <= maxLength; length++)
        {
            var next = new List<string>();
            foreach (var prefix in current)
            {
                foreach (var piece in alphabet)
                {
                    next.Add(prefix + piece);
                }
            }

            foreach (var text in next)
            {
                yield return text;
            }

            current = next;
        }
    }
}
