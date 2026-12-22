using DemaConsulting.Fonts.NotoSans;
using DemaConsulting.Fonts.TestSupport;

namespace OtsSoftwareTests;

/// <summary>
///     Integration tests that prove the Noto Sans font that ships in the DemaConsulting.Fonts.NotoSans package is what
///     the package promises: the face is a valid, embeddable TrueType font of the right family and style, it covers the
///     printable ASCII characters, and it is byte-identical to the checksum in the provenance document (the file is a
///     derived instance that cannot be reproduced bit for bit, so the recorded checksum is the contract). The tests
///     read the embedded font file of the package, so they test exactly the file that ships.
/// </summary>
public class NotoSansTests
{
    /// <summary>
    ///     The tables that every TrueType font with outlines must have.
    /// </summary>
    private static readonly string[] RequiredTables = { "cmap", "glyf", "head", "hhea", "hmtx", "loca", "maxp", "name", "OS/2" };

    /// <summary>
    ///     The SHA-256 checksum of the <c>OFL.txt</c> license file of the Noto Sans project (4,396 bytes), as the
    ///     provenance document records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "cee9892f9f0cc8fe882c9e9537ee6a89621d86ee7ceaf70b02e2b2b1c25c061a";

    /// <summary>
    ///     Validates that the face parses as an embeddable TrueType font with the expected family and style names.
    /// </summary>
    [Fact]
    public void NotoSans_Load_EachFace_ParsesAsEmbeddableTrueType()
    {
        // Act / Assert: read the face
        Assert.All(NotoSansFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);

            Assert.Multiple(
                () => Assert.All(RequiredTables, table => Assert.True(font.HasTable(table), face.FileName + " lacks " + table)),

                // The instancer removes the variation tables: a static font must not have them
                () => Assert.All(new[] { "fvar", "gvar", "avar", "HVAR" }, table => Assert.False(font.HasTable(table), face.FileName + " still has " + table)),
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
    public void NotoSans_Load_EachFace_StyleMatchesFaceFlags()
    {
        // Act / Assert
        Assert.All(NotoSansFonts.Collection.Faces, face =>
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
    ///     Validates that the face has a glyph for each printable ASCII character, and that the reader reports a
    ///     character that the font does not cover as missing.
    /// </summary>
    [Fact]
    public void NotoSans_Coverage_Face_CoversPrintableAscii()
    {
        // Arrange
        var font = FontTestSupport.Read(NotoSansFonts.Regular);

        // Act: the printable ASCII characters that the font does not map
        var missing = Enumerable.Range(0x20, 0x7E - 0x20 + 1).Where(codePoint => !font.HasGlyph(codePoint)).ToArray();

        // Assert: nothing is missing; as a negative control, an emoji is not in the font
        Assert.Multiple(
            () => Assert.Empty(missing),
            () => Assert.False(font.HasGlyph(0x1F600), "The font unexpectedly maps U+1F600"));
    }

    /// <summary>
    ///     Validates that the embedded font file is byte-identical to the checksum in the provenance document.
    /// </summary>
    [Fact]
    public void NotoSans_Provenance_EachFace_Sha256MatchesRecordedChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(NotoSansFonts.Collection.Provenance);

        // Act / Assert: one checksum is recorded, and the embedded file hashes to its recorded value
        Assert.Multiple(
            () => Assert.Single(recorded),
            () => Assert.All(NotoSansFonts.Collection.Faces, face =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, face.Sha256);
            }));
    }

    /// <summary>
    ///     Validates that the provenance document discloses that the file is derived from the variable font, with the
    ///     command and the source.
    /// </summary>
    [Fact]
    public void NotoSans_Provenance_Document_DisclosesDerivationFromVariableFont()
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
    ///     Validates that the license that ships is the <c>OFL.txt</c> file of the project byte for byte (including its
    ///     line endings), and that the provenance document records its checksum.
    /// </summary>
    [Fact]
    public void NotoSans_License_Bytes_MatchRecordedChecksum()
    {
        // Act: the bytes of the embedded license resource, without any text decoding
        var bytes = FontTestSupport.ReadResourceBytes(typeof(NotoSansFonts).Assembly, "DemaConsulting.Fonts.NotoSans.License.txt");

        // Assert: the size and checksum of the project file, and the same checksum in the provenance document
        Assert.Multiple(
            () => Assert.Equal(4396, bytes.Length),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(bytes)),
            () => Assert.Contains(UpstreamLicenseSha256, NotoSansFonts.Collection.Provenance, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Validates that the license text that ships is the SIL Open Font License with the copyright notice.
    /// </summary>
    [Fact]
    public void NotoSans_License_Text_IsOpenFontLicenseWithCopyrightNotice()
    {
        // Act
        var text = NotoSansFonts.Collection.LicenseText;

        // Assert
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", text, StringComparison.Ordinal),
            () => Assert.Contains("PERMISSION & CONDITIONS", text, StringComparison.Ordinal),
            () => Assert.Contains("Copyright 2022 The Noto Project Authors (https://github.com/notofonts/latin-greek-cyrillic)", text, StringComparison.Ordinal));
    }
}
