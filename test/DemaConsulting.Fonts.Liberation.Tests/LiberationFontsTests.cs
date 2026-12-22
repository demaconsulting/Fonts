using System.Reflection;
using System.Text.RegularExpressions;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Liberation.Tests;

/// <summary>
///     Unit tests for <see cref="LiberationFonts"/>.
/// </summary>
public class LiberationFontsTests
{
    /// <summary>
    ///     The SHA-256 checksum of the upstream <c>LICENSE</c> file of Liberation Fonts 2.1.5 (4,414 bytes), as the
    ///     provenance document records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "93fed46019c38bbe566b479d22148e2e8a1e85ada614accb0211c37b2c61c19b";
    /// <summary>
    ///     The twelve expected faces in the documented order: file name, family, bold, italic.
    /// </summary>
    private static readonly (string FileName, string Family, bool Bold, bool Italic)[] ExpectedFaces =
    {
        ("LiberationSans-Regular.ttf", "Liberation Sans", false, false),
        ("LiberationSans-Bold.ttf", "Liberation Sans", true, false),
        ("LiberationSans-Italic.ttf", "Liberation Sans", false, true),
        ("LiberationSans-BoldItalic.ttf", "Liberation Sans", true, true),
        ("LiberationSerif-Regular.ttf", "Liberation Serif", false, false),
        ("LiberationSerif-Bold.ttf", "Liberation Serif", true, false),
        ("LiberationSerif-Italic.ttf", "Liberation Serif", false, true),
        ("LiberationSerif-BoldItalic.ttf", "Liberation Serif", true, true),
        ("LiberationMono-Regular.ttf", "Liberation Mono", false, false),
        ("LiberationMono-Bold.ttf", "Liberation Mono", true, false),
        ("LiberationMono-Italic.ttf", "Liberation Mono", false, true),
        ("LiberationMono-BoldItalic.ttf", "Liberation Mono", true, true),
    };

    /// <summary>
    ///     Gets the twelve named faces in the documented order.
    /// </summary>
    /// <returns>The faces, Sans then Serif then Mono, each Regular, Bold, Italic, Bold Italic.</returns>
    private static FontFace[] NamedFaces()
    {
        return new[]
        {
            LiberationFonts.SansRegular, LiberationFonts.SansBold, LiberationFonts.SansItalic, LiberationFonts.SansBoldItalic,
            LiberationFonts.SerifRegular, LiberationFonts.SerifBold, LiberationFonts.SerifItalic, LiberationFonts.SerifBoldItalic,
            LiberationFonts.MonoRegular, LiberationFonts.MonoBold, LiberationFonts.MonoItalic, LiberationFonts.MonoBoldItalic,
        };
    }

    /// <summary>
    ///     Validates that the collection holds exactly the twelve faces, in the documented order.
    /// </summary>
    [Fact]
    public void LiberationFonts_Collection_Faces_AreTwelveInDocumentedOrder()
    {
        // Arrange / Act
        var faces = LiberationFonts.Collection.Faces;

        // Assert: twelve faces whose file names follow the documented order
        Assert.Multiple(
            () => Assert.Equal("Liberation Fonts", LiberationFonts.Collection.Name),
            () => Assert.Equal(12, faces.Count),
            () => Assert.Equal(ExpectedFaces.Select(face => face.FileName), faces.Select(face => face.FileName)));
    }

    /// <summary>
    ///     Validates that each named face has the family and style that its name says.
    /// </summary>
    [Fact]
    public void LiberationFonts_NamedFaces_FamilyAndStyleFlags_MatchTheirNames()
    {
        // Arrange
        var faces = NamedFaces();

        // Act / Assert: family, bold, and italic of each face equal the expectation
        Assert.Multiple(ExpectedFaces
            .Select((expected, index) => (Action)(() =>
            {
                var face = faces[index];
                Assert.Equal(expected.Family, face.Family);
                Assert.Equal(expected.Bold, face.IsBold);
                Assert.Equal(expected.Italic, face.IsItalic);
            }))
            .ToArray());
    }

