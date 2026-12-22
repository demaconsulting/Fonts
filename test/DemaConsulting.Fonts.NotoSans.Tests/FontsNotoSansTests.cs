using System.Text;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.NotoSans.Tests;

/// <summary>
///     System-level tests of the DemaConsulting.Fonts.NotoSans package: they use the public API the way a consumer does.
/// </summary>
public class FontsNotoSansTests
{
    /// <summary>
    ///     The tables that every TrueType font with outlines must have.
    /// </summary>
    private static readonly string[] RequiredTables = { "cmap", "glyf", "head", "hhea", "hmtx", "loca", "maxp", "name", "OS/2" };

    /// <summary>
    ///     The tables that only a variable font has; a static instance must not have them.
    /// </summary>
    private static readonly string[] VariationTables = { "fvar", "gvar", "avar", "HVAR" };

    /// <summary>
    ///     The SHA-256 checksum of the <c>OFL.txt</c> license file of the Noto Sans project (4,396 bytes), as the
    ///     provenance document records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "cee9892f9f0cc8fe882c9e9537ee6a89621d86ee7ceaf70b02e2b2b1c25c061a";

    /// <summary>
    ///     Validates that the package exposes one Regular face: Noto Sans.
    /// </summary>
    [Fact]
    public void FontsNotoSans_SystemIntegration_Collection_ExposesRegularFace()
    {
        // Arrange / Act
        var faces = NotoSansFonts.Collection.Faces;

        // Assert: one family in the Regular style only
        Assert.Multiple(
            () => Assert.Single(faces),
            () => Assert.Equal("Noto Sans", faces[0].Family),
            () => Assert.False(faces[0].IsBold || faces[0].IsItalic));
    }

    /// <summary>
    ///     Validates that the named face is the face of the collection.
    /// </summary>
    [Fact]
    public void FontsNotoSans_SystemIntegration_NamedFace_IsFaceOfTheCollection()
    {
        // Act / Assert: the same instance
        Assert.Same(NotoSansFonts.Regular, Assert.Single(NotoSansFonts.Collection.Faces));
    }

    /// <summary>
    ///     Validates that Find returns the face of the requested family and exact style.
    /// </summary>
    [Fact]
    public void FontsNotoSans_SystemIntegration_Find_ReturnsMatchingFace()
    {
        // Act / Assert: exact style, family case ignored, no face for another family or another style
        Assert.Multiple(
            () => Assert.Same(NotoSansFonts.Regular, NotoSansFonts.Collection.Find("Noto Sans", false, false)),
            () => Assert.Same(NotoSansFonts.Regular, NotoSansFonts.Collection.Find("noto sans", false, false)),
            () => Assert.Same(NotoSansFonts.Regular, NotoSansFonts.Collection.Find(NotoSansFonts.Family, false, false)),
            () => Assert.Null(NotoSansFonts.Collection.Find("Noto Sans", true, false)),
            () => Assert.Null(NotoSansFonts.Collection.Find("Noto Sans Math", false, false)));
    }

