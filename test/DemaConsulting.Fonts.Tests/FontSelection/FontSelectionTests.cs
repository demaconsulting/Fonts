namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Subsystem tests of the FontSelection subsystem: the family-list parser, the fallback chain, the glyph fallback, and
///     the resolver working together on synthetic fonts, without any third-party font file and without depending on the
///     fonts that are installed on the machine that runs the tests.
/// </summary>
public class FontSelectionTests
{
    /// <summary>
    ///     Validates the flow of a renderer: a family list is resolved to a primary face, and every character of a text is
    ///     then resolved to the face that draws it, with the characters that no face covers reported.
    /// </summary>
    [Fact]
    public void FontSelection_ResolveThenFallback_TextIsDrawnWithTheFirstCoveringFace()
    {
        // Arrange
        var chain = SelectionTestFonts.StandardChain();
        var resolver = new FontResolver(chain, new FontResolverOptions { MapCommonAliasesToBundled = true });
        const string Text = "a \u221D \u2717 \u274C \u4E2D";

        // Act
        var primary = resolver.Resolve("\"Helvetica Neue\", Arial, sans-serif", false, false, out var failure);
        var faces = Text
            .Where(character => GlyphFallback.NeedsGlyph(character))
            .Select(character => GlyphFallback.Resolve(primary.Face, character, chain))
            .ToList();
        var missing = GlyphFallback.FindMissing(primary.Face, Text, chain);

        // Assert
        Assert.Null(failure);
        Assert.Equal("Liberation Sans", primary.Family);
        Assert.Equal(
            ["Liberation Sans", "Noto Sans Math", "Noto Sans Symbols 2", "Noto Emoji", "Liberation Sans"],
            faces.Select(resolution => resolution.Face.Family));
        Assert.Equal([true, true, true, true, false], faces.Select(resolution => resolution.IsCovered));
        Assert.Equal([0x4E2D], missing);
    }

    /// <summary>
    ///     Validates that faces appended to the chain extend the fallback after the standard stages and leave the standard
    ///     result alone: a character that only a brand font covers is found there, and a character that a standard stage
    ///     covers still resolves to the standard stage.
    /// </summary>
    [Fact]
    public void FontSelection_AppendedFace_ExtendsTheFallbackAfterTheStandardStages()
    {
        // Arrange: a brand face read from a file that covers U+4E2D and U+221D
        using var directory = new TempFontDirectory();
        var path = directory.Write(SelectionTestFonts.Font("Brand CJK", codePoints: [0x4E2D, 0x221D]), "brand.ttf");
        var standard = SelectionTestFonts.StandardChain();
        var extended = standard.Append([FontFace.FromFile(path)]);
        var primary = standard.FindDefault(false, false, false, false)!;

        // Act
        var cjk = GlyphFallback.Resolve(primary, 0x4E2D, extended);
        var math = GlyphFallback.Resolve(primary, 0x221D, extended);
        var unextended = GlyphFallback.Resolve(primary, 0x4E2D, standard);

        // Assert
        Assert.Equal(("Brand CJK", true), (cjk.Face.Family, cjk.IsCovered));
        Assert.Equal("Noto Sans Math", math.Face.Family);
        Assert.False(unextended.IsCovered);
        Assert.Equal(6, standard.StageCount);
    }

    /// <summary>
    ///     Validates that a resolver over a directory of fonts and a chain that appends the same faces agree on what the
    ///     directory holds, and that the opt-in is explicit: system fonts are consulted only through the option.
    /// </summary>
    [Fact]
    public void FontSelection_DirectoryFonts_AreUsedByTheResolverAndTheChainAlike()
    {
        // Arrange
        using var directory = new TempFontDirectory();
        directory.Write(SelectionTestFonts.Font("Brand Sans", codePoints: [0x41]), "BrandSans.ttf");
        var chain = SelectionTestFonts.StandardChain();
        var scanned = FontDirectoryScanner.Scan([directory.Path], cancellationToken: TestContext.Current.CancellationToken);
        var resolver = new FontResolver(chain, new FontResolverOptions { AdditionalDirectories = [directory.Path] });

        // Act
        var resolved = resolver.Resolve("Brand Sans, sans-serif", false, false, out var failure);
        var appended = chain.Append(scanned);

        // Assert
        Assert.Null(failure);
        Assert.Equal((FontSource.AdditionalDirectory, "Brand Sans"), (resolved.Source, resolved.Family));
        Assert.Equal(7, appended.StageCount);
        Assert.Equal("Brand Sans", appended.Faces[appended.Faces.Count - 1].Family);
        Assert.Equal(resolved.Face.FilePath, scanned[0].FilePath);
    }

    /// <summary>
    ///     Validates that a hostile family list never makes the resolver throw and always yields the default face.
    /// </summary>
    [Fact]
    public void FontSelection_HostileFamilyList_ResolvesToTheDefault()
    {
        // Arrange
        var chain = SelectionTestFonts.StandardChain();
        var resolver = new FontResolver(chain);
        var lists = new[] { "\\", "'unterminated", "a\\\nb, serif", new string('\\', 1000), "\"\\110000\"", "\uD800, \uDC00" };

        // Act / Assert
        foreach (var list in lists)
        {
            var resolved = resolver.Resolve(list, false, false, out _);
            Assert.True(resolved.Source == FontSource.Bundled, list);
        }
    }
}
