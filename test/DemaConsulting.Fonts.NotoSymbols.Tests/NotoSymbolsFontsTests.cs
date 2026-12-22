using System.Reflection;
using System.Text.RegularExpressions;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.NotoSymbols.Tests;

/// <summary>
///     Unit tests for <see cref="NotoSymbolsFonts"/>.
/// </summary>
public class NotoSymbolsFontsTests
{
    /// <summary>
    ///     The symbols that the faces promise together: check marks (U+2713, U+2714, U+2717, U+2718), the warning sign
    ///     (U+26A0), and the ballot boxes (U+2610, U+2611, U+2612).
    /// </summary>
    private static readonly int[] PromisedSymbols = { 0x2713, 0x2714, 0x2717, 0x2718, 0x26A0, 0x2610, 0x2611, 0x2612 };

    /// <summary>
    ///     The SHA-256 checksum of the upstream <c>OFL.txt</c> file of the Noto Sans Symbols releases (4,383 bytes), as
    ///     the provenance document records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "b118dd41337806a5d4797052c77caf3bd096aed783e5eb21b4d11154351e1ac0";

    /// <summary>
    ///     The two expected faces in the documented order: file name, family.
    /// </summary>
    private static readonly (string FileName, string Family)[] ExpectedFaces =
    {
        ("NotoSansSymbols-Regular.ttf", "Noto Sans Symbols"),
        ("NotoSansSymbols2-Regular.ttf", "Noto Sans Symbols 2"),
    };

    /// <summary>
    ///     Gets the two named faces in the documented order.
    /// </summary>
    /// <returns>The faces: Symbols, then Symbols 2.</returns>
    private static FontFace[] NamedFaces()
    {
        return new[] { NotoSymbolsFonts.Symbols, NotoSymbolsFonts.Symbols2 };
    }

    /// <summary>
    ///     Validates that the collection holds exactly the two faces, in the documented order.
    /// </summary>
    [Fact]
    public void NotoSymbolsFonts_Collection_Faces_AreTwoInDocumentedOrder()
    {
        // Arrange / Act
        var faces = NotoSymbolsFonts.Collection.Faces;

        // Assert: two faces whose file names follow the documented order
        Assert.Multiple(
            () => Assert.Equal("Noto Symbols Fonts", NotoSymbolsFonts.Collection.Name),
            () => Assert.Equal(2, faces.Count),
            () => Assert.Equal(ExpectedFaces.Select(face => face.FileName), faces.Select(face => face.FileName)));
    }

    /// <summary>
    ///     Validates that each named face has the family and the Regular style that its name says.
    /// </summary>
    [Fact]
    public void NotoSymbolsFonts_NamedFaces_FamilyAndStyleFlags_MatchTheirNames()
    {
        // Arrange
        var faces = NamedFaces();

        // Act / Assert: family, bold, and italic of each face equal the expectation
        Assert.Multiple(ExpectedFaces
            .Select((expected, index) => (Action)(() =>
            {
                var face = faces[index];
                Assert.Equal(expected.Family, face.Family);
                Assert.False(face.IsBold);
                Assert.False(face.IsItalic);
            }))
            .ToArray());
    }

