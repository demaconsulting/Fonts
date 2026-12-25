using DemaConsulting.Fonts.Liberation;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for the family and style override of <see cref="FontFace"/>: <see cref="FontFace.WithFamily"/>,
///     <see cref="FontFace.WithStyle(bool, bool)"/>, and <see cref="FontFace.OriginalFamily"/>.
/// </summary>
public class FontFaceFamilyTests
{
    /// <summary>
    ///     Validates that WithFamily returns a face over the same data under another family name, with every other
    ///     property of the face unchanged, and leaves the original face as it was.
    /// </summary>
    [Fact]
    public void FontFace_WithFamily_ValidName_ReturnsTheSameFontUnderTheAlias()
    {
        // Arrange: a face from bytes that has a family of its own and covers A
        var content = SelectionTestFonts.Font("Brand Sans Pro", bold: true, codePoints: [0x41]);
        var original = FontFace.FromBytes(content, "BrandSansPro-Bold.ttf");

        // Act
        var alias = original.WithFamily("Brand");

        // Assert: the alias has the new family and everything else of the original
        Assert.Multiple(
            () => Assert.NotSame(original, alias),
            () => Assert.Equal("Brand", alias.Family),
            () => Assert.Equal("Brand Sans Pro", alias.OriginalFamily),
            () => Assert.Equal("Brand Sans Pro", original.Family),
            () => Assert.Equal("Brand Sans Pro", original.OriginalFamily),
            () => Assert.Equal((true, false), (alias.IsBold, alias.IsItalic)),
            () => Assert.Equal("BrandSansPro-Bold.ttf", alias.FileName),
            () => Assert.Equal(original.License, alias.License),
            () => Assert.Equal(original.FaceIndex, alias.FaceIndex),
            () => Assert.Null(alias.FilePath),
            () => Assert.Equal(original.WeightClass, alias.WeightClass),
            () => Assert.Equal(original.IsEmbeddable, alias.IsEmbeddable),
            () => Assert.Equal(original.Length, alias.Length),
            () => Assert.Equal(original.Sha256, alias.Sha256),
            () => Assert.Equal(content, alias.ReadAllBytes()),
            () => Assert.True(alias.Covers(0x41)),
            () => Assert.False(alias.Covers(0x42)));
    }

    /// <summary>
    ///     Validates that WithFamily keeps the face index and the file path of a face from a file, and the license and name
    ///     of an embedded face, and that the original family stays the original through repeated aliases.
    /// </summary>
    [Fact]
    public void FontFace_WithFamily_FileAndEmbeddedFaces_KeepTheirDescriptionAndTheOriginalFamily()
    {
        // Arrange: a face of a collection file and an embedded face
        using var directory = new TempFontDirectory();
        var path = directory.Write(
            SyntheticFontBuilder.Ttc([SelectionTestFonts.Font("Alpha"), SelectionTestFonts.Font("Beta", bold: true)]),
            "c.ttc");
        var member = FontFace.FromFile(path, 1);
        var embedded = LiberationFonts.SansBold;

        // Act
        var memberAlias = member.WithFamily("First").WithFamily("Second");
        var embeddedAlias = embedded.WithFamily("Brand");

        // Assert
        Assert.Multiple(
            () => Assert.Equal("Second", memberAlias.Family),
            () => Assert.Equal("Beta", memberAlias.OriginalFamily),
            () => Assert.Equal(1, memberAlias.FaceIndex),
            () => Assert.Equal(member.FilePath, memberAlias.FilePath),
            () => Assert.True(member.IsSameData(memberAlias)),
            () => Assert.Equal("Brand", embeddedAlias.Family),
            () => Assert.Equal("Liberation Sans", embeddedAlias.OriginalFamily),
            () => Assert.Equal(embedded.License, embeddedAlias.License),
            () => Assert.Equal(embedded.FileName, embeddedAlias.FileName),
            () => Assert.Equal(embedded.Sha256, embeddedAlias.Sha256),
            () => Assert.True(embeddedAlias.IsBold));
    }

    /// <summary>
    ///     Validates that WithFamily returns the same face when the family is already the family of the face, and that the
    ///     comparison is exact (a different case is another name).
    /// </summary>
    [Fact]
    public void FontFace_WithFamily_SameName_ReturnsTheSameFace()
    {
        // Arrange
        var face = SelectionTestFonts.Face("Brand");

        // Act / Assert
        Assert.Same(face, face.WithFamily("Brand"));
        Assert.NotSame(face, face.WithFamily("BRAND"));
        Assert.Equal("BRAND", face.WithFamily("BRAND").Family);
    }

