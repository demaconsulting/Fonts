using DemaConsulting.Fonts.Liberation;
using DemaConsulting.Fonts.NotoEmoji;
using DemaConsulting.Fonts.NotoMath;
using DemaConsulting.Fonts.NotoSans;
using DemaConsulting.Fonts.NotoSymbols;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     System-level tests of the font selection with the real font packages: the standard fallback chain is built from the
///     collections of all five packages and the characters that decide the order of the chain are resolved to the faces that
///     really cover them. The expectations were verified against the fonts themselves (the character maps of the 17 files);
///     where they differ from what one might expect, the tests say why.
/// </summary>
/// <remarks>
///     The core test project references the font packages only for these tests and for the robustness tests; the unit tests
///     of the library use synthetic fonts.
/// </remarks>
public class FontsFallbackChainTests
{
    /// <summary>
    ///     The collections of the five font packages, in an order that is not the order of the chain.
    /// </summary>
    private static readonly FontCollection[] Collections =
    [
        NotoEmojiFonts.Collection,
        NotoSymbolsFonts.Collection,
        LiberationFonts.Collection,
        NotoMathFonts.Collection,
        NotoSansFonts.Collection,
    ];

    /// <summary>
    ///     Validates that the family names of the five packages are exactly the names of the standard order, so that a
    ///     rename in a font package fails here, and that the chain has one stage for each design family.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_StandardChain_FamilyNamesMatchTheStandardOrder()
    {
        // Act
        var chain = FontFallbackChain.CreateStandard(Collections);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(6, chain.StageCount),
            () => Assert.Equal(17, chain.Faces.Count),
            () => Assert.Equal(FontFallbackChain.StandardFamilyOrder, chain.Faces.Select(face => face.Family).Distinct()),
            () => Assert.Equal(
                ["Liberation Sans", "Liberation Serif", "Liberation Mono", "Noto Sans", "Noto Sans Math", "Noto Sans Symbols", "Noto Sans Symbols 2", "Noto Emoji"],
                FontFallbackChain.StandardFamilyOrder));
    }

    /// <summary>
    ///     Validates that the order in which the collections are passed does not change the chain, and that a package that is
    ///     not referenced is absent from the chain.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_StandardChain_ArgumentOrderAndMissingPackages()
    {
        // Arrange
        var expected = FontFallbackChain.CreateStandard(Collections).Faces;

        // Act
        var reversed = FontFallbackChain.CreateStandard(Enumerable.Reverse(Collections));
        var withoutMath = FontFallbackChain.CreateStandard(Collections.Where(collection => collection != NotoMathFonts.Collection));
        var onlyEmojiAndLiberation = FontFallbackChain.CreateStandard(NotoEmojiFonts.Collection, LiberationFonts.Collection);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(expected, reversed.Faces),
            () => Assert.Equal(5, withoutMath.StageCount),
            () => Assert.DoesNotContain(withoutMath.Faces, face => face.Family == "Noto Sans Math"),
            () => Assert.Equal(2, onlyEmojiAndLiberation.StageCount),
            () => Assert.Equal("Noto Emoji", onlyEmojiAndLiberation.Faces[onlyEmojiAndLiberation.Faces.Count - 1].Family));
    }

    /// <summary>
    ///     Validates which face of the standard chain draws each character that decides the order of the chain, for the
    ///     Liberation Sans Regular primary face. U+2211 is covered by Liberation itself and U+2713 by Noto Sans Math, which
    ///     comes before Noto Sans Symbols 2 (the only Symbols font that covers it), so the characters that reach Math and
    ///     Symbols 2 are U+221D and U+2717.
    /// </summary>
    /// <param name="codePoint">The character.</param>
    /// <param name="family">The family that must draw it.</param>
    [Theory]
    [InlineData(0x0041, "Liberation Sans")]
    [InlineData(0x2211, "Liberation Sans")]
    [InlineData(0x2011, "Noto Sans")]
    [InlineData(0x221D, "Noto Sans Math")]
    [InlineData(0x226B, "Noto Sans Math")]
    [InlineData(0x2713, "Noto Sans Math")]
    [InlineData(0x2160, "Noto Sans Symbols")]
    [InlineData(0x2717, "Noto Sans Symbols 2")]
    [InlineData(0x2603, "Noto Sans Symbols 2")]
    [InlineData(0x274C, "Noto Emoji")]
    [InlineData(0x1F600, "Noto Emoji")]
    public void Fonts_SystemIntegration_GlyphFallback_Character_ResolvesToTheDocumentedFace(int codePoint, string family)
    {
        // Arrange
        var chain = FontFallbackChain.CreateStandard(Collections);

        // Act
        var resolution = GlyphFallback.Resolve(LiberationFonts.SansRegular, codePoint, chain);

        // Assert
        Assert.Multiple(
            () => Assert.True(resolution.IsCovered, $"U+{codePoint:X4} is not covered"),
            () => Assert.Equal(family, resolution.Face.Family),
            () => Assert.True(resolution.Face.Covers(codePoint)));
    }

    /// <summary>
    ///     Validates the coverage of the 17 real fonts for the characters of the acceptance table: which families cover
    ///     each one, in chain order. This is the evidence for the order of the chain: where several families cover a
    ///     character, the earliest stage draws it.
    /// </summary>
    /// <param name="codePoint">The character.</param>
    /// <param name="families">The families that cover the character, as one comma separated text in chain order.</param>
    [Theory]
    [InlineData(0x0041, "Liberation Sans,Liberation Serif,Liberation Mono,Noto Sans,Noto Sans Math,Noto Sans Symbols,Noto Sans Symbols 2")]
    [InlineData(0x2211, "Liberation Sans,Liberation Serif,Liberation Mono,Noto Sans Math")]
    [InlineData(0x2011, "Noto Sans")]
    [InlineData(0x221D, "Noto Sans Math")]
    [InlineData(0x226B, "Noto Sans Math")]
    [InlineData(0x2713, "Noto Sans Math,Noto Sans Symbols 2")]
    [InlineData(0x2160, "Noto Sans Symbols")]
    [InlineData(0x2717, "Noto Sans Symbols 2")]
    [InlineData(0x2603, "Noto Sans Symbols 2,Noto Emoji")]
    [InlineData(0x274C, "Noto Emoji")]
    [InlineData(0x1F600, "Noto Emoji")]
    [InlineData(0x4E2D, "")]
    public void Fonts_SystemIntegration_GlyphFallback_Coverage_OfTheRealFonts_IsAsDocumented(int codePoint, string families)
    {
        // Arrange
        var chain = FontFallbackChain.CreateStandard(Collections);

        // Act
        var covering = chain.Faces.Where(face => face.Covers(codePoint)).Select(face => face.Family).Distinct();

        // Assert
        Assert.Equal(families.Length == 0 ? Array.Empty<string>() : families.Split(','), covering);
    }

    /// <summary>
    ///     Validates that a character that no bundled font covers (a CJK ideograph) stays unresolved, is listed as missing,
    ///     and is never replaced by an invisible character's handling.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_GlyphFallback_CjkCharacter_IsUnresolvedWithTheBundledChain()
    {
        // Arrange
        var chain = FontFallbackChain.CreateStandard(Collections);

        // Act
        var resolution = GlyphFallback.Resolve(LiberationFonts.SansRegular, 0x4E2D, chain);
        var missing = GlyphFallback.FindMissing(LiberationFonts.SansRegular, "A \u221D \u4E2D \u200D \u4E2D \uD83D\uDE00 \u4E2D\u6587", chain);

        // Assert
        Assert.Multiple(
            () => Assert.False(resolution.IsCovered),
            () => Assert.Same(LiberationFonts.SansRegular, resolution.Face),
            () => Assert.Equal([0x4E2D, 0x6587], missing));
    }

    /// <summary>
    ///     Validates that the first fallback face matches the design and the style of the primary face, for a primary face
    ///     that is not a Liberation face and lacks the character: a bold serif face is replaced by Liberation Serif Bold, a
    ///     monospace face by Liberation Mono.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_GlyphFallback_NonCoveringPrimary_GetsLiberationOfItsDesignAndStyle()
    {
        // Arrange: faces that cover nothing, so that every character falls back
        var chain = FontFallbackChain.CreateStandard(Collections);
        var serifBold = SelectionTestFonts.Face("Primary Serif", bold: true, serif: true, name: "serif.ttf");
        var mono = SelectionTestFonts.Face("Primary Mono", fixedPitch: true, name: "mono.ttf");
        var italic = SelectionTestFonts.Face("Primary Italic", italic: true, name: "italic.ttf");

        // Act
        var forSerif = GlyphFallback.Resolve(serifBold, 'A', chain);
        var forMono = GlyphFallback.Resolve(mono, 'A', chain);
        var forItalic = GlyphFallback.Resolve(italic, 'A', chain);

        // Assert
        Assert.Multiple(
            () => Assert.Same(LiberationFonts.SerifBold, forSerif.Face),
            () => Assert.Same(LiberationFonts.MonoRegular, forMono.Face),
            () => Assert.Same(LiberationFonts.SansItalic, forItalic.Face),
            () => Assert.Equal(6, chain.GetCandidates(serifBold).Count));
    }

    /// <summary>
    ///     Validates that a Liberation face that is the primary face is not asked twice: its stage offers nothing and the
    ///     next stage is the first candidate.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_GlyphFallback_LiberationPrimary_IsNotItsOwnCandidate()
    {
        // Arrange
        var chain = FontFallbackChain.CreateStandard(Collections);

        // Act
        var candidates = chain.GetCandidates(LiberationFonts.SerifBold);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(5, candidates.Count),
            () => Assert.Equal("Noto Sans", candidates[0].Family),
            () => Assert.DoesNotContain(LiberationFonts.SerifBold, candidates));
    }

    /// <summary>
    ///     Validates that a face that is appended to the standard chain extends it without changing the standard result: a
    ///     font file with CJK coverage resolves the ideograph, and a character that a standard stage covers is still drawn by
    ///     that stage.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_FallbackChain_AppendedFontFile_ResolvesWhatTheBundledFontsLack()
    {
        // Arrange: a font file of the user that covers U+4E2D and, as a trap, U+221D too
        using var directory = new TempFontDirectory();
        var path = directory.Write(SelectionTestFonts.Font("Brand CJK", codePoints: [0x4E2D, 0x221D]), "brand.ttf");
        var standard = FontFallbackChain.CreateStandard(Collections);
        var extended = standard.Append([FontFace.FromFile(path)]);

        // Act
        var cjk = GlyphFallback.Resolve(LiberationFonts.SansRegular, 0x4E2D, extended);
        var math = GlyphFallback.Resolve(LiberationFonts.SansRegular, 0x221D, extended);
        var withoutBrand = GlyphFallback.Resolve(LiberationFonts.SansRegular, 0x4E2D, standard);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(("Brand CJK", true), (cjk.Face.Family, cjk.IsCovered)),
            () => Assert.Equal("Noto Sans Math", math.Face.Family),
            () => Assert.False(withoutBrand.IsCovered),
            () => Assert.Equal(6, standard.StageCount),
            () => Assert.Equal(7, extended.StageCount));
    }

    /// <summary>
    ///     Validates the resolver with the real chain: generic keywords and aliases resolve to Liberation in the requested
    ///     style, a family name of another package resolves to that package, and an unknown family falls back with a reason.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_FontResolver_RealChain_ResolvesFamilyLists()
    {
        // Arrange
        var chain = FontFallbackChain.CreateStandard(Collections);
        var resolver = new FontResolver(chain, new FontResolverOptions { MapCommonAliasesToBundled = true });

        // Act
        var helvetica = resolver.Resolve("\"Helvetica Neue\", Arial, sans-serif", false, false, out var helveticaFailure);
        var mono = resolver.Resolve("Courier New, monospace", true, false, out var monoFailure);
        var serif = resolver.Resolve("Georgia", true, true, out var serifFailure);
        var math = resolver.Resolve("Noto Sans Math, serif", false, false, out var mathFailure);
        var unknown = resolver.Resolve("No Such Family", false, false, out var unknownFailure);

        // Assert
        Assert.Multiple(
            () => Assert.Same(LiberationFonts.SansRegular, helvetica.Face),
            () => Assert.Null(helveticaFailure),
            () => Assert.Same(LiberationFonts.MonoBold, mono.Face),
            () => Assert.Null(monoFailure),
            () => Assert.Same(LiberationFonts.SerifBoldItalic, serif.Face),
            () => Assert.Null(serifFailure),
            () => Assert.Equal((FontSource.Bundled, "Noto Sans Math"), (math.Source, math.Family)),
            () => Assert.Same(NotoMathFonts.Math, math.Face),
            () => Assert.Null(mathFailure),
            () => Assert.Same(LiberationFonts.SansRegular, unknown.Face),
            () => Assert.Equal("no such font family was found", unknownFailure));
    }

    /// <summary>
    ///     Validates the resolver with the real chain as a long-lived resolver of untrusted lists: many thousands of
    ///     distinct lists and one very long list never grow the request cache past its default bound, and a list that is
    ///     asked again after the flood gets the same face and reason as before it.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_FontResolver_RealChain_ManyDistinctLists_KeepTheRequestCacheBounded()
    {
        // Arrange: one resolver with the default options, and the answers to two lists before the flood
        var chain = FontFallbackChain.CreateStandard(Collections);
        var resolver = new FontResolver(chain);
        var before = resolver.Resolve("Georgia, serif", true, false, out var beforeFailure);
        var beforeUnknown = resolver.Resolve("No Such Family", false, false, out var beforeUnknownFailure);

        // Act: resolve thousands of distinct lists, a list of a million characters, and the first two lists again
        for (var index = 0; index < 5000; index++)
        {
            resolver.Resolve($"Untrusted {index}, 'x{index}'", index % 2 == 0, false, out _);
        }

        resolver.Resolve(new string('x', 1_000_000), false, false, out _);
        var after = resolver.Resolve("Georgia, serif", true, false, out var afterFailure);
        var afterUnknown = resolver.Resolve("No Such Family", false, false, out var afterUnknownFailure);

        // Assert: the cache holds no more than its bound, and the answers are what they were
        Assert.Multiple(
            () => Assert.Equal(new FontResolverOptions().MaxCachedRequests, resolver.CachedRequestCount),
            () => Assert.Equal(before, after),
            () => Assert.Equal(beforeFailure, afterFailure),
            () => Assert.Equal(beforeUnknown, afterUnknown),
            () => Assert.Equal("no such font family was found", beforeUnknownFailure),
            () => Assert.Equal(beforeUnknownFailure, afterUnknownFailure));
    }

    /// <summary>
    ///     Validates the options of the resolver at system level: a font file of a user directory that forbids embedding is
    ///     used when the caller does not mind and skipped when the caller asks for embeddable faces only, and the installed
    ///     fonts, which are opt-in, are only ever used when they may be embedded if the caller says so.
    /// </summary>
    /// <remarks>
    ///     The installed fonts are injected (the internal constructor that takes the faces of the system), so that the
    ///     result does not depend on the machine that runs the test; probing the real fonts of the host is left out of
    ///     the gating tests (the real catalog is exercised by <c>SystemFontCatalogRealDiscoveryTests</c>).
    /// </remarks>
    [Fact]
    public void Fonts_SystemIntegration_FontResolver_Options_DirectoryAndSystemFontsRespectEmbeddableOnly()
    {
        // Arrange: a font file in a user directory that forbids embedding (restricted license embedding), and two
        // injected "installed" faces, one that forbids embedding and one that does not
        using var directory = new TempFontDirectory();
        directory.Write(SelectionTestFonts.Font("Locked Brand", fsType: 0x0002), "locked.ttf");
        var chain = FontFallbackChain.CreateStandard(Collections);
        var any = new FontResolver(chain, new FontResolverOptions { AdditionalDirectories = [directory.Path] });
        var embeddable = new FontResolver(chain, new FontResolverOptions { AdditionalDirectories = [directory.Path], EmbeddableOnly = true });
        IReadOnlyList<FontFace> installedFaces =
        [
            SelectionTestFonts.Face("Installed Locked", fsType: 0x0002, name: "installed-locked.ttf"),
            SelectionTestFonts.Face("Installed Open", name: "installed-open.ttf"),
        ];
        FontResolver System(FontResolverOptions options) => new(chain, options, default, () => installedFaces);
        var off = System(new FontResolverOptions());
        var onAny = System(new FontResolverOptions { UseSystemFonts = true });
        var onEmbeddable = System(new FontResolverOptions { UseSystemFonts = true, EmbeddableOnly = true });

        // Act
        var used = any.Resolve("Locked Brand", false, false, out var usedFailure);
        var skipped = embeddable.Resolve("Locked Brand", false, false, out var skippedFailure);
        var notOptedIn = off.Resolve("Installed Open", false, false, out var notOptedInFailure);
        var lockedAllowed = onAny.Resolve("Installed Locked", false, false, out var lockedAllowedFailure);
        var lockedRefused = onEmbeddable.Resolve("Installed Locked, Installed Open", false, false, out var lockedRefusedFailure);
        var onlyLocked = onEmbeddable.Resolve("Installed Locked", false, false, out var onlyLockedFailure);

        // Assert: the system fonts are consulted only when the caller opts in, and then only embeddable ones if asked
        Assert.Multiple(
            () => Assert.Equal((FontSource.AdditionalDirectory, "Locked Brand"), (used.Source, used.Family)),
            () => Assert.Null(usedFailure),
            () => Assert.Equal(FontSource.Bundled, skipped.Source),
            () => Assert.Equal("no such font family was found", skippedFailure),
            () => Assert.Equal(FontSource.Bundled, notOptedIn.Source),
            () => Assert.Equal("no such font family was found", notOptedInFailure),
            () => Assert.Equal((FontSource.System, "Installed Locked"), (lockedAllowed.Source, lockedAllowed.Family)),
            () => Assert.Null(lockedAllowedFailure),
            () => Assert.Equal((FontSource.System, "Installed Open"), (lockedRefused.Source, lockedRefused.Family)),
            () => Assert.Null(lockedRefusedFailure),
            () => Assert.Equal(FontSource.Bundled, onlyLocked.Source),
            () => Assert.Equal("no such font family was found", onlyLockedFailure));
    }

    /// <summary>
    ///     Validates the whole flow that a renderer such as PrintMark uses: resolve a family list, then resolve every
    ///     character of a text to the face that draws it, and list what no face covers.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_FontResolver_RealChain_TextIsDrawnWithTheCoveringFaces()
    {
        // Arrange
        var chain = FontFallbackChain.CreateStandard(Collections);
        var resolver = new FontResolver(chain);
        const string Text = "x \u221D \u2717 \u274C \u4E2D";

        // Act
        var primary = resolver.Resolve("sans-serif", false, false, out _).Face;
        var families = Text.Where(character => GlyphFallback.NeedsGlyph(character))
            .Select(character => GlyphFallback.Resolve(primary, character, chain))
            .Select(resolution => resolution.IsCovered ? resolution.Face.Family : "none")
            .ToList();
        var missing = GlyphFallback.FindMissing(primary, Text, chain);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(["Liberation Sans", "Noto Sans Math", "Noto Sans Symbols 2", "Noto Emoji", "none"], families),
            () => Assert.Equal([0x4E2D], missing));
    }

    /// <summary>
    ///     Validates the flow of a renderer with a theme font: font files that were read as bytes are given the name of the
    ///     theme and registered as named faces, a family list that names the theme finds them, and with the real chain the
    ///     generic keywords and the default are still the Liberation faces, the characters that the theme font lacks are
    ///     drawn by the chain, and the theme font is not a fallback that nobody asked for.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_FontResolver_NamedFaces_AreFoundByNameAndNeverTheDefault()
    {
        // Arrange: a regular and a bold theme font as bytes (as a sandbox would hand them over), covering a CJK character
        var regular = FontFace.FromBytes(SelectionTestFonts.Font("Brand Sans Pro", codePoints: [0x4E2D, 'x']), "Brand-Regular.ttf").WithFamily("Brand");
        var bold = FontFace.FromBytes(SelectionTestFonts.Font("Brand Sans Pro", bold: true, codePoints: [0x4E2D, 'x']), "Brand-Bold.ttf").WithFamily("Brand");
        var chain = FontFallbackChain.CreateStandard(Collections);
        var resolver = new FontResolver(chain, new FontResolverOptions { AdditionalFaces = [regular, bold], EmbeddableOnly = true });

        // Act
        var brand = resolver.Resolve("Brand, serif", false, false, out var brandFailure);
        var brandBold = resolver.Resolve("brand, serif", true, false, out _);
        var serif = resolver.Resolve("serif", false, false, out _);
        var sans = resolver.Resolve("sans-serif", true, false, out _);
        var mono = resolver.Resolve("monospace", false, true, out _);
        var nothing = resolver.Resolve(null, false, false, out _);
        var unknown = resolver.Resolve("No Such Family", false, false, out var unknownFailure);
        var math = GlyphFallback.Resolve(brand.Face, 0x221D, chain);
        var own = GlyphFallback.Resolve(brand.Face, 0x4E2D, chain);
        var notAsked = GlyphFallback.Resolve(LiberationFonts.SansRegular, 0x4E2D, chain);

        // Assert
        Assert.Multiple(
            () => Assert.Same(regular, brand.Face),
            () => Assert.Equal((FontSource.AdditionalFace, "Brand"), (brand.Source, brand.Family)),
            () => Assert.Null(brandFailure),
            () => Assert.Same(bold, brandBold.Face),
            () => Assert.Same(LiberationFonts.SerifRegular, serif.Face),
            () => Assert.Same(LiberationFonts.SansBold, sans.Face),
            () => Assert.Same(LiberationFonts.MonoItalic, mono.Face),
            () => Assert.Same(LiberationFonts.SansRegular, nothing.Face),
            () => Assert.Same(LiberationFonts.SansRegular, unknown.Face),
            () => Assert.Equal("no such font family was found", unknownFailure),
            () => Assert.Equal(("Noto Sans Math", true), (math.Face.Family, math.IsCovered)),
            () => Assert.Equal((regular, true), (own.Face, own.IsCovered)),
            () => Assert.False(notAsked.IsCovered));
    }

    /// <summary>
    ///     Validates the fallback list for a font that is not a face with the real chain: for a design and a style the
    ///     list has the best face of each of the six stages, starting with the Liberation face of that design and style,
    ///     and it is the list that a face with those traits gets.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_FallbackCandidates_DesignAndStyle_AreTheBestFacesOfTheStages()
    {
        // Arrange
        var chain = FontFallbackChain.CreateStandard(Collections);

        // Act
        var serifBold = chain.GetCandidates(serif: true, fixedPitch: false, bold: true, italic: false);
        var monoItalic = chain.GetCandidates(serif: false, fixedPitch: true, bold: false, italic: true);
        var forFace = chain.GetCandidates(SelectionTestFonts.Face("Some Font", bold: true, serif: true, name: "some.ttf"));

        // Assert
        Assert.Multiple(
            () => Assert.Equal(6, serifBold.Count),
            () => Assert.Same(LiberationFonts.SerifBold, serifBold[0]),
            () => Assert.Same(LiberationFonts.MonoItalic, monoItalic[0]),
            () => Assert.Equal(serifBold, forFace),
            () => Assert.Equal(
                ["Noto Sans", "Noto Sans Math", "Noto Sans Symbols", "Noto Sans Symbols 2", "Noto Emoji"],
                serifBold.Skip(1).Select(face => face.Family)));
    }

    /// <summary>
    ///     Validates the explicit faces against the alias map with the real chain: a theme font that is called like a
    ///     common font (Segoe UI) is found instead of Liberation Sans, whether it is registered as a named face or appended
    ///     to the chain, while the other common names and the generic keywords still resolve to the bundled fonts.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_FontResolver_ExplicitFaces_WinOverTheAliasMap()
    {
        // Arrange: a Segoe UI as bytes, as a named face and as a face that is appended to the chain
        var segoe = FontFace.FromBytes(SelectionTestFonts.Font("Segoe UI", codePoints: ['x']), "segoe-ui.ttf");
        var standard = FontFallbackChain.CreateStandard(Collections);
        var named = new FontResolver(standard, new FontResolverOptions { AdditionalFaces = [segoe], MapCommonAliasesToBundled = true });
        var appended = new FontResolver(standard.Append([segoe]), new FontResolverOptions { MapCommonAliasesToBundled = true });
        var plain = new FontResolver(standard, new FontResolverOptions { MapCommonAliasesToBundled = true });

        // Act
        var fromNamed = named.Resolve("Segoe UI, Arial, sans-serif", false, false, out _);
        var fromChain = appended.Resolve("Segoe UI, Arial, sans-serif", false, false, out _);
        var withoutFace = plain.Resolve("Segoe UI, Arial, sans-serif", false, false, out _);
        var helvetica = named.Resolve("Helvetica", false, false, out _);
        var serif = named.Resolve("Georgia", false, false, out _);

        // Assert
        Assert.Multiple(
            () => Assert.Equal((segoe, FontSource.AdditionalFace), (fromNamed.Face, fromNamed.Source)),
            () => Assert.Equal((segoe, FontSource.Bundled), (fromChain.Face, fromChain.Source)),
            () => Assert.Same(LiberationFonts.SansRegular, withoutFace.Face),
            () => Assert.Same(LiberationFonts.SansRegular, helvetica.Face),
            () => Assert.Same(LiberationFonts.SerifRegular, serif.Face));
    }

    /// <summary>
    ///     Validates over the real bundled fonts and the standard chain that the space after an emoji belongs to the primary
    ///     face (Liberation Sans) and not to Noto Emoji, whose space is much wider, so that the run of the emoji holds the
    ///     emoji alone.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_GlyphRuns_SpaceAfterEmoji_BelongsToThePrimaryFace()
    {
        // Arrange
        var chain = FontFallbackChain.CreateStandard(Collections);
        const string Text = "\u274C ";
        const string Sentence = "ok \u274C done";

        // Act
        var runs = GlyphFallback.SplitRuns(LiberationFonts.SansRegular, Text, chain);
        var sentence = GlyphFallback.SplitRuns(LiberationFonts.SansRegular, Sentence, chain);

        // Assert
        Assert.Multiple(
            () => Assert.Equal(
                [("\u274C", "Noto Emoji", true), (" ", "Liberation Sans", true)],
                runs.Select(run => (Text.Substring(run.Start, run.Length), run.Face.Family, run.IsCovered))),
            () => Assert.Equal(
                [("ok ", "Liberation Sans", true), ("\u274C", "Noto Emoji", true), (" done", "Liberation Sans", true)],
                sentence.Select(run => (Sentence.Substring(run.Start, run.Length), run.Face.Family, run.IsCovered))));
    }

    /// <summary>
    ///     Validates the split of a text into runs with the real fonts, as a renderer uses it for a theme font that was
    ///     read as bytes: the runs follow the characters that the theme font covers and those that the chain covers, the
    ///     character that no face covers is reported as not covered, and a cache that is keyed by the face keeps one
    ///     entry for each face, also for the same theme font read again.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_GlyphRuns_ThemeFontAndBundledFonts_AreSplitIntoRunsOfOneFace()
    {
        // Arrange: a theme font as bytes that covers x and a space, read twice, and the real chain
        var content = SelectionTestFonts.Font("Brand Sans Pro", codePoints: ['x', ' ']);
        var brand = FontFace.FromBytes(content, "Brand-Regular.ttf").WithFamily("Brand");
        var again = FontFace.FromBytes((byte[])content.Clone(), "again.ttf").WithFamily("Brand");
        var chain = FontFallbackChain.CreateStandard(Collections);
        const string Text = "x \u2713 \u274C \u4E2D x";

        // Act
        var runs = GlyphFallback.SplitRuns(brand, Text, chain);
        var againRuns = GlyphFallback.SplitRuns(again, Text, chain);
        var cache = new Dictionary<FontFace, int>();
        foreach (var run in runs.Concat(againRuns))
        {
            cache[run.Face] = cache.GetValueOrDefault(run.Face) + 1;
        }

        // Assert
        Assert.Multiple(
            () => Assert.Equal(
                [
                    ("x ", "Brand", true), ("\u2713", "Noto Sans Math", true), (" ", "Brand", true), ("\u274C", "Noto Emoji", true),
                    (" ", "Brand", true), ("\u4E2D", "Brand", false), (" x", "Brand", true),
                ],
                runs.Select(run => (Text.Substring(run.Start, run.Length), run.Face.Family, run.IsCovered))),
            () => Assert.Equal(runs, againRuns),
            () => Assert.Equal(3, cache.Count),
            () => Assert.Equal(10, cache[brand]));
    }
}
