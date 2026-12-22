using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for <see cref="FontDirectoryScanner"/> and <see cref="FontScanLimits"/>. Every test scans a controlled
///     temporary directory populated with synthetic fonts, so none depends on what is installed on the machine running
///     the tests. The link tests create their links without administrator privileges where the platform allows it (a
///     symbolic link on Unix, a junction on Windows) and return early where it does not.
/// </summary>
public class FontDirectoryScannerTests
{
    /// <summary>A regular sans face.</summary>
    private static readonly byte[] Regular = DiscoveryTestFonts.Font("Alpha Sans");

    /// <summary>A bold sans face.</summary>
    private static readonly byte[] Bold = DiscoveryTestFonts.Font("Alpha Sans", bold: true);

    /// <summary>An italic serif face.</summary>
    private static readonly byte[] SerifItalic = DiscoveryTestFonts.Font("Alpha Serif", italic: true);

    /// <summary>A regular fixed-pitch face.</summary>
    private static readonly byte[] Mono = DiscoveryTestFonts.Font("Alpha Mono", fixedPitch: true);

    /// <summary>
    ///     Validates that a scan reports the family, style, and absolute path of each face it finds, reading the headers
    ///     of the fonts.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_SyntheticFonts_ReportsFamilyStyleAndAbsolutePath()
    {
        // Arrange: a directory with a bold sans and an italic serif face
        using var directory = new TempFontDirectory();
        directory.Write(Bold, "Bold.ttf");
        directory.Write(SerifItalic, "SerifItalic.ttf");

        // Act: scan the directory
        var result = Scan(new[] { directory.Path });

        // Assert: each face reports its family, style flags, names, and absolute path
        Assert.Equal(2, result.Count);
        var bold = Assert.Single(result, f => f.Family == "Alpha Sans");
        Assert.True(bold.IsBold);
        Assert.False(bold.IsItalic);
        Assert.False(bold.IsFixedPitch);
        Assert.Equal("Bold", bold.SubfamilyName);
        Assert.Equal(700, bold.WeightClass);
        Assert.Equal(Path.Join(directory.Path, "Bold.ttf"), bold.FilePath);
        Assert.Equal("Bold.ttf", bold.FileName);
        Assert.Equal(0, bold.FaceIndex);
        Assert.Equal("NOASSERTION", bold.License);
        var italic = Assert.Single(result, f => f.Family == "Alpha Serif");
        Assert.True(italic.IsItalic);
        Assert.False(italic.IsBold);
    }

    /// <summary>
    ///     Validates that the result is the same, in the same order, on every scan, and that the order is the traversal
    ///     order - a directory's font files in path order, then its subdirectories in path order - regardless of the
    ///     order the files were created in.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_NestedDirectories_ResultIsDeterministicallyOrdered()
    {
        // Arrange: fonts in nested directories, created out of path order
        using var directory = new TempFontDirectory();
        directory.Write(Mono, "z.ttf");
        directory.Write(Regular, "B.ttf");
        directory.Write(Bold, Path.Join("sub", "a.ttf"));
        directory.Write(SerifItalic, Path.Join("sub", "deeper", "c.ttf"));
        directory.Write(Bold, Path.Join("Another", "m.ttf"));
        directory.Write(Regular, "a.ttf");

        // Act: scan the directory twice
        var first = Scan(new[] { directory.Path });
        var second = Scan(new[] { directory.Path });

        // Assert: both scans give the traversal order, case-insensitive alphabetical (an ordinal order would put
        // B.ttf and Another first)
        var expected = new[]
            {
                "a.ttf", "B.ttf", "z.ttf",
                Path.Join("Another", "m.ttf"),
                Path.Join("sub", "a.ttf"),
                Path.Join("sub", "deeper", "c.ttf"),
            }
            .Select(name => Path.Join(directory.Path, name))
            .ToArray();
        Assert.Equal(expected, first.Select(f => f.FilePath));
        Assert.Equal(expected, second.Select(f => f.FilePath));
    }

    /// <summary>
    ///     Validates that roots are scanned in the order given and that a file reachable from two roots is reported once.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_SeveralRoots_RootOrderKeptAndDuplicatesReportedOnce()
    {
        // Arrange: two directories, one of which is also reachable by a second spelling
        using var first = new TempFontDirectory();
        using var second = new TempFontDirectory();
        first.Write(Regular, "z.ttf");
        second.Write(Bold, "a.ttf");

        // Act: scan the roots, repeating the first one
        var result = Scan(new[] { first.Path, second.Path, first.Path, Path.Join(first.Path, ".") });

        // Assert: root order is kept and each file appears once
        Assert.Equal(
            new[] { Path.Join(first.Path, "z.ttf"), Path.Join(second.Path, "a.ttf") },
            result.Select(f => f.FilePath));
    }

