using System.Text.RegularExpressions;

namespace DemaConsulting.Fonts.Liberation.Tests;

/// <summary>
///     Unit tests for <see cref="LiberationFonts"/>.
/// </summary>
public class LiberationFontsTests
{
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
            Assert.Same(LiberationFonts.Collection.LicenseText, result.LicenseText);
        });
    }
}
