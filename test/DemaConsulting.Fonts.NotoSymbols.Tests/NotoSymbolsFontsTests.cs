using System.Text.RegularExpressions;

namespace DemaConsulting.Fonts.NotoSymbols.Tests;

/// <summary>
///     Unit tests for <see cref="NotoSymbolsFonts"/>.
/// </summary>
public class NotoSymbolsFontsTests
{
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
            Assert.Same(NotoSymbolsFonts.Collection.LicenseText, result.LicenseText);
        });
    }
}