    /// <summary>
    ///     Validates that a bound that is exactly consumed ends the scan before the remaining roots are even enumerated
    ///     (the item that reaches the bound is still used).
    /// </summary>
    /// <param name="maxDirectories">The directory bound.</param>
    /// <param name="maxEntries">The entry bound.</param>
    /// <param name="maxFontFiles">The font file bound.</param>
    /// <param name="maxFaces">The face bound.</param>
    [Theory]
    [InlineData(1, 5_000, 5_000, 5_000)]
    [InlineData(5_000, 1, 5_000, 5_000)]
    [InlineData(5_000, 5_000, 1, 5_000)]
    [InlineData(5_000, 5_000, 5_000, 1)]
    public void FontDirectoryScanner_Scan_BoundReached_RemainingRootsAreNotEnumerated(
        int maxDirectories, int maxEntries, int maxFontFiles, int maxFaces)
    {
        // Arrange: one directory, one entry, one font file, one face: each bound is consumed exactly, never exceeded
        using var directory = new TempFontDirectory();
        directory.Write(Regular, "a.ttf");

        // Act: scan with the roots enumerated lazily, a second root failing if it is ever reached
        var result = FontDirectoryScanner.Scan(
            RootThenFail(directory.Path),
            new FontScanLimits
            {
                MaxDirectories = maxDirectories,
                MaxEntries = maxEntries,
                MaxFontFiles = maxFontFiles,
                MaxFaces = maxFaces,
            },
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert: the face that reached the bound is still reported
        Assert.Equal(Path.Join(directory.Path, "a.ttf"), Assert.Single(result).FilePath);
    }

    /// <summary>
    ///     Validates that a root given more than once does not consume the font-file bound again: only unique files count.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_RepeatedRoot_DuplicatesDoNotConsumeTheFontFileBound()
    {
        // Arrange: two directories with one font file each
        using var first = new TempFontDirectory();
        using var second = new TempFontDirectory();
        first.Write(Regular, "a.ttf");
        second.Write(Bold, "b.ttf");

        // Act: scan with the first root repeated and a bound of two font files
        var result = Scan(new[] { first.Path, first.Path, second.Path }, new FontScanLimits { MaxFontFiles = 2 });

        // Assert: both unique files are reported
        Assert.Equal(
            new[] { Path.Join(first.Path, "a.ttf"), Path.Join(second.Path, "b.ttf") },
            result.Select(f => f.FilePath));
    }

    /// <summary>
    ///     Validates that a collection header declaring more faces than the file can hold is rejected without reading or
    ///     sizing anything from the count, and that a declared count that fits the file is still bounded by the face
    ///     bound (the faces after it are not read).
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_CraftedCollectionHeaders_AreBoundedByTheFileAndTheFaceLimit()
    {
        // Arrange: a collection that declares too many faces for its size, one that declares many, and a plain font
        using var directory = new TempFontDirectory();
        directory.Write(CollectionHeader(uint.MaxValue, 0), "a-huge.ttc");
        directory.Write(CollectionHeader(10_000, 10_000), "b-big.ttc");
        directory.Write(Regular, "z.ttf");

        // Act: scan with a face bound of two
        var result = Scan(new[] { directory.Path }, new FontScanLimits { MaxFaces = 2 });

        // Assert: the huge declaration is rejected (and costs no face); the large one uses up the face bound
        Assert.Empty(result);
        var unbound = Scan(new[] { directory.Path }, new FontScanLimits { MaxFaces = 10_003 });
        Assert.Equal(Path.Join(directory.Path, "z.ttf"), Assert.Single(unbound).FilePath);
    }

    /// <summary>
    ///     Validates that a missing, empty, or <see langword="null"/> root contributes nothing and does not stop the
    ///     other roots from being scanned.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_MissingEmptyAndNullRoots_AreSkipped()
    {
        // Arrange: a directory with one font
        using var directory = new TempFontDirectory();
        directory.Write(Regular, "Regular.ttf");

        // Act: scan the unusable roots before the real one
        var result = Scan(
            new[] { Path.Join(directory.Path, "missing"), string.Empty, null!, "\0invalid", directory.Path });

        // Assert: only the real root contributes
        Assert.Equal(Path.Join(directory.Path, "Regular.ttf"), Assert.Single(result).FilePath);
    }

    /// <summary>
    ///     Validates that the font extensions are recognized in any case, that other files are ignored, and that an
    ///     malformed font file is skipped without hiding its siblings.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_ExtensionsAndMalformedFiles_OnlyWellFormedFontsReported()
    {
        // Arrange: font extensions in several cases, other extensions, and malformed font files
        using var directory = new TempFontDirectory();
        directory.Write(Regular, "a.ttf");
        directory.Write(Regular, "b.OTF");
        directory.Write(Regular, "c.ttc");
        directory.Write(Regular, "d.OtC");
        directory.Write(Regular, "e.woff");
        directory.Write(Regular, "f.txt");
        directory.Write(Regular, "no-extension");
        directory.Write(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04 }, "g.ttf");
        directory.Write(Array.Empty<byte>(), "h.ttf");

        // Act: scan the directory
        var result = Scan(new[] { directory.Path });

        // Assert: only the well-formed fonts with a font extension are reported
        Assert.Equal(
            new[] { "a.ttf", "b.OTF", "c.ttc", "d.OtC" },
            result.Select(f => Path.GetFileName(f.FilePath)));
    }

