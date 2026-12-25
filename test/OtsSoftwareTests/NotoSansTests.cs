using DemaConsulting.Fonts.NotoSans;
using DemaConsulting.Fonts.TestSupport;

namespace OtsSoftwareTests;

/// <summary>
///     Integration tests that prove the Noto Sans fonts that ship in the DemaConsulting.Fonts.NotoSans package are what
///     the package promises: every face is a valid, embeddable TrueType font of the right family, weight, and style, it
///     covers the printable ASCII characters, and it is byte-identical to the checksum in the provenance document (the
///     files are the unmodified static files of the upstream release, so the recorded checksums are those of the
///     upstream files). The tests read the embedded font files of the package, so they test exactly the files that
///     ship.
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
    ///     The SHA-256 checksum of the release archive <c>NotoSans-v2.015.zip</c> that the fonts come from, as the
    ///     provenance document records it.
    /// </summary>
    private const string ArchiveSha256 = "0C34DF072A3FA7EFBB7CBF34950E1F971A4447CFFE365D3A359E2D4089B958F5";

    /// <summary>
    ///     Validates that every face parses as an embeddable TrueType font with the expected family and style names.
    /// </summary>
    [Fact]
    public void NotoSans_Load_EachFace_ParsesAsEmbeddableTrueType()
    {
        // Act / Assert: read each face
        Assert.All(NotoSansFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            var styleName = (face.IsBold, face.IsItalic) switch
            {
                (true, true) => "Bold Italic",
                (true, false) => "Bold",
                (false, true) => "Italic",
                _ => "Regular",
            };

            Assert.Multiple(
                () => Assert.All(RequiredTables, table => Assert.True(font.HasTable(table), face.FileName + " lacks " + table)),

                // The files are static: a variable font would have the variation tables
                () => Assert.All(new[] { "fvar", "gvar", "avar", "HVAR" }, table => Assert.False(font.HasTable(table), face.FileName + " has " + table)),
                () => Assert.True(font.UnitsPerEm > 0),
                () => Assert.Equal(face.Family, font.FamilyName),
                () => Assert.Equal(styleName, font.StyleName),

                // fsType 0: installable embedding, so the font may be embedded and subset in documents
                () => Assert.Equal(0, font.EmbeddingFlags));
        });
    }

    /// <summary>
    ///     Validates that the weight, macStyle, and selection flags of every face say the weight and style of the face.
    /// </summary>
    [Fact]
    public void NotoSans_Load_EachFace_StyleMatchesFaceFlags()
    {
        // Act / Assert
        Assert.All(NotoSansFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            Assert.Multiple(
                () => Assert.Equal(face.Weight, font.WeightClass),
                () => Assert.Equal(face.IsBold, font.HeadBold),
                () => Assert.Equal(face.IsItalic, font.HeadItalic),
                () => Assert.Equal(face.IsItalic, (font.SelectionFlags & 0x0001) != 0),
                () => Assert.Equal(face.IsBold, (font.SelectionFlags & 0x0020) != 0));
        });
    }

    /// <summary>
    ///     Validates that every face has a glyph for each printable ASCII character, and that the reader reports a
    ///     character that the font does not cover as missing.
    /// </summary>
    [Fact]
    public void NotoSans_Coverage_Face_CoversPrintableAscii()
    {
        // Act / Assert: nothing is missing from any face; as a negative control, an emoji is not in the font
        Assert.All(NotoSansFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            var missing = Enumerable.Range(0x20, 0x7E - 0x20 + 1).Where(codePoint => !font.HasGlyph(codePoint)).ToArray();
            Assert.Multiple(
                () => Assert.Empty(missing),
                () => Assert.False(font.HasGlyph(0x1F600), face.FileName + " unexpectedly maps U+1F600"));
        });
    }

    /// <summary>
    ///     Validates that every embedded font file is byte-identical to the checksum in the provenance document.
    /// </summary>
    [Fact]
    public void NotoSans_Provenance_EachFace_Sha256MatchesRecordedChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(NotoSansFonts.Collection.Provenance);

        // Act / Assert: one checksum per face is recorded, and each embedded file hashes to its recorded value
        Assert.Multiple(
            () => Assert.Equal(4, recorded.Count),
            () => Assert.All(NotoSansFonts.Collection.Faces, face =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, face.Sha256);
            }));
    }

    /// <summary>
    ///     Validates that the provenance document discloses that the files are the unmodified static files of the
    ///     upstream release, with the archive, its checksum, and the path of every file in it.
    /// </summary>
    [Fact]
    public void NotoSans_Provenance_Document_DisclosesUnmodifiedUpstreamFiles()
    {
        // Act
        var text = NotoSansFonts.Collection.Provenance;

        // Assert: the release and the archive with its checksum, the build, the statement, and the path of each file
        Assert.Multiple(
            () => Assert.Contains("https://github.com/notofonts/latin-greek-cyrillic/releases/download/NotoSans-v2.015/NotoSans-v2.015.zip", text, StringComparison.Ordinal),
            () => Assert.Contains(ArchiveSha256, text, StringComparison.Ordinal),
            () => Assert.Contains("unmodified", text, StringComparison.OrdinalIgnoreCase),
            () => Assert.All(NotoSansFonts.Collection.Faces, face =>
                Assert.Contains("NotoSans/full/ttf/" + face.FileName, text, StringComparison.Ordinal)));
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
    ///     Validates that the license text that ships is the SIL Open Font License with the copyright notice, and that
    ///     every font carries that copyright notice in its name table.
    /// </summary>
    [Fact]
    public void NotoSans_License_Text_IsOpenFontLicenseWithCopyrightNotice()
    {
        // Arrange
        const string copyright = "Copyright 2022 The Noto Project Authors (https://github.com/notofonts/latin-greek-cyrillic)";

        // Act
        var text = NotoSansFonts.Collection.LicenseText;

        // Assert
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", text, StringComparison.Ordinal),
            () => Assert.Contains("PERMISSION & CONDITIONS", text, StringComparison.Ordinal),
            () => Assert.Contains(copyright, text, StringComparison.Ordinal),
            () => Assert.All(NotoSansFonts.Collection.Faces, face =>
                Assert.Equal(copyright, FontTestSupport.Read(face).GetName(0))));
    }
}
