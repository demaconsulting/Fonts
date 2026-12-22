namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for <see cref="FontFallbackChain"/>: the stages of the standard chain, the caller-defined chain, the
///     added faces, and the per-request choice of a face, over synthetic faces.
/// </summary>
public class FontFallbackChainTests
{
    /// <summary>
    ///     Proves that the standard family order is the documented one, and that the chain made from the synthetic
    ///     collections has exactly those families, in that order.
    /// </summary>
    [Fact]
    public void FontFallbackChain_StandardFamilyOrder_IsTheDocumentedOrder()
    {
        // Act
        var order = FontFallbackChain.StandardFamilyOrder;
        var chain = SelectionTestFonts.StandardChain();

        // Assert
        Assert.Equal(
            [
                "Liberation Sans", "Liberation Serif", "Liberation Mono", "Noto Sans", "Noto Sans Math",
                "Noto Sans Symbols", "Noto Sans Symbols 2", "Noto Emoji",
            ],
            order);
        Assert.Equal(6, chain.StageCount);
        Assert.Equal(order, chain.Faces.Select(face => face.Family).Distinct());
        Assert.Equal(12 + 5, chain.Faces.Count);
    }

    /// <summary>
    ///     Proves that the order of the collections that are passed to the standard chain does not matter: every order
    ///     gives the same faces in the same order.
    /// </summary>
    [Fact]
    public void FontFallbackChain_CreateStandard_ArgumentOrder_DoesNotChangeTheChain()
    {
        // Arrange
        var collections = SelectionTestFonts.StandardCollections();
        var expected = FontFallbackChain.CreateStandard(collections).Faces;

        // Act / Assert: the reverse order and a few rotations and shuffles
        var orders = new[]
        {
            collections.Reverse().ToArray(),
            collections.Skip(2).Concat(collections.Take(2)).ToArray(),
            new[] { collections[3], collections[0], collections[5], collections[1], collections[4], collections[2] },
        };
        foreach (var order in orders)
        {
            Assert.Equal(expected, FontFallbackChain.CreateStandard(order).Faces);
            Assert.Equal(expected, FontFallbackChain.CreateStandard((IEnumerable<FontCollection>)order).Faces);
        }
    }

    /// <summary>
    ///     Proves that a collection that is not passed (a package that is not referenced) is simply absent, down to a
    ///     chain with one stage, and that no collection gives the empty chain.
    /// </summary>
    [Fact]
    public void FontFallbackChain_CreateStandard_MissingCollections_AreSkipped()
    {
        // Arrange
        var collections = SelectionTestFonts.StandardCollections();

        // Act
        var onlyMath = FontFallbackChain.CreateStandard(collections[2]);
        var withoutSans = FontFallbackChain.CreateStandard(collections[5], collections[0], collections[4]);
        var none = FontFallbackChain.CreateStandard();

        // Assert
        Assert.Equal(1, onlyMath.StageCount);
        Assert.Equal(["Noto Sans Math"], onlyMath.Faces.Select(face => face.Family));
        Assert.Equal(3, withoutSans.StageCount);
        Assert.Equal(
            ["Liberation Sans", "Liberation Serif", "Liberation Mono", "Noto Sans Symbols 2", "Noto Emoji"],
            withoutSans.Faces.Select(face => face.Family).Distinct());
        Assert.Equal(0, none.StageCount);
        Assert.Empty(none.Faces);
        Assert.Same(FontFallbackChain.Empty, none);
    }

    /// <summary>
    ///     Proves that the family names are compared ignoring case, and that the three Liberation families are one stage.
    /// </summary>
    [Fact]
    public void FontFallbackChain_CreateStandard_FamilyNames_AreComparedIgnoringCase()
    {
        // Arrange: a lower-case name still lands in the Noto Sans Math stage, ahead of the Symbols stage
        var symbols = SelectionTestFonts.Single("NOTO SANS SYMBOLS", false, 0x2160);
        var math = SelectionTestFonts.Single("noto sans math", null, 0x221D);

        // Act
        var chain = FontFallbackChain.CreateStandard(symbols, math);

        // Assert
        Assert.Equal(["noto sans math", "NOTO SANS SYMBOLS"], chain.Faces.Select(face => face.Family));
        Assert.Equal(2, chain.StageCount);
        Assert.Equal(1, FontFallbackChain.CreateStandard(SelectionTestFonts.Liberation('A')).StageCount);
    }

