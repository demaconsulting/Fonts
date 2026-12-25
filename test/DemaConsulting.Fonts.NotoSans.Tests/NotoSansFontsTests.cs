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
    ///     The faces in the documented order of the collection, with their documented file name, weight, italic flag,
    ///     and the style name in the font.
    /// </summary>
    private static readonly (Func<FontFace> Face, string FileName, int Weight, bool Italic, string StyleName)[] Expected =
    {
        (() => NotoSansFonts.Regular, "NotoSans-Regular.ttf", 400, false, "Regular"),
        (() => NotoSansFonts.Bold, "NotoSans-Bold.ttf", 700, false, "Bold"),
        (() => NotoSansFonts.Italic, "NotoSans-Italic.ttf", 400, true, "Italic"),
        (() => NotoSansFonts.BoldItalic, "NotoSans-BoldItalic.ttf", 700, true, "Bold Italic"),
    };

    /// <summary>
    ///     The tables that only a variable font has; a static font must not have them.
    /// </summary>
    private static readonly string[] VariationTables = { "fvar", "gvar", "avar", "HVAR" };

    /// <summary>
    ///     Validates that the collection holds exactly the four faces, in the documented order.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_Faces_AreTheFourFacesInOrder()
    {
        // Arrange / Act
        var faces = NotoSansFonts.Collection.Faces;

        // Assert: four faces, the same instances as the named properties, in the order Regular, Bold, Italic, Bold Italic
        Assert.Multiple(
            () => Assert.Equal("Noto Sans Fonts", NotoSansFonts.Collection.Name),
            () => Assert.Equal(4, faces.Count),
            () => Assert.Equal(Expected.Select(item => item.FileName), faces.Select(face => face.FileName)),
            () => Assert.Equal(Expected.Select(item => item.Face()), faces));
    }

    /// <summary>
    ///     Validates that each named face has the family, the weight, and the style that its name says.
    /// </summary>
    [Fact]
    public void NotoSansFonts_NamedFaces_FamilyWeightAndStyle_MatchTheirNames()
    {
        // Act / Assert: the family, the weight, and the flags derived from them
        Assert.All(Expected, item =>
        {
            var face = item.Face();
            Assert.Multiple(
                () => Assert.Equal("Noto Sans", face.Family),
                () => Assert.Equal(item.Weight, face.Weight),
                () => Assert.Equal(item.Weight >= 600, face.IsBold),
                () => Assert.Equal(item.Italic, face.IsItalic));
        });
    }

    /// <summary>
    ///     Validates that the file names are the documented file names and the license identifier is OFL-1.1-no-RFN.
    /// </summary>
    [Fact]
    public void NotoSansFonts_NamedFaces_FileNameAndLicense_AreDocumentedValues()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal("Noto Sans", NotoSansFonts.Family),
            () => Assert.All(Expected, item =>
            {
                Assert.Equal(item.FileName, item.Face().FileName);
                Assert.Equal("OFL-1.1-no-RFN", item.Face().License);
            }));
    }

    /// <summary>
    ///     Validates that Find by family, weight, and italic returns each named face, with the family case ignored.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_FindWeight_Family_ReturnsEachNamedFace()
    {
        // Act / Assert: the collection returns the very instance of the static property
        Assert.All(Expected, item =>
        {
            Assert.Same(item.Face(), NotoSansFonts.Collection.Find(NotoSansFonts.Family, item.Weight, item.Italic));
            Assert.Same(item.Face(), NotoSansFonts.Collection.Find("noto sans", item.Weight, item.Italic));
        });
    }

    /// <summary>
    ///     Validates that Find by the bold and italic flags returns each named face.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_FindFlags_Family_ReturnsEachNamedFace()
    {
        // Act / Assert: the bold flag is true exactly for the 700 faces
        Assert.All(Expected, item =>
            Assert.Same(item.Face(), NotoSansFonts.Collection.Find(NotoSansFonts.Family, item.Weight >= 600, item.Italic)));
    }

    /// <summary>
    ///     Validates that Find does not find another family or a weight that the collection does not have.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_Find_OtherFamilyOrWeight_ReturnsNull()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Null(NotoSansFonts.Collection.Find("Arial", 400, false)),
            () => Assert.Null(NotoSansFonts.Collection.Find("Arial", false, false)),
            () => Assert.All(new[] { 100, 300, 500, 600, 800, 900 }, weight =>
            {
                Assert.Null(NotoSansFonts.Collection.Find(NotoSansFonts.Family, weight, false));
                Assert.Null(NotoSansFonts.Collection.Find(NotoSansFonts.Family, weight, true));
            }));
    }

    /// <summary>
    ///     Validates that every face embeds a font file that maps each printable ASCII character to a glyph.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Faces_Coverage_EveryFaceCoversPrintableAscii()
    {
        // Act / Assert: nothing is missing; as a negative control, an emoji is not in the font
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
    ///     Validates that the bytes of each face hash to the checksum that the provenance records, and that the
    ///     checksum that the face reports is the same value.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Faces_Checksum_EveryFaceMatchesProvenanceChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(NotoSansFonts.Collection.Provenance);

        // Act / Assert: one checksum per face, and no other
        Assert.Multiple(
            () => Assert.Equal(4, recorded.Count),
            () => Assert.All(NotoSansFonts.Collection.Faces, face =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, FontTestSupport.Sha256Hex(face.ReadAllBytes()));
                Assert.Equal(expected, face.Sha256);
            }));
    }

    /// <summary>
    ///     Validates that every font file is static, as the upstream release publishes it: it has none of the tables of
    ///     a variable font, and its weight class and style bits are the weight and style of the named face.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Faces_Static_EveryFaceHasNoVariationTables()
    {
        // Act / Assert
        Assert.All(Expected, item =>
        {
            var font = FontTestSupport.Read(item.Face());
            Assert.Multiple(
                () => Assert.All(VariationTables, table => Assert.False(font.HasTable(table), item.FileName + " has " + table)),
                () => Assert.Equal(item.Weight, font.WeightClass),
                () => Assert.Equal(item.Weight >= 600, font.HeadBold),
                () => Assert.Equal(item.Italic, font.HeadItalic),
                () => Assert.Equal("Noto Sans", font.FamilyName),
                () => Assert.Equal(item.StyleName, font.StyleName));
        });
    }

    /// <summary>
    ///     Validates that the provenance discloses that the files are the unmodified static files of the upstream
    ///     release, with the release, the checksum of the archive, and the path of every file in the archive.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_Provenance_DisclosesUpstreamOrigin()
    {
        // Act
        var text = NotoSansFonts.Collection.Provenance;

        // Assert: the release, the archive and its checksum, the build, and the path of each file
        Assert.Multiple(
            () => Assert.Contains("NotoSans-v2.015", text, StringComparison.Ordinal),
            () => Assert.Contains("NotoSans-v2.015.zip", text, StringComparison.Ordinal),
            () => Assert.Contains(ArchiveSha256, text, StringComparison.Ordinal),
            () => Assert.Contains("NotoSans/full/ttf/", text, StringComparison.Ordinal),
            () => Assert.Contains("unmodified", text, StringComparison.OrdinalIgnoreCase),
            () => Assert.All(Expected, item =>
                Assert.Contains("`NotoSans/full/ttf/" + item.FileName + "`", text, StringComparison.Ordinal)));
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
    ///     Validates that every font carries the copyright line of the license text in its name table, so that the
    ///     license text applies to the files.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Faces_Copyright_MatchesTheLicenseTextCopyrightLine()
    {
        // Arrange
        const string line = "Copyright 2022 The Noto Project Authors (https://github.com/notofonts/latin-greek-cyrillic)";

        // Act / Assert: the copyright of the name table (name ID 0) is the line of the license text
        Assert.Contains(line, NotoSansFonts.Collection.LicenseText, StringComparison.Ordinal);
        Assert.All(NotoSansFonts.Collection.Faces, face =>
            Assert.Equal(line, FontTestSupport.Read(face).GetName(0)));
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
    ///     Validates that the provenance names the version and the project and lists every font file once.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_Provenance_ContainsVersionAndEveryFontFile()
    {
        // Act
        var text = NotoSansFonts.Collection.Provenance;

        // Assert: the version, the project, and one checksum line for each file
        Assert.Multiple(
            () => Assert.Contains("2.015", text, StringComparison.Ordinal),
            () => Assert.Contains("https://github.com/notofonts/latin-greek-cyrillic", text, StringComparison.Ordinal),
            () => Assert.All(Expected, item =>
                Assert.Single(Regex.Matches(text, @"^[0-9a-f]{64}  " + Regex.Escape(item.FileName) + "$", RegexOptions.Multiline))));
    }

    /// <summary>
    ///     Validates that every face resolves to an embedded font resource that is not empty.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Faces_Open_EveryFace_ReturnsNonEmptyReadOnlyStream()
    {
        // Act / Assert: open each face; a missing resource would throw InvalidOperationException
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
    ///     faces and collection.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_FirstAccess_ConcurrentThreadsShareInstances()
    {
        // Act: sixteen threads read the collection of a fresh copy of the assembly at the same moment
        var result = FirstAccessProbe.ReadStaticPropertyOnFirstAccess(typeof(NotoSansFonts), nameof(NotoSansFonts.Collection), 16);
        var collection = Assert.IsAssignableFrom<FontCollection>(result.Values[0]);
        FontFace? FreshProperty(string name) =>
            (FontFace?)result.FreshType.GetProperty(name, BindingFlags.Public | BindingFlags.Static)?.GetValue(null);

        // Assert: the copy was fresh, every thread got the same collection with the four faces, and each named
        // property is the face of that collection
        Assert.Multiple(
            () => Assert.NotEqual(typeof(NotoSansFonts), result.FreshType),
            () => Assert.NotSame(NotoSansFonts.Collection, collection),
            () => Assert.All(result.Values, value => Assert.Same(collection, value)),
            () => Assert.Equal(Expected.Select(item => item.FileName), collection.Faces.Select(face => face.FileName)),
            () => Assert.Same(collection.Faces[0], FreshProperty(nameof(NotoSansFonts.Regular))),
            () => Assert.Same(collection.Faces[1], FreshProperty(nameof(NotoSansFonts.Bold))),
            () => Assert.Same(collection.Faces[2], FreshProperty(nameof(NotoSansFonts.Italic))),
            () => Assert.Same(collection.Faces[3], FreshProperty(nameof(NotoSansFonts.BoldItalic))));
    }

    /// <summary>
    ///     Validates that concurrent first access to the static members returns the same instances on every thread.
    /// </summary>
    [Fact]
    public async Task NotoSansFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread()
    {
        // Act: many tasks read the collection, the faces, and the license text at once
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () => (NotoSansFonts.Collection, NotoSansFonts.Regular, NotoSansFonts.BoldItalic, NotoSansFonts.Collection.LicenseText),
                TestContext.Current.CancellationToken)));

        // Assert: every thread saw the same instances
        Assert.All(results, result =>
        {
            Assert.Same(NotoSansFonts.Collection, result.Collection);
            Assert.Same(NotoSansFonts.Regular, result.Regular);
            Assert.Same(NotoSansFonts.BoldItalic, result.BoldItalic);
            Assert.Equal(NotoSansFonts.Collection.LicenseText, result.LicenseText);
        });
    }
}
