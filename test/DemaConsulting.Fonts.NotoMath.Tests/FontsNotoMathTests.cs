namespace DemaConsulting.Fonts.NotoMath.Tests;

/// <summary>
///     System-level tests of the DemaConsulting.Fonts.NotoMath package: they use the public API the way a consumer does.
/// </summary>
public class FontsNotoMathTests
{
    /// <summary>
    ///     Validates that the package exposes one Regular face: Noto Sans Math.
    /// </summary>
    [Fact]
    public void FontsNotoMath_SystemIntegration_Collection_ExposesRegularFace()
    {
        // Arrange / Act
        var faces = NotoMathFonts.Collection.Faces;

        // Assert: one family in the Regular style only
        Assert.Multiple(
            () => Assert.Single(faces),
            () => Assert.Equal("Noto Sans Math", faces[0].Family),
            () => Assert.False(faces[0].IsBold || faces[0].IsItalic));
    }

    /// <summary>
    ///     Validates that the named face is the face of the collection.
    /// </summary>
    [Fact]
    public void FontsNotoMath_SystemIntegration_NamedFace_IsFaceOfTheCollection()
    {
        // Act / Assert: the same instance
        Assert.Same(NotoMathFonts.Math, Assert.Single(NotoMathFonts.Collection.Faces));
    }

    /// <summary>
    ///     Validates that Find returns the face of the requested family and exact style.
    /// </summary>
    [Fact]
    public void FontsNotoMath_SystemIntegration_Find_ReturnsMatchingFace()
    {
        // Act / Assert: exact style, family case ignored, no face for another family or another style
        Assert.Multiple(
            () => Assert.Same(NotoMathFonts.Math, NotoMathFonts.Collection.Find("Noto Sans Math", false, false)),
            () => Assert.Same(NotoMathFonts.Math, NotoMathFonts.Collection.Find("noto sans math", false, false)),
            () => Assert.Same(NotoMathFonts.Math, NotoMathFonts.Collection.Find(NotoMathFonts.MathFamily, false, false)),
            () => Assert.Null(NotoMathFonts.Collection.Find("Noto Sans Math", true, false)),
            () => Assert.Null(NotoMathFonts.Collection.Find("Noto Sans", false, false)));
    }

    /// <summary>
    ///     Validates that opening the face gives the font file: a TrueType font that starts with the sfnt version 1.0.
    /// </summary>
    [Fact]
    public void FontsNotoMath_SystemIntegration_OpenFace_StreamsTrueTypeFontFile()
    {
        // Act: read the first four bytes of every face
        Assert.All(NotoMathFonts.Collection.Faces, face =>
        {
            using var stream = face.Open();
            var header = new byte[4];
            var read = stream.Read(header, 0, header.Length);

            // Assert: sfnt version 0x00010000, which identifies TrueType outlines
            Assert.Equal(4, read);
            Assert.Equal(new byte[] { 0, 1, 0, 0 }, header);
        });
    }

    /// <summary>
    ///     Validates that the license text is the SIL Open Font License.
    /// </summary>
    [Fact]
    public void FontsNotoMath_SystemIntegration_LicenseText_IsOpenFontLicense()
    {
        // Act / Assert
        Assert.Contains("SIL OPEN FONT LICENSE", NotoMathFonts.Collection.LicenseText, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the provenance document names every font file of the package.
    /// </summary>
    [Fact]
    public void FontsNotoMath_SystemIntegration_Provenance_ListsEveryFontFile()
    {
        // Arrange
        var provenance = NotoMathFonts.Collection.Provenance;

        // Act / Assert: each face's file name and checksum appear together in one line of the provenance
        Assert.All(NotoMathFonts.Collection.Faces, face =>
            Assert.Contains(face.Sha256 + "  " + face.FileName, provenance, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that many threads can use the package at the same time and see the same results.
    /// </summary>
    [Fact]
    public async Task FontsNotoMath_SystemIntegration_ConcurrentAccess_ReturnsConsistentResults()
    {
        // Act: each task finds the face and reads its checksum and the license text
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () => (Face: NotoMathFonts.Collection.Find("Noto Sans Math", false, false), NotoMathFonts.Math.Sha256, NotoMathFonts.Collection.LicenseText),
                TestContext.Current.CancellationToken)));

        // Assert
        Assert.All(results, result =>
        {
            Assert.Same(NotoMathFonts.Math, result.Face);
            Assert.Equal(results[0].Sha256, result.Sha256);
            Assert.Same(results[0].LicenseText, result.LicenseText);
        });
    }
}
