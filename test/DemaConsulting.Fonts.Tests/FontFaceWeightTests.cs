using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for the weight of <see cref="FontFace"/>: <see cref="FontFace.Weight"/>, the embedded constructor that
///     takes a weight, and <see cref="FontFace.WithStyle(int, bool)"/> with the weight rule of
///     <see cref="FontFace.WithStyle(bool, bool)"/>.
/// </summary>
public class FontFaceWeightTests
{
    /// <summary>The <c>OS/2</c> <c>fsSelection</c> bit of a bold face.</summary>
    private const int SelectionBold = 0x20;

    /// <summary>The <c>OS/2</c> <c>fsSelection</c> bit of a regular face.</summary>
    private const int SelectionRegular = 0x40;

    /// <summary>
    ///     Builds a synthetic font whose weight class and bold bit are chosen independently.
    /// </summary>
    /// <param name="weightClass">The <c>usWeightClass</c> of the <c>OS/2</c> table.</param>
    /// <param name="boldBit">Whether the <c>fsSelection</c> bold bit is set.</param>
    /// <returns>The font file.</returns>
    private static byte[] Font(int weightClass, bool boldBit)
    {
        var builder = SyntheticFontBuilder.MinimalValid();
        builder.AddTable("name", SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Weighted"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, boldBit ? "Bold" : "Regular"),
        }));
        builder.AddTable("OS/2", SyntheticFontBuilder.Os2(weightClass, boldBit ? SelectionBold : SelectionRegular));
        builder.AddTable("post", SyntheticFontBuilder.Post(0));
        return builder.Build();
    }

    /// <summary>
    ///     Creates an embedded face of a weight; its data is never read by these tests.
    /// </summary>
    /// <param name="weight">The weight.</param>
    /// <param name="italic">Whether the face is italic.</param>
    /// <returns>The face.</returns>
    private static FontFace Embedded(int weight, bool italic = false) =>
        new(SampleFonts.Assembly, SampleFonts.RegularResource, "Weighted", weight, italic, "Weighted.bin", "OFL-1.1");

    /// <summary>
    ///     Validates that the weight that each font package declares for an embedded face is the weight class that the font
    ///     itself declares, so that a declared weight can be trusted without reading the font.
    /// </summary>
    [Fact]
    public void FontFace_Weight_BundledFaces_EqualTheWeightClassOfTheFont()
    {
        // Arrange / Act: every face of the five font packages
        var mismatches = BundledFontData.Faces
            .Where(face => face.Weight != face.WeightClass || face.IsBold != (face.Weight >= 600))
            .Select(face => $"{face.FileName}: weight {face.Weight}, class {face.WeightClass}")
            .ToList();

        // Assert: none differs
        Assert.Empty(mismatches);
    }

    /// <summary>
    ///     Validates that the embedded constructor with a bold flag gives the weight 700 for bold and 400 otherwise.
    /// </summary>
    [Fact]
    public void FontFace_Weight_EmbeddedFaceWithBoldFlag_IsSevenHundredOrFourHundred()
    {
        // Arrange / Act
        var regular = SampleFonts.CreateRegular();
        var bold = SampleFonts.CreateBold();

        // Assert: the weight follows the flag, and the flag follows the weight
        Assert.Multiple(
            () => Assert.Equal(400, regular.Weight),
            () => Assert.False(regular.IsBold),
            () => Assert.Equal(700, bold.Weight),
            () => Assert.True(bold.IsBold));
    }

    /// <summary>
    ///     Validates that the embedded constructor with a weight reports the weight, that bold means 600 or more, and that
    ///     the font data is not read.
    /// </summary>
    [Theory]
    [InlineData(1, false)]
    [InlineData(300, false)]
    [InlineData(400, false)]
    [InlineData(500, false)]
    [InlineData(599, false)]
    [InlineData(600, true)]
    [InlineData(700, true)]
    [InlineData(800, true)]
    [InlineData(1000, true)]
    public void FontFace_Weight_EmbeddedFaceWithWeight_IsTheDeclaredWeightAndBoldFollowsIt(int weight, bool expectedBold)
    {
        // Arrange: a face whose resource is a stand-in that is not a font, so reading the header would fail
        var face = Embedded(weight);

        // Act / Assert: the declared weight and the derived flag are known without reading the font
        Assert.Multiple(
            () => Assert.Equal(weight, face.Weight),
            () => Assert.Equal(expectedBold, face.IsBold),
            () => Assert.False(face.IsItalic));
    }

    /// <summary>
    ///     Validates that a face from a file or from bytes takes its weight from the weight class of the font.
    /// </summary>
    [Fact]
    public void FontFace_Weight_FileAndBytesFaces_FollowTheWeightClassOfTheFont()
    {
        // Arrange: fonts of the weight classes 300 (light), 450, 700, and 800 (extra bold), written to files as well
        using var directory = new TempFontDirectory();
        var classes = new[] { 300, 450, 700, 800 };

        foreach (var weightClass in classes)
        {
            // Act
            var data = Font(weightClass, boldBit: weightClass >= 700);
            var fromBytes = FontFace.FromBytes(data, $"w{weightClass}.ttf");
            var fromFile = FontFace.FromFile(directory.Write(data, $"w{weightClass}.ttf"));

            // Assert: the effective weight is the weight class, and the class itself is reported as well
            Assert.Multiple(
                () => Assert.Equal(weightClass, fromBytes.Weight),
                () => Assert.Equal(weightClass, fromFile.Weight),
                () => Assert.Equal(weightClass, fromBytes.WeightClass),
                () => Assert.Equal(weightClass >= 600, fromBytes.IsBold));
        }
    }

    /// <summary>
    ///     Validates that a font that is flagged bold but has a lighter weight class gets the weight 700, so that the
    ///     bold flag is always true exactly when the weight is 600 or more.
    /// </summary>
    [Fact]
    public void FontFace_Weight_BoldFontWithLightClass_IsRaisedToSevenHundred()
    {
        // Arrange: the bold bit is set while usWeightClass says 300
        var data = Font(300, boldBit: true);

        // Act
        var face = FontFace.FromBytes(data, "bold-light.ttf");

        // Assert: the effective weight is 700, and the weight class of the font is untouched
        Assert.Multiple(
            () => Assert.True(face.IsBold),
            () => Assert.Equal(700, face.Weight),
            () => Assert.Equal(300, face.WeightClass));
    }

    /// <summary>
    ///     Validates that a style override changes the weight that selection sees but not the weight class that the font
    ///     declares.
    /// </summary>
    [Fact]
    public void FontFace_Weight_WithStyleOverride_KeepsTheWeightClassOfTheFont()
    {
        // Arrange: a regular font
        var face = FontFace.FromBytes(Font(400, boldBit: false), "regular.ttf");

        // Act
        var light = face.WithStyle(300, false);
        var bold = face.WithStyle(true, false);

        // Assert: the font data (weight class, subfamily) is the font's, the weight is the label
        Assert.Multiple(
            () => Assert.Equal(300, light.Weight),
            () => Assert.Equal(700, bold.Weight),
            () => Assert.Equal(400, light.WeightClass),
            () => Assert.Equal(400, bold.WeightClass),
            () => Assert.Equal(face.SubfamilyName, light.SubfamilyName));
    }

    /// <summary>
    ///     Validates that the weight is part of the identity: equal weights are equal faces with equal hash codes and
    ///     different weights are different faces.
    /// </summary>
    [Fact]
    public void FontFace_Equals_Weight_IsPartOfTheIdentity()
    {
        // Arrange: the same embedded data under the weights 300, 300, 400 and a bold flag (700)
        var light = Embedded(300);
        var lightAgain = Embedded(300);
        var regular = Embedded(400);
        var bold = Embedded(700);
        var boldByFlag = new FontFace(SampleFonts.Assembly, SampleFonts.RegularResource, "Weighted", true, false, "Weighted.bin", "OFL-1.1");

        // Act / Assert: the same weight is equal, another weight is not, and the flag constructor is the weight 700
        Assert.Multiple(
            () => Assert.Equal(light, lightAgain),
            () => Assert.Equal(light.GetHashCode(), lightAgain.GetHashCode()),
            () => Assert.NotEqual(light, regular),
            () => Assert.NotEqual(regular, bold),
            () => Assert.Equal(bold, boldByFlag),
            () => Assert.Equal(bold.GetHashCode(), boldByFlag.GetHashCode()),
            () => Assert.NotEqual(regular.WithStyle(300, false), regular));
    }

    /// <summary>
    ///     Validates that WithStyle with a weight returns a face with that weight and italic flag over the same data, and
    ///     keeps the family and the original family.
    /// </summary>
    [Fact]
    public void FontFace_WithStyle_Weight_ReturnsTheSameFontWithTheGivenWeight()
    {
        // Arrange: a face under an alias
        var face = FontFace.FromBytes(Font(400, boldBit: false), "regular.ttf").WithFamily("Brand");

        // Act
        var light = face.WithStyle(300, false);
        var extraBoldItalic = face.WithStyle(800, true);

        // Assert: new weight and style, same data and family
        Assert.Multiple(
            () => Assert.Equal((300, false, false), (light.Weight, light.IsBold, light.IsItalic)),
            () => Assert.Equal((800, true, true), (extraBoldItalic.Weight, extraBoldItalic.IsBold, extraBoldItalic.IsItalic)),
            () => Assert.Equal("Brand", light.Family),
            () => Assert.Equal(face.OriginalFamily, light.OriginalFamily),
            () => Assert.Equal(face.Sha256, light.Sha256),
            () => Assert.True(light.IsSameData(face)),
            () => Assert.Equal(light, face.WithStyle(300, false)));
    }

    /// <summary>
    ///     Validates that WithStyle with a bold flag changes the weight to 700 or 400 only when the flag differs from
    ///     the face, and keeps the weight when the flag agrees.
    /// </summary>
    [Fact]
    public void FontFace_WithStyle_BoldFlag_ChangesTheWeightOnlyWhenTheFlagDiffers()
    {
        // Arrange: a light face (300, not bold) and an extra bold face (800, bold)
        var light = Embedded(300);
        var extraBold = Embedded(800);

        // Act / Assert: the agreeing flag keeps the weight (and gives the same face), the other flag gives 700 or 400
        Assert.Multiple(
            () => Assert.Same(light, light.WithStyle(false, false)),
            () => Assert.Equal(700, light.WithStyle(true, false).Weight),
            () => Assert.Same(extraBold, extraBold.WithStyle(true, false)),
            () => Assert.Equal(400, extraBold.WithStyle(false, false).Weight),
            () => Assert.Equal(300, light.WithStyle(false, true).Weight),
            () => Assert.Equal(800, extraBold.WithStyle(true, true).Weight));
    }

    /// <summary>
    ///     Validates that WithStyle returns the face itself when the weight and the italic flag are those of the face.
    /// </summary>
    [Fact]
    public void FontFace_WithStyle_SameWeightAndItalic_ReturnsTheSameFace()
    {
        // Arrange
        var face = Embedded(300, italic: true);

        // Act / Assert
        Assert.Multiple(
            () => Assert.Same(face, face.WithStyle(300, true)),
            () => Assert.NotSame(face, face.WithStyle(300, false)),
            () => Assert.NotSame(face, face.WithStyle(301, true)));
    }

    /// <summary>
    ///     Validates that a weight outside 1 to 1000 is refused by the embedded constructor and by WithStyle, and that
    ///     the bounds are accepted.
    /// </summary>
    [Fact]
    public void FontFace_Weight_OutOfRange_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var face = Embedded(400);

        // Act / Assert: 0, 1001, and a negative weight are refused; 1 and 1000 are accepted
        Assert.Multiple(
            () => Assert.Throws<ArgumentOutOfRangeException>(() => Embedded(0)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => Embedded(1001)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => Embedded(-1)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => face.WithStyle(0, false)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => face.WithStyle(1001, false)),
            () => Assert.Equal(1, Embedded(1).Weight),
            () => Assert.Equal(1000, face.WithStyle(1000, false).Weight));
    }

    /// <summary>
    ///     Validates that the embedded constructor with a weight validates its other arguments like the constructor with a
    ///     bold flag does.
    /// </summary>
    [Fact]
    public void FontFace_Constructor_WeightOverloadNullAndEmptyArguments_Throw()
    {
        // Act / Assert
        var assembly = SampleFonts.Assembly;
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => new FontFace(null!, "r", "f", 400, false, "n", "l")),
            () => Assert.Throws<ArgumentNullException>(() => new FontFace(assembly, null!, "f", 400, false, "n", "l")),
            () => Assert.Throws<ArgumentNullException>(() => new FontFace(assembly, "r", null!, 400, false, "n", "l")),
            () => Assert.Throws<ArgumentNullException>(() => new FontFace(assembly, "r", "f", 400, false, null!, "l")),
            () => Assert.Throws<ArgumentNullException>(() => new FontFace(assembly, "r", "f", 400, false, "n", null!)),
            () => Assert.Throws<ArgumentException>(() => new FontFace(assembly, string.Empty, "f", 400, false, "n", "l")),
            () => Assert.Throws<ArgumentException>(() => new FontFace(assembly, "r", string.Empty, 400, false, "n", "l")),
            () => Assert.Throws<ArgumentException>(() => new FontFace(assembly, "r", "f", 400, false, string.Empty, "l")),
            () => Assert.Throws<ArgumentException>(() => new FontFace(assembly, "r", "f", 400, false, "n", string.Empty)));
    }
}
