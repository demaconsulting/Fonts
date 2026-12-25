using System.Text;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Montserrat.Tests;

/// <summary>
///     System-level tests of the DemaConsulting.Fonts.Montserrat package: they use the public API the way a consumer
///     does.
/// </summary>
public class FontsMontserratTests
{
    /// <summary>
    ///     The tables that every TrueType font with outlines must have.
    /// </summary>
    private static readonly string[] RequiredTables = { "cmap", "glyf", "head", "hhea", "hmtx", "loca", "maxp", "name", "OS/2" };

    /// <summary>
    ///     The tables that only a variable font has; a static font must not have them.
    /// </summary>
    private static readonly string[] VariationTables = { "fvar", "gvar", "avar", "HVAR" };

    /// <summary>
    ///     The SHA-256 checksum of the <c>OFL.txt</c> license file of the Montserrat project (4,392 bytes), as the
    ///     provenance document records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "41f82bb4d24b304f30f7136bc47abdd083782e4265c984160f5649d1e78ea49c";

    /// <summary>
    ///     Validates that the package exposes the six faces of Montserrat: Light, Regular, Bold, ExtraBold, Italic, and
    ///     Bold Italic.
    /// </summary>
    [Fact]
    public void FontsMontserrat_SystemIntegration_Collection_ExposesSixFaces()
    {
        // Arrange / Act
        var faces = MontserratFonts.Collection.Faces;

        // Assert: one family, in the order Light, Regular, Bold, ExtraBold, Italic, Bold Italic, with the weights
        // 300, 400, 700, 800, 400, 700
        Assert.Multiple(
            () => Assert.Equal(6, faces.Count),
            () => Assert.All(faces, face => Assert.Equal("Montserrat", face.Family)),
            () => Assert.Equal(new[] { 300, 400, 700, 800, 400, 700 }, faces.Select(face => face.Weight)),
            () => Assert.Equal(new[] { false, false, false, false, true, true }, faces.Select(face => face.IsItalic)),
            () => Assert.Equal(new[] { false, false, true, true, false, true }, faces.Select(face => face.IsBold)));
    }

    /// <summary>
    ///     Validates that each named face is the face of the collection.
    /// </summary>
    [Fact]
    public void FontsMontserrat_SystemIntegration_NamedFaces_AreFacesOfTheCollection()
    {
        // Act / Assert: the same instances, in the documented order
        Assert.Equal(
            new[]
            {
                MontserratFonts.Light, MontserratFonts.Regular, MontserratFonts.Bold, MontserratFonts.ExtraBold,
                MontserratFonts.Italic, MontserratFonts.BoldItalic,
            },
            MontserratFonts.Collection.Faces);
    }

    /// <summary>
    ///     Validates that Find by family, weight, and style returns the face of that weight and style, including the
    ///     Light and ExtraBold faces that the bold flag alone cannot select.
    /// </summary>
    [Fact]
    public void FontsMontserrat_SystemIntegration_FindWeight_ReturnsMatchingFace()
    {
        // Act / Assert: exact weight and style, family case ignored, and no face for another family or weight
        Assert.Multiple(
            () => Assert.Same(MontserratFonts.Light, MontserratFonts.Collection.Find("Montserrat", 300, false)),
            () => Assert.Same(MontserratFonts.Regular, MontserratFonts.Collection.Find("Montserrat", 400, false)),
            () => Assert.Same(MontserratFonts.Bold, MontserratFonts.Collection.Find("Montserrat", 700, false)),
            () => Assert.Same(MontserratFonts.ExtraBold, MontserratFonts.Collection.Find("montserrat", 800, false)),
            () => Assert.Same(MontserratFonts.Italic, MontserratFonts.Collection.Find("Montserrat", 400, true)),
            () => Assert.Same(MontserratFonts.BoldItalic, MontserratFonts.Collection.Find("Montserrat", 700, true)),
            () => Assert.Null(MontserratFonts.Collection.Find("Montserrat", 600, false)),
            () => Assert.Null(MontserratFonts.Collection.Find("Montserrat", 900, true)),
            () => Assert.Null(MontserratFonts.Collection.Find("Noto Sans", 400, false)));
    }

