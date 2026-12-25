using System.Reflection;
using System.Text.RegularExpressions;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Montserrat.Tests;

/// <summary>
///     Unit tests for <see cref="MontserratFonts"/>.
/// </summary>
public class MontserratFontsTests
{
    /// <summary>
    ///     The SHA-256 checksum of the <c>OFL.txt</c> license file of the Montserrat project (4,392 bytes), as the
    ///     provenance document records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "41f82bb4d24b304f30f7136bc47abdd083782e4265c984160f5649d1e78ea49c";

    /// <summary>
    ///     The commit of the upstream tag <c>v7.222</c> that the fonts come from, as the provenance document records it.
    /// </summary>
    private const string TagCommit = "5dae7a4ef9c0bf9fe48dc54fd1076eefaa0a8c7e";

    /// <summary>
    ///     The copyright line of the license text and of the name table of every font.
    /// </summary>
    private const string CopyrightLine = "Copyright 2011 The Montserrat Project Authors (https://github.com/JulietaUla/Montserrat)";

    /// <summary>
    ///     The faces in the documented order of the collection, with their documented file name, weight, italic flag,
    ///     and the style name (name ID 17, or name ID 2 when the font has no name ID 17) in the font.
    /// </summary>
    private static readonly (Func<FontFace> Face, string FileName, int Weight, bool Italic, string StyleName)[] Expected =
    {
        (() => MontserratFonts.Light, "Montserrat-Light.ttf", 300, false, "Light"),
        (() => MontserratFonts.Regular, "Montserrat-Regular.ttf", 400, false, "Regular"),
        (() => MontserratFonts.Bold, "Montserrat-Bold.ttf", 700, false, "Bold"),
        (() => MontserratFonts.ExtraBold, "Montserrat-ExtraBold.ttf", 800, false, "ExtraBold"),
        (() => MontserratFonts.Italic, "Montserrat-Italic.ttf", 400, true, "Italic"),
        (() => MontserratFonts.BoldItalic, "Montserrat-BoldItalic.ttf", 700, true, "Bold Italic"),
    };

    /// <summary>
    ///     The tables that only a variable font has; a static font must not have them.
    /// </summary>
    private static readonly string[] VariationTables = { "fvar", "gvar", "avar", "HVAR" };

    /// <summary>
    ///     Validates that the collection holds exactly the six faces, in the documented order.
    /// </summary>
    [Fact]
    public void MontserratFonts_Collection_Faces_AreTheSixFacesInOrder()
    {
        // Arrange / Act
        var faces = MontserratFonts.Collection.Faces;

        // Assert: six faces, the same instances as the named properties, in the order Light, Regular, Bold, ExtraBold,
        // Italic, Bold Italic
        Assert.Multiple(
            () => Assert.Equal("Montserrat Fonts", MontserratFonts.Collection.Name),
            () => Assert.Equal(6, faces.Count),
            () => Assert.Equal(Expected.Select(item => item.FileName), faces.Select(face => face.FileName)),
            () => Assert.Equal(Expected.Select(item => item.Face()), faces));
    }

    /// <summary>
    ///     Validates that each named face has the family, the weight, and the style that its name says.
    /// </summary>
    [Fact]
    public void MontserratFonts_NamedFaces_FamilyWeightAndStyle_MatchTheirNames()
    {
        // Act / Assert: the family, the weight, and the flags derived from them
        Assert.All(Expected, item =>
        {
            var face = item.Face();
            Assert.Multiple(
                () => Assert.Equal("Montserrat", face.Family),
                () => Assert.Equal(item.Weight, face.Weight),
                () => Assert.Equal(item.Weight >= 600, face.IsBold),
                () => Assert.Equal(item.Italic, face.IsItalic));
        });
    }

