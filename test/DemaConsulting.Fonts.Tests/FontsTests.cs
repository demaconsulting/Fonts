using System.Text;
using DemaConsulting.Fonts.Liberation;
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

        // Act / Assert: exact style found, family case ignored, no synthesis of a missing style, and the same by weight
        Assert.Multiple(
            () => Assert.Same(collection.Faces[1], collection.Find("sample sans", true, false)),
            () => Assert.Null(collection.Find("Sample Sans", false, true)),
            () => Assert.Null(collection.Find("Unknown", false, false)),
            () => Assert.Same(collection.Faces[1], collection.Find("sample sans", 700, false)),
            () => Assert.Same(collection.Faces[0], collection.Find("Sample Sans", 400, false)),
            () => Assert.Null(collection.Find("Sample Sans", 300, false)),
            () => Assert.Same(collection.Faces[2], collection.Find("Sample Sans", 700, true)),
            () => Assert.Null(collection.Find("Sample Sans", 400, true)));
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
    ///     The test drives the public API with a synthetic font: the well-formed font is accepted, and every truncated copy
    ///     of it, read from bytes and from a file, throws InvalidDataException and nothing else.
    /// </remarks>
    [Fact]
    public void Fonts_SystemIntegration_MalformedFontData_IsReportedAsInvalidData()
    {
        // Arrange: a valid synthetic font
        var font = SyntheticFontBuilder.BuildFace(codePoints: new[] { 0x41 });
        var path = Path.Join(Path.GetTempPath(), "FontsSystem-" + Guid.NewGuid().ToString("N") + ".ttf");

        // Act: the valid font is read, and so is every shortened copy of it, from bytes and from a file
        var face = FontFace.FromBytes(font, "Synthetic.ttf");
        var failures = new List<Exception?>();
        try
        {
            for (var length = 0; length < font.Length; length++)
            {
                var truncated = font.Take(length).ToArray();
                failures.Add(Record.Exception(() => FontFace.FromBytes(truncated, "Truncated.ttf")));
                File.WriteAllBytes(path, truncated);
                failures.Add(Record.Exception(() => FontFace.FromFile(path)));
            }
        }
        finally
        {
            File.Delete(path);
        }

        // Assert: the valid font is read, and every truncated copy fails with InvalidDataException only
        Assert.Equal("Synthetic Sans", face.Family);
        Assert.Multiple(failures.Select<Exception?, Action>(failure => () => Assert.IsType<InvalidDataException>(failure)).ToArray());
    }

    /// <summary>
    ///     Validates that the names and the style of a font file are read from its header tables.
    /// </summary>
    /// <remarks>
    ///     The test drives the public API with a synthetic bold serif face that is read from bytes.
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

        // Act: read the face from bytes
        var face = FontFace.FromBytes(font, "System-Bold.ttf");

        // Assert: the identity and the style of the face
        Assert.Multiple(
            () => Assert.Equal("System Serif", face.Family),
            () => Assert.Equal("Bold", face.SubfamilyName),
            () => Assert.True(face.IsBold),
            () => Assert.False(face.IsItalic),
            () => Assert.False(face.IsFixedPitch),
            () => Assert.Equal(700, face.WeightClass),
            () => Assert.True(face.IsEmbeddable),
            () => Assert.Equal(true, face.IsSerif));
    }

    /// <summary>
    ///     Validates that the characters that a font covers are determined from its cmap table.
    /// </summary>
    /// <remarks>
    ///     The test drives the public API with synthetic faces that are read from bytes.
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

        // Act: describe each face from bytes
        var faces = new[] { bmp, full, none }.Select(font => FontFace.FromBytes(font, "Coverage.ttf")).ToList();

        // Assert: coverage follows each face's cmap table, and a face without a cmap table covers nothing
        Assert.Multiple(
            () => Assert.True(faces[0].Covers(0x41)),
            () => Assert.True(faces[0].Covers(0x2713)),
            () => Assert.False(faces[0].Covers(0x43)),
            () => Assert.True(faces[1].Covers(0x1F64F)),
            () => Assert.False(faces[1].Covers(0x41)),
            () => Assert.False(faces[2].Covers(0x41)),
            () => Assert.False(faces[0].Covers(-1)));
    }

    /// <summary>
    ///     Validates that the faces of a font file on disk, including every member of a collection, are described and can
    ///     be used like the faces of a font package.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_FontFile_Collection_DescribesEveryFace()
    {
        // Arrange: a collection file of a regular and a bold face on disk
        var directory = Path.Join(Path.GetTempPath(), "FontsSystem-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var regular = SyntheticFontBuilder.BuildFace(family: "Brand", subfamily: "Regular", codePoints: new[] { 0x41 });
        var bold = SyntheticFontBuilder.MinimalValid(macStyle: 1)
            .AddTable("name", SyntheticFontBuilder.Name(new[]
            {
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Brand"),
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, "Bold"),
            }))
            .AddTable("cmap", SyntheticFontBuilder.CmapFormat4(3, 1, new[] { (0x42, 1) }))
            .Build();
        var collection = SyntheticFontBuilder.Ttc(new[] { regular, bold });
        var path = Path.Join(directory, "Brand.ttc");
        File.WriteAllBytes(path, collection);
        try
        {
            // Act: read every face of the file, and the second one directly
            var faces = FontFace.ReadFaces(path);
            var second = FontFace.FromFile(path, 1);
            using var stream = second.Open();

            // Assert: both faces are described, each addressed by its index, over the one collection file
            Assert.Multiple(
                () => Assert.Equal(2, faces.Count),
                () => Assert.Equal(new[] { 0, 1 }, faces.Select(face => face.FaceIndex).ToArray()),
                () => Assert.All(faces, face => Assert.Equal("Brand", face.Family)),
                () => Assert.False(faces[0].IsBold),
                () => Assert.True(faces[1].IsBold),
                () => Assert.True(faces[0].Covers(0x41)),
                () => Assert.True(faces[1].Covers(0x42)),
                () => Assert.False(faces[1].Covers(0x41)),
                () => Assert.Equal(1, second.FaceIndex),
                () => Assert.Equal(Path.GetFullPath(path), second.FilePath),
                () => Assert.Equal(collection.LongLength, stream.Length));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>
    ///     Validates that a font that forbids embedding is reported as not embeddable, and that a font that sets several
    ///     usage permissions (the least restrictive applies) or none is embeddable, from the font data of bytes.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_Embeddable_RestrictedLicenseFont_IsNotEmbeddable()
    {
        // Arrange: a font with the restricted-license embedding bit, one that sets it with the editable and the
        // preview-and-print bits too (fsType 14), one that allows embedding, and one with bitmap-only embedding
        var restricted = SyntheticFontBuilder.MinimalValid()
            .AddTable("OS/2", SyntheticFontBuilder.Os2(400, 0, fsType: 0x0002))
            .Build();
        var several = SyntheticFontBuilder.MinimalValid()
            .AddTable("OS/2", SyntheticFontBuilder.Os2(400, 0, fsType: 0x000E))
            .Build();
        var bitmapOnly = SyntheticFontBuilder.MinimalValid()
            .AddTable("OS/2", SyntheticFontBuilder.Os2(400, 0, fsType: 0x0200))
            .Build();
        var open = SyntheticFontBuilder.MinimalValid()
            .AddTable("OS/2", SyntheticFontBuilder.Os2(400, 0, fsType: 0))
            .Build();

        // Act
        var restrictedFace = FontFace.FromBytes(restricted, "Restricted.ttf");
        var severalFace = FontFace.FromBytes(several, "Several.ttf");
        var bitmapOnlyFace = FontFace.FromBytes(bitmapOnly, "BitmapOnly.ttf");
        var openFace = FontFace.FromBytes(open, "Open.ttf");

        // Assert: the raw bits and the decision
        Assert.Multiple(
            () => Assert.False(restrictedFace.IsEmbeddable),
            () => Assert.Equal((ushort)2, restrictedFace.FsType),
            () => Assert.True(severalFace.IsEmbeddable),
            () => Assert.Equal((ushort)14, severalFace.FsType),
            () => Assert.False(bitmapOnlyFace.IsEmbeddable),
            () => Assert.True(openFace.IsEmbeddable));
    }

    /// <summary>
    ///     Validates that the fonts of a folder tree are discovered as faces, in a deterministic order, and that a file
    ///     that is not a font does not stop the discovery.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_FontDiscovery_Folder_DescribesEveryFontDeterministically()
    {
        // Arrange: a brand font folder with a font in a sub folder, a collection, and a damaged file
        var directory = Path.Join(Path.GetTempPath(), "FontsSystem-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Join(directory, "extra"));
        var regular = SyntheticFontBuilder.BuildFace(family: "Brand", subfamily: "Regular", codePoints: new[] { 0x41 });
        var bold = SyntheticFontBuilder.BuildFace(family: "Brand", subfamily: "Bold", weightClass: 700, fsSelection: 0x20);
        File.WriteAllBytes(Path.Join(directory, "Brand-Regular.ttf"), regular);
        File.WriteAllBytes(Path.Join(directory, "Damaged.ttf"), new byte[] { 1, 2, 3 });
        File.WriteAllBytes(Path.Join(directory, "extra", "Brand-Bold.otf"), bold);
        File.WriteAllBytes(Path.Join(directory, "extra", "Pair.ttc"), SyntheticFontBuilder.Ttc(new[] { regular, bold }));
        try
        {
            // Act: scan twice
            var first = FontDirectoryScanner.Scan(new[] { directory }, cancellationToken: TestContext.Current.CancellationToken);
            var second = FontDirectoryScanner.Scan(new[] { directory }, cancellationToken: TestContext.Current.CancellationToken);

            // Assert: every readable face, in the traversal order (a folder's files, then its sub folders), described
            // like any other face, and the same on the second scan
            Assert.Multiple(
                () => Assert.Equal(4, first.Count),
                () => Assert.Equal(
                    new[] { "Brand-Regular.ttf", "Brand-Bold.otf", "Pair.ttc", "Pair.ttc" },
                    first.Select(face => face.FileName).ToArray()),
                () => Assert.Equal(new[] { 0, 0, 0, 1 }, first.Select(face => face.FaceIndex).ToArray()),
                () => Assert.All(first, face => Assert.Equal("Brand", face.Family)),
                () => Assert.Equal(new[] { false, true, false, true }, first.Select(face => face.IsBold).ToArray()),
                () => Assert.True(first[0].Covers(0x41)),
                () => Assert.Equal(first.Select(face => face.FilePath).ToArray(), second.Select(face => face.FilePath).ToArray()));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>
    ///     Validates that system fonts are found by family and style through the opt-in catalog, that a face whose
    ///     license forbids embedding can be left out, and that asking for the system fonts never fails.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_SystemFonts_FoundByFamilyAndRespectEmbedding()
    {
        // Arrange: faces as the system catalog would list them (a bold face that forbids embedding, and a regular one)
        var directory = Path.Join(Path.GetTempPath(), "FontsSystem-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var restricted = SyntheticFontBuilder.MinimalValid()
            .AddTable("name", SyntheticFontBuilder.Name(new[]
            {
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Installed"),
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, "Bold"),
            }))
            .AddTable("OS/2", SyntheticFontBuilder.Os2(700, 0x20, fsType: 0x0002))
            .Build();
        var open = SyntheticFontBuilder.BuildFace(family: "Installed", subfamily: "Regular");
        File.WriteAllBytes(Path.Join(directory, "Installed-Bold.ttf"), restricted);
        File.WriteAllBytes(Path.Join(directory, "Installed-Regular.ttf"), open);
        try
        {
            // Act
            var faces = FontDirectoryScanner.Scan(new[] { directory }, cancellationToken: TestContext.Current.CancellationToken);
            var exact = SystemFontCatalog.FindInFamily(faces, "installed", bold: true, italic: false);
            var embeddable = SystemFontCatalog.FindInFamily(faces, "installed", bold: true, italic: false, embeddableOnly: true);
            var system = SystemFontCatalog.Faces;

            // Assert: the exact style is found; with the option, the closest embeddable face; the system catalog exists
            Assert.Multiple(
                () => Assert.Equal("Installed-Bold.ttf", exact?.FileName),
                () => Assert.False(exact?.IsEmbeddable),
                () => Assert.Equal("Installed-Regular.ttf", embeddable?.FileName),
                () => Assert.NotNull(system));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>
    ///     Validates the identity of faces through the public API, as a renderer uses it to cache its font objects: the
    ///     same font data with the same family and style gives equal faces whether it comes from bytes (two copies), a
    ///     file (read twice), or a font package, and a face with another family name or style, or another font, is not.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_FaceIdentity_SameFace_IsOneCacheEntry()
    {
        // Arrange: one font as two copies of bytes and as a file, and a different font
        using var directory = new TempFontDirectory();
        var content = SelectionTestFonts.Font("Brand", codePoints: [0x41]);
        var path = directory.Write(content, "Brand-Regular.ttf");
        var cache = new Dictionary<FontFace, string>();

        // Act: cache a renderer object for each face once, asking again with another object for the same face
        foreach (var face in new[]
        {
            FontFace.FromBytes(content, "Brand-Regular.ttf"),
            FontFace.FromBytes((byte[])content.Clone(), "copy.ttf"),
            FontFace.FromBytes((byte[])content.Clone(), "copy.ttf").WithFamily("Alias"),
            FontFace.FromBytes(content, "Brand-Regular.ttf").WithFamily("Alias"),
            FontFace.FromFile(path),
            FontFace.FromFile(path),
            LiberationFonts.SansRegular,
            LiberationFonts.Collection.Find("Liberation Sans", false, false)!,
            LiberationFonts.SansBold,
        })
        {
            cache.TryAdd(face, face.Family);
        }

        // Assert: the bytes are one entry, the alias one, the file one, and the two Liberation faces one each
        Assert.Equal(5, cache.Count);
    }

    /// <summary>
    ///     Validates that a face can be given the family name and the style that a document uses, that the family that
    ///     the font declares stays available, and that the new face describes the same font data.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_FaceFamilyAlias_GivesTheFontTheNameOfTheDocument()
    {
        // Arrange: a font file whose name table says "Brand Sans Pro"
        var content = SelectionTestFonts.Font("Brand Sans Pro", bold: true, codePoints: [0x41]);
        var face = FontFace.FromBytes(content, "BrandSansPro-Bold.ttf");

        // Act
        var alias = face.WithFamily("Brand").WithStyle(bold: false, italic: true);

        // Assert
        Assert.Multiple(
            () => Assert.Equal("Brand", alias.Family),
            () => Assert.Equal("Brand Sans Pro", alias.OriginalFamily),
            () => Assert.Equal("Brand Sans Pro", face.Family),
            () => Assert.Equal((true, false), (face.IsBold, face.IsItalic)),
            () => Assert.Equal((false, true), (alias.IsBold, alias.IsItalic)),
            () => Assert.Equal(content, alias.ReadAllBytes()),
            () => Assert.True(alias.Covers(0x41)),
            () => Assert.True(face.IsSameData(alias)),
            () => Assert.NotEqual(face, alias),
            () => Assert.Throws<ArgumentException>(() => alias.WithFamily(" ")));
    }

    /// <summary>
    ///     Validates the selection by weight end to end: a theme family of four weights (made from the real Liberation Sans
    ///     files and labeled by weight) is resolved for weights from 1 to 1000, the face that the matching order of CSS
    ///     Fonts Level 4 gives is chosen, its weight is reported, and a bundled family is matched the same way.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_WeightSelection_ThemeFamily_ResolvesTheNearestWeight()
    {
        // Arrange: the theme faces light 300, regular 400, bold 700, and black 900, and a resolver over the bundled chain
        FontFace Theme(FontFace font, int weight) => font.WithFamily("Theme").WithStyle(weight, false);
        var faces = new[]
        {
            Theme(LiberationFonts.SansRegular, 300),
            Theme(LiberationFonts.SansRegular, 400),
            Theme(LiberationFonts.SansBold, 700),
            Theme(LiberationFonts.SansBold, 900),
        };
        var chain = FontFallbackChain.CreateStandard(LiberationFonts.Collection);
        var resolver = new FontResolver(chain, new FontResolverOptions { AdditionalFaces = faces });

        // Act / Assert: the weights between and beyond the faces follow the order of the CSS algorithm
        foreach (var (requested, expected) in new[]
        {
            (1, 300), (200, 300), (300, 300), (399, 300), (400, 400), (500, 400), (600, 700), (700, 700), (800, 900),
            (900, 900), (1000, 900),
        })
        {
            var resolved = resolver.Resolve("Missing, Theme, serif", requested, false, out var failure);
            Assert.Equal((expected, "Theme", FontSource.AdditionalFace), (resolved.Weight, resolved.Family, resolved.Source));
            Assert.Null(failure);
        }

        // Assert: a bundled family has the weights 400 and 700 only, so 300 and 500 give Regular, 600 and 900 give Bold
        Assert.Multiple(
            () => Assert.Same(LiberationFonts.SansRegular, resolver.Resolve("Liberation Sans", 300, false, out _).Face),
            () => Assert.Same(LiberationFonts.SansRegular, resolver.Resolve("Liberation Sans", 500, false, out _).Face),
            () => Assert.Same(LiberationFonts.SansBold, resolver.Resolve("Liberation Sans", 600, false, out _).Face),
            () => Assert.Same(LiberationFonts.SansBold, resolver.Resolve("Liberation Sans", 900, false, out _).Face),
            () => Assert.Same(LiberationFonts.SerifBoldItalic, resolver.Resolve("serif", 800, true, out _).Face),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => resolver.Resolve("Theme", 0, false, out _)));
    }

    /// <summary>
    ///     Validates that the calls that take a bold flag give the faces that the calls with the weights 700 and 400 give,
    ///     for the twelve real Liberation faces in the collection, the chain, and the resolver: the existing callers keep
    ///     their results.
    /// </summary>
    [Fact]
    public void Fonts_SystemIntegration_WeightSelection_BoldFlagCalls_EqualTheWeightCalls()
    {
        // Arrange
        var chain = FontFallbackChain.CreateStandard(LiberationFonts.Collection);
        var resolver = new FontResolver(chain);

        foreach (var face in LiberationFonts.Collection.Faces)
        {
            // Act: every face of the collection is found by its flags and by its weight, as the same face
            var byFlags = LiberationFonts.Collection.Find(face.Family, face.IsBold, face.IsItalic);
            var byWeight = LiberationFonts.Collection.Find(face.Family, face.IsBold ? 700 : 400, face.IsItalic);
            var resolvedByFlags = resolver.Resolve(face.Family, face.IsBold, face.IsItalic, out _);
            var resolvedByWeight = resolver.Resolve(face.Family, face.IsBold ? 700 : 400, face.IsItalic, out _);

            // Assert
            Assert.Same(face, byFlags);
            Assert.Same(face, byWeight);
            Assert.Same(face, resolvedByFlags.Face);
            Assert.Equal(resolvedByFlags, resolvedByWeight);
            Assert.Equal(face.IsBold ? 700 : 400, face.Weight);
        }

        // Assert: the default faces of the chain agree as well
        foreach (var (serif, fixedPitch, bold, italic) in new[]
        {
            (false, false, false, false), (true, false, true, false), (false, true, false, true), (false, false, true, true),
        })
        {
            Assert.Same(chain.FindDefault(serif, fixedPitch, bold, italic), chain.FindDefault(serif, fixedPitch, bold ? 700 : 400, italic));
        }
    }
}