    /// <summary>
    ///     Validates that Find by the bold and italic flags returns the face of that style: Bold and Regular, not
    ///     ExtraBold and Light.
    /// </summary>
    [Fact]
    public void FontsMontserrat_SystemIntegration_Find_ReturnsMatchingFace()
    {
        // Act / Assert: each flag combination, family case ignored, no face for another family
        Assert.Multiple(
            () => Assert.Same(MontserratFonts.Regular, MontserratFonts.Collection.Find("Montserrat", false, false)),
            () => Assert.Same(MontserratFonts.Regular, MontserratFonts.Collection.Find("montserrat", false, false)),
            () => Assert.Same(MontserratFonts.Bold, MontserratFonts.Collection.Find("Montserrat", true, false)),
            () => Assert.Same(MontserratFonts.Italic, MontserratFonts.Collection.Find("Montserrat", false, true)),
            () => Assert.Same(MontserratFonts.BoldItalic, MontserratFonts.Collection.Find("Montserrat", true, true)),
            () => Assert.Null(MontserratFonts.Collection.Find("Noto Sans", false, false)));
    }

    /// <summary>
    ///     Validates that a font resolver over the package resolves the family by weight and style: each exact weight
    ///     gives its face, and any other weight gives the nearest face.
    /// </summary>
    [Fact]
    public void FontsMontserrat_SystemIntegration_Resolver_ResolvesFamilyByWeightAndStyle()
    {
        // Arrange: the package as the bundled chain of a resolver
        var resolver = new FontResolver(new FontFallbackChain(new[] { MontserratFonts.Collection }));

        // Act / Assert: the exact weights, the nearest weights (600 gives Bold, 500 gives Regular, 900 gives ExtraBold,
        // 200 gives Light), the styles, and the bold flag overload
        (string List, int Weight, bool Italic, FontFace Expected)[] cases =
        {
            ("Montserrat", 300, false, MontserratFonts.Light),
            ("Montserrat", 400, false, MontserratFonts.Regular),
            ("Montserrat", 700, false, MontserratFonts.Bold),
            ("Montserrat", 800, false, MontserratFonts.ExtraBold),
            ("Montserrat", 400, true, MontserratFonts.Italic),
            ("Montserrat", 700, true, MontserratFonts.BoldItalic),
            ("Montserrat", 600, false, MontserratFonts.Bold),
            ("Montserrat", 500, false, MontserratFonts.Regular),
            ("Montserrat", 900, false, MontserratFonts.ExtraBold),
            ("Montserrat", 200, false, MontserratFonts.Light),
            ("MONTSERRAT, sans-serif", 800, false, MontserratFonts.ExtraBold),
        };
        Assert.All(cases, item =>
        {
            var resolved = resolver.Resolve(item.List, item.Weight, item.Italic, out var failure);
            Assert.Multiple(
                () => Assert.Null(failure),
                () => Assert.Same(item.Expected, resolved.Face),
                () => Assert.Equal(item.Expected.Weight, resolved.Weight),
                () => Assert.Equal("Montserrat", resolved.Family));
        });
        Assert.Multiple(
            () => Assert.Same(MontserratFonts.Bold, resolver.Resolve("Montserrat", true, false, out _).Face),
            () => Assert.Same(MontserratFonts.Regular, resolver.Resolve("Montserrat", false, false, out _).Face));
    }

    /// <summary>
    ///     Validates that the default face of a chain over the package follows the requested weight.
    /// </summary>
    [Fact]
    public void FontsMontserrat_SystemIntegration_FallbackChain_FindDefaultFollowsWeight()
    {
        // Arrange
        var chain = new FontFallbackChain(new[] { MontserratFonts.Collection });

        // Act / Assert: the sans-serif default of the chain is the face of the nearest weight
        Assert.Multiple(
            () => Assert.Same(MontserratFonts.Light, chain.FindDefault(false, false, 300, false)),
            () => Assert.Same(MontserratFonts.ExtraBold, chain.FindDefault(false, false, 800, false)),
            () => Assert.Same(MontserratFonts.BoldItalic, chain.FindDefault(false, false, 800, true)));
    }

    /// <summary>
    ///     Validates that opening each face gives a valid TrueType font file: the sfnt version, the required tables,
    ///     and the family and style of the face.
    /// </summary>
    [Fact]
    public void FontsMontserrat_SystemIntegration_OpenFace_StreamsTrueTypeFontFile()
    {
        // Act: read every face through the stream of the face and parse the font
        Assert.All(MontserratFonts.Collection.Faces, face =>
        {
            using var stream = face.Open();
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            var bytes = buffer.ToArray();
            var font = new TrueTypeReader(bytes);

            // Assert: sfnt version 0x00010000 (TrueType outlines), the tables that a TrueType font with outlines must
            // have, and the same family and weight as the face (Light and ExtraBold name the family in name ID 16);
            // the stream holds the whole font file
            Assert.Multiple(
                () => Assert.Equal(new byte[] { 0, 1, 0, 0 }, bytes.Take(4)),
                () => Assert.Equal(face.Length, bytes.Length),
                () => Assert.All(RequiredTables, table => Assert.True(font.HasTable(table), face.FileName + " lacks " + table)),
                () => Assert.True(font.UnitsPerEm > 0),
                () => Assert.Equal(face.Family, font.GetName(16) ?? font.FamilyName),
                () => Assert.Equal(face.Weight, font.WeightClass),
                () => Assert.Equal(face.IsItalic, font.HeadItalic));
        });
    }

