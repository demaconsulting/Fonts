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
    ///     Validates that the weight that a family list resolves to decides the fallback face for a character that the
    ///     primary face lacks: a light primary gets the light face of a wide-coverage family, an extra bold primary the
    ///     extra bold one.
    /// </summary>
    [Fact]
    public void FontSelection_ResolveWeightThenFallback_TheFallbackFaceHasTheNearestWeight()
    {
        // Arrange: a theme family of a light and an extra bold face that cover only "a"; a chain that appends a family of
        // the weights 300, 400, and 800 that cover U+4E2D
        var themeLight = SelectionTestFonts.Face("Original", name: "theme-300.ttf", codePoints: [0x61]).WithFamily("Theme").WithStyle(300, false);
        var themeHeavy = SelectionTestFonts.Face("Original", name: "theme-800.ttf", codePoints: [0x61, 0x62]).WithFamily("Theme").WithStyle(800, false);
        var wide = new[]
        {
            SelectionTestFonts.Face("Wide", name: "wide-300.ttf", codePoints: [0x4E2D, 0x61]).WithStyle(300, false),
            SelectionTestFonts.Face("Wide", name: "wide-400.ttf", codePoints: [0x4E2D, 0x62]),
            SelectionTestFonts.Face("Wide", name: "wide-800.ttf", codePoints: [0x4E2D, 0x63]).WithStyle(800, false),
        };
        var chain = SelectionTestFonts.StandardChain().Append(wide);
        var resolver = new FontResolver(chain, new FontResolverOptions { AdditionalFaces = [themeLight, themeHeavy] });

        // Act: resolve the theme family in three weights, and ask the chain for the character that the theme lacks
        var light = resolver.Resolve("Theme", 300, false, out _);
        var heavy = resolver.Resolve("Theme", 900, false, out _);
        var lightFallback = GlyphFallback.Resolve(light.Face, 0x4E2D, chain);
        var heavyFallback = GlyphFallback.Resolve(heavy.Face, 0x4E2D, chain);

        // Assert: the theme faces have the nearest weights, and the fallback follows the weight of the primary face
        Assert.Multiple(
            () => Assert.Equal(300, light.Weight),
            () => Assert.Equal(800, heavy.Weight),
            () => Assert.Equal(("Wide", 300, true), (lightFallback.Face.Family, lightFallback.Face.Weight, lightFallback.IsCovered)),
            () => Assert.Equal(("Wide", 800, true), (heavyFallback.Face.Family, heavyFallback.Face.Weight, heavyFallback.IsCovered)));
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
    ///     Validates that named faces of the caller are found by their family name without becoming the default: a theme
    ///     font is resolved by name, the keywords and the default stay with the chain, and the characters that the theme
    ///     font lacks are drawn by the chain.
    /// </summary>
    [Fact]
    public void FontSelection_NamedFaces_AreFoundByNameAndNeverTheDefault()
    {
        // Arrange: a theme face under the alias "Brand" that covers U+4E2D and the letter a
        var chain = SelectionTestFonts.StandardChain();
        var brand = SelectionTestFonts.Face("Brand Sans Pro", name: "Brand-Regular.ttf", codePoints: [0x4E2D, 'a']).WithFamily("Brand");
        var resolver = new FontResolver(chain, new FontResolverOptions { AdditionalFaces = [brand] });

        // Act
        var named = resolver.Resolve("Brand, serif", false, false, out var failure);
        var serif = resolver.Resolve("serif", false, false, out _);
        var nothing = resolver.Resolve(string.Empty, false, false, out _);
        var cjk = GlyphFallback.Resolve(named.Face, 0x4E2D, chain);
        var math = GlyphFallback.Resolve(named.Face, 0x221D, chain);

        // Assert
        Assert.Null(failure);
        Assert.Equal((FontSource.AdditionalFace, "Brand"), (named.Source, named.Family));
        Assert.Same(chain.FindDefault(true, false, false, false), serif.Face);
        Assert.Same(chain.FindDefault(false, false, false, false), nothing.Face);
        Assert.Equal((brand, true), (cjk.Face, cjk.IsCovered));
        Assert.Equal("Noto Sans Math", math.Face.Family);
    }

    /// <summary>
    ///     Validates that the explicit faces of the caller win over the common-alias map when the aliases are on: a face
    ///     of the additional faces and a face of the chain that have the name of an alias are found, the other aliases
    ///     and the generic keywords are not affected.
    /// </summary>
    [Fact]
    public void FontSelection_AliasMap_ExplicitFacesWinOverTheAliases()
    {
        // Arrange: a Segoe UI among the additional faces, a Verdana appended to the chain
        var chain = SelectionTestFonts.StandardChain();
        var segoe = SelectionTestFonts.Face("Segoe UI", name: "segoe-ui.ttf", codePoints: ['x']);
        var verdana = SelectionTestFonts.Face("Verdana", name: "verdana.ttf", codePoints: ['x']);
        var resolver = new FontResolver(
            chain.Append([verdana]),
            new FontResolverOptions { AdditionalFaces = [segoe], MapCommonAliasesToBundled = true });

        // Act
        var additional = resolver.Resolve("Segoe UI, Arial", false, false, out _);
        var fromChain = resolver.Resolve("Verdana, Arial", false, false, out _);
        var alias = resolver.Resolve("Arial", false, false, out _);
        var keyword = resolver.Resolve("serif", false, false, out _);

        // Assert
        Assert.Equal((segoe, FontSource.AdditionalFace), (additional.Face, additional.Source));
        Assert.Equal((verdana, FontSource.Bundled), (fromChain.Face, fromChain.Source));
        Assert.Equal("Liberation Sans", alias.Family);
        Assert.Equal("Liberation Serif", keyword.Family);
    }

    /// <summary>
    ///     Validates that a text is split into runs of one face over the resolved primary face and the chain: the runs
    ///     follow the resolution of each character, keep white space that the primary face lacks and marks with the previous
    ///     run, and report the character that no face covers.
    /// </summary>
    [Fact]
    public void FontSelection_SplitRuns_TextIsSplitByTheFacesOfTheChain()
    {
        // Arrange
        var chain = SelectionTestFonts.StandardChain();
        var resolver = new FontResolver(chain, new FontResolverOptions { MapCommonAliasesToBundled = true });
        var primary = resolver.Resolve("Arial", false, false, out _).Face;
        const string Text = "a \u221D\u0301 \u2717 \u274C \u4E2D";

        // Act
        var runs = GlyphFallback.SplitRuns(primary, Text, chain);

        // Assert
        Assert.Equal(
            [
                ("a ", "Liberation Sans", true), ("\u221D\u0301 ", "Noto Sans Math", true), ("\u2717 ", "Noto Sans Symbols 2", true),
                ("\u274C ", "Noto Emoji", true), ("\u4E2D", "Liberation Sans", false),
            ],
            runs.Select(run => (Text.Substring(run.Start, run.Length), run.Face.Family, run.IsCovered)));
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

    /// <summary>
    ///     Validates at subsystem level that the resolver keeps its memory bounded when it resolves hostile family lists
    ///     (the cache holds at most the configured number of requests, a huge list is not kept) and that the answers do not
    ///     depend on the cache.
    /// </summary>
    [Fact]
    public void FontSelection_HostileFamilyLists_KeepTheRequestCacheBoundedAndTheResultsTheSame()
    {
        // Arrange: a resolver with a cache of 32 requests and one without a cache
        var chain = SelectionTestFonts.StandardChain();
        var cached = new FontResolver(chain, new FontResolverOptions { MaxCachedRequests = 32 });
        var uncached = new FontResolver(chain, new FontResolverOptions { MaxCachedRequests = 0 });
        var lists = Enumerable.Range(0, 500)
            .Select(index => index % 3 == 0 ? $"'unterminated {index}" : $"Name {index}, \\{index}, serif")
            .Append(new string('a', 100_000))
            .ToArray();

        // Act / Assert: every answer equals the uncached answer, and the cache stays within its bound
        foreach (var list in lists)
        {
            var expected = uncached.Resolve(list, true, false, out var expectedFailure);
            var actual = cached.Resolve(list, true, false, out var actualFailure);

            Assert.Equal(expected, actual);
            Assert.Equal(expectedFailure, actualFailure);
            Assert.True(cached.CachedRequestCount <= 32);
        }

        Assert.Equal(32, cached.CachedRequestCount);
        Assert.Equal(0, uncached.CachedRequestCount);
    }
}