    /// <summary>
    ///     Validates that opening the face gives a valid TrueType font file: the sfnt version, the required tables, and
    ///     the family and style of the face.
    /// </summary>
    [Fact]
    public void FontsNotoSans_SystemIntegration_OpenFace_StreamsTrueTypeFontFile()
    {
        // Act: read every face through the stream of the face and parse the font
        Assert.All(NotoSansFonts.Collection.Faces, face =>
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
    ///     Validates that the face has a glyph for each printable ASCII character.
    /// </summary>
    [Fact]
    public void FontsNotoSans_SystemIntegration_Coverage_TheFaceCoversPrintableAscii()
    {
        // Act / Assert: no printable ASCII character is missing from the face
        Assert.All(NotoSansFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            var missing = Enumerable.Range(0x20, 0x7E - 0x20 + 1).Where(codePoint => !font.HasGlyph(codePoint)).ToArray();
            Assert.Empty(missing);

            // Negative control: an emoji is not in Noto Sans, so the reader must say so
            Assert.False(font.HasGlyph(0x1F600), face.FileName + " unexpectedly maps U+1F600");
        });
    }

    /// <summary>
    ///     Validates that the bytes of the face hash to the checksum that the provenance document records.
    /// </summary>
    [Fact]
    public void FontsNotoSans_SystemIntegration_Checksum_TheFaceMatchesProvenanceChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(NotoSansFonts.Collection.Provenance);

        // Act / Assert: one checksum is recorded, and the bytes of the face hash to the recorded value
        Assert.Multiple(
            () => Assert.Single(recorded),
            () => Assert.All(NotoSansFonts.Collection.Faces, face =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, FontTestSupport.Sha256Hex(face.ReadAllBytes()));
            }));
    }

    /// <summary>
    ///     Validates that the font file of the package is a static instance: it has none of the tables of a variable
    ///     font and the weight class 400 of the instance that the provenance document describes.
    /// </summary>
    [Fact]
    public void FontsNotoSans_SystemIntegration_StaticInstance_TheFaceHasNoVariationTables()
    {
        // Act / Assert: no variation table in the font of any face, and the Regular weight
        Assert.All(NotoSansFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            Assert.Multiple(
                () => Assert.All(VariationTables, table => Assert.False(font.HasTable(table), face.FileName + " still has " + table)),
                () => Assert.Equal(400, font.WeightClass));
        });
    }

    /// <summary>
    ///     Validates that the provenance document discloses that the font file is derived from the upstream variable
    ///     font, with the command, the source, and the statement that it cannot be reproduced bit for bit.
    /// </summary>
    [Fact]
    public void FontsNotoSans_SystemIntegration_Derivation_ProvenanceDisclosesInstancing()
    {
        // Act
        var text = NotoSansFonts.Collection.Provenance;

        // Assert: the derivation is stated, with the exact command and the source variable font
        Assert.Multiple(
            () => Assert.Contains("derived", text, StringComparison.OrdinalIgnoreCase),
            () => Assert.Contains("python -m fontTools.varLib.instancer \"NotoSans[wdth,wght].ttf\" wght=400 wdth=100 -o NotoSans-Regular.ttf --update-name-table", text, StringComparison.Ordinal),
            () => Assert.Contains("2984c575fdce412ee02b2baaba67672b9a9434d8", text, StringComparison.Ordinal),
            () => Assert.Contains("not bit for bit", text, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that the license text is the SIL Open Font License exactly as the upstream project publishes it.
    /// </summary>
    [Fact]
    public void FontsNotoSans_SystemIntegration_LicenseText_IsOpenFontLicense()
    {
        // Act
        var text = NotoSansFonts.Collection.LicenseText;

        // Assert: the license header, and the very text of the upstream OFL.txt file (4,396 bytes)
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE", text, StringComparison.Ordinal),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(new UTF8Encoding(false).GetBytes(text))));
    }

    /// <summary>
    ///     Validates that the provenance document names the source and the version and the font file of the package.
    /// </summary>
    [Fact]
    public void FontsNotoSans_SystemIntegration_Provenance_ListsEveryFontFile()
    {
        // Arrange
        var provenance = NotoSansFonts.Collection.Provenance;

        // Act / Assert: the source and the version, and each face's file name and checksum together in one line
        Assert.Multiple(
            () => Assert.Contains("https://github.com/notofonts/latin-greek-cyrillic", provenance, StringComparison.Ordinal),
            () => Assert.Contains("2.015", provenance, StringComparison.Ordinal),
            () => Assert.All(NotoSansFonts.Collection.Faces, face =>
                Assert.Contains(face.Sha256 + "  " + face.FileName, provenance, StringComparison.Ordinal)));
    }

    /// <summary>
    ///     Validates that threads that make the first use of the package at the same moment all get the same complete
    ///     collection.
    /// </summary>
    [Fact]
    public void FontsNotoSans_SystemIntegration_FirstAccess_ConcurrentThreadsSeeSameCollection()
    {
        // Act: sixteen threads read the collection of a fresh copy of the package at the same moment
        var result = FirstAccessProbe.ReadStaticPropertyOnFirstAccess(typeof(NotoSansFonts), nameof(NotoSansFonts.Collection), 16);
        var collection = Assert.IsAssignableFrom<FontCollection>(result.Values[0]);

        // Assert: the copy was fresh (not the already initialized type of this test run), every thread got the same
        // collection, and it is complete
        Assert.Multiple(
            () => Assert.NotEqual(typeof(NotoSansFonts), result.FreshType),
            () => Assert.NotSame(NotoSansFonts.Collection, collection),
            () => Assert.All(result.Values, value => Assert.Same(collection, value)),
            () => Assert.Equal(NotoSansFonts.Collection.Faces.Select(face => face.FileName), collection.Faces.Select(face => face.FileName)));
    }

    /// <summary>
    ///     Validates that many threads can use the package at the same time and see the same results.
    /// </summary>
    [Fact]
    public async Task FontsNotoSans_SystemIntegration_ConcurrentAccess_ReturnsConsistentResults()
    {
        // Act: each task finds the face and reads its checksum and the license text
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () => (Face: NotoSansFonts.Collection.Find("Noto Sans", false, false), NotoSansFonts.Regular.Sha256, NotoSansFonts.Collection.LicenseText),
                TestContext.Current.CancellationToken)));

        // Assert
        Assert.All(results, result =>
        {
            Assert.Same(NotoSansFonts.Regular, result.Face);
            Assert.Equal(results[0].Sha256, result.Sha256);
            Assert.Equal(results[0].LicenseText, result.LicenseText);
        });
    }
}