    /// <summary>
    ///     Validates that the file names are the documented file names and the license identifier is OFL-1.1-no-RFN.
    /// </summary>
    [Fact]
    public void MontserratFonts_NamedFaces_FileNameAndLicense_AreDocumentedValues()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal("Montserrat", MontserratFonts.Family),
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
    public void MontserratFonts_Collection_FindWeight_Family_ReturnsEachNamedFace()
    {
        // Act / Assert: the collection returns the very instance of the static property
        Assert.All(Expected, item =>
        {
            Assert.Same(item.Face(), MontserratFonts.Collection.Find(MontserratFonts.Family, item.Weight, item.Italic));
            Assert.Same(item.Face(), MontserratFonts.Collection.Find("montserrat", item.Weight, item.Italic));
        });
    }

    /// <summary>
    ///     Validates that Find by the bold and italic flags returns Bold and Regular, not ExtraBold and Light, because
    ///     700 and 400 are the weights of the flags.
    /// </summary>
    [Fact]
    public void MontserratFonts_Collection_FindFlags_Family_ReturnsBoldAndRegularNotExtremes()
    {
        // Act / Assert: ExtraBold also has the bold flag and Light the regular flag, but the flags select the faces
        // nearest to 700 and 400
        Assert.Multiple(
            () => Assert.Same(MontserratFonts.Regular, MontserratFonts.Collection.Find(MontserratFonts.Family, false, false)),
            () => Assert.Same(MontserratFonts.Bold, MontserratFonts.Collection.Find(MontserratFonts.Family, true, false)),
            () => Assert.Same(MontserratFonts.Italic, MontserratFonts.Collection.Find(MontserratFonts.Family, false, true)),
            () => Assert.Same(MontserratFonts.BoldItalic, MontserratFonts.Collection.Find(MontserratFonts.Family, true, true)),
            () => Assert.True(MontserratFonts.ExtraBold.IsBold),
            () => Assert.False(MontserratFonts.Light.IsBold));
    }

    /// <summary>
    ///     Validates that Find does not find another family or a weight that the collection does not have.
    /// </summary>
    [Fact]
    public void MontserratFonts_Collection_Find_OtherFamilyOrWeight_ReturnsNull()
    {
        // Act / Assert: no substitution of the nearest weight, and no Italic Light or ExtraBold
        Assert.Multiple(
            () => Assert.Null(MontserratFonts.Collection.Find("Arial", 400, false)),
            () => Assert.Null(MontserratFonts.Collection.Find("Arial", false, false)),
            () => Assert.All(new[] { 100, 200, 500, 600, 900 }, weight =>
            {
                Assert.Null(MontserratFonts.Collection.Find(MontserratFonts.Family, weight, false));
                Assert.Null(MontserratFonts.Collection.Find(MontserratFonts.Family, weight, true));
            }),
            () => Assert.Null(MontserratFonts.Collection.Find(MontserratFonts.Family, 300, true)),
            () => Assert.Null(MontserratFonts.Collection.Find(MontserratFonts.Family, 800, true)));
    }

    /// <summary>
    ///     Validates that the nearest-weight lookup over the faces of the collection gives the face that the CSS rules
    ///     choose for a weight that the family does not have.
    /// </summary>
    [Fact]
    public void MontserratFonts_Faces_NearestWeight_FollowsTheCssRules()
    {
        // Arrange: a weight and an italic request, and the file name of the face that the CSS Fonts matching chooses
        (int Weight, bool Italic, string FileName)[] cases =
        {
            (100, false, "Montserrat-Light.ttf"),
            (200, false, "Montserrat-Light.ttf"),
            (300, false, "Montserrat-Light.ttf"),
            (400, false, "Montserrat-Regular.ttf"),
            (500, false, "Montserrat-Regular.ttf"),
            (600, false, "Montserrat-Bold.ttf"),
            (700, false, "Montserrat-Bold.ttf"),
            (800, false, "Montserrat-ExtraBold.ttf"),
            (900, false, "Montserrat-ExtraBold.ttf"),
            (1000, false, "Montserrat-ExtraBold.ttf"),
            (300, true, "Montserrat-Italic.ttf"),
            (500, true, "Montserrat-Italic.ttf"),
            (600, true, "Montserrat-BoldItalic.ttf"),
            (900, true, "Montserrat-BoldItalic.ttf"),
        };

        // Act / Assert
        Assert.All(cases, item =>
            Assert.Equal(
                item.FileName,
                SystemFontCatalog.FindInFamily(MontserratFonts.Collection.Faces, MontserratFonts.Family, item.Weight, item.Italic)?.FileName));
    }

