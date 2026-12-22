using DemaConsulting.Fonts.NotoMath;
using DemaConsulting.Fonts.TestSupport;

namespace OtsSoftwareTests;

/// <summary>
///     Integration tests that prove the Noto Sans Math font that ships in the DemaConsulting.Fonts.NotoMath package is
///     what the package promises: the face is a valid, embeddable TrueType font with a MATH table, it covers the
///     summation sign, the integral, and the comparisons, and it is byte-identical to the checksum in the provenance
///     document. The tests read the embedded font file of the package, so they test exactly the file that ships.
/// </summary>
public class NotoSansMathTests
{
    /// <summary>
    ///     The tables that every TrueType font with outlines must have, and the OpenType MATH table of a math font.
    /// </summary>
    private static readonly string[] RequiredTables = { "cmap", "glyf", "head", "hhea", "hmtx", "loca", "maxp", "name", "OS/2", "MATH" };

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
    ///     Validates that the face parses as an embeddable TrueType font with the expected family and style names.
    /// </summary>
    [Fact]
    public void NotoSansMath_Load_EachFace_ParsesAsEmbeddableTrueType()
    {
        // Act / Assert: read the face
        Assert.All(NotoMathFonts.Collection.Faces, face =>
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
    public void NotoSansMath_Load_EachFace_StyleMatchesFaceFlags()
    {
        // Act / Assert
        Assert.All(NotoMathFonts.Collection.Faces, face =>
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
    ///     Validates that the face has a glyph for each promised character, and that the reader reports a character that
    ///     the font does not cover as missing.
    /// </summary>
    [Fact]
    public void NotoSansMath_Coverage_Face_CoversSummationIntegralAndComparisons()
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
    ///     Validates that the embedded font file is byte-identical to the checksum in the provenance document.
    /// </summary>
    [Fact]
    public void NotoSansMath_Provenance_EachFace_Sha256MatchesRecordedChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(NotoMathFonts.Collection.Provenance);

        // Act / Assert: one checksum is recorded, and the embedded file hashes to its recorded value
        Assert.Multiple(
            () => Assert.Single(recorded),
            () => Assert.All(NotoMathFonts.Collection.Faces, face =>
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
    public void NotoSansMath_License_Bytes_MatchRecordedChecksum()
    {
        // Act: the bytes of the embedded license resource, without any text decoding
        var bytes = FontTestSupport.ReadResourceBytes(typeof(NotoMathFonts).Assembly, "DemaConsulting.Fonts.NotoMath.License.txt");

        // Assert: the upstream size and checksum, and the same checksum in the provenance document
        Assert.Multiple(
            () => Assert.Equal(4380, bytes.Length),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(bytes)),
            () => Assert.Contains(UpstreamLicenseSha256, NotoMathFonts.Collection.Provenance, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Validates that the license text that ships is the SIL Open Font License with the copyright notice.
    /// </summary>
    [Fact]
    public void NotoSansMath_License_Text_IsOpenFontLicenseWithCopyrightNotice()
    {
        // Act
        var text = NotoMathFonts.Collection.LicenseText;

        // Assert
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", text, StringComparison.Ordinal),
            () => Assert.Contains("PERMISSION & CONDITIONS", text, StringComparison.Ordinal),
            () => Assert.Contains("Copyright 2022 The Noto Project Authors (https://github.com/notofonts/math)", text, StringComparison.Ordinal));
    }
}
