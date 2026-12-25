namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for the weight matching of <see cref="SystemFontCatalog"/>: the order of CSS Fonts Level 4 within one
///     family, the italic state first, the faces that the old flag overloads choose, and the validation of the weight.
/// </summary>
public class SystemFontCatalogWeightTests
{
    /// <summary>
    ///     The <c>OS/2</c> embedding permission bits of a font that forbids embedding (restricted license).
    /// </summary>
    private const int NoEmbedding = 0x0002;

    /// <summary>
    ///     Creates a synthetic face of a family with a weight, labeled by <see cref="FontFace.WithStyle(int, bool)"/>.
    /// </summary>
    /// <param name="family">The family name.</param>
    /// <param name="weight">The weight.</param>
    /// <param name="italic">Whether the face is italic.</param>
    /// <param name="fsType">The embedding permission bits.</param>
    /// <returns>The face; its file name tells family, weight, and italic state.</returns>
    private static FontFace Face(string family, int weight, bool italic = false, int fsType = 0) =>
        DiscoveryTestFonts.Face(family, fsType: fsType, name: $"{family}-{weight}{(italic ? "i" : string.Empty)}.ttf")
            .WithStyle(weight, italic);

    /// <summary>
    ///     Creates the regular faces of a family for a list of weights, in the order of the list.
    /// </summary>
    /// <param name="weights">The weights, as a comma separated list.</param>
    /// <returns>The faces of the family "Fam".</returns>
    private static FontFace[] Family(string weights) =>
        weights.Split(',').Select(weight => Face("Fam", int.Parse(weight, System.Globalization.CultureInfo.InvariantCulture))).ToArray();

    /// <summary>
    ///     Validates the whole matching table of the weights, at every boundary of the CSS algorithm: the range from 400 to
    ///     500, below 400, above 500, and the families that lack the weights that the request names.
    /// </summary>
    /// <param name="weights">The weights of the faces of the family.</param>
    /// <param name="requested">The requested weight.</param>
    /// <param name="expected">The weight of the face that must be chosen.</param>
    [Theory]

    // A full family: the exact weights, and the weights that fall between them
    [InlineData("100,300,400,500,700,900", 400, 400)]
    [InlineData("100,300,400,500,700,900", 500, 500)]
    [InlineData("100,300,400,500,700,900", 450, 500)]
    [InlineData("100,300,400,500,700,900", 300, 300)]
    [InlineData("100,300,400,500,700,900", 100, 100)]
    [InlineData("100,300,400,500,700,900", 200, 100)]
    [InlineData("100,300,400,500,700,900", 350, 300)]
    [InlineData("100,300,400,500,700,900", 600, 700)]
    [InlineData("100,300,400,500,700,900", 700, 700)]
    [InlineData("100,300,400,500,700,900", 800, 900)]
    [InlineData("100,300,400,500,700,900", 1000, 900)]
    [InlineData("100,300,400,500,700,900", 1, 100)]

    // The range from 400 to 500 is tried first, ascending, even when the request is 400 itself
    [InlineData("100,300,500,700,900", 400, 500)]
    [InlineData("100,300,700,900", 400, 300)]
    [InlineData("100,300,700,900", 450, 300)]
    [InlineData("100,300,700,900", 500, 300)]
    [InlineData("100,300,400,700,900", 500, 400)]
    [InlineData("100,300,400,700,900", 450, 400)]
    [InlineData("350,500", 400, 500)]
    [InlineData("350,600", 400, 350)]
    [InlineData("450,600", 500, 450)]
    [InlineData("400,700", 500, 400)]

    // After the range and the lighter weights, the heavier ones (above 500) in ascending order
    [InlineData("700,900", 400, 700)]
    [InlineData("700,900", 450, 700)]
    [InlineData("700,900", 100, 700)]
    [InlineData("700,900", 300, 700)]
    [InlineData("600,800", 400, 600)]
    [InlineData("600,800", 500, 600)]
    [InlineData("600,800", 300, 600)]

    // Below 400: lighter or equal first, descending, then heavier, ascending
    [InlineData("100,200,300", 400, 300)]
    [InlineData("100,200,300", 150, 100)]
    [InlineData("100,200,300", 250, 200)]
    [InlineData("100,200,300", 1000, 300)]
    [InlineData("300,400", 399, 300)]
    [InlineData("400,600", 399, 400)]
    [InlineData("400,300", 399, 300)]

    // Above 500: heavier or equal first, ascending, then lighter, descending
    [InlineData("100,300,400,700,900", 600, 700)]
    [InlineData("400,900", 600, 900)]
    [InlineData("400", 600, 400)]
    [InlineData("400,500", 800, 500)]
    [InlineData("600,800", 900, 800)]
    [InlineData("600,800", 700, 800)]
    [InlineData("600,700", 650, 700)]
    [InlineData("500,600", 501, 600)]
    [InlineData("500,400", 501, 500)]
    [InlineData("400,500,700", 800, 700)]