    /// <summary>
    ///     Validates that every face embeds a font file that maps each printable ASCII character to a glyph.
    /// </summary>
    [Fact]
    public void MontserratFonts_Faces_Coverage_EveryFaceCoversPrintableAscii()
    {
        // Act / Assert: nothing is missing; as a negative control, an emoji is not in the font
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
    ///     Validates that every face maps all of Latin-1 Supplement and Latin Extended-A, the Vietnamese alphabet, and the
    ///     basic Cyrillic letters, as the documentation says, and maps no Greek letter and no Arabic.
    /// </summary>
    [Fact]
    public void MontserratFonts_Faces_Coverage_EveryFaceCoversLatinVietnameseAndCyrillic()
    {
        // Arrange: the code points that the documentation promises, and some that it says are missing
        var promised = Enumerable.Range(0xA0, 0xFF - 0xA0 + 1)                 // Latin-1 Supplement
            .Concat(Enumerable.Range(0x100, 0x17F - 0x100 + 1))                // Latin Extended-A
            .Concat(Enumerable.Range(0x400, 0x45F - 0x400 + 1))                // Cyrillic: Russian, Ukrainian, Serbian, ...
            .Concat(Enumerable.Range(0x1EA0, 0x1EF9 - 0x1EA0 + 1))             // Latin Extended Additional: Vietnamese
            .Concat(new[] { 0x1A0, 0x1A1, 0x1AF, 0x1B0, 0x20AC, 0x20BD })      // Vietnamese horns, euro, ruble
            .ToArray();
        var missing = new[] { 0x3B1, 0x3B2, 0x391, 0x627, 0x5D0, 0x4E2D };    // alpha, beta, Alpha, Arabic alef, Hebrew alef, CJK

        // Act / Assert
        Assert.All(MontserratFonts.Collection.Faces, face =>
        {
            var font = FontTestSupport.Read(face);
            var notCovered = promised.Where(codePoint => !font.HasGlyph(codePoint)).ToArray();
            var unexpected = missing.Where(font.HasGlyph).ToArray();
            Assert.Multiple(
                () => Assert.Empty(notCovered),
                () => Assert.Empty(unexpected),
                () => Assert.All(promised.Take(40), codePoint => Assert.True(face.Covers(codePoint))),
                () => Assert.False(face.Covers(0x3B1)));
        });
    }

    /// <summary>
    ///     Validates that the bytes of each face hash to the checksum that the provenance records, and that the
    ///     checksum that the face reports is the same value.
    /// </summary>
    [Fact]
    public void MontserratFonts_Faces_Checksum_EveryFaceMatchesProvenanceChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(MontserratFonts.Collection.Provenance);

        // Act / Assert: one checksum per face, and no other
        Assert.Multiple(
            () => Assert.Equal(6, recorded.Count),
            () => Assert.All(MontserratFonts.Collection.Faces, face =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, FontTestSupport.Sha256Hex(face.ReadAllBytes()));
                Assert.Equal(expected, face.Sha256);
            }));
    }

    /// <summary>
    ///     Validates that every font file is static, as the upstream tag publishes it: it has none of the tables of a
    ///     variable font, and its weight class, style bits, family, and style are those of the named face.
    /// </summary>
    [Fact]
    public void MontserratFonts_Faces_Static_EveryFaceHasNoVariationTables()
    {
        // Act / Assert: Light and ExtraBold name the family "Montserrat" in the typographic family (name ID 16), and
        // the others in name ID 1
        Assert.All(Expected, item =>
        {
            var font = FontTestSupport.Read(item.Face());
            Assert.Multiple(
                () => Assert.All(VariationTables, table => Assert.False(font.HasTable(table), item.FileName + " has " + table)),
                () => Assert.Equal(item.Weight, font.WeightClass),
                () => Assert.Equal(item.Weight == 700, font.HeadBold), // ExtraBold sets only the weight class, not the bold bit
                () => Assert.Equal(item.Italic, font.HeadItalic),
                () => Assert.Equal("Montserrat", font.GetName(16) ?? font.FamilyName),
                () => Assert.Equal(item.StyleName, font.GetName(17) ?? font.StyleName));
        });
    }

    /// <summary>
    ///     Validates that the provenance discloses that the files are the unmodified static files of the upstream tag,
    ///     with the project, the tag, the commit, and the source of every file.
    /// </summary>
    [Fact]
    public void MontserratFonts_Collection_Provenance_DisclosesUpstreamOrigin()
    {
        // Act
        var text = MontserratFonts.Collection.Provenance;

        // Assert: the project, the tag and its commit, the unmodified statement, and the source folder of the files
        Assert.Multiple(
            () => Assert.Contains("https://github.com/JulietaUla/Montserrat", text, StringComparison.Ordinal),
            () => Assert.Contains("`v7.222`", text, StringComparison.Ordinal),
            () => Assert.Contains(TagCommit, text, StringComparison.Ordinal),
            () => Assert.Contains("fonts/ttf", text, StringComparison.Ordinal),
            () => Assert.Contains("unmodified", text, StringComparison.OrdinalIgnoreCase),
            () => Assert.All(Expected, item => Assert.Contains("`" + item.FileName + "`", text, StringComparison.Ordinal)));
    }

    /// <summary>
    ///     Validates that the license text is the SIL Open Font License with the Montserrat Project copyright notice.
    /// </summary>
    [Fact]
    public void MontserratFonts_Collection_LicenseText_ContainsOpenFontLicenseAndCopyright()
    {
        // Act
        var text = MontserratFonts.Collection.LicenseText;

        // Assert
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", text, StringComparison.Ordinal),
            () => Assert.Contains(CopyrightLine, text, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that every font carries the copyright line of the license text in its name table, so that the
    ///     license text applies to the files.
    /// </summary>
    [Fact]
    public void MontserratFonts_Faces_Copyright_MatchesTheLicenseTextCopyrightLine()
    {
        // Act / Assert: the copyright of the name table (name ID 0) is the line of the license text
        Assert.Contains(CopyrightLine, MontserratFonts.Collection.LicenseText, StringComparison.Ordinal);
        Assert.All(MontserratFonts.Collection.Faces, face =>
            Assert.Equal(CopyrightLine, FontTestSupport.Read(face).GetName(0)));
    }

    /// <summary>
    ///     Validates that the embedded license is the <c>OFL.txt</c> file of the project byte for byte, and that the
    ///     provenance records its checksum.
    /// </summary>
    [Fact]
    public void MontserratFonts_Collection_LicenseText_IsUpstreamLicenseFile()
    {
        // Act: the bytes of the embedded resource, without any text decoding
        var bytes = FontTestSupport.ReadResourceBytes(typeof(MontserratFonts).Assembly, "DemaConsulting.Fonts.Montserrat.License.txt");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(4392, bytes.Length),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(bytes)),
            () => Assert.Contains(UpstreamLicenseSha256, MontserratFonts.Collection.Provenance, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Validates that the provenance names the version and the project and lists every font file once.
    /// </summary>
    [Fact]
    public void MontserratFonts_Collection_Provenance_ContainsVersionAndEveryFontFile()
    {
        // Act
        var text = MontserratFonts.Collection.Provenance;

        // Assert: the version, the project, and one checksum line for each file
        Assert.Multiple(
            () => Assert.Contains("7.222", text, StringComparison.Ordinal),
            () => Assert.Contains("https://github.com/JulietaUla/Montserrat", text, StringComparison.Ordinal),
            () => Assert.All(Expected, item =>
                Assert.Single(Regex.Matches(text, @"^[0-9a-f]{64}  " + Regex.Escape(item.FileName) + "$", RegexOptions.Multiline))));
    }

    /// <summary>
    ///     Validates that every face resolves to an embedded font resource that is not empty.
    /// </summary>
    [Fact]
    public void MontserratFonts_Faces_Open_EveryFace_ReturnsNonEmptyReadOnlyStream()
    {
        // Act / Assert: open each face; a missing resource would throw InvalidOperationException
        Assert.All(MontserratFonts.Collection.Faces, face =>
        {
            using var stream = face.Open();
            Assert.False(stream.CanWrite);
            Assert.True(stream.Length > 200_000, face.FileName + " is unexpectedly small");
            Assert.Equal(stream.Length, face.Length);
        });
    }

    /// <summary>
    ///     Validates that threads that make the first use of the class at the same moment all see the same, complete
    ///     faces and collection.
    /// </summary>
    [Fact]
    public void MontserratFonts_Collection_FirstAccess_ConcurrentThreadsShareInstances()
    {
        // Act: sixteen threads read the collection of a fresh copy of the assembly at the same moment
        var result = FirstAccessProbe.ReadStaticPropertyOnFirstAccess(typeof(MontserratFonts), nameof(MontserratFonts.Collection), 16);
        var collection = Assert.IsAssignableFrom<FontCollection>(result.Values[0]);
        FontFace? FreshProperty(string name) =>
            (FontFace?)result.FreshType.GetProperty(name, BindingFlags.Public | BindingFlags.Static)?.GetValue(null);

        // Assert: the copy was fresh, every thread got the same collection with the six faces, and each named
        // property is the face of that collection
        Assert.Multiple(
            () => Assert.NotEqual(typeof(MontserratFonts), result.FreshType),
            () => Assert.NotSame(MontserratFonts.Collection, collection),
            () => Assert.All(result.Values, value => Assert.Same(collection, value)),
            () => Assert.Equal(Expected.Select(item => item.FileName), collection.Faces.Select(face => face.FileName)),
            () => Assert.Same(collection.Faces[0], FreshProperty(nameof(MontserratFonts.Light))),
            () => Assert.Same(collection.Faces[1], FreshProperty(nameof(MontserratFonts.Regular))),
            () => Assert.Same(collection.Faces[2], FreshProperty(nameof(MontserratFonts.Bold))),
            () => Assert.Same(collection.Faces[3], FreshProperty(nameof(MontserratFonts.ExtraBold))),
            () => Assert.Same(collection.Faces[4], FreshProperty(nameof(MontserratFonts.Italic))),
            () => Assert.Same(collection.Faces[5], FreshProperty(nameof(MontserratFonts.BoldItalic))));
    }

    /// <summary>
    ///     Validates that concurrent first access to the static members returns the same instances on every thread.
    /// </summary>
    [Fact]
    public async Task MontserratFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread()
    {
        // Act: many tasks read the collection, the faces, and the license text at once
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () => (MontserratFonts.Collection, MontserratFonts.Light, MontserratFonts.ExtraBold, MontserratFonts.Collection.LicenseText),
                TestContext.Current.CancellationToken)));

        // Assert: every thread saw the same instances
        Assert.All(results, result =>
        {
            Assert.Same(MontserratFonts.Collection, result.Collection);
            Assert.Same(MontserratFonts.Light, result.Light);
            Assert.Same(MontserratFonts.ExtraBold, result.ExtraBold);
            Assert.Equal(MontserratFonts.Collection.LicenseText, result.LicenseText);
        });
    }
}
