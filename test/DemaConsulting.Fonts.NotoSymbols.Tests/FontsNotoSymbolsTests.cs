using System.Text;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.NotoSymbols.Tests;

/// <summary>
///     System-level tests of the DemaConsulting.Fonts.NotoSymbols package: they use the public API the way a consumer
///     does.
/// </summary>
public class FontsNotoSymbolsTests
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
    ///     The SHA-256 checksum of the upstream <c>OFL.txt</c> file of the Noto Sans Symbols releases (4,383 bytes), as the
    ///     provenance document records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "b118dd41337806a5d4797052c77caf3bd096aed783e5eb21b4d11154351e1ac0";

    /// <summary>
    ///     Validates that the package exposes two Regular faces: Noto Sans Symbols and Noto Sans Symbols 2.
    /// </summary>
    [Fact]
    public void FontsNotoSymbols_SystemIntegration_Collection_ExposesTwoRegularFaces()
    {
        // Arrange / Act
        var faces = NotoSymbolsFonts.Collection.Faces;

        // Assert: two families, each in the Regular style only
        Assert.Multiple(
            () => Assert.Equal(2, faces.Count),
            () => Assert.Equal(
                new[] { "Noto Sans Symbols", "Noto Sans Symbols 2" },
                faces.Select(face => face.Family)),
            () => Assert.All(faces, face => Assert.False(face.IsBold || face.IsItalic)));
    }

    /// <summary>
    ///     Validates that the named faces are the faces of the collection.
    /// </summary>
    [Fact]
    public void FontsNotoSymbols_SystemIntegration_NamedFaces_AreFacesOfTheCollection()
    {
        // Act / Assert: the same two instances, in the same order
        Assert.Equal(
            new[] { NotoSymbolsFonts.Symbols, NotoSymbolsFonts.Symbols2 },
            NotoSymbolsFonts.Collection.Faces);
    }

    /// <summary>
    ///     Validates that Find returns the face of the requested family and exact style.
    /// </summary>
    [Fact]
    public void FontsNotoSymbols_SystemIntegration_Find_ReturnsMatchingFace()
    {
        // Act / Assert: exact style, family case ignored, no face for another family or another style
        Assert.Multiple(
            () => Assert.Same(NotoSymbolsFonts.Symbols, NotoSymbolsFonts.Collection.Find("Noto Sans Symbols", false, false)),
            () => Assert.Same(NotoSymbolsFonts.Symbols2, NotoSymbolsFonts.Collection.Find("noto sans symbols 2", false, false)),
            () => Assert.Same(NotoSymbolsFonts.Symbols2, NotoSymbolsFonts.Collection.Find(NotoSymbolsFonts.Symbols2Family, false, false)),
            () => Assert.Null(NotoSymbolsFonts.Collection.Find("Noto Sans Symbols", true, false)),
            () => Assert.Null(NotoSymbolsFonts.Collection.Find("Noto Sans Math", false, false)));
    }

    /// <summary>
    ///     Validates that opening a face gives a valid TrueType font file: the sfnt version, the required tables, and
    ///     the family and style of the face.
    /// </summary>
    [Fact]
    public void FontsNotoSymbols_SystemIntegration_OpenFace_StreamsTrueTypeFontFile()
    {
        // Act: read every face through the stream of the face and parse the font
        Assert.All(NotoSymbolsFonts.Collection.Faces, face =>
        {
            using var stream = face.Open();
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            var bytes = buffer.ToArray();
            var font = new TrueTypeReader(bytes);

            // Assert: sfnt version 0x00010000 (TrueType outlines), the tables that a TrueType font with outlines must
            // have, and the same family and style (Regular) as the face; the stream holds the whole font file
            Assert.Multiple(
                () => Assert.Equal(new byte[] { 0, 1, 0, 0 }, bytes.Take(4)),
                () => Assert.Equal(face.Length, bytes.Length),
                () => Assert.All(RequiredTables, table => Assert.True(font.HasTable(table), face.FileName + " lacks " + table)),
                () => Assert.True(font.UnitsPerEm > 0),
                () => Assert.Equal(face.Family, font.FamilyName),
                () => Assert.Equal("Regular", font.StyleName));
        });
    }

    /// <summary>
    ///     Validates that the collection has a glyph for each promised symbol, although no single face has all of them.
    /// </summary>
    [Fact]
    public void FontsNotoSymbols_SystemIntegration_Coverage_CollectionCoversCheckMarksWarningAndBallotBoxes()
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
    ///     Validates that the bytes of every face hash to the checksum that the provenance document records.
    /// </summary>
    [Fact]
    public void FontsNotoSymbols_SystemIntegration_Unmodified_EveryFaceMatchesProvenanceChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(NotoSymbolsFonts.Collection.Provenance);

        // Act / Assert: two checksums are recorded, and the bytes of each face hash to the recorded value
        Assert.Multiple(
            () => Assert.Equal(2, recorded.Count),
            () => Assert.All(NotoSymbolsFonts.Collection.Faces, face =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, FontTestSupport.Sha256Hex(face.ReadAllBytes()));
            }));
    }

    /// <summary>
    ///     Validates that the license text is the SIL Open Font License exactly as the upstream project publishes it.
    /// </summary>
    [Fact]
    public void FontsNotoSymbols_SystemIntegration_LicenseText_IsOpenFontLicense()
    {
        // Act
        var text = NotoSymbolsFonts.Collection.LicenseText;

        // Assert: the license header, and the very text of the upstream OFL.txt file (4,383 bytes)
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE", text, StringComparison.Ordinal),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(new UTF8Encoding(false).GetBytes(text))));
    }

    /// <summary>
    ///     Validates that the provenance document names every font file of the package.
    /// </summary>
    [Fact]
    public void FontsNotoSymbols_SystemIntegration_Provenance_ListsEveryFontFile()
    {
        // Arrange
        var provenance = NotoSymbolsFonts.Collection.Provenance;

        // Act / Assert: each face's file name and checksum appear together in one line of the provenance
        Assert.All(NotoSymbolsFonts.Collection.Faces, face =>
            Assert.Contains(face.Sha256 + "  " + face.FileName, provenance, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that threads that make the first use of the package at the same moment all get the same complete
    ///     collection.
    /// </summary>
    [Fact]
    public void FontsNotoSymbols_SystemIntegration_FirstAccess_ConcurrentThreadsSeeSameCollection()
    {
        // Act: sixteen threads read the collection of a fresh copy of the package at the same moment
        var result = FirstAccessProbe.ReadStaticPropertyOnFirstAccess(typeof(NotoSymbolsFonts), nameof(NotoSymbolsFonts.Collection), 16);
        var collection = Assert.IsAssignableFrom<FontCollection>(result.Values[0]);

        // Assert: the copy was fresh (not the already initialized type of this test run), every thread got the same
        // collection, and it is complete
        Assert.Multiple(
            () => Assert.NotEqual(typeof(NotoSymbolsFonts), result.FreshType),
            () => Assert.NotSame(NotoSymbolsFonts.Collection, collection),
            () => Assert.All(result.Values, value => Assert.Same(collection, value)),
            () => Assert.Equal(NotoSymbolsFonts.Collection.Faces.Select(face => face.FileName), collection.Faces.Select(face => face.FileName)));
    }

    /// <summary>
    ///     Validates that many threads can use the package at the same time and see the same results.
    /// </summary>
    [Fact]
    public async Task FontsNotoSymbols_SystemIntegration_ConcurrentAccess_ReturnsConsistentResults()
    {
        // Act: each task finds a face and reads its checksum and the license text
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () => (Face: NotoSymbolsFonts.Collection.Find("Noto Sans Symbols 2", false, false), NotoSymbolsFonts.Symbols2.Sha256, NotoSymbolsFonts.Collection.LicenseText),
                TestContext.Current.CancellationToken)));

        // Assert
        Assert.All(results, result =>
        {
            Assert.Same(NotoSymbolsFonts.Symbols2, result.Face);
            Assert.Equal(results[0].Sha256, result.Sha256);
            Assert.Equal(results[0].LicenseText, result.LicenseText);
        });
    }
}