    /// <summary>
    ///     Validates that the file names are the upstream file names and the license identifier is OFL-1.1-RFN.
    /// </summary>
    [Fact]
    public void LiberationFonts_NamedFaces_FileNamesAndLicense_AreUpstreamNames()
    {
        // Arrange
        var faces = NamedFaces();

        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal(ExpectedFaces.Select(face => face.FileName), faces.Select(face => face.FileName)),
            () => Assert.All(faces, face => Assert.Equal("OFL-1.1-RFN", face.License)),
            () => Assert.Equal("Liberation Sans", LiberationFonts.SansFamily),
            () => Assert.Equal("Liberation Serif", LiberationFonts.SerifFamily),
            () => Assert.Equal("Liberation Mono", LiberationFonts.MonoFamily));
    }

    /// <summary>
    ///     Validates that Find returns the named face for every style of every family.
    /// </summary>
    [Fact]
    public void LiberationFonts_Collection_Find_EachStyleOfEachFamily_ReturnsNamedFace()
    {
        // Arrange
        var faces = NamedFaces();

        // Act / Assert: the collection returns the very instance of the static property
        Assert.Multiple(ExpectedFaces
            .Select((expected, index) => (Action)(() =>
                Assert.Same(faces[index], LiberationFonts.Collection.Find(expected.Family, expected.Bold, expected.Italic))))
            .ToArray());
    }

    /// <summary>
    ///     Validates that Find does not find a family that the collection does not have.
    /// </summary>
    [Fact]
    public void LiberationFonts_Collection_Find_OtherFamily_ReturnsNull()
    {
        // Act / Assert
        Assert.Null(LiberationFonts.Collection.Find("Arial", false, false));
    }

    /// <summary>
    ///     Validates that the license text is the SIL Open Font License with the copyright and Reserved Font Names.
    /// </summary>
    [Fact]
    public void LiberationFonts_Collection_LicenseText_ContainsOpenFontLicenseAndReservedNames()
    {
        // Act
        var text = LiberationFonts.Collection.LicenseText;

        // Assert
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", text, StringComparison.Ordinal),
            () => Assert.Contains("Digitized data copyright (c) 2010 Google Corporation", text, StringComparison.Ordinal),
            () => Assert.Contains("Reserved Font Name Liberation", text, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that the provenance names the version and the archive checksum and lists every font file once.
    /// </summary>
    [Fact]
    public void LiberationFonts_Collection_Provenance_ContainsVersionAndEveryFontFile()
    {
        // Act
        var text = LiberationFonts.Collection.Provenance;

        // Assert: version, upstream archive checksum, and one checksum line for each of the twelve files
        Assert.Multiple(
            () => Assert.Contains("2.1.5", text, StringComparison.Ordinal),
            () => Assert.Contains("7191C669BF38899F73A2094ED00F7B800553364F90E2637010A69C0E268F25D0", text, StringComparison.Ordinal),
            () => Assert.All(ExpectedFaces, face => Assert.Single(
                Regex.Matches(text, @"^[0-9a-f]{64}  " + Regex.Escape(face.FileName) + "$", RegexOptions.Multiline))));
    }

    /// <summary>
    ///     Validates that every face resolves to an embedded font resource that is not empty.
    /// </summary>
    [Fact]
    public void LiberationFonts_Faces_Open_EveryFace_ReturnsNonEmptyReadOnlyStream()
    {
        // Act / Assert: open every face; a missing resource would throw InvalidOperationException
        Assert.All(LiberationFonts.Collection.Faces, face =>
        {
            using var stream = face.Open();
            Assert.False(stream.CanWrite);
            Assert.True(stream.Length > 200_000, face.FileName + " is unexpectedly small");
            Assert.Equal(stream.Length, face.Length);
        });
    }

    /// <summary>
    ///     Validates that every named face embeds a font file that maps each printable ASCII character to a glyph.
    /// </summary>
    [Fact]
    public void LiberationFonts_Faces_Coverage_EveryNamedFaceCoversPrintableAscii()
    {
        // Act / Assert: no printable ASCII character is missing from any named face
        Assert.All(NamedFaces(), face =>
        {
            var font = FontTestSupport.Read(face);
            var missing = Enumerable.Range(0x20, 0x7E - 0x20 + 1).Where(codePoint => !font.HasGlyph(codePoint)).ToArray();
            Assert.Empty(missing);

            // Negative control: an emoji is not in Liberation, so the reader must say so
            Assert.False(font.HasGlyph(0x1F600), face.FileName + " unexpectedly maps U+1F600");
        });
    }

    /// <summary>
    ///     Validates that the bytes of every named face hash to the checksum that the provenance records, and that the
    ///     checksum that the face reports is the same value.
    /// </summary>
    [Fact]
    public void LiberationFonts_Faces_Unmodified_EveryNamedFaceMatchesProvenanceChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(LiberationFonts.Collection.Provenance);

        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal(12, recorded.Count),
            () => Assert.All(NamedFaces(), face =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, FontTestSupport.Sha256Hex(face.ReadAllBytes()));
                Assert.Equal(expected, face.Sha256);
            }));
    }

    /// <summary>
    ///     Validates that the embedded license is the upstream <c>LICENSE</c> file byte for byte, and that the provenance
    ///     records its checksum.
    /// </summary>
    [Fact]
    public void LiberationFonts_Collection_LicenseText_IsUpstreamLicenseFile()
    {
        // Act: the bytes of the embedded resource, without any text decoding
        var bytes = FontTestSupport.ReadResourceBytes(typeof(LiberationFonts).Assembly, "DemaConsulting.Fonts.Liberation.License.txt");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(4414, bytes.Length),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(bytes)),
            () => Assert.Contains(UpstreamLicenseSha256, LiberationFonts.Collection.Provenance, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Validates that threads that make the first use of the class at the same moment all see the same, complete
    ///     faces and collection, created once.
    /// </summary>
    [Fact]
    public void LiberationFonts_Collection_FirstAccess_ConcurrentThreadsCreateOnceAndShareInstances()
    {
        // Act: sixteen threads read the collection of a fresh copy of the assembly at the same moment
        var result = FirstAccessProbe.ReadStaticPropertyOnFirstAccess(typeof(LiberationFonts), nameof(LiberationFonts.Collection), 16);
        var collection = Assert.IsAssignableFrom<FontCollection>(result.Values[0]);
        var freshSansBold = (FontFace?)result.FreshType.GetProperty(nameof(LiberationFonts.SansBold), BindingFlags.Public | BindingFlags.Static)?.GetValue(null);

        // Assert: the copy was fresh, every thread got the same collection with the twelve faces in the documented
        // order, and the named property is the face of that collection (the faces were created once)
        Assert.Multiple(
            () => Assert.NotEqual(typeof(LiberationFonts), result.FreshType),
            () => Assert.NotSame(LiberationFonts.Collection, collection),
            () => Assert.All(result.Values, value => Assert.Same(collection, value)),
            () => Assert.Equal(ExpectedFaces.Select(face => face.FileName), collection.Faces.Select(face => face.FileName)),
            () => Assert.Same(collection.Faces[1], freshSansBold));
    }

    /// <summary>
    ///     Validates that concurrent first access to the static members returns the same instances on every thread.
    /// </summary>
    [Fact]
    public async Task LiberationFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread()
    {
        // Act: many tasks read the collection, a face, and the license text at once
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () => (LiberationFonts.Collection, LiberationFonts.SansRegular, LiberationFonts.Collection.LicenseText),
                TestContext.Current.CancellationToken)));

        // Assert: every thread saw the same instances
        Assert.All(results, result =>
        {
            Assert.Same(LiberationFonts.Collection, result.Collection);
            Assert.Same(LiberationFonts.SansRegular, result.SansRegular);
            Assert.Equal(LiberationFonts.Collection.LicenseText, result.LicenseText);
        });
    }
}