    /// <summary>
    ///     Proves that the faces of a family that is not a standard family follow the standard stages, one stage for each
    ///     family, in the order in which they were given, and that a face given twice is used once.
    /// </summary>
    [Fact]
    public void FontFallbackChain_CreateStandard_UnknownFamilies_FollowTheStandardStages()
    {
        // Arrange
        var brand = SelectionTestFonts.Collection(
            "Brand",
            SelectionTestFonts.Face("Brand Sans", name: "BrandSans.ttf"),
            SelectionTestFonts.Face("Theme Serif", serif: true, name: "ThemeSerif.ttf"),
            SelectionTestFonts.Face("Brand Sans", bold: true, name: "BrandSans-Bold.ttf"));
        var collections = SelectionTestFonts.StandardCollections();

        // Act
        var chain = FontFallbackChain.CreateStandard(brand, collections[5], collections[0], collections[0]);

        // Assert: Liberation, Emoji, then Brand Sans (both faces), then Theme Serif
        Assert.Equal(4, chain.StageCount);
        Assert.Equal(
            ["Liberation Sans", "Liberation Serif", "Liberation Mono", "Noto Emoji", "Brand Sans", "Theme Serif"],
            chain.Faces.Select(face => face.Family).Distinct());
        Assert.Equal(12 + 1 + 3, chain.Faces.Count);
    }

    /// <summary>
    ///     Proves that the constructor makes one stage for each collection in the order given, drops a face that an
    ///     earlier collection holds, and adds no stage for a collection that has nothing new.
    /// </summary>
    [Fact]
    public void FontFallbackChain_Constructor_CallerOrder_IsKept()
    {
        // Arrange
        var emoji = SelectionTestFonts.Single("Noto Emoji", false, 0x274C);
        var math = SelectionTestFonts.Single("Noto Sans Math", null, 0x221D);
        var again = SelectionTestFonts.Collection("Again", emoji.Faces[0], math.Faces[0]);

        // Act
        var chain = new FontFallbackChain([emoji, math, again]);

        // Assert: the stages are in the order given, and the third collection adds nothing
        Assert.Equal(2, chain.StageCount);
        Assert.Equal(["Noto Emoji", "Noto Sans Math"], chain.Faces.Select(face => face.Family));
    }

    /// <summary>
    ///     Proves that the constructor and the factory reject null arguments and null collections.
    /// </summary>
    [Fact]
    public void FontFallbackChain_NullArguments_AreRejected()
    {
        // Act / Assert
        var collection = SelectionTestFonts.Single("Noto Emoji", false);
        Assert.Throws<ArgumentNullException>("stagesInOrder", () => new FontFallbackChain(null!));
        Assert.Throws<ArgumentException>("collections", () => FontFallbackChain.CreateStandard(collection, null!));
        Assert.Throws<ArgumentNullException>("collections", () => FontFallbackChain.CreateStandard((FontCollection[])null!));
        Assert.Throws<ArgumentNullException>("collections", () => FontFallbackChain.CreateStandard((IEnumerable<FontCollection>)null!));
        Assert.Throws<ArgumentException>("stagesInOrder", () => new FontFallbackChain(new FontCollection[] { collection, null! }));
        Assert.Throws<ArgumentNullException>("faces", () => FontFallbackChain.Empty.Append(null!));
        Assert.Throws<ArgumentNullException>("faces", () => FontFallbackChain.Empty.Prepend(null!));
        Assert.Throws<ArgumentException>("faces", () => FontFallbackChain.Empty.Append(new FontFace[] { null! }));
        Assert.Throws<ArgumentNullException>("primary", () => FontFallbackChain.Empty.GetCandidates(null!));
    }

    /// <summary>
    ///     Proves that the empty chain has no stage, no default face, and no candidate.
    /// </summary>
    [Fact]
    public void FontFallbackChain_Empty_OffersNothing()
    {
        // Arrange
        var face = SelectionTestFonts.Face("Some Font");

        // Act / Assert
        Assert.Equal(0, FontFallbackChain.Empty.StageCount);
        Assert.Null(FontFallbackChain.Empty.FindDefault(false, false, false, false));
        Assert.Empty(FontFallbackChain.Empty.GetCandidates(face));
    }

