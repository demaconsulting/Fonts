using System.Reflection;
using System.Text.RegularExpressions;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.NotoEmoji.Tests;

/// <summary>
///     Unit tests for <see cref="NotoEmojiFonts"/>.
/// </summary>
public class NotoEmojiFontsTests
{
    /// <summary>
    ///     The expected file name of the face.
    /// </summary>
    private const string ExpectedFileName = "NotoEmoji-Regular.ttf";

    /// <summary>
    ///     The SHA-256 checksum of the upstream <c>OFL.txt</c> file of Noto Emoji 3.006 (4,423 bytes), as the provenance
    ///     document records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "ab2dcc4de7edccb08a7e453bb88dd21bd3035fd5e8c9a2e977368b0ba3992281";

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
    ///     Validates that the collection holds exactly the one face.
    /// </summary>
    [Fact]
    public void NotoEmojiFonts_Collection_Faces_IsTheOneFace()
    {
        // Arrange / Act
        var faces = NotoEmojiFonts.Collection.Faces;

        // Assert: one face with the documented file name
        Assert.Multiple(
            () => Assert.Equal("Noto Emoji Fonts", NotoEmojiFonts.Collection.Name),
            () => Assert.Single(faces),
            () => Assert.Equal(ExpectedFileName, faces[0].FileName));
    }

