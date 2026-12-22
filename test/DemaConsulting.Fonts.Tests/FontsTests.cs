using System.Text;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     System-level tests of the core library: they use the public API the way a font package and its consumers do,
///     with a sample collection built over embedded resources of the test assembly.
/// </summary>
public class FontsTests
{
    /// <summary>
    ///     Validates that a collection built over embedded resources exposes its faces with their metadata.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_SampleCollection_ExposesFacesAndMetadata()
    {
        // Arrange / Act
        var collection = SampleFonts.CreateCollection();

        // Assert: the three faces with family, style flags, file names, and license identifiers
        Assert.Multiple(
            () => Assert.Equal("Sample Fonts", collection.Name),
            () => Assert.Equal(3, collection.Faces.Count),
            () => Assert.All(collection.Faces, face => Assert.Equal(SampleFonts.Family, face.Family)),
            () => Assert.All(collection.Faces, face => Assert.Equal("OFL-1.1", face.License)),
            () => Assert.Equal(
                new[] { "Sample-Regular.bin", "Sample-Bold.bin", "Sample-BoldItalic.bin" },
                collection.Faces.Select(face => face.FileName)),
            () => Assert.Equal(
                new[] { (false, false), (true, false), (true, true) },
                collection.Faces.Select(face => (face.IsBold, face.IsItalic))));
    }

    /// <summary>
    ///     Validates that opening a face gives a read-only stream of exactly the embedded bytes, a new one per call.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_OpenFace_ReturnsReadOnlyStreamOfEmbeddedBytes()
    {
        // Arrange
        var face = SampleFonts.CreateCollection().Faces[0];

        // Act: read the whole stream
        using var first = face.Open();
        using var second = face.Open();
        using var buffer = new MemoryStream();
        first.CopyTo(buffer);

        // Assert
        Assert.Multiple(
            () => Assert.False(first.CanWrite),
            () => Assert.True(first.CanSeek),
            () => Assert.NotSame(first, second),
            () => Assert.Equal(Encoding.ASCII.GetBytes(SampleFonts.RegularContent), buffer.ToArray()));
    }

