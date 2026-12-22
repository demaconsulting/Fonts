namespace DemaConsulting.Fonts.NotoEmoji.Tests;

/// <summary>
///     System-level tests of the DemaConsulting.Fonts.NotoEmoji package: they use the public API the way a consumer does.
/// </summary>
public class FontsNotoEmojiTests
{
    /// <summary>
    ///     Validates that the package exposes one Regular face: Noto Emoji.
    /// </summary>
    [Fact]
    public void FontsNotoEmoji_SystemIntegration_Collection_ExposesRegularFace()
    {
        // Arrange / Act
        var faces = NotoEmojiFonts.Collection.Faces;

        // Assert: one family in the Regular style only
        Assert.Multiple(
            () => Assert.Single(faces),
            () => Assert.Equal("Noto Emoji", faces[0].Family),
            () => Assert.False(faces[0].IsBold || faces[0].IsItalic));
    }

    /// <summary>
    ///     Validates that the named face is the face of the collection.
    /// </summary>
    [Fact]
    public void FontsNotoEmoji_SystemIntegration_NamedFace_IsFaceOfTheCollection()
    {
        // Act / Assert: the same instance
        Assert.Same(NotoEmojiFonts.Regular, Assert.Single(NotoEmojiFonts.Collection.Faces));
    }

    /// <summary>
    ///     Validates that Find returns the face of the requested family and exact style.
    /// </summary>
    [Fact]
    public void FontsNotoEmoji_SystemIntegration_Find_ReturnsMatchingFace()
    {
        // Act / Assert: exact style, family case ignored, no face for another family or another style
        Assert.Multiple(
            () => Assert.Same(NotoEmojiFonts.Regular, NotoEmojiFonts.Collection.Find("Noto Emoji", false, false)),
            () => Assert.Same(NotoEmojiFonts.Regular, NotoEmojiFonts.Collection.Find("noto emoji", false, false)),
            () => Assert.Same(NotoEmojiFonts.Regular, NotoEmojiFonts.Collection.Find(NotoEmojiFonts.Family, false, false)),
            () => Assert.Null(NotoEmojiFonts.Collection.Find("Noto Emoji", true, false)),
            () => Assert.Null(NotoEmojiFonts.Collection.Find("Noto Sans", false, false)));
    }

    /// <summary>
    ///     Validates that opening the face gives the font file: a TrueType font that starts with the sfnt version 1.0.
    /// </summary>
    [Fact]
    public void FontsNotoEmoji_SystemIntegration_OpenFace_StreamsTrueTypeFontFile()
    {
        // Act: read the first four bytes of every face
        Assert.All(NotoEmojiFonts.Collection.Faces, face =>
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
    public void FontsNotoEmoji_SystemIntegration_LicenseText_IsOpenFontLicense()
    {
        // Act / Assert
        Assert.Contains("SIL OPEN FONT LICENSE", NotoEmojiFonts.Collection.LicenseText, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the provenance document names every font file of the package.
    /// </summary>
    [Fact]
    public void FontsNotoEmoji_SystemIntegration_Provenance_ListsEveryFontFile()
    {
        // Arrange
        var provenance = NotoEmojiFonts.Collection.Provenance;

        // Act / Assert: each face's file name and checksum appear together in one line of the provenance
        Assert.All(NotoEmojiFonts.Collection.Faces, face =>
            Assert.Contains(face.Sha256 + "  " + face.FileName, provenance, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that many threads can use the package at the same time and see the same results.
    /// </summary>
    [Fact]
    public async Task FontsNotoEmoji_SystemIntegration_ConcurrentAccess_ReturnsConsistentResults()
    {
        // Act: each task finds the face and reads its checksum and the license text
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () => (Face: NotoEmojiFonts.Collection.Find("Noto Emoji", false, false), NotoEmojiFonts.Regular.Sha256, NotoEmojiFonts.Collection.LicenseText),
                TestContext.Current.CancellationToken)));

        // Assert
        Assert.All(results, result =>
        {
            Assert.Same(NotoEmojiFonts.Regular, result.Face);
            Assert.Equal(results[0].Sha256, result.Sha256);
            Assert.Same(results[0].LicenseText, result.LicenseText);
        });
    }
}
