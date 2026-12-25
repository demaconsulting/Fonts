using DemaConsulting.Fonts.Montserrat;
using DemaConsulting.Fonts.TestSupport;

namespace OtsSoftwareTests;

/// <summary>
///     Integration tests that prove the Montserrat fonts that ship in the DemaConsulting.Fonts.Montserrat package are
///     what the package promises: every face is a valid, embeddable TrueType font of the right family, weight, and
///     style, it covers the printable ASCII characters, the Latin, Vietnamese, and Cyrillic characters that the
///     documentation names, and it is byte-identical to the checksum in the provenance document (the files are the
///     unmodified static files of the upstream tag, so the recorded checksums are those of the upstream files). The
///     tests read the embedded font files of the package, so they test exactly the files that ship.
/// </summary>
public class MontserratTests
{
    /// <summary>
    ///     The tables that every TrueType font with outlines must have.
    /// </summary>
    private static readonly string[] RequiredTables = { "cmap", "glyf", "head", "hhea", "hmtx", "loca", "maxp", "name", "OS/2" };

    /// <summary>
    ///     The SHA-256 checksum of the <c>OFL.txt</c> license file of the Montserrat project (4,392 bytes), as the
    ///     provenance document records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "41f82bb4d24b304f30f7136bc47abdd083782e4265c984160f5649d1e78ea49c";

    /// <summary>
    ///     The copyright line of the license text and of the name table of every font.
    /// </summary>
    private const string CopyrightLine = "Copyright 2011 The Montserrat Project Authors (https://github.com/JulietaUla/Montserrat)";

    /// <summary>
    ///     The style name of each face, as the font states it (name ID 17, the typographic subfamily, or name ID 2 when
    ///     the font has no name ID 17), by file name.
    /// </summary>
    private static readonly Dictionary<string, string> StyleNames = new(StringComparer.Ordinal)
    {
        ["Montserrat-Light.ttf"] = "Light",
        ["Montserrat-Regular.ttf"] = "Regular",
        ["Montserrat-Bold.ttf"] = "Bold",
        ["Montserrat-ExtraBold.ttf"] = "ExtraBold",
        ["Montserrat-Italic.ttf"] = "Italic",
        ["Montserrat-BoldItalic.ttf"] = "Bold Italic",
    };