    /// <summary>
    ///     Validates that the length and the SHA-256 checksum describe the embedded bytes.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_FaceDigest_DescribesEmbeddedBytes()
    {
        // Arrange
        var face = SampleFonts.CreateCollection().Faces[0];

        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal(15L, face.Length),
            () => Assert.Equal(SampleFonts.RegularSha256, face.Sha256),
            () => Assert.Equal(face.ReadAllBytes().LongLength, face.Length));
    }

    /// <summary>
    ///     Validates that Find returns the face of the requested family and exact style, and null otherwise.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_FindFace_ReturnsExactStyleMatch()
    {
        // Arrange
        var collection = SampleFonts.CreateCollection();

        // Act / Assert: exact style found, family case ignored, no synthesis of a missing style
        Assert.Multiple(
            () => Assert.Same(collection.Faces[1], collection.Find("sample sans", true, false)),
            () => Assert.Null(collection.Find("Sample Sans", false, true)),
            () => Assert.Null(collection.Find("Unknown", false, false)));
    }

    /// <summary>
    ///     Validates that the license text and the provenance document of a collection can be read.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_LicenseAndProvenance_ReturnEmbeddedText()
    {
        // Arrange
        var collection = SampleFonts.CreateCollection();

        // Act / Assert
        Assert.Multiple(
            () => Assert.StartsWith(SampleFonts.LicenseStart, collection.LicenseText, StringComparison.Ordinal),
            () => Assert.StartsWith(SampleFonts.ProvenanceStart, collection.Provenance, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that many threads can use one collection at the same time and see the same results.
    /// </summary>
    [Fact]
    public async Task Fonts_SystemIntegration_ConcurrentAccess_ReturnsConsistentResults()
    {
        // Arrange
        var collection = SampleFonts.CreateCollection();

        // Act: each task finds a face, reads its digest, and reads the texts
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(
                () =>
                {
                    var face = collection.Find(SampleFonts.Family, false, false);
                    return (Face: face, face!.Sha256, collection.LicenseText);
                },
                TestContext.Current.CancellationToken)));

        // Assert: every task saw the same face, checksum, and complete license text (the text, not the identity of the
        // string, is the contract)
        Assert.All(results, result =>
        {
            Assert.Same(collection.Faces[0], result.Face);
            Assert.Equal(SampleFonts.RegularSha256, result.Sha256);
            Assert.StartsWith(SampleFonts.LicenseStart, result.LicenseText, StringComparison.Ordinal);
            Assert.Equal(results[0].LicenseText, result.LicenseText);
        });
    }

    /// <summary>
    ///     Validates that a missing embedded resource is reported as an invalid operation naming the resource.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_MissingResource_ThrowsInvalidOperationException()
    {
        // Arrange: a face and a collection that name resources that do not exist
        var face = new FontFace(SampleFonts.Assembly, "No.Such.Font", "Sample Sans", false, false, "x.ttf", "OFL-1.1");
        var collection = new FontCollection("Sample", new[] { face }, SampleFonts.Assembly, "No.License", "No.Provenance");

        // Act / Assert: every accessor throws InvalidOperationException, and each message names the missing resource
        var fontException = Assert.Throws<InvalidOperationException>(() => face.Open());
        var lengthException = Assert.Throws<InvalidOperationException>(() => face.Length);
        var licenseException = Assert.Throws<InvalidOperationException>(() => collection.LicenseText);
        var provenanceException = Assert.Throws<InvalidOperationException>(() => collection.Provenance);
        Assert.Multiple(
            () => Assert.Contains("No.Such.Font", fontException.Message, StringComparison.Ordinal),
            () => Assert.Contains("No.Such.Font", lengthException.Message, StringComparison.Ordinal),
            () => Assert.Contains("No.License", licenseException.Message, StringComparison.Ordinal),
            () => Assert.Contains("No.Provenance", provenanceException.Message, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that the public API rejects null arguments.
    /// </summary>
    [Fact]
    public void Fonts_SystemValidation_NullArguments_AreRejected()
    {
        // Arrange
        var collection = SampleFonts.CreateCollection();

        // Act / Assert
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(
                () => new FontFace(null!, "r", "f", false, false, "n", "l")),
            () => Assert.Throws<ArgumentNullException>(
                () => new FontCollection("n", null!, SampleFonts.Assembly, "l", "p")),
            () => Assert.Throws<ArgumentNullException>(() => collection.Find(null!, false, false)));
    }

    /// <summary>
    ///     Validates that the public API rejects empty strings, an empty or null-containing list of faces, and two faces
    ///     of the same family and style.
    /// </summary>
    [Fact]
    public void Fonts_SystemValidation_EmptyAndInvalidArguments_AreRejected()
    {
        // Arrange
        var collection = SampleFonts.CreateCollection();
        var regular = SampleFonts.CreateRegular();
        var duplicate = SampleFonts.CreateRegular();

        // Act / Assert: empty strings, no faces, a null face, two faces of one family and style, and an empty family
        Assert.Multiple(
            () => Assert.Throws<ArgumentException>(
                () => new FontFace(SampleFonts.Assembly, string.Empty, "f", false, false, "n", "l")),
            () => Assert.Throws<ArgumentException>(
                () => new FontFace(SampleFonts.Assembly, "r", string.Empty, false, false, "n", "l")),
            () => Assert.Throws<ArgumentException>(
                () => new FontCollection(string.Empty, new[] { regular }, SampleFonts.Assembly, "l", "p")),
            () => Assert.Throws<ArgumentException>(
                () => new FontCollection("n", Array.Empty<FontFace>(), SampleFonts.Assembly, "l", "p")),
            () => Assert.Throws<ArgumentException>(
                () => new FontCollection("n", new FontFace[] { regular, null! }, SampleFonts.Assembly, "l", "p")),
            () => Assert.Throws<ArgumentException>(
                () => new FontCollection("n", new[] { regular, duplicate }, SampleFonts.Assembly, "l", "p")),
            () => Assert.Throws<ArgumentException>(() => collection.Find(string.Empty, false, false)));
    }

    /// <summary>
    ///     Validates that font data with a malformed structure is reported as invalid data and never as another failure.
    /// </summary>
    /// <remarks>
    ///     The font readers are internal until the public face API exposes them, so this system test drives the
    ///     internal table directory reader (through the internal visibility of the library to this test assembly) with
    ///     a synthetic font: the well-formed font is accepted, and every truncation of its offset table and table
    ///     directory throws InvalidDataException.
    /// </remarks>
    [Fact]
    public void Fonts_SystemIntegration_MalformedFontData_IsReportedAsInvalidData()
    {
        // Arrange: a valid synthetic font, and every truncation of its header and table directory
        var font = SyntheticFontBuilder.MinimalValid().Build();
        var directoryEnd = 12 + (6 * 16);

        // Act: the valid font is read, and so is every shortened copy of the directory
        var container = SfntContainer.Parse(font);
        var failures = new List<Exception?>();
        for (var length = 0; length < directoryEnd; length++)
        {
            failures.Add(Record.Exception(() => SfntContainer.Parse(font.Take(length).ToArray())));
        }

        // Assert: the valid font has its tables, and every truncated copy fails with InvalidDataException only
        Assert.True(container.TryGetTable("head", out _));
        Assert.Multiple(failures.Select<Exception?, Action>(failure => () => Assert.IsType<InvalidDataException>(failure)).ToArray());
    }

    /// <summary>
    ///     Validates that the names and the style of a font file are read from its header tables.
    /// </summary>
    /// <remarks>
    ///     The font readers are internal until the public face API exposes them, so this system test drives the internal
    ///     table readers through the internal visibility of the library to this test assembly, with a synthetic bold
    ///     serif face.
    /// </remarks>
    [Fact]
    public void Fonts_SystemIntegration_FontIdentity_SyntheticFace_ReportsNamesAndStyle()
    {
        // Arrange: a synthetic face with names, a bold serif OS/2 table that may be embedded, and a post table
        var font = SyntheticFontBuilder.MinimalValid(macStyle: 1)
            .AddTable("name", SyntheticFontBuilder.Name(new[]
            {
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "System Serif"),
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, "Bold"),
            }))
            .AddTable("OS/2", SyntheticFontBuilder.Os2(700, 0x20, fsType: 0, sFamilyClass: 0x0105))
            .AddTable("post", SyntheticFontBuilder.Post(0))
            .Build();

        // Act: find the tables and read the names and the style
        var container = SfntContainer.Parse(font);
        Assert.True(container.TryGetTable("name", out var nameRange));
        Assert.True(container.TryGetTable("OS/2", out var os2Range));
        Assert.True(container.TryGetTable("post", out var postRange));
        var name = NameTable.Parse(font, nameRange.Offset, nameRange.Length);
        var style = StyleTable.Parse(font, 1, os2Range, postRange);

        // Assert: the identity and the style of the face
        Assert.Multiple(
            () => Assert.Equal("System Serif", name.FamilyName),
            () => Assert.Equal("Bold", name.SubfamilyName),
            () => Assert.True(style.IsBold),
            () => Assert.False(style.IsItalic),
            () => Assert.False(style.IsFixedPitch),
            () => Assert.Equal(700, style.WeightClass),
            () => Assert.True(style.IsEmbeddable),
            () => Assert.Equal(true, style.IsSerif));
    }

    /// <summary>
    ///     Validates that the characters that a font covers are determined from its cmap table.
    /// </summary>
    /// <remarks>
    ///     The font readers are internal until the public face API exposes them, so this system test drives the internal
    ///     table readers through the internal visibility of the library to this test assembly, with synthetic faces.
    /// </remarks>
    [Fact]
    public void Fonts_SystemIntegration_FontCoverage_SyntheticFaces_ReportCoveredCharacters()
    {
        // Arrange: a face with a BMP cmap, a face with a full repertoire cmap, and a face without a cmap table
        var bmp = SyntheticFontBuilder.BuildFace(codePoints: new[] { 0x41, 0x42, 0x2713 });
        var full = SyntheticFontBuilder.MinimalValid()
            .AddTable("cmap", SyntheticFontBuilder.CmapFormat12(3, 10, new[] { (0x1F600u, 0x1F64Fu, 5u) }))
            .Build();
        var none = SyntheticFontBuilder.MinimalValid().Build();

        // Act: read the cmap table of each face
        var tables = new[] { bmp, full, none }.Select(font =>
        {
            var container = SfntContainer.Parse(font);
            return container.TryGetTable("cmap", out var range) ? CmapTable.Parse(font, range.Offset, range.Length) : CmapTable.Empty;
        }).ToList();

        // Assert: coverage follows each face's cmap table, and a face without a cmap table covers nothing
        Assert.Multiple(
            () => Assert.True(tables[0].Covers(0x41)),
            () => Assert.True(tables[0].Covers(0x2713)),
            () => Assert.False(tables[0].Covers(0x43)),
            () => Assert.True(tables[1].Covers(0x1F64F)),
            () => Assert.False(tables[1].Covers(0x41)),
            () => Assert.False(tables[2].Covers(0x41)),
            () => Assert.False(tables[0].Covers(-1)));
    }
}