    /// <summary>
    ///     Validates that WithFamily rejects a null name with ArgumentNullException and an empty or white-space name with
    ///     ArgumentException.
    /// </summary>
    [Fact]
    public void FontFace_WithFamily_InvalidName_ThrowsArgumentExceptions()
    {
        // Arrange
        var face = SelectionTestFonts.Face("Brand");

        // Act / Assert
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>("family", () => face.WithFamily(null!)),
            () => Assert.Throws<ArgumentException>("family", () => face.WithFamily(string.Empty)),
            () => Assert.Throws<ArgumentException>("family", () => face.WithFamily("  \t")));
    }

    /// <summary>
    ///     Validates that a face and its alias are not equal (the family is part of the identity) but are the same font
    ///     data, and that two aliases that are made the same way from copies of the bytes are equal.
    /// </summary>
    [Fact]
    public void FontFace_WithFamily_Alias_IsAnotherValueOverTheSameData()
    {
        // Arrange: a face and two aliases, one of them made from a copy of the bytes
        var content = SelectionTestFonts.Font("Brand Sans Pro", codePoints: [0x41]);
        var original = FontFace.FromBytes(content, "brand.ttf");
        var alias = original.WithFamily("Brand");
        var aliasOfCopy = FontFace.FromBytes((byte[])content.Clone(), "copy.ttf").WithFamily("Brand");
        var otherAlias = FontFace.FromBytes((byte[])content.Clone(), "copy.ttf").WithFamily("Other");

        // Act / Assert
        Assert.Multiple(
            () => Assert.NotEqual(original, alias),
            () => Assert.NotEqual(alias, original),
            () => Assert.Equal(alias, aliasOfCopy),
            () => Assert.Equal(alias.GetHashCode(), aliasOfCopy.GetHashCode()),
            () => Assert.NotEqual(alias, otherAlias),
            () => Assert.True(original.IsSameData(alias)),
            () => Assert.True(alias.IsSameData(otherAlias)));
    }

    /// <summary>
    ///     Validates that WithStyle returns a face over the same data with the given bold and italic flags, with every
    ///     other property unchanged, including the family and the properties that describe the font data.
    /// </summary>
    [Fact]
    public void FontFace_WithStyle_Flags_ReturnTheSameFontInTheGivenStyle()
    {
        // Arrange: a regular face from bytes that covers A
        var content = SelectionTestFonts.Font("Brand Sans Pro", codePoints: [0x41]);
        var original = FontFace.FromBytes(content, "BrandSansPro-Regular.ttf");

        // Act
        var bold = original.WithStyle(bold: true, italic: false);
        var boldItalic = original.WithStyle(bold: true, italic: true);

        // Assert: the style is the given one, and the font is the same
        Assert.Multiple(
            () => Assert.NotSame(original, bold),
            () => Assert.Equal((false, false), (original.IsBold, original.IsItalic)),
            () => Assert.Equal((true, false), (bold.IsBold, bold.IsItalic)),
            () => Assert.Equal((true, true), (boldItalic.IsBold, boldItalic.IsItalic)),
            () => Assert.Equal("Brand Sans Pro", bold.Family),
            () => Assert.Equal("Brand Sans Pro", bold.OriginalFamily),
            () => Assert.Equal(original.SubfamilyName, bold.SubfamilyName),
            () => Assert.Equal(original.WeightClass, bold.WeightClass),
            () => Assert.Equal(original.FileName, bold.FileName),
            () => Assert.Equal(original.Sha256, bold.Sha256),
            () => Assert.Equal(content, bold.ReadAllBytes()),
            () => Assert.True(bold.Covers(0x41)),
            () => Assert.False(bold.Covers(0x42)));
    }

    /// <summary>
    ///     Validates that WithStyle returns the same face when the face has that style already, and that it keeps the
    ///     index and the path of a face of a collection file.
    /// </summary>
    [Fact]
    public void FontFace_WithStyle_SameStyleOrFileFace_ReturnsTheSameFaceOrKeepsTheDescription()
    {
        // Arrange: a bold face and a face of a collection file
        using var directory = new TempFontDirectory();
        var path = directory.Write(
            SyntheticFontBuilder.Ttc([SelectionTestFonts.Font("Alpha"), SelectionTestFonts.Font("Beta")]),
            "c.ttc");
        var member = FontFace.FromFile(path, 1);
        var boldFace = SelectionTestFonts.Face("Brand", bold: true);

        // Act
        var restyled = member.WithStyle(bold: false, italic: true);

        // Assert
        Assert.Multiple(
            () => Assert.Same(boldFace, boldFace.WithStyle(bold: true, italic: false)),
            () => Assert.NotSame(boldFace, boldFace.WithStyle(bold: true, italic: true)),
            () => Assert.Equal(1, restyled.FaceIndex),
            () => Assert.Equal(member.FilePath, restyled.FilePath),
            () => Assert.True(member.IsSameData(restyled)),
            () => Assert.True(restyled.IsItalic));
    }

    /// <summary>
    ///     Validates that WithFamily and WithStyle can be combined in either order, with the same result, and that the
    ///     original family stays the original.
    /// </summary>
    [Fact]
    public void FontFace_WithFamilyAndWithStyle_EitherOrder_GiveTheSameFace()
    {
        // Arrange
        var original = SelectionTestFonts.Face("Brand Sans Pro", codePoints: [0x41]);

        // Act
        var familyFirst = original.WithFamily("Brand").WithStyle(bold: true, italic: true);
        var styleFirst = original.WithStyle(bold: true, italic: true).WithFamily("Brand");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(familyFirst, styleFirst),
            () => Assert.Equal("Brand", styleFirst.Family),
            () => Assert.Equal("Brand Sans Pro", styleFirst.OriginalFamily),
            () => Assert.Equal((true, true), (styleFirst.IsBold, styleFirst.IsItalic)),
            () => Assert.Equal("Brand", familyFirst.Family),
            () => Assert.Equal("Brand Sans Pro", familyFirst.OriginalFamily),
            () => Assert.Equal((true, true), (familyFirst.IsBold, familyFirst.IsItalic)));
    }

    /// <summary>
    ///     Validates that the style override is what selection sees: <see cref="FontCollection.Find(string, bool, bool)"/> and
    ///     <see cref="SystemFontCatalog.FindInFamily(IReadOnlyList{FontFace}, string, bool, bool, bool)"/> match the flags of the override, not those of the font file.
    /// </summary>
    [Fact]
    public void FontFace_WithStyle_Override_IsHonoredByFindAndFindInFamily()
    {
        // Arrange: two regular files, restyled as the bold and the italic slot of one family
        var bold = SelectionTestFonts.Face("Brand", codePoints: [0x41]).WithStyle(bold: true, italic: false);
        var italic = SelectionTestFonts.Face("Brand", codePoints: [0x42]).WithStyle(bold: false, italic: true);
        var collection = SelectionTestFonts.Collection("Brand", bold, italic);
        IReadOnlyList<FontFace> list = [bold, italic];

        // Act / Assert: each style is found by its override
        Assert.Multiple(
            () => Assert.Same(bold, collection.Find("Brand", bold: true, italic: false)),
            () => Assert.Same(italic, collection.Find("brand", bold: false, italic: true)),
            () => Assert.Null(collection.Find("Brand", bold: false, italic: false)),
            () => Assert.Same(bold, SystemFontCatalog.FindInFamily(list, "BRAND", bold: true, italic: false)),
            () => Assert.Same(italic, SystemFontCatalog.FindInFamily(list, "BRAND", bold: false, italic: true)));
    }

    /// <summary>
    ///     Validates the duplicate rule of a collection with overrides: it compares the family and the style of the
    ///     faces as they are, so two files restyled into one slot collide, and one file in two styles does not.
    /// </summary>
    [Fact]
    public void FontFace_WithStyle_InCollection_UsesTheOverrideForUniqueness()
    {
        // Arrange: one file in two styles, and two files in one style
        var regular = SelectionTestFonts.Face("Brand", codePoints: [0x41]);
        var asBold = regular.WithStyle(bold: true, italic: false);
        var other = SelectionTestFonts.Face("Brand", codePoints: [0x42]).WithStyle(bold: true, italic: false);

        // Act
        var collection = SelectionTestFonts.Collection("Brand", regular, asBold);

        // Assert
        Assert.Same(asBold, collection.Find("Brand", bold: true, italic: false));
        Assert.Same(regular, collection.Find("Brand", bold: false, italic: false));
        Assert.Throws<ArgumentException>(() => SelectionTestFonts.Collection("Brand", asBold, other));
    }

    /// <summary>
    ///     Validates the uniqueness rule of a collection with aliases: it uses the family name, so a face and its alias can
    ///     be in one collection, and two different fonts with the same alias and style cannot.
    /// </summary>
    [Fact]
    public void FontFace_WithFamily_InCollection_UsesTheAliasForUniqueness()
    {
        // Arrange: a font, its alias, and another font with the same alias
        var original = SelectionTestFonts.Face("Brand Sans Pro", codePoints: [0x41]);
        var alias = original.WithFamily("Brand");
        var otherFont = SelectionTestFonts.Face("Other", codePoints: [0x42]).WithFamily("Brand");

        // Act
        var collection = SelectionTestFonts.Collection("Brand", original, alias);

        // Assert
        Assert.Same(alias, collection.Find("brand", bold: false, italic: false));
        Assert.Same(original, collection.Find("Brand Sans Pro", bold: false, italic: false));
        Assert.Throws<ArgumentException>(() => SelectionTestFonts.Collection("Brand", alias, otherFont));
    }
}
