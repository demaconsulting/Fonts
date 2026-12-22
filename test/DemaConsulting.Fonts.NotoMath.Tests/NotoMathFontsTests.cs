using System.Text.RegularExpressions;

namespace DemaConsulting.Fonts.NotoMath.Tests;

/// <summary>
///     Unit tests for <see cref="NotoMathFonts"/>.
/// </summary>
public class NotoMathFontsTests
{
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
            Assert.Same(NotoMathFonts.Collection.LicenseText, result.LicenseText);
        });
    }
}
