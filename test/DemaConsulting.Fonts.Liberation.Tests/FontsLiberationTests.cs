using System.Text;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Liberation.Tests;

/// <summary>
///     System-level tests of the DemaConsulting.Fonts.Liberation package: they use the public API the way a consumer does.
/// </summary>
public class FontsLiberationTests
{
    /// <summary>
    ///     The tables that every TrueType font with outlines must have.
    /// </summary>
    private static readonly string[] RequiredTables = { "cmap", "glyf", "head", "hhea", "hmtx", "loca", "maxp", "name", "OS/2" };

    /// <summary>
    ///     The SHA-256 checksum of the upstream <c>LICENSE</c> file of Liberation Fonts 2.1.5, as the provenance document
    ///     records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "93fed46019c38bbe566b479d22148e2e8a1e85ada614accb0211c37b2c61c19b";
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
    ///     Validates that opening a face gives a valid TrueType font file: the sfnt version, the required tables, and
    ///     the family and style of the face.
    /// </summary>
    [Fact]
    public void FontsLiberation_SystemIntegration_OpenFace_StreamsTrueTypeFontFile()
    {
        // Act: read every face through the stream of the face and parse the font
        Assert.All(LiberationFonts.Collection.Faces, face =>
        {
            using var stream = face.Open();
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            var bytes = buffer.ToArray();
            var font = new TrueTypeReader(bytes);
            var style = (face.IsBold, face.IsItalic) switch
            {
                (false, false) => "Regular",
                (true, false) => "Bold",
                (false, true) => "Italic",
                _ => "Bold Italic",
            };

            // Assert: sfnt version 0x00010000 (TrueType outlines), the tables that a TrueType font with outlines must
            // have, and the same family and style as the face; the stream holds the whole font file
            Assert.Multiple(
                () => Assert.Equal(new byte[] { 0, 1, 0, 0 }, bytes.Take(4)),
                () => Assert.Equal(face.Length, bytes.Length),
                () => Assert.All(RequiredTables, table => Assert.True(font.HasTable(table), face.FileName + " lacks " + table)),
                () => Assert.True(font.UnitsPerEm > 0),
                () => Assert.Equal(face.Family, font.FamilyName),
                () => Assert.Equal(style, font.StyleName));
        });
    }

    /// <summary>
    ///     Validates that every face has a glyph for each printable ASCII character.
    /// </summary>
    [Fact]
    public void FontsLiberation_SystemIntegration_Coverage_EveryFaceCoversPrintableAscii()
    {
        // Act / Assert: no printable ASCII character is missing from any face
        Assert.All(LiberationFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            var missing = Enumerable.Range(0x20, 0x7E - 0x20 + 1).Where(codePoint => !font.HasGlyph(codePoint)).ToArray();
            Assert.Empty(missing);

            // Negative control: an emoji is not in Liberation, so the reader must say so
            Assert.False(font.HasGlyph(0x1F600), face.FileName + " unexpectedly maps U+1F600");
        });
    }

    /// <summary>
    ///     Validates that the bytes of every face hash to the checksum that the provenance document records.
    /// </summary>
    [Fact]
    public void FontsLiberation_SystemIntegration_Unmodified_EveryFaceMatchesProvenanceChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(LiberationFonts.Collection.Provenance);

        // Act / Assert: twelve checksums are recorded, and the bytes of each face hash to the recorded value
        Assert.Multiple(
            () => Assert.Equal(12, recorded.Count),
            () => Assert.All(LiberationFonts.Collection.Faces, face =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, FontTestSupport.Sha256Hex(face.ReadAllBytes()));
            }));
    }

    /// <summary>
    ///     Validates that the license text is the SIL Open Font License exactly as the upstream project publishes it.
    /// </summary>
    [Fact]
    public void FontsLiberation_SystemIntegration_LicenseText_IsOpenFontLicense()
    {
        // Act
        var text = LiberationFonts.Collection.LicenseText;

        // Assert: the license header, and the very text of the upstream LICENSE file (4,414 bytes)
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE", text, StringComparison.Ordinal),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(new UTF8Encoding(false).GetBytes(text))));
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
    ///     Validates that threads that make the first use of the package at the same moment all get the same complete
    ///     collection.
    /// </summary>
    [Fact]
    public void FontsLiberation_SystemIntegration_FirstAccess_ConcurrentThreadsSeeSameCollection()
    {
        // Act: sixteen threads read the collection of a fresh copy of the package at the same moment
        var result = FirstAccessProbe.ReadStaticPropertyOnFirstAccess(typeof(LiberationFonts), nameof(LiberationFonts.Collection), 16);
        var collection = Assert.IsAssignableFrom<FontCollection>(result.Values[0]);

        // Assert: the copy was fresh (not the already initialized type of this test run), every thread got the same
        // collection, and it is complete
        Assert.Multiple(
            () => Assert.NotEqual(typeof(LiberationFonts), result.FreshType),
            () => Assert.NotSame(LiberationFonts.Collection, collection),
            () => Assert.All(result.Values, value => Assert.Same(collection, value)),
            () => Assert.Equal(LiberationFonts.Collection.Faces.Select(face => face.FileName), collection.Faces.Select(face => face.FileName)));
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
            Assert.Equal(results[0].LicenseText, result.LicenseText);
        });
    }
}