    /// <summary>
    ///     Validates that the font-file bound stops the collection at the first files of a directory in path order.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_FontFileLimit_KeepsTheFirstFilesInPathOrder()
    {
        // Arrange: four font files, created out of path order
        using var directory = new TempFontDirectory();
        foreach (var name in new[] { "d.ttf", "b.ttf", "a.ttf", "c.ttf" })
        {
            directory.Write(Regular, name);
        }

        // Act: scan with a bound of two font files
        var result = Scan(new[] { directory.Path }, new FontScanLimits { MaxFontFiles = 2 });

        // Assert: the first two files in path order are kept
        Assert.Equal(new[] { "a.ttf", "b.ttf" }, result.Select(f => Path.GetFileName(f.FilePath)));
    }

    /// <summary>
    ///     Validates that a directory's own font files come before those of its subdirectories - so the first of two
    ///     equally good faces is the one in the parent directory - and that the font-file bound counts in that same
    ///     traversal order.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_RootFileAndChildFile_RootFileComesFirstAndCountsFirst()
    {
        // Arrange: a font in the root directory and an equally good one in a subdirectory that sorts earlier
        using var directory = new TempFontDirectory();
        directory.Write(Regular, "z.ttf");
        directory.Write(Regular, Path.Join("a", "a.ttf"));
        var rootFile = Path.Join(directory.Path, "z.ttf");

        // Act: scan without a bound and with a bound of one font file
        var all = Scan(new[] { directory.Path });
        var limited = Scan(new[] { directory.Path }, new FontScanLimits { MaxFontFiles = 1 });

        // Assert: the root file comes first, is found first, and is the one kept by the bound
        Assert.Equal(new[] { rootFile, Path.Join(directory.Path, "a", "a.ttf") }, all.Select(f => f.FilePath));
        Assert.Equal(rootFile, SystemFontCatalog.FindInFamily(all, "Alpha Sans", false, false)?.FilePath);
        Assert.Equal(rootFile, Assert.Single(limited).FilePath);
    }

    /// <summary>
    ///     Validates that the face bound stops the reading, keeping the faces read before it.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_FaceLimit_KeepsTheFirstFaces()
    {
        // Arrange: four font files, created out of path order
        using var directory = new TempFontDirectory();
        foreach (var name in new[] { "d.ttf", "b.ttf", "a.ttf", "c.ttf" })
        {
            directory.Write(Regular, name);
        }

        // Act: scan with a bound of three faces
        var result = Scan(new[] { directory.Path }, new FontScanLimits { MaxFaces = 3 });

        // Assert: the first three faces in path order are kept
        Assert.Equal(new[] { "a.ttf", "b.ttf", "c.ttf" }, result.Select(f => Path.GetFileName(f.FilePath)));
    }