    // A family with one face gives it for every weight
    [InlineData("500", 1, 500)]
    [InlineData("500", 400, 500)]
    [InlineData("500", 1000, 500)]
    public void SystemFontCatalog_FindInFamily_RequestedWeight_FollowsTheCssMatchingOrder(string weights, int requested, int expected)
    {
        // Arrange: one family with the given weights
        var faces = Family(weights);

        // Act
        var found = SystemFontCatalog.FindInFamily(faces, "fam", requested, false);

        // Assert
        Assert.Equal(expected, found?.Weight);
    }

    /// <summary>
    ///     Validates that an italic request considers only the italic faces of the family, choosing the nearest weight
    ///     among them, and a non-italic request only the non-italic faces.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindInFamily_ItalicRequested_MatchesItalicFacesFirst()
    {
        // Arrange: regular 400, bold 700, and an italic 300 (the italic face is far from 400, the regular face is exact)
        var regular = Face("Fam", 400);
        var bold = Face("Fam", 700);
        var italicLight = Face("Fam", 300, italic: true);
        var italicBold = Face("Fam", 800, italic: true);
        var faces = new[] { regular, bold, italicLight, italicBold };

        // Act / Assert: italic requests pick among the italic faces only, the others among the non-italic ones
        Assert.Multiple(
            () => Assert.Same(italicLight, SystemFontCatalog.FindInFamily(faces, "Fam", 400, true)),
            () => Assert.Same(italicBold, SystemFontCatalog.FindInFamily(faces, "Fam", 700, true)),
            () => Assert.Same(italicBold, SystemFontCatalog.FindInFamily(faces, "Fam", 900, true)),
            () => Assert.Same(regular, SystemFontCatalog.FindInFamily(faces, "Fam", 400, false)),
            () => Assert.Same(bold, SystemFontCatalog.FindInFamily(faces, "Fam", 800, false)));
    }

    /// <summary>
    ///     Validates that a family that lacks the requested italic state is used as it is: all its faces take part.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindInFamily_ItalicStateMissing_UsesTheWholeFamily()
    {
        // Arrange: a family without an italic face, and a family with only italic faces
        var upright = new[] { Face("Fam", 300), Face("Fam", 400), Face("Fam", 700) };
        var onlyItalic = new[] { Face("Fam", 300, italic: true), Face("Fam", 700, italic: true) };

        // Act / Assert: italic is asked from the upright family and upright from the italic one, the weight decides
        Assert.Multiple(
            () => Assert.Equal(400, SystemFontCatalog.FindInFamily(upright, "Fam", 400, true)?.Weight),
            () => Assert.Equal(700, SystemFontCatalog.FindInFamily(upright, "Fam", 800, true)?.Weight),
            () => Assert.Equal(300, SystemFontCatalog.FindInFamily(onlyItalic, "Fam", 400, false)?.Weight),
            () => Assert.Equal(700, SystemFontCatalog.FindInFamily(onlyItalic, "Fam", 600, false)?.Weight));
    }

    /// <summary>
    ///     Validates that the first of two faces of the same weight and italic state in the list wins.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindInFamily_EqualWeights_FirstWins()
    {
        // Arrange: two faces of weight 400 (different files), then one of 700
        var first = Face("Fam", 400);
        var second = DiscoveryTestFonts.Face("Fam", name: "second.ttf").WithStyle(400, false);
        var faces = new[] { first, second, Face("Fam", 700) };

        // Act / Assert: the first wins whichever way the match reaches the weight
        Assert.Multiple(
            () => Assert.Same(first, SystemFontCatalog.FindInFamily(faces, "Fam", 400, false)),
            () => Assert.Same(first, SystemFontCatalog.FindInFamily(faces, "Fam", 300, false)),
            () => Assert.Same(second, SystemFontCatalog.FindInFamily(new[] { second, first }, "Fam", 400, false)));
    }

    /// <summary>
    ///     Validates that the weight overload skips the faces that forbid embedding when asked to, and chooses among the
    ///     others.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindInFamily_WeightWithEmbeddableOnly_SkipsFacesThatForbidEmbedding()
    {
        // Arrange: the exact weight forbids embedding, a lighter and a heavier weight allow it
        var exact = Face("Fam", 400, fsType: NoEmbedding);
        var light = Face("Fam", 300);
        var bold = Face("Fam", 700);
        var faces = new[] { exact, light, bold };

        // Act / Assert: without the option the exact face wins; with it, the matching order goes on without that face
        Assert.Multiple(
            () => Assert.Same(exact, SystemFontCatalog.FindInFamily(faces, "Fam", 400, false)),
            () => Assert.Same(light, SystemFontCatalog.FindInFamily(faces, "Fam", 400, false, embeddableOnly: true)),
            () => Assert.Null(SystemFontCatalog.FindInFamily(new[] { exact }, "Fam", 400, false, embeddableOnly: true)));
    }

