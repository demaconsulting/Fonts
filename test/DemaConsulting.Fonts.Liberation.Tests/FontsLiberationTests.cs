namespace DemaConsulting.Fonts.Liberation.Tests;

/// <summary>
///     System-level tests of the DemaConsulting.Fonts.Liberation package: they use the public API the way a consumer does.
/// </summary>
public class FontsLiberationTests
{
    /// <summary>
    ///     Validates that the package exposes twelve faces: Sans, Serif, and Mono, each in four styles.
    /// </summary>
    [Fact]
    public void FontsLiberation_SystemIntegration_Collection_ExposesTwelveFaces()
    {
        // Arrange / Act
        var faces = LiberationFonts.Collection.Faces;

        // Assert: three families, and each family has the four styles
        Assert.Multiple(
            () => Assert.Equal(12, faces.Count),
            () => Assert.Equal(
                new[] { "Liberation Sans", "Liberation Serif", "Liberation Mono" },
                faces.Select(face => face.Family).Distinct()),
            () => Assert.All(
                faces.GroupBy(face => face.Family),
                group => Assert.Equal(
                    new[] { (false, false), (true, false), (false, true), (true, true) }.OrderBy(style => style),
                    group.Select(face => (face.IsBold, face.IsItalic)).OrderBy(style => style))));
    }

    /// <summary>
    ///     Validates that the named faces are the faces of the collection.
    /// </summary>
    [Fact]
    public void FontsLiberation_SystemIntegration_NamedFaces_AreFacesOfTheCollection()
    {
        // Arrange
        var named = new[]
        {
            LiberationFonts.SansRegular, LiberationFonts.SansBold, LiberationFonts.SansItalic, LiberationFonts.SansBoldItalic,
            LiberationFonts.SerifRegular, LiberationFonts.SerifBold, LiberationFonts.SerifItalic, LiberationFonts.SerifBoldItalic,
            LiberationFonts.MonoRegular, LiberationFonts.MonoBold, LiberationFonts.MonoItalic, LiberationFonts.MonoBoldItalic,
        };

        // Act / Assert: the same twelve instances, in the same order
        Assert.Equal(named, LiberationFonts.Collection.Faces);
    }

    /// <summary>
    ///     Validates that Find returns the face of the requested family and exact style.
    /// </summary>
    [Fact]
    public void FontsLiberation_SystemIntegration_Find_ReturnsMatchingStyles()
    {
        // Act / Assert: exact style, family case ignored, no face for another family
        Assert.Multiple(
            () => Assert.Same(LiberationFonts.SansBold, LiberationFonts.Collection.Find("Liberation Sans", true, false)),
            () => Assert.Same(LiberationFonts.SerifItalic, LiberationFonts.Collection.Find("liberation serif", false, true)),
            () => Assert.Same(LiberationFonts.MonoBoldItalic, LiberationFonts.Collection.Find(LiberationFonts.MonoFamily, true, true)),
            () => Assert.Null(LiberationFonts.Collection.Find("Liberation Narrow", false, false)));
    }

    /// <summary>
    ///     Validates that opening a face gives the font file: a TrueType font that starts with the sfnt version 1.0.
    /// </summary>
    [Fact]
    public void FontsLiberation_SystemIntegration_OpenFace_StreamsTrueTypeFontFile()
    {
        // Act: read the first four bytes of every face
        Assert.All(LiberationFonts.Collection.Faces, face =>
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
    public void FontsLiberation_SystemIntegration_LicenseText_IsOpenFontLicense()
    {
        // Act / Assert
        Assert.Contains("SIL OPEN FONT LICENSE", LiberationFonts.Collection.LicenseText, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the provenance document names every font file of the package.
    /// </summary>
    [Fact]
    public void FontsLiberation_SystemIntegration_Provenance_ListsEveryFontFile()
    {
        // Arrange
        var provenance = LiberationFonts.Collection.Provenance;

        // Act / Assert: each face's file name and checksum appear together in one line of the provenance
        Assert.All(LiberationFonts.Collection.Faces, face =>
            Assert.Contains(face.Sha256 + "  " + face.FileName, provenance, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that many threads can use the package at the same time and see the same results.
    /// </summary>
    [Fact]
    public async Task FontsLiberation_SystemIntegration_ConcurrentAccess_ReturnsConsistentResults()
    {
        // Act: each task finds a face and reads its checksum and the license text
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () => (Face: LiberationFonts.Collection.Find("Liberation Mono", false, false), LiberationFonts.MonoRegular.Sha256, LiberationFonts.Collection.LicenseText),
                TestContext.Current.CancellationToken)));

        // Assert
        Assert.All(results, result =>
        {
            Assert.Same(LiberationFonts.MonoRegular, result.Face);
            Assert.Equal(results[0].Sha256, result.Sha256);
            Assert.Same(results[0].LicenseText, result.LicenseText);
        });
    }
}
