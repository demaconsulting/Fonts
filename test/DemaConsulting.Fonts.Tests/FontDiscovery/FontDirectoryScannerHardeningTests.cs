using System.Runtime.InteropServices;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Tests of the size bound of <see cref="FontScanLimits"/> (<see cref="FontScanLimits.MaxFileBytes"/>) and of the
///     identification of the same file under several path spellings by <see cref="FontDirectoryScanner"/>. Every test
///     scans a controlled temporary directory, so none depends on what is installed on the machine.
/// </summary>
public class FontDirectoryScannerHardeningTests
{
    /// <summary>
    ///     Validates that the size bound has the documented default and is validated like the other bounds.
    /// </summary>
    [Fact]
    public void FontScanLimits_MaxFileBytes_HasDocumentedDefaultAndRejectsLessThanOne()
    {
        // Act: create the default bounds
        var defaults = new FontScanLimits();

        // Assert: 256 MiB by default; one is the smallest bound; anything below is rejected
        Assert.Equal(268_435_456L, defaults.MaxFileBytes);
        Assert.Equal(1L, new FontScanLimits { MaxFileBytes = 1 }.MaxFileBytes);
        Assert.Equal(long.MaxValue, new FontScanLimits { MaxFileBytes = long.MaxValue }.MaxFileBytes);
        Assert.Throws<ArgumentOutOfRangeException>(() => new FontScanLimits { MaxFileBytes = 0 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new FontScanLimits { MaxFileBytes = -1 });
    }

    /// <summary>
    ///     Validates that a font file of exactly the bound is accepted, that one byte more is skipped, and that the
    ///     scan goes on with the files after the oversized one (the bound excludes a file, it does not end the scan).
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_FileSizeBound_AcceptsTheBoundAndSkipsLargerFiles()
    {
        // Arrange: a font of n bytes, a copy with one trailing byte more (still a valid font), and another font of n bytes
        var font = DiscoveryTestFonts.Font("Small");
        var larger = font.Concat(new byte[] { 0 }).ToArray();
        using var directory = new TempFontDirectory();
        directory.Write(font, "A.ttf");
        directory.Write(larger, "B.ttf");
        directory.Write(font, "C.ttf");

        // Act: scan with the bound at n bytes
        var result = Scan(new[] { directory.Path }, new FontScanLimits { MaxFileBytes = font.Length });

        // Assert: the files at the bound are accepted, the larger one is skipped, and the scan went on after it
        Assert.Equal(new[] { "A.ttf", "C.ttf" }, result.Select(face => Path.GetFileName(face.FilePath)));
    }

    /// <summary>
    ///     Validates that a font file that is skipped for its size does not use up the bound on font files.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_OversizedFile_DoesNotConsumeTheFontFileBound()
    {
        // Arrange: an oversized file that sorts first, and a good one
        var font = DiscoveryTestFonts.Font("Small");
        using var directory = new TempFontDirectory();
        directory.Write(font.Concat(new byte[] { 0 }).ToArray(), "A-Big.ttf");
        directory.Write(font, "B.ttf");

        // Act: scan with room for one font file only
        var result = Scan(new[] { directory.Path }, new FontScanLimits { MaxFontFiles = 1, MaxFileBytes = font.Length });

        // Assert: the good file is the one that is accepted
        Assert.Equal("B.ttf", Path.GetFileName(Assert.Single(result).FilePath));
    }

    /// <summary>
    ///     Validates that a collection file is bounded as a whole: its length is the length of the file, not of a face.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_CollectionFile_IsBoundedByTheLengthOfTheWholeFile()
    {
        // Arrange: a collection of two faces
        var collection = SyntheticFontBuilder.Ttc(new[] { DiscoveryTestFonts.Font("A"), DiscoveryTestFonts.Font("B") });
        using var directory = new TempFontDirectory();
        directory.Write(collection, "Collection.ttc");

        // Act: scan with the bound one byte below and exactly at the length of the file
        var below = Scan(new[] { directory.Path }, new FontScanLimits { MaxFileBytes = collection.Length - 1 });
        var exact = Scan(new[] { directory.Path }, new FontScanLimits { MaxFileBytes = collection.Length });

        // Assert: the file is skipped below its length and both faces are accepted at it
        Assert.Empty(below);
        Assert.Equal(2, exact.Count);
    }

    /// <summary>
    ///     Validates that the size bound of the scan also bounds the later use of a face: a file that grew past the bound
    ///     after it was scanned is not read into an array, and its stream can still be opened.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_ScannedFace_ReadAllBytesRefusesAFileThatGrewPastTheBound()
    {
        // Arrange: a font that is within the bound when it is scanned
        var font = DiscoveryTestFonts.Font("Growing");
        using var directory = new TempFontDirectory();
        var path = directory.Write(font, "Growing.ttf");
        var face = Assert.Single(Scan(new[] { directory.Path }, new FontScanLimits { MaxFileBytes = font.Length + 10 }));
        Assert.Equal(font, face.ReadAllBytes());

        // Act: the file grows past the bound after the scan
        File.WriteAllBytes(path, font.Concat(new byte[11]).ToArray());

        // Assert: the array is refused with an IOException that names the limit, while the stream is still available
        var exception = Assert.Throws<IOException>(() => face.ReadAllBytes());
        Assert.Contains((font.Length + 10).ToString(System.Globalization.CultureInfo.InvariantCulture), exception.Message);
        using var stream = face.Open();
        Assert.Equal(font.Length + 11, stream.Length);
    }

    /// <summary>
    ///     Validates that an ordinary font is far below the default size bound and is accepted.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_OrdinaryFontOnTheDefaultLimits_IsAccepted()
    {
        // Arrange: an ordinary font
        using var directory = new TempFontDirectory();
        directory.Write(DiscoveryTestFonts.Font("Ordinary"), "Ordinary.ttf");

        // Act: scan with the default bounds
        var result = Scan(new[] { directory.Path });

        // Assert: an ordinary font is far below the default bound
        Assert.Single(result);
    }

    /// <summary>
    ///     Validates that the same files reached through alternate spellings of a root (a trailing separator, a
    ///     <c>.</c> segment, a <c>..</c> segment, a repeated root) are reported once, under the path of the first
    ///     spelling, and do not use up the bounds more than once.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_AlternateRootSpellings_ReportEachFileOnceUnderTheFirstPath()
    {
        // Arrange: two fonts, an empty subdirectory to spell a root with a parent segment, and the spellings
        using var directory = new TempFontDirectory();
        var font = DiscoveryTestFonts.Font("Spelling");
        directory.Write(font, "a.ttf");
        directory.Write(font, "b.ttf");
        Directory.CreateDirectory(Path.Join(directory.Path, "empty"));
        var spellings = new[]
        {
            directory.Path,
            directory.Path + Path.DirectorySeparatorChar,
            Path.Join(directory.Path, "."),
            Path.Join(directory.Path, "empty", ".."),
            directory.Path,
        };

        // Act: scan every spelling, and scan again with room for two font files only
        var result = Scan(spellings);
        var bounded = Scan(spellings, new FontScanLimits { MaxFontFiles = 2 });

        // Assert: each file is reported once under the first spelling, and the repeats did not use up the bound
        var expected = new[] { Path.Join(directory.Path, "a.ttf"), Path.Join(directory.Path, "b.ttf") };
        Assert.Equal(expected, result.Select(face => face.FilePath));
        Assert.Equal(expected, bounded.Select(face => face.FilePath));
    }

    /// <summary>
    ///     Validates that, on the platforms whose file systems are case-insensitive by default (Windows and macOS), a
    ///     root that is spelled in another case names the same files, so they are reported once, under the first path.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_CaseVariantRoot_OnCaseInsensitivePlatforms_ReportsEachFileOnce()
    {
        // Arrange: skip where the platform compares paths case-sensitively
        Assert.SkipUnless(HasCaseInsensitiveFileSystem(), "The file system of this platform is case-sensitive.");
        using var directory = new TempFontDirectory();
        directory.Write(DiscoveryTestFonts.Font("Case"), "Case.ttf");
        var variant = directory.Path.ToUpperInvariant();
        Assert.True(Directory.Exists(variant), "the case variant of the temporary directory is the same directory");

        // Act: scan both spellings, then with room for one font file only
        var result = Scan(new[] { directory.Path, variant });
        var bounded = Scan(new[] { variant, directory.Path }, new FontScanLimits { MaxFontFiles = 1 });

        // Assert: the file is reported once, under the path of the first spelling that reached it
        Assert.Equal(Path.Join(directory.Path, "Case.ttf"), Assert.Single(result).FilePath);
        Assert.Equal(Path.Join(variant, "Case.ttf"), Assert.Single(bounded).FilePath);
    }

    /// <summary>
    ///     Validates that, on the platforms whose file systems are case-sensitive by default, two files whose names
    ///     differ only in case are two files, and both are reported.
    /// </summary>
    [Fact]
    public void FontDirectoryScanner_Scan_CaseVariantNames_OnCaseSensitivePlatforms_AreDifferentFiles()
    {
        // Arrange: skip where the platform compares paths case-insensitively
        Assert.SkipUnless(!HasCaseInsensitiveFileSystem(), "The file system of this platform is case-insensitive.");
        using var directory = new TempFontDirectory();
        directory.Write(DiscoveryTestFonts.Font("Lower"), "font.ttf");
        directory.Write(DiscoveryTestFonts.Font("Upper"), "FONT.ttf");

        // Act: scan the directory
        var result = Scan(new[] { directory.Path });

        // Assert: both files are reported
        Assert.Equal(new[] { "FONT.ttf", "font.ttf" }, result.Select(face => Path.GetFileName(face.FilePath)));
    }

    /// <summary>
    ///     Validates, as the subsystem sees it, that a scan skips an oversized font file and still offers the other fonts
    ///     of the folder to the matching.
    /// </summary>
    [Fact]
    public void FontDiscovery_Directories_OversizedFile_IsSkippedAndTheScanGoesOn()
    {
        // Arrange: an oversized font of one family, and an ordinary font of another family
        var font = DiscoveryTestFonts.Font("Ordinary");
        using var directory = new TempFontDirectory();
        directory.Write(DiscoveryTestFonts.Font("Enormous").Concat(new byte[100]).ToArray(), "A-Enormous.ttf");
        directory.Write(font, "B-Ordinary.ttf");

        // Act: scan with a size bound that the first font exceeds, then look both families up
        var faces = Scan(new[] { directory.Path }, new FontScanLimits { MaxFileBytes = font.Length + 50 });
        var enormous = SystemFontCatalog.FindInFamily(faces, "Enormous", bold: false, italic: false);
        var ordinary = SystemFontCatalog.FindInFamily(faces, "Ordinary", bold: false, italic: false);

        // Assert: only the ordinary font is offered
        Assert.Null(enormous);
        Assert.NotNull(ordinary);
    }

    /// <summary>
    ///     Reports whether the platform of the test run compares file paths case-insensitively by default.
    /// </summary>
    /// <returns><see langword="true"/> on Windows and macOS.</returns>
    private static bool HasCaseInsensitiveFileSystem() =>
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows) || RuntimeInformation.IsOSPlatform(OSPlatform.OSX);

    /// <summary>
    ///     Scans with the test's cancellation token.
    /// </summary>
    /// <param name="directories">The roots to scan.</param>
    /// <param name="limits">The bounds, or <see langword="null"/> for the defaults.</param>
    /// <returns>The faces found.</returns>
    private static IReadOnlyList<FontFace> Scan(IEnumerable<string> directories, FontScanLimits? limits = null) =>
        FontDirectoryScanner.Scan(directories, limits, false, TestContext.Current.CancellationToken);
}
