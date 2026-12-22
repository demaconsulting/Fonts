using System.Reflection;
using System.Text.RegularExpressions;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.NotoMath.Tests;

/// <summary>
///     Unit tests for <see cref="NotoMathFonts"/>.
/// </summary>
public class NotoMathFontsTests
{
    /// <summary>
    ///     The SHA-256 checksum of the upstream <c>OFL.txt</c> file of Noto Sans Math 3.000 (4,380 bytes), as the
    ///     provenance document records it.
    /// </summary>
    private const string UpstreamLicenseSha256 = "c9c63b8ed6cf76b2ce0c58b241acfc1195c2c928334c989c7047cbdac58773d9";

    /// <summary>
    ///     The characters that the package promises: the summation sign (U+2211), the integral (U+222B), and the
    ///     comparisons less than or equal (U+2264) and greater than or equal (U+2265).
    /// </summary>
    private static readonly int[] PromisedCharacters = { 0x2211, 0x222B, 0x2264, 0x2265 };
    /// <summary>
    ///     The expected file name of the face.
    /// </summary>
    private const string ExpectedFileName = "NotoSansMath-Regular.ttf";

    /// <summary>
    ///     Validates that the collection holds exactly the one face.
    /// </summary>
    [Fact]
    public void NotoMathFonts_Collection_Faces_IsTheOneFace()
    {
        // Arrange / Act
        var faces = NotoMathFonts.Collection.Faces;

        // Assert: one face with the documented file name
        Assert.Multiple(
            () => Assert.Equal("Noto Math Fonts", NotoMathFonts.Collection.Name),
            () => Assert.Single(faces),
            () => Assert.Equal(ExpectedFileName, faces[0].FileName));
    }