    /// <summary>
    ///     Validates that the weight of a face that carries a style override is the overridden weight, in every family
    ///     search.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindInFamily_WeightOfAnOverriddenFace_IsTheOverriddenWeight()
    {
        // Arrange: three files of one font, labeled by a theme as light, regular, and black
        var data = DiscoveryTestFonts.Font("Original");
        var light = FontFace.FromBytes(data, "a.ttf").WithFamily("Theme").WithStyle(300, false);
        var regular = FontFace.FromBytes(data, "b.ttf").WithFamily("Theme").WithStyle(400, false);
        var black = FontFace.FromBytes(data, "c.ttf").WithFamily("Theme").WithStyle(900, false);
        var faces = new[] { regular, black, light };

        // Act / Assert
        Assert.Multiple(
            () => Assert.Same(light, SystemFontCatalog.FindInFamily(faces, "Theme", 300, false)),
            () => Assert.Same(black, SystemFontCatalog.FindInFamily(faces, "Theme", 800, false)),
            () => Assert.Same(regular, SystemFontCatalog.FindInFamily(faces, "Theme", 500, false)));
    }

    /// <summary>
    ///     Validates that the weight overloads refuse a weight outside 1 to 1000 and a null list or family, and accept the
    ///     bounds.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_Weight_OutOfRange_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var faces = new[] { Face("Fam", 400) };

