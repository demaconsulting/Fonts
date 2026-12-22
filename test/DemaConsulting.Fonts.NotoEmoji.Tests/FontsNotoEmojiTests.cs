using System.Text;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.NotoEmoji.Tests;

/// <summary>
///     System-level tests of the DemaConsulting.Fonts.NotoEmoji package: they use the public API the way a consumer does.
/// </summary>
public class FontsNotoEmojiTests
{
    /// <summary>
    ///     The tables that every TrueType font with outlines must have.
    /// </summary>
    private static readonly string[] RequiredTables = { "cmap", "glyf", "head", "hhea", "hmtx", "loca", "maxp", "name", "OS/2" };

    /// <summary>
    ///     The tables that carry color: the layered color glyphs (COLR and its palette CPAL), the color bitmaps (CBDT and
    ///     its locations CBLC, and sbix), and the color SVG documents (the tag is "SVG " with a trailing space). A
    ///     monochrome font has none of them.
    /// </summary>
    private static readonly string[] ColorTables = { "COLR", "CPAL", "CBDT", "CBLC", "sbix", "SVG " };

    /// <summary>
    ///     The characters that the package promises: the cross mark (U+274C), the check mark button (U+2705), and the
    ///     common emoji grinning face (U+1F600), thumbs up (U+1F44D), red heart (U+2764), and fire (U+1F525).
    /// </summary>
    private static readonly int[] PromisedCharacters = { 0x274C, 0x2705, 0x1F600, 0x1F44D, 0x2764, 0x1F525 };

    /// <summary>
    ///     The SHA-256 checksum of the upstream <c>OFL.txt</c> file of Noto Emoji 3.006 (4,423 bytes), as the provenance
    ///     document records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "ab2dcc4de7edccb08a7e453bb88dd21bd3035fd5e8c9a2e977368b0ba3992281";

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
    ///     Validates that opening a face gives a valid TrueType font file: the sfnt version, the required tables, and
    ///     the family and style of the face.
    /// </summary>
    [Fact]
    public void FontsNotoEmoji_SystemIntegration_OpenFace_StreamsTrueTypeFontFile()
    {
        // Act: read every face through the stream of the face and parse the font
        Assert.All(NotoEmojiFonts.Collection.Faces, face =>
        {
            using var stream = face.Open();
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            var bytes = buffer.ToArray();
            var font = new TrueTypeReader(bytes);

            // Assert: sfnt version 0x00010000 (TrueType outlines), the tables that a TrueType font with outlines must
            // have, and the same family and style as the face; the stream holds the whole font file
            Assert.Multiple(
                () => Assert.Equal(new byte[] { 0, 1, 0, 0 }, bytes.Take(4)),
                () => Assert.Equal(face.Length, bytes.Length),
                () => Assert.All(RequiredTables, table => Assert.True(font.HasTable(table), face.FileName + " lacks " + table)),
                () => Assert.True(font.UnitsPerEm > 0),
                () => Assert.Equal(face.Family, font.FamilyName),
                () => Assert.Equal("Regular", font.StyleName));
        });
    }

    /// <summary>
    ///     Validates that the face has a glyph for each promised character.
    /// </summary>
    [Fact]
    public void FontsNotoEmoji_SystemIntegration_Coverage_FaceCoversCrossCheckAndCommonEmoji()
    {
        // Act / Assert: no promised character is missing from the face of the collection
        Assert.All(NotoEmojiFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            var missing = PromisedCharacters.Where(codePoint => !font.HasGlyph(codePoint)).ToArray();
            Assert.Empty(missing);

            // Negative control: the Latin letter A is not in Noto Emoji, so the reader must say so
            Assert.False(font.HasGlyph(0x41), face.FileName + " unexpectedly maps U+0041");
        });
    }

    /// <summary>
    ///     Validates that the face is monochrome: it has outlines and none of the tables that carry color.
    /// </summary>
    [Fact]
    public void FontsNotoEmoji_SystemIntegration_Monochrome_FaceHasOutlinesAndNoColorTables()
    {
        // Act / Assert: the outlines are in the glyf table and none of the color tables is listed
        Assert.All(NotoEmojiFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);

            Assert.Multiple(
                () => Assert.True(font.HasTable("glyf"), face.FileName + " lacks the outlines"),
                () => Assert.All(ColorTables, table => Assert.False(font.HasTable(table), face.FileName + " has the color table " + table)));
        });
    }

    /// <summary>
    ///     Validates that the bytes of the face hash to the checksum that the provenance document records.
    /// </summary>
    [Fact]
    public void FontsNotoEmoji_SystemIntegration_Unmodified_FaceMatchesProvenanceChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(NotoEmojiFonts.Collection.Provenance);

        // Act / Assert: one checksum is recorded, and the bytes of the face hash to the recorded value
        Assert.Multiple(
            () => Assert.Single(recorded),
            () => Assert.All(NotoEmojiFonts.Collection.Faces, face =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, FontTestSupport.Sha256Hex(face.ReadAllBytes()));
            }));
    }

    /// <summary>
    ///     Validates that the license text is the SIL Open Font License exactly as the upstream project publishes it.
    /// </summary>
    [Fact]
    public void FontsNotoEmoji_SystemIntegration_LicenseText_IsOpenFontLicense()
    {
        // Act
        var text = NotoEmojiFonts.Collection.LicenseText;

        // Assert: the license header, and the very text of the upstream OFL.txt file (4,423 bytes)
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE", text, StringComparison.Ordinal),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(new UTF8Encoding(false).GetBytes(text))));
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
    ///     Validates that threads that make the first use of the package at the same moment all get the same complete
    ///     collection.
    /// </summary>
    [Fact]
    public void FontsNotoEmoji_SystemIntegration_FirstAccess_ConcurrentThreadsSeeSameCollection()
    {
        // Act: sixteen threads read the collection of a fresh copy of the package at the same moment
        var result = FirstAccessProbe.ReadStaticPropertyOnFirstAccess(typeof(NotoEmojiFonts), nameof(NotoEmojiFonts.Collection), 16);
        var collection = Assert.IsAssignableFrom<FontCollection>(result.Values[0]);

        // Assert: the copy was fresh (not the already initialized type of this test run), every thread got the same
        // collection, and it is complete
        Assert.Multiple(
            () => Assert.NotEqual(typeof(NotoEmojiFonts), result.FreshType),
            () => Assert.NotSame(NotoEmojiFonts.Collection, collection),
            () => Assert.All(result.Values, value => Assert.Same(collection, value)),
            () => Assert.Equal(NotoEmojiFonts.Collection.Faces.Select(face => face.FileName), collection.Faces.Select(face => face.FileName)));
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
            Assert.Equal(results[0].LicenseText, result.LicenseText);
        });
    }
}