    /// <summary>
    ///     Validates that every face parses as an embeddable TrueType font with the expected family and style names.
    /// </summary>
    [Fact]
    public void Montserrat_Load_EachFace_ParsesAsEmbeddableTrueType()
    {
        // Act / Assert: read each face
        Assert.All(MontserratFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);

            Assert.Multiple(
                () => Assert.All(RequiredTables, table => Assert.True(font.HasTable(table), face.FileName + " lacks " + table)),

                // The files are static: a variable font would have the variation tables
                () => Assert.All(new[] { "fvar", "gvar", "avar", "HVAR" }, table => Assert.False(font.HasTable(table), face.FileName + " has " + table)),
                () => Assert.True(font.UnitsPerEm > 0),

                // Light and ExtraBold state the family in the typographic family name (name ID 16); name ID 1 holds
                // "Montserrat Light" and "Montserrat ExtraBold" for them, as the legacy style-linked family
                () => Assert.Equal(face.Family, font.GetName(16) ?? font.FamilyName),
                () => Assert.Equal(StyleNames[face.FileName], font.GetName(17) ?? font.StyleName),

                // fsType 0: installable embedding, so the font may be embedded and subset in documents
                () => Assert.Equal(0, font.EmbeddingFlags));
        });
    }

    /// <summary>
    ///     Validates that the weight class, the macStyle bits, and the selection flags of every face say the weight and
    ///     the style of the face.
    /// </summary>
    [Fact]
    public void Montserrat_Load_EachFace_WeightAndStyleMatchFaceValues()
    {
        // Act / Assert: the weight class is the weight of the face; the italic bits agree; the bold bits are set for
        // the 700 faces only (ExtraBold is bold through its weight, not through the bold bit)
        Assert.All(MontserratFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            Assert.Multiple(
                () => Assert.Equal(face.Weight, font.WeightClass),
                () => Assert.Equal(face.Weight == 700, font.HeadBold),
                () => Assert.Equal(face.IsItalic, font.HeadItalic),
                () => Assert.Equal(face.IsItalic, (font.SelectionFlags & 0x0001) != 0),
                () => Assert.Equal(face.Weight == 700, (font.SelectionFlags & 0x0020) != 0),
                () => Assert.Equal(face.Weight >= 600, face.IsBold));
        });
    }

    /// <summary>
    ///     Validates that every face has a glyph for each printable ASCII character, and that the reader reports a
    ///     character that the font does not cover as missing.
    /// </summary>
    [Fact]
    public void Montserrat_Coverage_Face_CoversPrintableAscii()
    {
        // Act / Assert: nothing is missing from any face; as a negative control, an emoji is not in the font
        Assert.All(MontserratFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            var missing = Enumerable.Range(0x20, 0x7E - 0x20 + 1).Where(codePoint => !font.HasGlyph(codePoint)).ToArray();
            Assert.Multiple(
                () => Assert.Empty(missing),
                () => Assert.False(font.HasGlyph(0x1F600), face.FileName + " unexpectedly maps U+1F600"));
        });
    }

    /// <summary>
    ///     Validates that every face covers Latin-1 Supplement, Latin Extended-A, the Vietnamese alphabet, and the basic
    ///     Cyrillic letters, which the documentation says, and has no Greek letter, Arabic, Hebrew, or CJK character.
    /// </summary>
    [Fact]
    public void Montserrat_Coverage_Face_CoversLatinVietnameseAndCyrillicOnly()
    {
        // Arrange: the code points that the documentation promises, and some that it says are missing
        var promised = Enumerable.Range(0xA0, 0xFF - 0xA0 + 1)
            .Concat(Enumerable.Range(0x100, 0x17F - 0x100 + 1))
            .Concat(Enumerable.Range(0x400, 0x45F - 0x400 + 1))
            .Concat(Enumerable.Range(0x1EA0, 0x1EF9 - 0x1EA0 + 1))
            .Concat(new[] { 0x1A0, 0x1A1, 0x1AF, 0x1B0, 0x20AC, 0x20BD })
            .ToArray();
        var missing = new[] { 0x391, 0x3B1, 0x3B2, 0x5D0, 0x627, 0x0E01, 0x4E2D, 0x2713 };

        // Act / Assert
        Assert.All(MontserratFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            var notCovered = promised.Where(codePoint => !font.HasGlyph(codePoint)).ToArray();
            var unexpected = missing.Where(font.HasGlyph).ToArray();
            Assert.Multiple(
                () => Assert.Empty(notCovered),
                () => Assert.Empty(unexpected));
        });
    }

    /// <summary>
    ///     Validates that every embedded font file is byte-identical to the checksum in the provenance document.
    /// </summary>
    [Fact]
    public void Montserrat_Provenance_EachFace_Sha256MatchesRecordedChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(MontserratFonts.Collection.Provenance);

        // Act / Assert: one checksum per face is recorded, and each embedded file hashes to its recorded value
        Assert.Multiple(
            () => Assert.Equal(6, recorded.Count),
            () => Assert.All(MontserratFonts.Collection.Faces, face =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, face.Sha256);
            }));
    }

    /// <summary>
    ///     Validates that the provenance document discloses that the files are the unmodified static files of the
    ///     upstream tag, with the tag, its commit, and the source of every file.
    /// </summary>
    [Fact]
    public void Montserrat_Provenance_Document_DisclosesUnmodifiedUpstreamFiles()
    {
        // Act
        var text = MontserratFonts.Collection.Provenance;

        // Assert: the project, the tag and its commit, the source folder, the statement, and every file
        Assert.Multiple(
            () => Assert.Contains("https://github.com/JulietaUla/Montserrat", text, StringComparison.Ordinal),
            () => Assert.Contains("5dae7a4ef9c0bf9fe48dc54fd1076eefaa0a8c7e", text, StringComparison.Ordinal),
            () => Assert.Contains("https://raw.githubusercontent.com/JulietaUla/Montserrat/v7.222/fonts/ttf/", text, StringComparison.Ordinal),
            () => Assert.Contains("unmodified", text, StringComparison.OrdinalIgnoreCase),
            () => Assert.All(MontserratFonts.Collection.Faces, face =>
                Assert.Contains("`" + face.FileName + "`", text, StringComparison.Ordinal)));
    }

    /// <summary>
    ///     Validates that the license that ships is the <c>OFL.txt</c> file of the project byte for byte (including its
    ///     line endings), and that the provenance document records its checksum.
    /// </summary>
    [Fact]
    public void Montserrat_License_Bytes_MatchRecordedChecksum()
    {
        // Act: the bytes of the embedded license resource, without any text decoding
        var bytes = FontTestSupport.ReadResourceBytes(typeof(MontserratFonts).Assembly, "DemaConsulting.Fonts.Montserrat.License.txt");

        // Assert: the size and checksum of the project file, and the same checksum in the provenance document
        Assert.Multiple(
            () => Assert.Equal(4392, bytes.Length),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(bytes)),
            () => Assert.Contains(UpstreamLicenseSha256, MontserratFonts.Collection.Provenance, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Validates that the license text that ships is the SIL Open Font License with the copyright notice, and that
    ///     every font carries that copyright notice in its name table.
    /// </summary>
    [Fact]
    public void Montserrat_License_Text_IsOpenFontLicenseWithCopyrightNotice()
    {
        // Act
        var text = MontserratFonts.Collection.LicenseText;

        // Assert
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", text, StringComparison.Ordinal),
            () => Assert.Contains("PERMISSION & CONDITIONS", text, StringComparison.Ordinal),
            () => Assert.Contains(CopyrightLine, text, StringComparison.Ordinal),
            () => Assert.All(MontserratFonts.Collection.Faces, face =>
                Assert.Equal(CopyrightLine, FontTestSupport.Read(face).GetName(0))));
    }
}