    /// <summary>
    ///     Validates that every face has a glyph for each printable ASCII character.
    /// </summary>
    [Fact]
    public void FontsMontserrat_SystemIntegration_Coverage_EveryFaceCoversPrintableAscii()
    {
        // Act / Assert: no printable ASCII character is missing from any face
        Assert.All(MontserratFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            var missing = Enumerable.Range(0x20, 0x7E - 0x20 + 1).Where(codePoint => !font.HasGlyph(codePoint)).ToArray();
            Assert.Empty(missing);

            // Negative control: an emoji is not in Montserrat, so the reader must say so
            Assert.False(font.HasGlyph(0x1F600), face.FileName + " unexpectedly maps U+1F600");
        });
    }

    /// <summary>
    ///     Validates that every face covers Latin-1 Supplement, Latin Extended-A, the Vietnamese alphabet, and the basic
    ///     Cyrillic letters, which the package promises, and that no face has Greek letters.
    /// </summary>
    [Fact]
    public void FontsMontserrat_SystemIntegration_Coverage_EveryFaceCoversLatinVietnameseAndCyrillic()
    {
        // Arrange: the promised characters (through the public Covers query of the face) and the Greek letters
        var promised = Enumerable.Range(0xA0, 0xFF - 0xA0 + 1)                 // Latin-1 Supplement
            .Concat(Enumerable.Range(0x100, 0x17F - 0x100 + 1))                // Latin Extended-A
            .Concat(Enumerable.Range(0x400, 0x45F - 0x400 + 1))                // basic Cyrillic letters
            .Concat(Enumerable.Range(0x1EA0, 0x1EF9 - 0x1EA0 + 1))             // Vietnamese tone marks
            .Concat(new[] { 0x1A0, 0x1A1, 0x1AF, 0x1B0 })                      // Vietnamese horn letters
            .ToArray();
        var greek = Enumerable.Range(0x391, 0x3A9 - 0x391 + 1).Concat(Enumerable.Range(0x3B1, 0x3C9 - 0x3B1 + 1))
            .Where(c => c != 0x3A2 && c != 0x394 && c != 0x3A9 && c != 0x3BC && c != 0x3C0)  // the four letters that are mapped as symbols
            .ToArray();

        // Act / Assert: every promised character is covered, and no Greek letter is
        Assert.All(MontserratFonts.Collection.Faces, face =>
        {
            var notCovered = promised.Where(codePoint => !face.Covers(codePoint)).ToArray();
            var unexpected = greek.Where(face.Covers).ToArray();
            Assert.Multiple(
                () => Assert.Empty(notCovered),
                () => Assert.Empty(unexpected));
        });
    }
    /// <summary>
    ///     Validates that the bytes of every face hash to the checksum that the provenance document records.
    /// </summary>
    [Fact]
    public void FontsMontserrat_SystemIntegration_Checksum_EveryFaceMatchesProvenanceChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(MontserratFonts.Collection.Provenance);

        // Act / Assert: one checksum per face is recorded, and the bytes of each face hash to the recorded value
        Assert.Multiple(
            () => Assert.Equal(6, recorded.Count),
            () => Assert.All(MontserratFonts.Collection.Faces, face =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, FontTestSupport.Sha256Hex(face.ReadAllBytes()));
            }));
    }

    /// <summary>
    ///     Validates that the font files of the package are static: none has a table of a variable font, and the weight
    ///     classes are the 300, 400, 700, 800, 400, and 700 of the six faces.
    /// </summary>
    [Fact]
    public void FontsMontserrat_SystemIntegration_Static_EveryFaceHasNoVariationTables()
    {
        // Act / Assert: no variation table in the font of any face, and the weight class of the face
        Assert.All(MontserratFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            Assert.Multiple(
                () => Assert.All(VariationTables, table => Assert.False(font.HasTable(table), face.FileName + " has " + table)),
                () => Assert.Equal(face.Weight, font.WeightClass));
        });
    }

    /// <summary>
    ///     Validates that the provenance document discloses that the files are the unmodified static files of the
    ///     upstream tag, with the tag, its commit, and the source of every file.
    /// </summary>
    [Fact]
    public void FontsMontserrat_SystemIntegration_Origin_ProvenanceDisclosesUpstreamFiles()
    {
        // Act
        var text = MontserratFonts.Collection.Provenance;

        // Assert: the tag, the commit, the unmodified statement, and the file names
        Assert.Multiple(
            () => Assert.Contains("v7.222", text, StringComparison.Ordinal),
            () => Assert.Contains("5dae7a4ef9c0bf9fe48dc54fd1076eefaa0a8c7e", text, StringComparison.Ordinal),
            () => Assert.Contains("https://raw.githubusercontent.com/JulietaUla/Montserrat/v7.222/fonts/ttf/", text, StringComparison.Ordinal),
            () => Assert.Contains("unmodified", text, StringComparison.OrdinalIgnoreCase),
            () => Assert.All(MontserratFonts.Collection.Faces, face =>
                Assert.Contains("`" + face.FileName + "`", text, StringComparison.Ordinal)));
    }

    /// <summary>
    ///     Validates that the license text is the SIL Open Font License exactly as the upstream project publishes it.
    /// </summary>
    [Fact]
    public void FontsMontserrat_SystemIntegration_LicenseText_IsOpenFontLicense()
    {
        // Act
        var text = MontserratFonts.Collection.LicenseText;

        // Assert: the license header, and the very text of the upstream OFL.txt file (4,392 bytes)
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE", text, StringComparison.Ordinal),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(new UTF8Encoding(false).GetBytes(text))));
    }

    /// <summary>
    ///     Validates that the provenance document names the source and the version and every font file of the package.
    /// </summary>
    [Fact]
    public void FontsMontserrat_SystemIntegration_Provenance_ListsEveryFontFile()
    {
        // Arrange
        var provenance = MontserratFonts.Collection.Provenance;

        // Act / Assert: the source and the version, and each face's file name and checksum together in one line
        Assert.Multiple(
            () => Assert.Contains("https://github.com/JulietaUla/Montserrat", provenance, StringComparison.Ordinal),
            () => Assert.Contains("7.222", provenance, StringComparison.Ordinal),
            () => Assert.All(MontserratFonts.Collection.Faces, face =>
                Assert.Contains(face.Sha256 + "  " + face.FileName, provenance, StringComparison.Ordinal)));
    }

    /// <summary>
    ///     Validates that threads that make the first use of the package at the same moment all get the same complete
    ///     collection.
    /// </summary>
    [Fact]
    public void FontsMontserrat_SystemIntegration_FirstAccess_ConcurrentThreadsSeeSameCollection()
    {
        // Act: sixteen threads read the collection of a fresh copy of the package at the same moment
        var result = FirstAccessProbe.ReadStaticPropertyOnFirstAccess(typeof(MontserratFonts), nameof(MontserratFonts.Collection), 16);
        var collection = Assert.IsAssignableFrom<FontCollection>(result.Values[0]);

        // Assert: the copy was fresh (not the already initialized type of this test run), every thread got the same
        // collection, and it is complete
        Assert.Multiple(
            () => Assert.NotEqual(typeof(MontserratFonts), result.FreshType),
            () => Assert.NotSame(MontserratFonts.Collection, collection),
            () => Assert.All(result.Values, value => Assert.Same(collection, value)),
            () => Assert.Equal(MontserratFonts.Collection.Faces.Select(face => face.FileName), collection.Faces.Select(face => face.FileName)));
    }

    /// <summary>
    ///     Validates that many threads can use the package at the same time and see the same results.
    /// </summary>
    [Fact]
    public async Task FontsMontserrat_SystemIntegration_ConcurrentAccess_ReturnsConsistentResults()
    {
        // Act: each task finds a face and reads its checksum and the license text
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () => (Face: MontserratFonts.Collection.Find("Montserrat", 800, false), MontserratFonts.ExtraBold.Sha256, MontserratFonts.Collection.LicenseText),
                TestContext.Current.CancellationToken)));

        // Assert
        Assert.All(results, result =>
        {
            Assert.Same(MontserratFonts.ExtraBold, result.Face);
            Assert.Equal(results[0].Sha256, result.Sha256);
            Assert.Equal(results[0].LicenseText, result.LicenseText);
        });
    }
}
