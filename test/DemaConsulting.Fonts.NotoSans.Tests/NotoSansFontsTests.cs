using System.Reflection;
using System.Text.RegularExpressions;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.NotoSans.Tests;

/// <summary>
///     Unit tests for <see cref="NotoSansFonts"/>.
/// </summary>
public class NotoSansFontsTests
{
    /// <summary>
    ///     The expected file name of the face.
    /// </summary>
    private const string ExpectedFileName = "NotoSans-Regular.ttf";

    /// <summary>
    ///     The SHA-256 checksum of the <c>OFL.txt</c> license file of the Noto Sans project (4,396 bytes), as the
    ///     provenance document records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "cee9892f9f0cc8fe882c9e9537ee6a89621d86ee7ceaf70b02e2b2b1c25c061a";

    /// <summary>
    ///     The tables that only a variable font has; a static instance must not have them.
    /// </summary>
    private static readonly string[] VariationTables = { "fvar", "gvar", "avar", "HVAR" };

    /// <summary>
    ///     Validates that the collection holds exactly the one face.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_Faces_IsTheOneFace()
    {
        // Arrange / Act
        var faces = NotoSansFonts.Collection.Faces;

        // Assert: one face with the documented file name
        Assert.Multiple(
            () => Assert.Equal("Noto Sans Fonts", NotoSansFonts.Collection.Name),
            () => Assert.Single(faces),
            () => Assert.Equal(ExpectedFileName, faces[0].FileName));
    }

