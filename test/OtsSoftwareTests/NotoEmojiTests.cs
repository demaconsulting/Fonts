using DemaConsulting.Fonts.NotoEmoji;
using DemaConsulting.Fonts.TestSupport;

namespace OtsSoftwareTests;

/// <summary>
///     Integration tests that prove the Noto Emoji font that ships in the DemaConsulting.Fonts.NotoEmoji package is what
///     the package promises: the face is a valid, embeddable TrueType font of the right family and style, it has no
///     color tables (it is the monochrome font), it covers the cross mark, the check mark button, and the common emoji,
///     and it is byte-identical to the checksum in the provenance document. The tests read the embedded font file of the
///     package, so they test exactly the file that ships.
/// </summary>
public class NotoEmojiTests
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
    ///     Validates that the face parses as an embeddable TrueType font with the expected family and style names.
    /// </summary>
    [Fact]
    public void NotoEmoji_Load_EachFace_ParsesAsEmbeddableTrueType()
    {
        // Act / Assert: read the face
        Assert.All(NotoEmojiFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);

            Assert.Multiple(
                () => Assert.All(RequiredTables, table => Assert.True(font.HasTable(table), face.FileName + " lacks " + table)),
                () => Assert.True(font.UnitsPerEm > 0),
                () => Assert.Equal(face.Family, font.FamilyName),
                () => Assert.Equal("Regular", font.StyleName),

                // fsType 0: installable embedding, so the font may be embedded and subset in documents
                () => Assert.Equal(0, font.EmbeddingFlags));
        });
    }

    /// <summary>
    ///     Validates that the weight, macStyle, and selection flags of the face say Regular.
    /// </summary>
    [Fact]
    public void NotoEmoji_Load_EachFace_StyleMatchesFaceFlags()
    {
        // Act / Assert
        Assert.All(NotoEmojiFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            Assert.Multiple(
                () => Assert.Equal(400, font.WeightClass),
                () => Assert.False(font.HeadBold),
                () => Assert.False(font.HeadItalic),
                () => Assert.Equal(0, font.SelectionFlags & 0x0020),
                () => Assert.Equal(0, font.SelectionFlags & 0x0001));
        });
    }

    /// <summary>
    ///     Validates that the face is monochrome: its table directory has none of the tables that carry color.
    /// </summary>
    [Fact]
    public void NotoEmoji_Load_EachFace_HasNoColorTables()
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
    ///     Validates that the face has a glyph for each promised character, and that the reader reports a character that
    ///     the font does not cover as missing.
    /// </summary>
    [Fact]
    public void NotoEmoji_Coverage_Face_CoversCrossCheckAndCommonEmoji()
    {
        // Arrange
        var font = FontTestSupport.Read(NotoEmojiFonts.Regular);

        // Act: the promised characters that the font does not map
        var missing = PromisedCharacters.Where(codePoint => !font.HasGlyph(codePoint)).ToArray();

        // Assert: nothing is missing; as a negative control, the Latin letter A is not in the font
        Assert.Multiple(
            () => Assert.Empty(missing),
            () => Assert.False(font.HasGlyph(0x41), "The font unexpectedly maps U+0041"));
    }

    /// <summary>
    ///     Validates that the embedded font file is byte-identical to the checksum in the provenance document.
    /// </summary>
    [Fact]
    public void NotoEmoji_Provenance_EachFace_Sha256MatchesRecordedChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(NotoEmojiFonts.Collection.Provenance);

        // Act / Assert: one checksum is recorded, and the embedded file hashes to its recorded value
        Assert.Multiple(
            () => Assert.Single(recorded),
            () => Assert.All(NotoEmojiFonts.Collection.Faces, face =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, face.Sha256);
            }));
    }

    /// <summary>
    ///     Validates that the license that ships is the upstream <c>OFL.txt</c> file byte for byte (including its line
    ///     endings), and that the provenance document records its checksum.
    /// </summary>
    [Fact]
    public void NotoEmoji_License_Bytes_MatchRecordedChecksum()
    {
        // Act: the bytes of the embedded license resource, without any text decoding
        var bytes = FontTestSupport.ReadResourceBytes(typeof(NotoEmojiFonts).Assembly, "DemaConsulting.Fonts.NotoEmoji.License.txt");

        // Assert: the upstream size and checksum, and the same checksum in the provenance document
        Assert.Multiple(
            () => Assert.Equal(4423, bytes.Length),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(bytes)),
            () => Assert.Contains(UpstreamLicenseSha256, NotoEmojiFonts.Collection.Provenance, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Validates that the license text that ships is the SIL Open Font License with the copyright notice.
    /// </summary>
    [Fact]
    public void NotoEmoji_License_Text_IsOpenFontLicenseWithCopyrightNotice()
    {
        // Act
        var text = NotoEmojiFonts.Collection.LicenseText;

        // Assert
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", text, StringComparison.Ordinal),
            () => Assert.Contains("PERMISSION & CONDITIONS", text, StringComparison.Ordinal),
            () => Assert.Contains("Copyright 2013 Google LLC", text, StringComparison.Ordinal));
    }
}