    /// <summary>
    ///     Validates that the directory bound stops the descent: the root's own fonts are kept, the subdirectory's are
    ///     not read.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_DirectoryLimit_StopsTheDescent()
    {
        // Arrange: a font in the root and one in a subdirectory
        using var directory = new TempFontDirectory();
        directory.Write(Regular, "a.ttf");
        directory.Write(Bold, Path.Join("sub", "b.ttf"));

        // Act: scan with a bound of one directory
        var result = Scan(new[] { directory.Path }, new FontScanLimits { MaxDirectories = 1 });

        // Assert: only the root's font is reported
        Assert.Equal(Path.Join(directory.Path, "a.ttf"), Assert.Single(result).FilePath);
    }

    /// <summary>
    ///     Validates that the entry bound counts a directory's entries as a whole: a directory the remaining budget
    ///     cannot cover is not used at all, whatever order the file system lists its entries in, while the complete
    ///     directories before it are kept.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_EntryLimit_StopsTheExamination()
    {
        // Arrange: a directory of three fonts, and a directory with a font and a subdirectory of three fonts
        using var tooBig = new TempFontDirectory();
        foreach (var name in new[] { "a.ttf", "b.ttf", "c.ttf" })
        {
            tooBig.Write(Regular, name);
        }

        using var nested = new TempFontDirectory();
        nested.Write(Regular, "a.ttf");
        foreach (var name in new[] { "x.ttf", "y.ttf", "z.ttf" })
        {
            nested.Write(Bold, Path.Join("sub", name));
        }

        // Act / Assert: three entries do not fit in a budget of one, so none of them is used
        Assert.Empty(Scan(new[] { tooBig.Path }, new FontScanLimits { MaxEntries = 1 }));

        // Act: the root's two entries (a font and the subdirectory) fit; the subdirectory's three do not
        var result = Scan(new[] { nested.Path }, new FontScanLimits { MaxEntries = 2 });

        // Assert: only the root's font is reported
        Assert.Equal(Path.Join(nested.Path, "a.ttf"), Assert.Single(result).FilePath);

        // Act / Assert: with room for everything, the subdirectory is read too
        Assert.Equal(4, Scan(new[] { nested.Path }, new FontScanLimits { MaxEntries = 5 }).Count);
    }

