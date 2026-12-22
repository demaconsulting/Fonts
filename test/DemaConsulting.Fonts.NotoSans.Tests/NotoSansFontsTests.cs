using System.Text.RegularExpressions;

namespace DemaConsulting.Fonts.NotoSans.Tests;

/// <summary>
///     Unit tests for <see cref="NotoSansFonts"/>.
/// </summary>
public class NotoSansFontsTests
{
    /// <summary>
    ///     The expected file name of the face.
    /// </summary>
    private const string ExpectedFileName = "NotoSans-Regular.ttf";

    /// <summary>
    ///     Validates that the collection holds exactly the one face.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_Faces_IsTheOneFace()
    {
        // Arrange / Act
        var faces = NotoSansFonts.Collection.Faces;

        // Assert: one face with the documented file name
        Assert.Multiple(
            () => Assert.Equal("Noto Sans Fonts", NotoSansFonts.Collection.Name),
            () => Assert.Single(faces),
            () => Assert.Equal(ExpectedFileName, faces[0].FileName));
    }

    /// <summary>
    ///     Validates that the named face has the family and the Regular style that its name says.
    /// </summary>
    [Fact]
    public void NotoSansFonts_NamedFace_FamilyAndStyleFlags_MatchItsName()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal("Noto Sans", NotoSansFonts.Regular.Family),
            () => Assert.False(NotoSansFonts.Regular.IsBold),
            () => Assert.False(NotoSansFonts.Regular.IsItalic));
    }

    /// <summary>
    ///     Validates that the file name is the documented file name and the license identifier is OFL-1.1-no-RFN.
    /// </summary>
    [Fact]
    public void NotoSansFonts_NamedFace_FileNameAndLicense_AreDocumentedValues()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal(ExpectedFileName, NotoSansFonts.Regular.FileName),
            () => Assert.Equal("OFL-1.1-no-RFN", NotoSansFonts.Regular.License),
            () => Assert.Equal("Noto Sans", NotoSansFonts.Family));
    }

    /// <summary>
    ///     Validates that Find returns the named face for the family.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_Find_Family_ReturnsNamedFace()
    {
        // Act / Assert: the collection returns the very instance of the static property
        Assert.Same(NotoSansFonts.Regular, NotoSansFonts.Collection.Find(NotoSansFonts.Family, false, false));
    }

    /// <summary>
    ///     Validates that Find does not find a family or a style that the collection does not have.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_Find_OtherFamilyOrStyle_ReturnsNull()
    {
        // Act / Assert
        Assert.Multiple(
            () => Assert.Null(NotoSansFonts.Collection.Find("Arial", false, false)),
            () => Assert.Null(NotoSansFonts.Collection.Find(NotoSansFonts.Family, true, false)),
            () => Assert.Null(NotoSansFonts.Collection.Find(NotoSansFonts.Family, false, true)));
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
    ///     Validates that the provenance names the version and the derivation, and lists the font file once.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Collection_Provenance_ContainsVersionDerivationAndTheFontFile()
    {
        // Act
        var text = NotoSansFonts.Collection.Provenance;

        // Assert: the version, the derivation from the variable font, and one checksum line for the file
        Assert.Multiple(
            () => Assert.Contains("2.015", text, StringComparison.Ordinal),
            () => Assert.Contains("fontTools.varLib.instancer", text, StringComparison.Ordinal),
            () => Assert.Contains("BFB7BB691513F12E734DC346C03A03F784912432D7E3FA8E56EFCF906FE86B3D", text, StringComparison.Ordinal),
            () => Assert.Single(
                Regex.Matches(text, @"^[0-9a-f]{64}  " + Regex.Escape(ExpectedFileName) + "$", RegexOptions.Multiline)));
    }

    /// <summary>
    ///     Validates that the face resolves to an embedded font resource that is not empty.
    /// </summary>
    [Fact]
    public void NotoSansFonts_Faces_Open_TheFace_ReturnsNonEmptyReadOnlyStream()
    {
        // Act / Assert: open the face; a missing resource would throw InvalidOperationException
        Assert.All(NotoSansFonts.Collection.Faces, face =>
        {
            using var stream = face.Open();
            Assert.False(stream.CanWrite);
            Assert.True(stream.Length > 300_000, face.FileName + " is unexpectedly small");
            Assert.Equal(stream.Length, face.Length);
        });
    }

    /// <summary>
    ///     Validates that concurrent first access to the static members returns the same instances on every thread.
    /// </summary>
    [Fact]
    public async Task NotoSansFonts_Collection_ConcurrentAccess_ReturnsSameInstancesOnEveryThread()
    {
        // Act: many tasks read the collection, the face, and the license text at once
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () => (NotoSansFonts.Collection, NotoSansFonts.Regular, NotoSansFonts.Collection.LicenseText),
                TestContext.Current.CancellationToken)));

        // Assert: every thread saw the same instances
        Assert.All(results, result =>
        {
            Assert.Same(NotoSansFonts.Collection, result.Collection);
            Assert.Same(NotoSansFonts.Regular, result.Regular);
            Assert.Same(NotoSansFonts.Collection.LicenseText, result.LicenseText);
        });
    }
}
