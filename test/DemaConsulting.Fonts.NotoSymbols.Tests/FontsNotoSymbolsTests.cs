namespace DemaConsulting.Fonts.NotoSymbols.Tests;

/// <summary>
///     System-level tests of the DemaConsulting.Fonts.NotoSymbols package: they use the public API the way a consumer
///     does.
/// </summary>
public class FontsNotoSymbolsTests
{
    /// <summary>
    ///     Validates that the package exposes two Regular faces: Noto Sans Symbols and Noto Sans Symbols 2.
    /// </summary>
    [Fact]
    public void FontsNotoSymbols_SystemIntegration_Collection_ExposesTwoRegularFaces()
    {
        // Arrange / Act
        var faces = NotoSymbolsFonts.Collection.Faces;

        // Assert: two families, each in the Regular style only
        Assert.Multiple(
            () => Assert.Equal(2, faces.Count),
            () => Assert.Equal(
                new[] { "Noto Sans Symbols", "Noto Sans Symbols 2" },
                faces.Select(face => face.Family)),
            () => Assert.All(faces, face => Assert.False(face.IsBold || face.IsItalic)));
    }

    /// <summary>
    ///     Validates that the named faces are the faces of the collection.
    /// </summary>
    [Fact]
    public void FontsNotoSymbols_SystemIntegration_NamedFaces_AreFacesOfTheCollection()
    {
        // Act / Assert: the same two instances, in the same order
        Assert.Equal(
            new[] { NotoSymbolsFonts.Symbols, NotoSymbolsFonts.Symbols2 },
            NotoSymbolsFonts.Collection.Faces);
    }

    /// <summary>
    ///     Validates that Find returns the face of the requested family and exact style.
    /// </summary>
    [Fact]
    public void FontsNotoSymbols_SystemIntegration_Find_ReturnsMatchingFace()
    {
        // Act / Assert: exact style, family case ignored, no face for another family or another style
        Assert.Multiple(
            () => Assert.Same(NotoSymbolsFonts.Symbols, NotoSymbolsFonts.Collection.Find("Noto Sans Symbols", false, false)),
            () => Assert.Same(NotoSymbolsFonts.Symbols2, NotoSymbolsFonts.Collection.Find("noto sans symbols 2", false, false)),
            () => Assert.Same(NotoSymbolsFonts.Symbols2, NotoSymbolsFonts.Collection.Find(NotoSymbolsFonts.Symbols2Family, false, false)),
            () => Assert.Null(NotoSymbolsFonts.Collection.Find("Noto Sans Symbols", true, false)),
            () => Assert.Null(NotoSymbolsFonts.Collection.Find("Noto Sans Math", false, false)));
    }

    /// <summary>
    ///     Validates that opening a face gives the font file: a TrueType font that starts with the sfnt version 1.0.
    /// </summary>
    [Fact]
    public void FontsNotoSymbols_SystemIntegration_OpenFace_StreamsTrueTypeFontFile()
    {
        // Act: read the first four bytes of every face
        Assert.All(NotoSymbolsFonts.Collection.Faces, face =>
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
    public void FontsNotoSymbols_SystemIntegration_LicenseText_IsOpenFontLicense()
    {
        // Act / Assert
        Assert.Contains("SIL OPEN FONT LICENSE", NotoSymbolsFonts.Collection.LicenseText, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the provenance document names every font file of the package.
    /// </summary>
    [Fact]
    public void FontsNotoSymbols_SystemIntegration_Provenance_ListsEveryFontFile()
    {
        // Arrange
        var provenance = NotoSymbolsFonts.Collection.Provenance;

        // Act / Assert: each face's file name and checksum appear together in one line of the provenance
        Assert.All(NotoSymbolsFonts.Collection.Faces, face =>
            Assert.Contains(face.Sha256 + "  " + face.FileName, provenance, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that many threads can use the package at the same time and see the same results.
    /// </summary>
    [Fact]
    public async Task FontsNotoSymbols_SystemIntegration_ConcurrentAccess_ReturnsConsistentResults()
    {
        // Act: each task finds a face and reads its checksum and the license text
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () => (Face: NotoSymbolsFonts.Collection.Find("Noto Sans Symbols 2", false, false), NotoSymbolsFonts.Symbols2.Sha256, NotoSymbolsFonts.Collection.LicenseText),
                TestContext.Current.CancellationToken)));

        // Assert
        Assert.All(results, result =>
        {
            Assert.Same(NotoSymbolsFonts.Symbols2, result.Face);
            Assert.Equal(results[0].Sha256, result.Sha256);
            Assert.Same(results[0].LicenseText, result.LicenseText);
        });
    }
}