    /// <summary>
    ///     Validates that the named face has the family and the Regular style that its name says.
    /// </summary>
    [Fact]
    public void NotoMathFonts_NamedFace_FamilyAndStyleFlags_MatchItsName()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal("Noto Sans Math", NotoMathFonts.Math.Family),
            () => Assert.False(NotoMathFonts.Math.IsBold),
            () => Assert.False(NotoMathFonts.Math.IsItalic));
    }

    /// <summary>
    ///     Validates that the file name is the upstream file name and the license identifier is OFL-1.1-no-RFN.
    /// </summary>
    [Fact]
    public void NotoMathFonts_NamedFace_FileNameAndLicense_AreUpstreamValues()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal(ExpectedFileName, NotoMathFonts.Math.FileName),
            () => Assert.Equal("OFL-1.1-no-RFN", NotoMathFonts.Math.License),
            () => Assert.Equal("Noto Sans Math", NotoMathFonts.MathFamily));
    }

    /// <summary>
    ///     Validates that Find returns the named face for the family.
    /// </summary>
    [Fact]
    public void NotoMathFonts_Collection_Find_Family_ReturnsNamedFace()
    {
        // Act / Assert: the collection returns the very instance of the static property
        Assert.Same(NotoMathFonts.Math, NotoMathFonts.Collection.Find(NotoMathFonts.MathFamily, false, false));
    }

    /// <summary>
    ///     Validates that Find does not find a family or a style that the collection does not have.
    /// </summary>
    [Fact]
    public void NotoMathFonts_Collection_Find_OtherFamilyOrStyle_ReturnsNull()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Null(NotoMathFonts.Collection.Find("Cambria Math", false, false)),
            () => Assert.Null(NotoMathFonts.Collection.Find(NotoMathFonts.MathFamily, true, false)),
            () => Assert.Null(NotoMathFonts.Collection.Find(NotoMathFonts.MathFamily, false, true)));
    }

    /// <summary>
    ///     Validates that the license text is the SIL Open Font License with the Noto Project copyright notice.
    /// </summary>
    [Fact]
    public void NotoMathFonts_Collection_LicenseText_ContainsOpenFontLicenseAndCopyright()
    {
        // Act
        var text = NotoMathFonts.Collection.LicenseText;

        // Assert
        Assert.Multiple(
            () => Assert.Contains("SIL OPEN FONT LICENSE Version 1.1", text, StringComparison.Ordinal),
            () => Assert.Contains("Copyright 2022 The Noto Project Authors (https://github.com/notofonts/math)", text, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that the provenance names the version and lists the font file once.
    /// </summary>
    [Fact]
    public void NotoMathFonts_Collection_Provenance_ContainsVersionAndTheFontFile()
    {
        // Act
        var text = NotoMathFonts.Collection.Provenance;

        // Assert: the version, and one checksum line for the file
        Assert.Multiple(
            () => Assert.Contains("3.000", text, StringComparison.Ordinal),
            () => Assert.Single(
                Regex.Matches(text, @"^[0-9a-f]{64}  " + Regex.Escape(ExpectedFileName) + "$", RegexOptions.Multiline)));
    }

    /// <summary>
    ///     Validates that the face resolves to an embedded font resource that is not empty.
    /// </summary>
    [Fact]
    public void NotoMathFonts_Faces_Open_TheFace_ReturnsNonEmptyReadOnlyStream()
    {
        // Act / Assert: open the face; a missing resource would throw InvalidOperationException
        Assert.All(NotoMathFonts.Collection.Faces, face =>
        {
            using var stream = face.Open();
            Assert.False(stream.CanWrite);
            Assert.True(stream.Length > 500_000, face.FileName + " is unexpectedly small");
            Assert.Equal(stream.Length, face.Length);
        });
    }

    /// <summary>
    ///     Validates that the embedded font file maps each promised character to a glyph: the summation sign, the
    ///     integral, and the comparisons.
    /// </summary>
    [Fact]
    public void NotoMathFonts_Faces_Coverage_FaceCoversSummationIntegralAndComparisons()
    {
        // Arrange
        var font = FontTestSupport.Read(NotoMathFonts.Math);

        // Act: the promised characters that the font does not map
        var missing = PromisedCharacters.Where(codePoint => !font.HasGlyph(codePoint)).ToArray();

        // Assert: nothing is missing; as a negative control, an emoji is not in the font
        Assert.Multiple(
            () => Assert.Empty(missing),
            () => Assert.False(font.HasGlyph(0x1F600), "The font unexpectedly maps U+1F600"));
    }

    /// <summary>
    ///     Validates that the bytes of the face hash to the checksum that the provenance records, and that the checksum
    ///     that the face reports is the same value.
    /// </summary>
    [Fact]
    public void NotoMathFonts_Faces_Unmodified_FaceMatchesProvenanceChecksum()
    {
        // Arrange: the checksums that the provenance document records, by file name
        var recorded = FontTestSupport.ParseChecksums(NotoMathFonts.Collection.Provenance);

        // Act / Assert
        Assert.Multiple(
            () => Assert.Single(recorded),
            () => Assert.All(new[] { NotoMathFonts.Math }, face =>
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
    public void NotoMathFonts_Collection_LicenseText_IsUpstreamLicenseFile()
    {
        // Act: the bytes of the embedded resource, without any text decoding
        var bytes = FontTestSupport.ReadResourceBytes(typeof(NotoMathFonts).Assembly, "DemaConsulting.Fonts.NotoMath.License.txt");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(4380, bytes.Length),
            () => Assert.Equal(UpstreamLicenseSha256, FontTestSupport.Sha256Hex(bytes)),
            () => Assert.Contains(UpstreamLicenseSha256, NotoMathFonts.Collection.Provenance, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Validates that threads that make the first use of the class at the same moment all see the same, complete
    ///     face and collection.
    /// </summary>
    [Fact]
    public void NotoMathFonts_Collection_FirstAccess_ConcurrentThreadsShareInstances()
    {
        // Act: sixteen threads read the collection of a fresh copy of the assembly at the same moment
        var result = FirstAccessProbe.ReadStaticPropertyOnFirstAccess(typeof(NotoMathFonts), nameof(NotoMathFonts.Collection), 16);
        var collection = Assert.IsAssignableFrom<FontCollection>(result.Values[0]);
        var freshMath = (FontFace?)result.FreshType.GetProperty(nameof(NotoMathFonts.Math), BindingFlags.Public | BindingFlags.Static)?.GetValue(null);

        // Assert: the copy was fresh, every thread got the same collection with the one face, and the named property is
        // the face of that collection
        Assert.Multiple(
            () => Assert.NotEqual(typeof(NotoMathFonts), result.FreshType),
            () => Assert.NotSame(NotoMathFonts.Collection, collection),
            () => Assert.All(result.Values, value => Assert.Same(collection, value)),
            () => Assert.Equal(new[] { ExpectedFileName }, collection.Faces.Select(face => face.FileName)),
            () => Assert.Same(collection.Faces[0], freshMath));
    }

    /// <summary>
    ///     Validates that concurrent first access to the static members returns the same instances on every thread.
    /// </summary>
    [Fact]
    public async Task NotoMathFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread()
    {
        // Act: many tasks read the collection, the face, and the license text at once
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () => (NotoMathFonts.Collection, NotoMathFonts.Math, NotoMathFonts.Collection.LicenseText),
                TestContext.Current.CancellationToken)));

        // Assert: every thread saw the same instances
        Assert.All(results, result =>
        {
            Assert.Same(NotoMathFonts.Collection, result.Collection);
            Assert.Same(NotoMathFonts.Math, result.Math);
            Assert.Equal(NotoMathFonts.Collection.LicenseText, result.LicenseText);
        });
    }
}
