using DemaConsulting.Fonts.Liberation;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for the family alias of <see cref="FontFace"/>: <see cref="FontFace.WithFamily"/> and
///     <see cref="FontFace.OriginalFamily"/>.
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
            () => Assert.Equal(member.DataKey, memberAlias.DataKey),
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
    ///     Validates that a face and its alias are equal, have the same hash code and the same data key, so that a cache
    ///     keyed by the face or by the data key finds one entry for the font whatever its family name.
    /// </summary>
    [Fact]
    public void FontFace_WithFamily_Alias_IsEqualToTheOriginalAndSharesItsDataKey()
    {
        // Arrange: a face and two aliases, one of them made from a copy of the bytes
        var content = SelectionTestFonts.Font("Brand Sans Pro", codePoints: [0x41]);
        var original = FontFace.FromBytes(content, "brand.ttf");
        var alias = original.WithFamily("Brand");
        var aliasOfCopy = FontFace.FromBytes((byte[])content.Clone(), "copy.ttf").WithFamily("Other");

        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal(original, alias),
            () => Assert.Equal(alias, original),
            () => Assert.Equal(alias, aliasOfCopy),
            () => Assert.Equal(original.GetHashCode(), alias.GetHashCode()),
            () => Assert.Equal(original.DataKey, alias.DataKey),
            () => Assert.Equal(original.DataKey, aliasOfCopy.DataKey),
            () => Assert.NotEqual(alias.Family, aliasOfCopy.Family));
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