    /// <summary>
    ///     Validates that a bound is at least one, and that the defaults are the documented ones.
    /// </summary>
    [Fact]
    public void FontScanLimits_Properties_RejectLessThanOneAndHaveDocumentedDefaults()
    {
        // Act: create the default bounds
        var defaults = new FontScanLimits();

        // Assert: the defaults are the documented ones and a bound below one is rejected
        Assert.Equal(10_000, defaults.MaxDirectories);
        Assert.Equal(200_000, defaults.MaxEntries);
        Assert.Equal(5_000, defaults.MaxFontFiles);
        Assert.Equal(20_000, defaults.MaxFaces);
        Assert.Throws<ArgumentOutOfRangeException>(() => new FontScanLimits { MaxDirectories = 0 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new FontScanLimits { MaxEntries = -1 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new FontScanLimits { MaxFontFiles = 0 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new FontScanLimits { MaxFaces = 0 });
        Assert.Equal(1, new FontScanLimits { MaxFaces = 1 }.MaxFaces);
    }

    /// <summary>
    ///     Validates that a canceled token ends the scan with <see cref="OperationCanceledException"/>, and that a
    ///     <see langword="null"/> directory list is rejected.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_CanceledTokenAndNullDirectories_Throw()
    {
        // Arrange: a directory with a font and a canceled token
        using var directory = new TempFontDirectory();
        directory.Write(Regular, "Regular.ttf");
        using var canceled = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        canceled.Cancel();

        // Act / Assert: the canceled token and the null directory list are both rejected
        Assert.Throws<OperationCanceledException>(
            () => FontDirectoryScanner.Scan(new[] { directory.Path }, cancellationToken: canceled.Token));
        Assert.Throws<ArgumentNullException>(
            () => FontDirectoryScanner.Scan(null!, cancellationToken: TestContext.Current.CancellationToken));
    }

    /// <summary>
    ///     Validates that a subdirectory that is a link is never followed, whether or not linked files are trusted.
    /// </summary>
    /// <param name="trustLinkedFiles">Whether linked files and roots are trusted.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FontDirectoryScanner_Scan_LinkedSubdirectory_IsNeverFollowed(bool trustLinkedFiles)
    {
        // Arrange: a directory with a font and a link to another directory with a font
        using var outside = new TempFontDirectory();
        outside.Write(Bold, "Outside.ttf");
        using var directory = new TempFontDirectory();
        directory.Write(Regular, "Inside.ttf");
        if (!DiscoveryTestFonts.TryCreateDirectoryLink(Path.Join(directory.Path, "linked"), outside.Path))
        {
            return; // This environment cannot create directory links: nothing more to verify
        }

        // Act: scan the directory
        var result = Scan(new[] { directory.Path }, trustLinkedFiles: trustLinkedFiles);

        // Assert: only the font inside the directory is reported
        Assert.Equal(Path.Join(directory.Path, "Inside.ttf"), Assert.Single(result).FilePath);
    }

    /// <summary>
    ///     Validates that a link cycle (a subdirectory linking back to its own parent) neither hangs the scan nor hides
    ///     the real font beside it.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_LinkBackToParent_TerminatesAndFindsTheFont()
    {
        // Arrange: a directory with a font and a link back to the directory itself
        using var directory = new TempFontDirectory();
        directory.Write(Regular, "Inside.ttf");
        if (!DiscoveryTestFonts.TryCreateDirectoryLink(Path.Join(directory.Path, "loop"), directory.Path))
        {
            return;
        }

        // Act: scan the directory, trusting links
        var result = Scan(new[] { directory.Path }, trustLinkedFiles: true);

        // Assert: the scan ends and reports the font once
        Assert.Equal(Path.Join(directory.Path, "Inside.ttf"), Assert.Single(result).FilePath);
    }

    /// <summary>
    ///     Validates that a root that is a link is refused unless linked files are trusted.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_LinkedRoot_IsRefusedUnlessTrusted()
    {
        // Arrange: a link to a directory with a font
        using var target = new TempFontDirectory();
        target.Write(Regular, "Target.ttf");
        using var holder = new TempFontDirectory();
        var root = Path.Join(holder.Path, "root");
        if (!DiscoveryTestFonts.TryCreateDirectoryLink(root, target.Path))
        {
            return;
        }

        // Act: scan the link without and with trust
        var refused = Scan(new[] { root });
        var trusted = Scan(new[] { root }, trustLinkedFiles: true);

        // Assert: the link is refused unless trusted
        Assert.Empty(refused);
        Assert.Equal("Target.ttf", Path.GetFileName(Assert.Single(trusted).FilePath));
    }

#if NET6_0_OR_GREATER
    /// <summary>
    ///     Validates that a font file that is a link is skipped unless linked files are trusted. File symbolic links
    ///     can be created only on .NET 6 and later, so the test does not exist on the older target frameworks.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_LinkedFile_IsSkippedUnlessTrusted()
    {
        // Arrange: a directory with a plain font and a symbolic link to a font elsewhere
        using var outside = new TempFontDirectory();
        var real = outside.Write(Bold, "Real.ttf");
        using var directory = new TempFontDirectory();
        directory.Write(Regular, "Plain.ttf");
        try
        {
            File.CreateSymbolicLink(Path.Join(directory.Path, "Linked.ttf"), real);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or PlatformNotSupportedException)
        {
            return; // This environment cannot create file symbolic links
        }

        // Act: scan the directory without and with trust
        var skipped = Scan(new[] { directory.Path });
        var trusted = Scan(new[] { directory.Path }, trustLinkedFiles: true);

        // Assert: the linked file is skipped unless trusted
        Assert.Equal(new[] { "Plain.ttf" }, skipped.Select(f => Path.GetFileName(f.FilePath)));
        Assert.Equal(new[] { "Linked.ttf", "Plain.ttf" }, trusted.Select(f => Path.GetFileName(f.FilePath)));
    }
#endif

    /// <summary>
    ///     Validates that every face of a collection file is reported with its own index and metadata, that the
    ///     faces share the file, and that a face whose own tables are malformed is skipped without hiding the others.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_Collection_ReportsEveryReadableFaceWithItsIndex()
    {
        // Arrange: a collection of a regular face, a face without its hmtx table, and a bold italic fixed-pitch face
        using var directory = new TempFontDirectory();
        var broken = SyntheticFontBuilder.MinimalValid().RemoveTable("hmtx").Build();
        var collection = SyntheticFontBuilder.Ttc(new[] { Regular, broken, DiscoveryTestFonts.Font("Beta", bold: true, italic: true, fixedPitch: true) });
        var path = directory.Write(collection, "Collection.ttc");

        // Act: scan the directory
        var result = Scan(new[] { directory.Path });

        // Assert: the readable faces are reported with their own index and metadata, sharing the file
        Assert.Equal(2, result.Count);
        Assert.Equal(new[] { 0, 2 }, result.Select(f => f.FaceIndex));
        Assert.All(result, face => Assert.Equal(path, face.FilePath));
        Assert.Equal("Alpha Sans", result[0].Family);
        Assert.Equal("Beta", result[1].Family);
        Assert.True(result[1].IsBold);
        Assert.True(result[1].IsItalic);
        Assert.True(result[1].IsFixedPitch);
        Assert.Equal((long)collection.Length, result[1].Length);
    }

    /// <summary>
    ///     Validates that a face without a usable <c>name</c> table takes the file name without its extension as its
    ///     family, so that every face has a family.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_FaceWithoutNameTable_UsesTheFileNameAsFamily()
    {
        // Arrange: a font without a family name
        using var directory = new TempFontDirectory();
        directory.Write(DiscoveryTestFonts.Font(family: null), "Nameless.Regular.ttf");

        // Act: scan the directory
        var face = Assert.Single(Scan(new[] { directory.Path }));

        // Assert: the family comes from the file name
        Assert.Equal("Nameless.Regular", face.Family);
        Assert.Equal(string.Empty, face.SubfamilyName);
    }

    /// <summary>
    ///     Validates that a scanned face is a complete file-backed face: it is not held open (the file can be deleted
    ///     after the scan), its coverage and its bytes are read on demand from the file, and the scan does not filter by
    ///     the embedding permission (the face reports it).
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_ScannedFace_IsFileBackedAndNotHeldOpen()
    {
        // Arrange: a font with a restricted embedding permission
        using var directory = new TempFontDirectory();
        var data = DiscoveryTestFonts.Font("Alpha Sans", fsType: 0x0002, codePoints: new[] { 0x41, 0x20AC });
        var path = directory.Write(data, "Restricted.ttf");

        // Act: scan the directory
        var face = Assert.Single(Scan(new[] { directory.Path }));

        // Assert: the face reports its permission, coverage, and bytes from the file
        Assert.False(face.IsEmbeddable);
        Assert.Equal(0x0002, face.FsType);
        Assert.True(face.Covers(0x20AC));
        Assert.False(face.Covers(0x42));
        Assert.Equal(data.Length, face.Length);
        Assert.Equal(data, face.ReadAllBytes());

        // Act / Assert: nothing holds the file: it can be deleted, and the face then reports its data as unavailable
        File.Delete(path);
        Assert.Throws<FileNotFoundException>(() => face.Open());
    }

    /// <summary>
    ///     Builds a collection header declaring a face count, followed by an offset table of the given length whose
    ///     entries all point at the start of the file (so no face parses).
    /// </summary>
    /// <param name="declaredCount">The face count to declare.</param>
    /// <param name="tableEntries">The number of offset-table entries to include.</param>
    /// <returns>The file bytes.</returns>
    private static byte[] CollectionHeader(uint declaredCount, int tableEntries)
    {
        var bytes = new byte[12 + (tableEntries * 4)];
        bytes[0] = (byte)'t';
        bytes[1] = (byte)'t';
        bytes[2] = (byte)'c';
        bytes[3] = (byte)'f';
        bytes[5] = 1; // version 1.0
        bytes[8] = (byte)(declaredCount >> 24);
        bytes[9] = (byte)(declaredCount >> 16);
        bytes[10] = (byte)(declaredCount >> 8);
        bytes[11] = (byte)declaredCount;
        return bytes;
    }

    /// <summary>
    ///     Yields a root and then throws, so that a scan that asks for a root after the first shows that it went on past
    ///     a bound that it had reached.
    /// </summary>
    /// <param name="root">The first root.</param>
    /// <returns>The roots.</returns>
    private static IEnumerable<string> RootThenFail(string root)
    {
        yield return root;
        throw new InvalidOperationException("The scan went on past a bound that was reached.");
    }

    /// <summary>
    ///     Scans with the test's cancellation token.
    /// </summary>
    /// <param name="directories">The roots to scan.</param>
    /// <param name="limits">The bounds, or <see langword="null"/> for the defaults.</param>
    /// <param name="trustLinkedFiles">Whether linked files and roots are trusted.</param>
    /// <returns>The faces found.</returns>
    private static IReadOnlyList<FontFace> Scan(
        IEnumerable<string> directories,
        FontScanLimits? limits = null,
        bool trustLinkedFiles = false) =>
        FontDirectoryScanner.Scan(directories, limits, trustLinkedFiles, TestContext.Current.CancellationToken);
}
