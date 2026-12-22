using DemaConsulting.Fonts.NotoSymbols;
using DemaConsulting.Fonts.TestSupport;

namespace OtsSoftwareTests;

/// <summary>
///     Integration tests that prove the Noto Sans Symbols and Noto Sans Symbols 2 fonts that ship in the
///     DemaConsulting.Fonts.NotoSymbols package are what the package promises: each face is a valid, embeddable
///     TrueType font of the right family and style, the collection covers the check marks, the warning sign, and the
///     ballot boxes, and every file is byte-identical to the checksum in the provenance document. The tests read the
///     embedded font files of the package, so they test exactly the files that ship.
/// </summary>
public class NotoSansSymbolsTests
{
    /// <summary>
    ///     The tables that every TrueType font with outlines must have.
    /// </summary>
    private static readonly string[] RequiredTables = { "cmap", "glyf", "head", "hhea", "hmtx", "loca", "maxp", "name", "OS/2" };

    /// <summary>
    ///     The symbols that the package promises across its collection: check marks (U+2713, U+2714, U+2717, U+2718),
    ///     the warning sign (U+26A0), and the ballot boxes (U+2610, U+2611, U+2612).
    /// </summary>
    private static readonly int[] PromisedSymbols = { 0x2713, 0x2714, 0x2717, 0x2718, 0x26A0, 0x2610, 0x2611, 0x2612 };

    /// <summary>
    ///     The SHA-256 checksum of the upstream <c>OFL.txt</c> file of the Noto Sans Symbols releases (4,383 bytes), as
    ///     the provenance document records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "b118dd41337806a5d4797052c77caf3bd096aed783e5eb21b4d11154351e1ac0";

    /// <summary>
    ///     Validates that every face parses as an embeddable TrueType font with the expected family and style names.
    /// </summary>
    [Fact]
    public void NotoSansSymbols_Load_EachFace_ParsesAsEmbeddableTrueType()
    {
        // Act / Assert: read both faces
        Assert.All(NotoSymbolsFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);

            Assert.Multiple(
                () => Assert.All(RequiredTables, table => Assert.True(font.HasTable(table), face.FileName + " lacks " + table)),
                () => Assert.True(font.UnitsPerEm > 0),
                () => Assert.Equal(face.Family, font.FamilyName),
                () => Assert.Equal("Regular", font.StyleName),

                // fsType 0: installable embedding, so the fonts may be embedded and subset in documents
                () => Assert.Equal(0, font.EmbeddingFlags));
        });
    }

    /// <summary>
    ///     Validates that the weight, macStyle, and selection flags of each face say Regular.
    /// </summary>
    [Fact]
    public void NotoSansSymbols_Load_EachFace_StyleMatchesFaceFlags()
    {
        // Act / Assert
        Assert.All(NotoSymbolsFonts.Collection.Faces, face =>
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
    ///     Validates that the collection as a whole has a glyph for each promised symbol, and that the reader reports a
    ///     character that neither font covers as missing.
    /// </summary>
    [Fact]
    public void NotoSansSymbols_Coverage_Collection_CoversCheckMarksWarningAndBallotBoxes()
    {
        // Arrange
        var fonts = NotoSymbolsFonts.Collection.Faces.Select(FontTestSupport.Read).ToArray();

        // Act: the symbols that no face of the collection maps
        var missing = PromisedSymbols.Where(codePoint => !fonts.Any(font => font.HasGlyph(codePoint))).ToArray();

        // Assert: nothing is missing across the collection; as a negative control, an emoji is in neither font
        Assert.Multiple(
            () => Assert.Empty(missing),
            () => Assert.All(NotoSymbolsFonts.Collection.Faces, face =>
                Assert.False(FontTestSupport.Read(face).HasGlyph(0x1F600), face.FileName + " unexpectedly maps U+1F600")));
    }

    /// <summary>
    ///     Validates that every embedded font file is byte-identical to the checksum in the provenance document.
    /// </summary>
    [Fact]
    public void NotoSansSymbols_Provenance_EachFace_Sha256MatchesRecordedChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(NotoSymbolsFonts.Collection.Provenance);

        // Act / Assert: two checksums are recorded, and each embedded file hashes to its recorded value
        Assert.Multiple(
            () => Assert.Equal(2, recorded.Count),
            () => Assert.All(NotoSymbolsFonts.Collection.Faces, face =>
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
    public void NotoSansSymbols_License_Bytes_MatchRecordedChecksum()
    {
        // Act: the bytes of the embedded license resource, without any text decoding
        var bytes = FontTestSupport.ReadResourceBytes(typeof(NotoSymbolsFonts).Assembly, "DemaConsulting.Fonts.NotoSymbols.License.txt");

        // Assert: the upstream size and checksum, and the same checksum in the provenance document
        Assert.Multiple(
            () => Assert.Equal(4383, bytes.Length),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(bytes)),
            () => Assert.Contains(UpstreamLicenseSha256, NotoSymbolsFonts.Collection.Provenance, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Validates that the license text that ships is the SIL Open Font License with the copyright notice.
    /// </summary>
    [Fact]
    public void NotoSansSymbols_License_Text_IsOpenFontLicenseWithCopyrightNotice()
    {
        // Act
        var text = NotoSymbolsFonts.Collection.LicenseText;

        // Assert
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", text, StringComparison.Ordinal),
            () => Assert.Contains("PERMISSION & CONDITIONS", text, StringComparison.Ordinal),
            () => Assert.Contains("Copyright 2022 The Noto Project Authors (https://github.com/notofonts/symbols)", text, StringComparison.Ordinal));
    }
}