    /// <summary>
    ///     Proves that appending faces returns a new chain with one stage for each family after the existing stages, leaves
    ///     the original unchanged, skips a face the chain already holds, and returns the same chain when nothing is new.
    /// </summary>
    [Fact]
    public void FontFallbackChain_Append_AddsStagesAfterTheExistingOnes()
    {
        // Arrange
        var chain = SelectionTestFonts.StandardChain();
        var cjk = SelectionTestFonts.Face("Brand CJK", name: "cjk.ttf", codePoints: [0x4E2D]);
        var cjkBold = SelectionTestFonts.Face("brand cjk", bold: true, name: "cjk-bold.ttf", codePoints: [0x4E2D]);
        var other = SelectionTestFonts.Face("Other", name: "other.ttf");

        // Act
        var appended = chain.Append([cjk, other, cjkBold, cjk, chain.Faces[0]]);

        // Assert
        Assert.Equal(6, chain.StageCount);
        Assert.Equal(8, appended.StageCount);
        Assert.Equal(chain.Faces, appended.Faces.Take(chain.Faces.Count));
        Assert.Equal(
            new[] { cjk, cjkBold, other },
            appended.Faces.Skip(chain.Faces.Count));
        Assert.Same(chain, chain.Append(Array.Empty<FontFace>()));
        Assert.Same(chain, chain.Append([chain.Faces[3]]));
    }

    /// <summary>
    ///     Proves that prepending faces returns a new chain with the stages before the existing ones, and that the first
    ///     stage then supplies the default face.
    /// </summary>
    [Fact]
    public void FontFallbackChain_Prepend_AddsStagesBeforeTheExistingOnes()
    {
        // Arrange
        var chain = SelectionTestFonts.StandardChain();
        var theme = SelectionTestFonts.Face("Theme Sans", name: "theme.ttf", codePoints: [0x41]);

        // Act
        var prepended = chain.Prepend([theme]);

        // Assert
        Assert.Equal(7, prepended.StageCount);
        Assert.Same(theme, prepended.Faces[0]);
        Assert.Same(theme, prepended.FindDefault(false, false, false, false));
        Assert.Equal("Liberation Sans", chain.FindDefault(false, false, false, false)!.Family);
        Assert.Same(chain, chain.Prepend(Array.Empty<FontFace>()));
    }

    /// <summary>
    ///     Proves that the default face is the face of the first stage whose design matches and whose style is closest,
    ///     for every design and style of the Liberation fonts.
    /// </summary>
    [Fact]
    public void FontFallbackChain_FindDefault_ChoosesDesignThenStyleInTheFirstStage()
    {
        // Arrange
        var chain = SelectionTestFonts.StandardChain();

        // Act / Assert
        foreach (var (serif, fixedPitch, family) in new[]
        {
            (false, false, "Liberation Sans"), (true, false, "Liberation Serif"), (false, true, "Liberation Mono"),
            (true, true, "Liberation Mono"),
        })
        {
            foreach (var (bold, italic) in new[] { (false, false), (true, false), (false, true), (true, true) })
            {
                var face = chain.FindDefault(serif, fixedPitch, bold, italic)!;
                Assert.Equal((family, bold, italic), (face.Family, face.IsBold, face.IsItalic));
            }
        }
    }

    /// <summary>
    ///     Proves that a design or style that the first stage lacks falls back to the closest face of that stage, and that
    ///     the first of equally close faces wins.
    /// </summary>
    [Fact]
    public void FontFallbackChain_FindDefault_MissingDesignOrStyle_FallsBackToTheClosestFace()
    {
        // Arrange: a first stage with a sans-serif regular and a sans-serif bold face
        var regular = SelectionTestFonts.Face("Only Sans", name: "regular.ttf");
        var bold = SelectionTestFonts.Face("Only Sans", bold: true, name: "bold.ttf");
        var chain = new FontFallbackChain([SelectionTestFonts.Collection("Only", regular, bold)]);

        // Act / Assert: the serif and monospace requests get a sans face of the closest style
        Assert.Same(regular, chain.FindDefault(true, false, false, false));
        Assert.Same(bold, chain.FindDefault(false, true, true, false));
        Assert.Same(regular, chain.FindDefault(false, false, false, true));
        Assert.Same(bold, chain.FindDefault(false, false, true, true));

        // Two faces that are equally close: the first one wins
        var first = SelectionTestFonts.Face("Alpha Sans", name: "alpha.ttf");
        var second = SelectionTestFonts.Face("Beta Sans", name: "beta.ttf");
        var tie = new FontFallbackChain([SelectionTestFonts.Collection("Tie", first, second)]);
        Assert.Same(first, tie.FindDefault(false, false, false, false));
        Assert.Same(first, tie.FindDefault(true, false, true, true));
    }