        // Act / Assert: 0, 1001, and negative weights are refused by both public overloads; 1 and 1000 are accepted
        Assert.Multiple(
            () => Assert.Throws<ArgumentOutOfRangeException>(() => SystemFontCatalog.FindInFamily(faces, "Fam", 0, false)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => SystemFontCatalog.FindInFamily(faces, "Fam", 1001, false)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => SystemFontCatalog.FindInFamily(faces, "Fam", -5, false)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => SystemFontCatalog.FindBestMatch("Fam", 0, false, false, false)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => SystemFontCatalog.FindBestMatch("Fam", 1001, false, false, false)),
            () => Assert.NotNull(SystemFontCatalog.FindInFamily(faces, "Fam", 1, false)),
            () => Assert.NotNull(SystemFontCatalog.FindInFamily(faces, "Fam", 1000, false)),
            () => Assert.Throws<ArgumentNullException>(() => SystemFontCatalog.FindInFamily(null!, "Fam", 400, false)),
            () => Assert.Throws<ArgumentNullException>(() => SystemFontCatalog.FindInFamily(faces, null!, 400, false)));
    }

    /// <summary>
    ///     Validates that the weight overload of the best match applies the weight in both tiers: in the family that was
    ///     named and in the generic family list.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindBestMatch_Weight_ChoosesTheNearestWeightInBothTiers()
    {
        // Arrange: the family that is named has 300 and 800; the generic sans-serif family Arial has 400 and 600
        var light = Face("Named", 300);
        var heavy = Face("Named", 800);
        var arialRegular = Face("Arial", 400);
        var arialSemibold = Face("Arial", 600);
        var candidates = new[] { light, heavy, arialRegular, arialSemibold };

        // Act
        var named = SystemFontCatalog.FindBestMatchCore(candidates, "named", 500, false, false, false);
        var namedHeavy = SystemFontCatalog.FindBestMatchCore(candidates, "named", 700, false, false, false);
        var generic = SystemFontCatalog.FindBestMatchCore(candidates, "Missing", 700, false, false, false);
        var genericLight = SystemFontCatalog.FindBestMatchCore(candidates, null, 300, false, false, false);

        // Assert: tier one chooses within the named family (500: no weight in 500..., lighter first), tier two within Arial
        Assert.Multiple(
            () => Assert.Same(light, named),
            () => Assert.Same(heavy, namedHeavy),
            () => Assert.Same(arialSemibold, generic),
            () => Assert.Same(arialRegular, genericLight));
    }

    /// <summary>
    ///     Validates that, for families with at most one face of each bold and italic combination, the calls with the bold
    ///     flag give the face of the flags, and the same face as the calls with the weights 700 and 400, for every subset of
    ///     the four styles and every request.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindInFamily_SingleWeightFamilies_BoldFlagCallsGiveTheFaceOfTheFlags()
    {
        // Arrange: every non-empty subset of regular, bold, italic, and bold italic (in that order of the list)
        var styles = new (bool Bold, bool Italic)[] { (false, false), (true, false), (false, true), (true, true) };
        for (var mask = 1; mask < 16; mask++)
        {
            var faces = styles
                .Where((_, index) => (mask & (1 << index)) != 0)
                .Select(style => Face("Fam", style.Bold ? 700 : 400, style.Italic))
                .ToArray();

            foreach (var (bold, italic) in styles)
            {
                // Act
                var byFlag = SystemFontCatalog.FindInFamily(faces, "Fam", bold, italic);
                var byWeight = SystemFontCatalog.FindInFamily(faces, "Fam", bold ? 700 : 400, italic);
                var exact = faces.FirstOrDefault(face => face.IsBold == bold && face.IsItalic == italic);

                // Assert: the flag overload is the weight overload, and an exact style is found as the exact face
                Assert.Same(byWeight, byFlag);
                if (exact is not null)
                {
                    Assert.Same(exact, byFlag);
                }
            }
        }
    }

    /// <summary>
    ///     Validates the claim that old callers keep their results: against a model of the algorithm that picked the fewest
    ///     differing flags (the first of equals), the new flag overload gives the same face whenever the old choice was
    ///     unique, and, when the old choice was a tie, one of the tied faces, an italic one first when italic is requested.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindInFamily_OldAlgorithmModel_AgreesUnlessTheOldChoiceWasATie()
    {
        // Arrange: every non-empty subset of the four styles, every request
        var styles = new (bool Bold, bool Italic)[] { (false, false), (true, false), (false, true), (true, true) };
        for (var mask = 1; mask < 16; mask++)
        {
            var faces = styles
                .Where((_, index) => (mask & (1 << index)) != 0)
                .Select(style => Face("Fam", style.Bold ? 700 : 400, style.Italic))
                .ToArray();

            foreach (var (bold, italic) in styles)
            {
                // Act: the model of the old algorithm (fewest differing flags) and the new answer
                var scores = faces.Select(face => (face.IsBold != bold ? 1 : 0) + (face.IsItalic != italic ? 1 : 0)).ToArray();
                var best = scores.Min();
                var tied = faces.Where((_, index) => scores[index] == best).ToArray();
                var actual = SystemFontCatalog.FindInFamily(faces, "Fam", bold, italic);

                // Assert
                if (tied.Length == 1)
                {
                    Assert.Same(tied[0], actual);
                }
                else
                {
                    Assert.Contains(actual, tied);
                    if (tied.Any(face => face.IsItalic == italic))
                    {
                        Assert.Equal(italic, actual!.IsItalic);
                    }
                }
            }
        }
    }

    /// <summary>
    ///     Validates the first documented corner of the bold flag overload: a family with several faces of one flag
    ///     combination gives the face whose weight is nearest to 400 or 700, and not the first one found.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindInFamily_SeveralFacesOfOneFlagCombination_BoldFlagPicksTheNearestToTheDefaultWeight()
    {
        // Arrange: a system family in the order of a scan: Light, Semibold, Regular, Bold, Black
        var light = Face("Segoe", 300);
        var semibold = Face("Segoe", 600);
        var regular = Face("Segoe", 400);
        var bold = Face("Segoe", 700);
        var black = Face("Segoe", 900);
        var faces = new[] { light, semibold, regular, bold, black };

        // Act / Assert: regular and bold are the faces of 400 and 700, wherever they are in the list
        Assert.Multiple(
            () => Assert.Same(regular, SystemFontCatalog.FindInFamily(faces, "Segoe", false, false)),
            () => Assert.Same(bold, SystemFontCatalog.FindInFamily(faces, "Segoe", true, false)),
            () => Assert.Same(light, SystemFontCatalog.FindInFamily(new[] { light, black }, "Segoe", false, false)),
            () => Assert.Same(black, SystemFontCatalog.FindInFamily(new[] { light, black }, "Segoe", true, false)));
    }

    /// <summary>
    ///     Validates the second documented corner of the bold flag overload: for a bold italic request in a family that has
    ///     only an Italic and a Bold face, the Italic face is chosen, because the italic state is matched first (the first
    ///     of the two in the list was chosen before).
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindInFamily_BoldItalicRequestWithOnlyBoldAndItalic_ChoosesItalic()
    {
        // Arrange: Bold is listed before Italic
        var bold = Face("Fam", 700);
        var italic = Face("Fam", 400, italic: true);

        // Act
        var found = SystemFontCatalog.FindInFamily(new[] { bold, italic }, "Fam", true, true);
        var foundReversed = SystemFontCatalog.FindInFamily(new[] { italic, bold }, "Fam", true, true);

        // Assert: the italic face, whatever the order
        Assert.Multiple(
            () => Assert.Same(italic, found),
            () => Assert.Same(italic, foundReversed));
    }
}
