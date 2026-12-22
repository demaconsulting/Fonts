using DemaConsulting.Fonts.Liberation;
using DemaConsulting.Fonts.TestSupport;

namespace OtsSoftwareTests;

/// <summary>
///     Integration tests that prove the Liberation fonts that ship in the DemaConsulting.Fonts.Liberation package are
///     what the package promises: every face is a valid, embeddable TrueType font of the right family and style, it
///     covers the printable ASCII characters, and it is byte-identical to the checksum in the provenance document. The
///     tests read the embedded font files of the package, so they test exactly the files that ship.
/// </summary>
public class LiberationFontsTests
{
    /// <summary>
    ///     The tables that every TrueType font with outlines must have.
    /// </summary>
    private static readonly string[] RequiredTables = { "cmap", "glyf", "head", "hhea", "hmtx", "loca", "maxp", "name", "OS/2" };

    /// <summary>
    ///     The SHA-256 checksum of the upstream <c>LICENSE</c> file of Liberation Fonts 2.1.5 (4,414 bytes), as the
    ///     provenance document records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "93fed46019c38bbe566b479d22148e2e8a1e85ada614accb0211c37b2c61c19b";

    /// <summary>
    ///     Validates that every face parses as an embeddable TrueType font with the expected family and style names.
    /// </summary>
    [Fact]
    public void LiberationFonts_Load_EachFace_ParsesAsEmbeddableTrueType()
    {
        // Act / Assert: read all twelve faces
        Assert.All(LiberationFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            var style = (face.IsBold, face.IsItalic) switch
            {
                (false, false) => "Regular",
                (true, false) => "Bold",
                (false, true) => "Italic",
                _ => "Bold Italic",
            };

            Assert.Multiple(
                () => Assert.All(RequiredTables, table => Assert.True(font.HasTable(table), face.FileName + " lacks " + table)),
                () => Assert.True(font.UnitsPerEm > 0),
                () => Assert.Equal(face.Family, font.FamilyName),
                () => Assert.Equal(style, font.StyleName),

                // fsType 0: installable embedding, so the fonts may be embedded and subset in documents
                () => Assert.Equal(0, font.EmbeddingFlags));
        });
    }

    /// <summary>
    ///     Validates that the weight, macStyle, and selection flags of each face match its bold and italic flags.
    /// </summary>
    [Fact]
    public void LiberationFonts_Load_EachFace_StyleMatchesFaceFlags()
    {
        // Act / Assert
        Assert.All(LiberationFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            Assert.Multiple(
                () => Assert.Equal(face.IsBold ? 700 : 400, font.WeightClass),
                () => Assert.Equal(face.IsBold, font.HeadBold),
                () => Assert.Equal(face.IsItalic, font.HeadItalic),
                () => Assert.Equal(face.IsBold, (font.SelectionFlags & 0x0020) != 0),
                () => Assert.Equal(face.IsItalic, (font.SelectionFlags & 0x0001) != 0));
        });
    }

    /// <summary>
    ///     Validates that every face has a glyph for each printable ASCII character, and that the reader reports a
    ///     character that Liberation does not cover as missing.
    /// </summary>
    [Fact]
    public void LiberationFonts_Coverage_EachFace_CoversPrintableAscii()
    {
        // Act / Assert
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
    ///     Validates that every embedded font file is byte-identical to the checksum in the provenance document.
    /// </summary>
    [Fact]
    public void LiberationFonts_Provenance_EachFace_Sha256MatchesRecordedChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(LiberationFonts.Collection.Provenance);

        // Act / Assert: twelve checksums are recorded, and each embedded file hashes to its recorded value
        Assert.Multiple(
            () => Assert.Equal(12, recorded.Count),
            () => Assert.All(LiberationFonts.Collection.Faces, face =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, face.Sha256);
            }));
    }

    /// <summary>
    ///     Validates that the license that ships is the upstream <c>LICENSE</c> file byte for byte (including its line
    ///     endings), and that the provenance document records its checksum.
    /// </summary>
    [Fact]
    public void LiberationFonts_License_Bytes_MatchRecordedChecksum()
    {
        // Act: the bytes of the embedded license resource, without any text decoding
        var bytes = FontTestSupport.ReadResourceBytes(typeof(LiberationFonts).Assembly, "DemaConsulting.Fonts.Liberation.License.txt");

        // Assert: the upstream size and checksum, and the same checksum in the provenance document
        Assert.Multiple(
            () => Assert.Equal(4414, bytes.Length),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(bytes)),
            () => Assert.Contains(UpstreamLicenseSha256, LiberationFonts.Collection.Provenance, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Validates that the license text that ships is the SIL Open Font License with the copyright notices.
    /// </summary>
    [Fact]
    public void LiberationFonts_License_Text_IsOpenFontLicenseWithCopyrightNotices()
    {
        // Act
        var text = LiberationFonts.Collection.LicenseText;

        // Assert
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", text, StringComparison.Ordinal),
            () => Assert.Contains("PERMISSION & CONDITIONS", text, StringComparison.Ordinal),
            () => Assert.Contains("Copyright (c) 2012 Red Hat, Inc.", text, StringComparison.Ordinal),
            () => Assert.Contains("Digitized data copyright (c) 2010 Google Corporation", text, StringComparison.Ordinal));
    }
}
