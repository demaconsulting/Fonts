using System.Text;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.NotoMath.Tests;

/// <summary>
///     System-level tests of the DemaConsulting.Fonts.NotoMath package: they use the public API the way a consumer does.
/// </summary>
public class FontsNotoMathTests
{
    /// <summary>
    ///     The tables that every TrueType font with outlines must have.
    /// </summary>
    private static readonly string[] RequiredTables = { "cmap", "glyf", "head", "hhea", "hmtx", "loca", "maxp", "name", "OS/2" };

    /// <summary>
    ///     The characters that the package promises: the summation sign (U+2211), the integral (U+222B), and the
    ///     comparisons less than or equal (U+2264) and greater than or equal (U+2265).
    /// </summary>
    private static readonly int[] PromisedCharacters = { 0x2211, 0x222B, 0x2264, 0x2265 };

    /// <summary>
    ///     The SHA-256 checksum of the upstream <c>OFL.txt</c> file of Noto Sans Math 3.000 (4,380 bytes), as the
    ///     provenance document records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "c9c63b8ed6cf76b2ce0c58b241acfc1195c2c928334c989c7047cbdac58773d9";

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
    ///     Validates that opening the face gives a valid TrueType font file: the sfnt version, the required tables, and
    ///     the family and style of the face.
    /// </summary>
    [Fact]
    public void FontsNotoMath_SystemIntegration_OpenFace_StreamsTrueTypeFontFile()
    {
        // Act: read every face through the stream of the face and parse the font
        Assert.All(NotoMathFonts.Collection.Faces, face =>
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
    ///     Validates that the face has a glyph for each promised character: the summation sign, the integral, and the
    ///     comparisons.
    /// </summary>
    [Fact]
    public void FontsNotoMath_SystemIntegration_Coverage_FaceCoversSummationIntegralAndComparisons()
    {
        // Arrange
        var font = FontTestSupport.Read(NotoMathFonts.Math);

        // Act: the promised characters that the font does not map
        var missing = PromisedCharacters.Where(codePoint => !font.HasGlyph(codePoint)).ToArray();

        // Assert: nothing is missing; as a negative control, an emoji is not in the font
        Assert.Multiple(
            () => Assert.Empty(missing),
            () => Assert.False(font.HasGlyph(0x1F600), "The font unexpectedly maps U+1F600"));
    }

    /// <summary>
    ///     Validates that the bytes of the face hash to the checksum that the provenance document records.
    /// </summary>
    [Fact]
    public void FontsNotoMath_SystemIntegration_Unmodified_FaceMatchesProvenanceChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(NotoMathFonts.Collection.Provenance);

        // Act / Assert: one checksum is recorded, and the bytes of the face hash to the recorded value
        Assert.Multiple(
            () => Assert.Single(recorded),
            () => Assert.All(NotoMathFonts.Collection.Faces, face =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, FontTestSupport.Sha256Hex(face.ReadAllBytes()));
            }));
    }

    /// <summary>
    ///     Validates that the license text is the SIL Open Font License exactly as the upstream project publishes it.
    /// </summary>
    [Fact]
    public void FontsNotoMath_SystemIntegration_LicenseText_IsOpenFontLicense()
    {
        // Act
        var text = NotoMathFonts.Collection.LicenseText;

        // Assert: the license header, and the very text of the upstream OFL.txt file (4,380 bytes)
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE", text, StringComparison.Ordinal),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(new UTF8Encoding(false).GetBytes(text))));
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
    ///     Validates that threads that make the first use of the package at the same moment all get the same complete
    ///     collection.
    /// </summary>
    [Fact]
    public void FontsNotoMath_SystemIntegration_FirstAccess_ConcurrentThreadsSeeSameCollection()
    {
        // Act: sixteen threads read the collection of a fresh copy of the package at the same moment
        var result = FirstAccessProbe.ReadStaticPropertyOnFirstAccess(typeof(NotoMathFonts), nameof(NotoMathFonts.Collection), 16);
        var collection = Assert.IsAssignableFrom<FontCollection>(result.Values[0]);

        // Assert: the copy was fresh (not the already initialized type of this test run), every thread got the same
        // collection, and it is complete
        Assert.Multiple(
            () => Assert.NotEqual(typeof(NotoMathFonts), result.FreshType),
            () => Assert.NotSame(NotoMathFonts.Collection, collection),
            () => Assert.All(result.Values, value => Assert.Same(collection, value)),
            () => Assert.Equal(NotoMathFonts.Collection.Faces.Select(face => face.FileName), collection.Faces.Select(face => face.FileName)));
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
            Assert.Equal(results[0].LicenseText, result.LicenseText);
        });
    }
}