    /// <summary>
    ///     Validates that the named face has the family and the Regular style that its name says.
    /// </summary>
    [Fact]
    public void NotoSansFonts_NamedFace_FamilyAndStyleFlags_MatchItsName()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal("Noto Sans", NotoSansFonts.Regular.Family),
            () => Assert.False(NotoSansFonts.Regular.IsBold),
            () => Assert.False(NotoSansFonts.Regular.IsItalic));
    }

    /// <summary>
    ///     Validates that the file name is the documented file name and the license identifier is OFL-1.1-no-RFN.
    /// </summary>
    [Fact]
    public void NotoSansFonts_NamedFace_FileNameAndLicense_AreDocumentedValues()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal(ExpectedFileName, NotoSansFonts.Regular.FileName),
            () => Assert.Equal("OFL-1.1-no-RFN", NotoSansFonts.Regular.License),
            () => Assert.Equal("Noto Sans", NotoSansFonts.Family));
    }

    /// <summary>
    ///     Validates that Find returns the named face for the family.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_Find_Family_ReturnsNamedFace()
    {
        // Act / Assert: the collection returns the very instance of the static property
        Assert.Same(NotoSansFonts.Regular, NotoSansFonts.Collection.Find(NotoSansFonts.Family, false, false));
    }

    /// <summary>
    ///     Validates that Find does not find a family or a style that the collection does not have.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_Find_OtherFamilyOrStyle_ReturnsNull()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Null(NotoSansFonts.Collection.Find("Arial", false, false)),
            () => Assert.Null(NotoSansFonts.Collection.Find(NotoSansFonts.Family, true, false)),
            () => Assert.Null(NotoSansFonts.Collection.Find(NotoSansFonts.Family, false, true)));
    }

    /// <summary>
    ///     Validates that the face embeds a font file that maps each printable ASCII character to a glyph.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Faces_Coverage_TheFaceCoversPrintableAscii()
    {
        // Arrange
        var font = FontTestSupport.Read(NotoSansFonts.Regular);

        // Act: the printable ASCII characters that the font does not map
        var missing = Enumerable.Range(0x20, 0x7E - 0x20 + 1).Where(codePoint => !font.HasGlyph(codePoint)).ToArray();

        // Assert: nothing is missing; as a negative control, an emoji is not in the font
        Assert.Multiple(
            () => Assert.Empty(missing),
            () => Assert.False(font.HasGlyph(0x1F600), ExpectedFileName + " unexpectedly maps U+1F600"));
    }

    /// <summary>
    ///     Validates that the bytes of the face hash to the checksum that the provenance records, and that the checksum
    ///     that the face reports is the same value.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Faces_Checksum_TheFaceMatchesProvenanceChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(NotoSansFonts.Collection.Provenance);
        var face = NotoSansFonts.Regular;

        // Act / Assert
        Assert.Multiple(
            () => Assert.Single(recorded),
            () =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, FontTestSupport.Sha256Hex(face.ReadAllBytes()));
                Assert.Equal(expected, face.Sha256);
            });
    }

    /// <summary>
    ///     Validates that the font file of the named face is a static instance: it has none of the tables of a variable
    ///     font and the weight class 400.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Faces_StaticInstance_TheFaceHasNoVariationTables()
    {
        // Arrange
        var font = FontTestSupport.Read(NotoSansFonts.Regular);

        // Act / Assert
        Assert.Multiple(
            () => Assert.All(VariationTables, table => Assert.False(font.HasTable(table), ExpectedFileName + " still has " + table)),
            () => Assert.Equal(400, font.WeightClass));
    }

    /// <summary>
    ///     Validates that the provenance discloses the derivation from the variable font, with the command, the source,
    ///     and the statement that the file cannot be reproduced bit for bit.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_Provenance_DisclosesDerivation()
    {
        // Act
        var text = NotoSansFonts.Collection.Provenance;

        // Assert: the derivation is stated, with the exact command and the source variable font
        Assert.Multiple(
            () => Assert.Contains("derived", text, StringComparison.OrdinalIgnoreCase),
            () => Assert.Contains("python -m fontTools.varLib.instancer \"NotoSans[wdth,wght].ttf\" wght=400 wdth=100 -o NotoSans-Regular.ttf --update-name-table", text, StringComparison.Ordinal),
            () => Assert.Contains("2984c575fdce412ee02b2baaba67672b9a9434d8", text, StringComparison.Ordinal),
            () => Assert.Contains("BFB7BB691513F12E734DC346C03A03F784912432D7E3FA8E56EFCF906FE86B3D", text, StringComparison.Ordinal),
            () => Assert.Contains("not bit for bit", text, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that the license text is the SIL Open Font License with the Noto Project copyright notice.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_LicenseText_ContainsOpenFontLicenseAndCopyright()
    {
        // Act
        var text = NotoSansFonts.Collection.LicenseText;

        // Assert
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", text, StringComparison.Ordinal),
            () => Assert.Contains("Copyright 2022 The Noto Project Authors (https://github.com/notofonts/latin-greek-cyrillic)", text, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that the embedded license is the <c>OFL.txt</c> file of the project byte for byte, and that the
    ///     provenance records its checksum.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_LicenseText_IsUpstreamLicenseFile()
    {
        // Act: the bytes of the embedded resource, without any text decoding
        var bytes = FontTestSupport.ReadResourceBytes(typeof(NotoSansFonts).Assembly, "DemaConsulting.Fonts.NotoSans.License.txt");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(4396, bytes.Length),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(bytes)),
            () => Assert.Contains(UpstreamLicenseSha256, NotoSansFonts.Collection.Provenance, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Validates that the provenance names the version and lists the font file once.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_Provenance_ContainsVersionAndTheFontFile()
    {
        // Act
        var text = NotoSansFonts.Collection.Provenance;

        // Assert: the version, the project, and one checksum line for the file
        Assert.Multiple(
            () => Assert.Contains("2.015", text, StringComparison.Ordinal),
            () => Assert.Contains("https://github.com/notofonts/latin-greek-cyrillic", text, StringComparison.Ordinal),
            () => Assert.Single(
                Regex.Matches(text, @"^[0-9a-f]{64}  " + Regex.Escape(ExpectedFileName) + "$", RegexOptions.Multiline)));
    }

    /// <summary>
    ///     Validates that the face resolves to an embedded font resource that is not empty.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Faces_Open_TheFace_ReturnsNonEmptyReadOnlyStream()
    {
        // Act / Assert: open the face; a missing resource would throw InvalidOperationException
        Assert.All(NotoSansFonts.Collection.Faces, face =>
        {
            using var stream = face.Open();
            Assert.False(stream.CanWrite);
            Assert.True(stream.Length > 300_000, face.FileName + " is unexpectedly small");
            Assert.Equal(stream.Length, face.Length);
        });
    }

    /// <summary>
    ///     Validates that threads that make the first use of the class at the same moment all see the same, complete
    ///     face and collection.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_FirstAccess_ConcurrentThreadsShareInstances()
    {
        // Act: sixteen threads read the collection of a fresh copy of the assembly at the same moment
        var result = FirstAccessProbe.ReadStaticPropertyOnFirstAccess(typeof(NotoSansFonts), nameof(NotoSansFonts.Collection), 16);
        var collection = Assert.IsAssignableFrom<FontCollection>(result.Values[0]);
        var freshRegular = (FontFace?)result.FreshType.GetProperty(nameof(NotoSansFonts.Regular), BindingFlags.Public | BindingFlags.Static)?.GetValue(null);

        // Assert: the copy was fresh, every thread got the same collection with the one face, and the named property
        // is the face of that collection
        Assert.Multiple(
            () => Assert.NotEqual(typeof(NotoSansFonts), result.FreshType),
            () => Assert.NotSame(NotoSansFonts.Collection, collection),
            () => Assert.All(result.Values, value => Assert.Same(collection, value)),
            () => Assert.Equal(new[] { ExpectedFileName }, collection.Faces.Select(face => face.FileName)),
            () => Assert.Same(collection.Faces[0], freshRegular));
    }

    /// <summary>
    ///     Validates that concurrent first access to the static members returns the same instances on every thread.
    /// </summary>
    [Fact]
    public async Task NotoSansFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread()
    {
        // Act: many tasks read the collection, the face, and the license text at once
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () => (NotoSansFonts.Collection, NotoSansFonts.Regular, NotoSansFonts.Collection.LicenseText),
                TestContext.Current.CancellationToken)));

        // Assert: every thread saw the same instances
        Assert.All(results, result =>
        {
            Assert.Same(NotoSansFonts.Collection, result.Collection);
            Assert.Same(NotoSansFonts.Regular, result.Regular);
            Assert.Equal(NotoSansFonts.Collection.LicenseText, result.LicenseText);
        });
    }
}