    /// <summary>
    ///     Proves that the candidates of a face are the best face of every stage for its design and style, in stage order,
    ///     and that a monospace bold primary gets Liberation Mono Bold first.
    /// </summary>
    [Fact]
    public void FontFallbackChain_GetCandidates_OneBestFacePerStageForTheDesignAndStyle()
    {
        // Arrange
        var chain = SelectionTestFonts.StandardChain();
        var primary = SelectionTestFonts.Face("Some Mono", bold: true, fixedPitch: true, name: "mono.ttf");

        // Act
        var candidates = chain.GetCandidates(primary);

        // Assert
        Assert.Equal(6, candidates.Count);
        Assert.Equal(("Liberation Mono", true, false), (candidates[0].Family, candidates[0].IsBold, candidates[0].IsItalic));
        Assert.Equal(
            ["Noto Sans", "Noto Sans Math", "Noto Sans Symbols", "Noto Sans Symbols 2", "Noto Emoji"],
            candidates.Skip(1).Select(face => face.Family));
        var serifItalic = chain.GetCandidates(SelectionTestFonts.Face("Some Serif", italic: true, serif: true, name: "serif.ttf"))[0];
        Assert.Equal(("Liberation Serif", false, true), (serifItalic.Family, serifItalic.IsBold, serifItalic.IsItalic));
        var unknown = chain.GetCandidates(SelectionTestFonts.Face("Unknown Design", serif: null, name: "unknown.ttf"))[0];
        Assert.Equal("Liberation Sans", unknown.Family);
    }

    /// <summary>
    ///     Proves that the primary face is never its own candidate: the face itself, another object for the same font file,
    ///     and the face of a stage that is the primary all leave their stage out.
    /// </summary>
    [Fact]
    public void FontFallbackChain_GetCandidates_PrimaryFace_IsExcludedByIdentity()
    {
        // Arrange
        var chain = SelectionTestFonts.StandardChain();
        var member = chain.FindDefault(false, false, false, false)!;
        using var directory = new TempFontDirectory();
        var path = directory.Write(SelectionTestFonts.Font("File Face", codePoints: [0x41]), "file.ttf");
        var first = FontFace.FromFile(path);
        var second = FontFace.FromFile(path);
        var withFile = chain.Append([first]);

        // Act
        var forMember = chain.GetCandidates(member);
        var forFirst = withFile.GetCandidates(first);
        var forSecond = withFile.GetCandidates(second);

        // Assert: the member's own stage offers nothing, and neither does the stage of the same file
        Assert.Equal(5, forMember.Count);
        Assert.DoesNotContain(member, forMember);
        Assert.Equal(6, forFirst.Count);
        Assert.DoesNotContain(first, forFirst);
        Assert.Equal(6, forSecond.Count);
        Assert.DoesNotContain(first, forSecond);
        Assert.NotSame(first, second);
    }

    /// <summary>
    ///     Proves that a face is recognized by its font data and not by its family: the alias of a face of the chain, and
    ///     a copy of the same bytes under another name, are excluded as the primary face and are not added to the chain
    ///     again.
    /// </summary>
    [Fact]
    public void FontFallbackChain_GetCandidates_AliasOrCopyOfAChainFace_IsTheSameFace()
    {
        // Arrange: the default face of the chain, an alias of it, and a copy of its bytes
        var chain = SelectionTestFonts.StandardChain();
        var member = chain.FindDefault(false, false, false, false)!;
        var alias = member.WithFamily("Brand");
        var copy = FontFace.FromBytes(member.ReadAllBytes(), "copy.ttf");

        // Act
        var forAlias = chain.GetCandidates(alias);
        var forCopy = chain.GetCandidates(copy);

        // Assert: the stage of the member offers nothing for either, and neither is added to the chain
        Assert.Equal(5, forAlias.Count);
        Assert.DoesNotContain(member, forAlias);
        Assert.Equal(5, forCopy.Count);
        Assert.DoesNotContain(member, forCopy);
        Assert.Same(chain, chain.Append([alias, copy]));
        Assert.Same(chain, chain.Prepend([alias, copy]));
    }

    /// <summary>
    ///     Proves that the result of a request is the same on every thread and for every call.
    /// </summary>
    [Fact]
    public void FontFallbackChain_GetCandidates_ConcurrentCalls_AreDeterministic()
    {
        // Arrange
        var chain = SelectionTestFonts.StandardChain();
        var primary = SelectionTestFonts.Face("Some Font", bold: true, serif: true, name: "primary.ttf");
        var results = new IReadOnlyList<FontFace>[64];

        // Act
        Parallel.For(0, results.Length, index => results[index] = chain.GetCandidates(primary));

        // Assert
        Assert.All(results, result => Assert.Equal(results[0], result));
        Assert.Equal(6, results[0].Count);
    }
}