    /// <summary>
    ///     Validates that the file names are the upstream file names and the license identifier is OFL-1.1-no-RFN.
    /// </summary>
    [Fact]
    public void NotoSymbolsFonts_NamedFaces_FileNamesAndLicense_AreUpstreamNames()
    {
        // Arrange
        var faces = NamedFaces();

        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal(ExpectedFaces.Select(face => face.FileName), faces.Select(face => face.FileName)),
            () => Assert.All(faces, face => Assert.Equal("OFL-1.1-no-RFN", face.License)),
            () => Assert.Equal("Noto Sans Symbols", NotoSymbolsFonts.SymbolsFamily),
            () => Assert.Equal("Noto Sans Symbols 2", NotoSymbolsFonts.Symbols2Family));
    }

    /// <summary>
    ///     Validates that Find returns the named face for each family.
    /// </summary>
    [Fact]
    public void NotoSymbolsFonts_Collection_Find_EachFamily_ReturnsNamedFace()
    {
        // Arrange
        var faces = NamedFaces();

        // Act / Assert: the collection returns the very instance of the static property
        Assert.Multiple(ExpectedFaces
            .Select((expected, index) => (Action)(() =>
                Assert.Same(faces[index], NotoSymbolsFonts.Collection.Find(expected.Family, false, false))))
            .ToArray());
    }

    /// <summary>
    ///     Validates that Find does not find a family or a style that the collection does not have.
    /// </summary>
    [Fact]
    public void NotoSymbolsFonts_Collection_Find_OtherFamilyOrStyle_ReturnsNull()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Null(NotoSymbolsFonts.Collection.Find("Arial", false, false)),
            () => Assert.Null(NotoSymbolsFonts.Collection.Find(NotoSymbolsFonts.SymbolsFamily, true, false)),
            () => Assert.Null(NotoSymbolsFonts.Collection.Find(NotoSymbolsFonts.Symbols2Family, false, true)));
    }

    /// <summary>
    ///     Validates that the license text is the SIL Open Font License with the Noto Project copyright notice.
    /// </summary>
    [Fact]
    public void NotoSymbolsFonts_Collection_LicenseText_ContainsOpenFontLicenseAndCopyright()
    {
        // Act
        var text = NotoSymbolsFonts.Collection.LicenseText;

        // Assert
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", text, StringComparison.Ordinal),
            () => Assert.Contains("Copyright 2022 The Noto Project Authors (https://github.com/notofonts/symbols)", text, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that the provenance names the versions and lists every font file once.
    /// </summary>
    [Fact]
    public void NotoSymbolsFonts_Collection_Provenance_ContainsVersionsAndEveryFontFile()
    {
        // Act
        var text = NotoSymbolsFonts.Collection.Provenance;

        // Assert: both versions, and one checksum line for each of the two files
        Assert.Multiple(
            () => Assert.Contains("2.003", text, StringComparison.Ordinal),
            () => Assert.Contains("2.008", text, StringComparison.Ordinal),
            () => Assert.All(ExpectedFaces, face => Assert.Single(
                Regex.Matches(text, @"^[0-9a-f]{64}  " + Regex.Escape(face.FileName) + "$", RegexOptions.Multiline))));
    }

    /// <summary>
    ///     Validates that every face resolves to an embedded font resource that is not empty.
    /// </summary>
    [Fact]
    public void NotoSymbolsFonts_Faces_Open_EveryFace_ReturnsNonEmptyReadOnlyStream()
    {
        // Act / Assert: open every face; a missing resource would throw InvalidOperationException
        Assert.All(NotoSymbolsFonts.Collection.Faces, face =>
        {
            using var stream = face.Open();
            Assert.False(stream.CanWrite);
            Assert.True(stream.Length > 100_000, face.FileName + " is unexpectedly small");
            Assert.Equal(stream.Length, face.Length);
        });
    }

    /// <summary>
    ///     Validates that the faces together embed font files that map each promised symbol to a glyph, although no
    ///     single face has all of them.
    /// </summary>
    [Fact]
    public void NotoSymbolsFonts_Faces_Coverage_NamedFacesTogetherCoverCheckMarksWarningAndBallotBoxes()
    {
        // Arrange
        var fonts = NamedFaces().Select(FontTestSupport.Read).ToArray();

        // Act: the symbols that no named face maps
        var missing = PromisedSymbols.Where(codePoint => !fonts.Any(font => font.HasGlyph(codePoint))).ToArray();

        // Assert: nothing is missing across the faces; as a negative control, an emoji is in neither font
        Assert.Multiple(
            () => Assert.Empty(missing),
            () => Assert.All(NamedFaces(), face =>
                Assert.False(FontTestSupport.Read(face).HasGlyph(0x1F600), face.FileName + " unexpectedly maps U+1F600")));
    }

    /// <summary>
    ///     Validates that the bytes of every named face hash to the checksum that the provenance records, and that the
    ///     checksum that the face reports is the same value.
    /// </summary>
    [Fact]
    public void NotoSymbolsFonts_Faces_Unmodified_EveryNamedFaceMatchesProvenanceChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(NotoSymbolsFonts.Collection.Provenance);

        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal(2, recorded.Count),
            () => Assert.All(NamedFaces(), face =>
            {
                Assert.True(recorded.TryGetValue(face.FileName, out var expected), face.FileName + " is not in the provenance");
                Assert.Equal(expected, FontTestSupport.Sha256Hex(face.ReadAllBytes()));
                Assert.Equal(expected, face.Sha256);
            }));
    }

    /// <summary>
    ///     Validates that the embedded license is the upstream <c>OFL.txt</c> file byte for byte, and that the provenance
    ///     records its checksum.
    /// </summary>
    [Fact]
    public void NotoSymbolsFonts_Collection_LicenseText_IsUpstreamLicenseFile()
    {
        // Act: the bytes of the embedded resource, without any text decoding
        var bytes = FontTestSupport.ReadResourceBytes(typeof(NotoSymbolsFonts).Assembly, "DemaConsulting.Fonts.NotoSymbols.License.txt");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(4383, bytes.Length),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(bytes)),
            () => Assert.Contains(UpstreamLicenseSha256, NotoSymbolsFonts.Collection.Provenance, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Validates that threads that make the first use of the class at the same moment all see the same, complete
    ///     faces and collection.
    /// </summary>
    [Fact]
    public void NotoSymbolsFonts_Collection_FirstAccess_ConcurrentThreadsShareCollectionAndFaces()
    {
        // Act: sixteen threads read the collection of a fresh copy of the assembly at the same moment
        var result = FirstAccessProbe.ReadStaticPropertyOnFirstAccess(typeof(NotoSymbolsFonts), nameof(NotoSymbolsFonts.Collection), 16);
        var collection = Assert.IsAssignableFrom<FontCollection>(result.Values[0]);
        var freshSymbols2 = (FontFace?)result.FreshType.GetProperty(nameof(NotoSymbolsFonts.Symbols2), BindingFlags.Public | BindingFlags.Static)?.GetValue(null);

        // Assert: the copy was fresh, every thread got the same collection with the two faces in the documented order,
        // and the named property is the face of that collection
        Assert.Multiple(
            () => Assert.NotEqual(typeof(NotoSymbolsFonts), result.FreshType),
            () => Assert.NotSame(NotoSymbolsFonts.Collection, collection),
            () => Assert.All(result.Values, value => Assert.Same(collection, value)),
            () => Assert.Equal(ExpectedFaces.Select(face => face.FileName), collection.Faces.Select(face => face.FileName)),
            () => Assert.Same(collection.Faces[1], freshSymbols2));
    }

    /// <summary>
    ///     Validates that concurrent first access to the static members returns the same instances on every thread.
    /// </summary>
    [Fact]
    public async Task NotoSymbolsFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread()
    {
        // Act: many tasks read the collection, a face, and the license text at once
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () => (NotoSymbolsFonts.Collection, NotoSymbolsFonts.Symbols, NotoSymbolsFonts.Collection.LicenseText),
                TestContext.Current.CancellationToken)));

        // Assert: every thread saw the same instances
        Assert.All(results, result =>
        {
            Assert.Same(NotoSymbolsFonts.Collection, result.Collection);
            Assert.Same(NotoSymbolsFonts.Symbols, result.Symbols);
            Assert.Equal(NotoSymbolsFonts.Collection.LicenseText, result.LicenseText);
        });
    }
}