    /// <summary>
    ///     Validates that the named face has the family and the Regular style that its name says.
    /// </summary>
    [Fact]
    public void NotoEmojiFonts_NamedFace_FamilyAndStyleFlags_MatchItsName()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal("Noto Emoji", NotoEmojiFonts.Regular.Family),
            () => Assert.False(NotoEmojiFonts.Regular.IsBold),
            () => Assert.False(NotoEmojiFonts.Regular.IsItalic));
    }

    /// <summary>
    ///     Validates that the file name is the upstream file name and the license identifier is OFL-1.1-no-RFN.
    /// </summary>
    [Fact]
    public void NotoEmojiFonts_NamedFace_FileNameAndLicense_AreUpstreamValues()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal(ExpectedFileName, NotoEmojiFonts.Regular.FileName),
            () => Assert.Equal("OFL-1.1-no-RFN", NotoEmojiFonts.Regular.License),
            () => Assert.Equal("Noto Emoji", NotoEmojiFonts.Family));
    }

    /// <summary>
    ///     Validates that Find returns the named face for the family.
    /// </summary>
    [Fact]
    public void NotoEmojiFonts_Collection_Find_Family_ReturnsNamedFace()
    {
        // Act / Assert: the collection returns the very instance of the static property
        Assert.Same(NotoEmojiFonts.Regular, NotoEmojiFonts.Collection.Find(NotoEmojiFonts.Family, false, false));
    }

    /// <summary>
    ///     Validates that Find does not find a family or a style that the collection does not have.
    /// </summary>
    [Fact]
    public void NotoEmojiFonts_Collection_Find_OtherFamilyOrStyle_ReturnsNull()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Null(NotoEmojiFonts.Collection.Find("Noto Color Emoji", false, false)),
            () => Assert.Null(NotoEmojiFonts.Collection.Find(NotoEmojiFonts.Family, true, false)),
            () => Assert.Null(NotoEmojiFonts.Collection.Find(NotoEmojiFonts.Family, false, true)));
    }

    /// <summary>
    ///     Validates that the license text is the SIL Open Font License with the Google copyright notice.
    /// </summary>
    [Fact]
    public void NotoEmojiFonts_Collection_LicenseText_ContainsOpenFontLicenseAndCopyright()
    {
        // Act
        var text = NotoEmojiFonts.Collection.LicenseText;

        // Assert
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", text, StringComparison.Ordinal),
            () => Assert.Contains("Copyright 2013 Google LLC", text, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that the provenance names the version and lists the font file once.
    /// </summary>
    [Fact]
    public void NotoEmojiFonts_Collection_Provenance_ContainsVersionAndTheFontFile()
    {
        // Act
        var text = NotoEmojiFonts.Collection.Provenance;

        // Assert: the version, and one checksum line for the file
        Assert.Multiple(
            () => Assert.Contains("3.006", text, StringComparison.Ordinal),
            () => Assert.Single(
                Regex.Matches(text, @"^[0-9a-f]{64}  " + Regex.Escape(ExpectedFileName) + "$", RegexOptions.Multiline)));
    }

    /// <summary>
    ///     Validates that the face resolves to an embedded font resource that is not empty.
    /// </summary>
    [Fact]
    public void NotoEmojiFonts_Faces_Open_TheFace_ReturnsNonEmptyReadOnlyStream()
    {
        // Act / Assert: open the face; a missing resource would throw InvalidOperationException
        Assert.All(NotoEmojiFonts.Collection.Faces, face =>
        {
            using var stream = face.Open();
            Assert.False(stream.CanWrite);
            Assert.True(stream.Length > 500_000, face.FileName + " is unexpectedly small");
            Assert.Equal(stream.Length, face.Length);
        });
    }

    /// <summary>
    ///     Validates that the named face embeds a font file that maps each promised character to a glyph.
    /// </summary>
    [Fact]
    public void NotoEmojiFonts_Faces_Coverage_NamedFaceCoversCrossCheckAndCommonEmoji()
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
    ///     Validates that the named face embeds a monochrome font file: it has outlines and none of the tables that
    ///     carry color.
    /// </summary>
    [Fact]
    public void NotoEmojiFonts_Faces_Monochrome_NamedFaceHasOutlinesAndNoColorTables()
    {
        // Arrange
        var font = FontTestSupport.Read(NotoEmojiFonts.Regular);

        // Act / Assert: the outlines are in the glyf table and none of the color tables is listed
        Assert.Multiple(
            () => Assert.True(font.HasTable("glyf"), "The font lacks the outlines"),
            () => Assert.All(ColorTables, table => Assert.False(font.HasTable(table), "The font has the color table " + table)));
    }

    /// <summary>
    ///     Validates that the bytes of the named face hash to the checksum that the provenance records, and that the
    ///     checksum that the face reports is the same value.
    /// </summary>
    [Fact]
    public void NotoEmojiFonts_Faces_Unmodified_NamedFaceMatchesProvenanceChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(NotoEmojiFonts.Collection.Provenance);

        // Act / Assert
        Assert.Multiple(
            () => Assert.Single(recorded),
            () =>
            {
                Assert.True(recorded.TryGetValue(NotoEmojiFonts.Regular.FileName, out var expected), "The file is not in the provenance");
                Assert.Equal(expected, FontTestSupport.Sha256Hex(NotoEmojiFonts.Regular.ReadAllBytes()));
                Assert.Equal(expected, NotoEmojiFonts.Regular.Sha256);
            });
    }

    /// <summary>
    ///     Validates that the embedded license is the upstream <c>OFL.txt</c> file byte for byte, and that the
    ///     provenance records its checksum.
    /// </summary>
    [Fact]
    public void NotoEmojiFonts_Collection_LicenseText_IsUpstreamLicenseFile()
    {
        // Act: the bytes of the embedded resource, without any text decoding
        var bytes = FontTestSupport.ReadResourceBytes(typeof(NotoEmojiFonts).Assembly, "DemaConsulting.Fonts.NotoEmoji.License.txt");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(4423, bytes.Length),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(bytes)),
            () => Assert.Contains(UpstreamLicenseSha256, NotoEmojiFonts.Collection.Provenance, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Validates that threads that make the first use of the class at the same moment all see the same, complete
    ///     face and collection, created once.
    /// </summary>
    [Fact]
    public void NotoEmojiFonts_Collection_FirstAccess_ConcurrentThreadsCreateOnceAndShareInstances()
    {
        // Act: sixteen threads read the collection of a fresh copy of the assembly at the same moment
        var result = FirstAccessProbe.ReadStaticPropertyOnFirstAccess(typeof(NotoEmojiFonts), nameof(NotoEmojiFonts.Collection), 16);
        var collection = Assert.IsAssignableFrom<FontCollection>(result.Values[0]);
        var freshRegular = (FontFace?)result.FreshType.GetProperty(nameof(NotoEmojiFonts.Regular), BindingFlags.Public | BindingFlags.Static)?.GetValue(null);

        // Assert: the copy was fresh, every thread got the same collection with the face of the documented file name,
        // and the named property is the face of that collection (the face was created once)
        Assert.Multiple(
            () => Assert.NotEqual(typeof(NotoEmojiFonts), result.FreshType),
            () => Assert.NotSame(NotoEmojiFonts.Collection, collection),
            () => Assert.All(result.Values, value => Assert.Same(collection, value)),
            () => Assert.Equal(new[] { ExpectedFileName }, collection.Faces.Select(face => face.FileName)),
            () => Assert.Same(collection.Faces[0], freshRegular));
    }

    /// <summary>
    ///     Validates that concurrent first access to the static members returns the same instances on every thread.
    /// </summary>
    [Fact]
    public async Task NotoEmojiFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread()
    {
        // Act: many tasks read the collection, the face, and the license text at once
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () => (NotoEmojiFonts.Collection, NotoEmojiFonts.Regular, NotoEmojiFonts.Collection.LicenseText),
                TestContext.Current.CancellationToken)));

        // Assert: every thread saw the same instances
        Assert.All(results, result =>
        {
            Assert.Same(NotoEmojiFonts.Collection, result.Collection);
            Assert.Same(NotoEmojiFonts.Regular, result.Regular);
            Assert.Equal(NotoEmojiFonts.Collection.LicenseText, result.LicenseText);
        });
    }
}
