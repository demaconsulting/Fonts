using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Subsystem tests of the FontDiscovery subsystem: the directory scanner and the system font catalog working
///     together on synthetic fonts in temporary directories, without any third-party font file and without depending on
///     the fonts that are installed on the machine that runs the tests.
/// </summary>
public class FontDiscoveryTests
{
    /// <summary>
    ///     Validates that the faces that a scan reports are what the matching of the catalog works on: a scan of two
    ///     folders, then a family lookup that picks the closest style, with the first of two equally good faces winning.
    /// </summary>
    [Fact]
    public void FontDiscovery_Directories_ScanThenFindInFamily_ChoosesTheClosestStyleOfTheScannedFaces()
    {
        // Arrange: a regular face in a folder and a bold face and a duplicate regular face in a second folder
        using var first = new TempFontDirectory();
        using var second = new TempFontDirectory();
        first.Write(DiscoveryTestFonts.Font("Brand"), "Brand-Regular.ttf");
        second.Write(DiscoveryTestFonts.Font("Brand", bold: true), "Brand-Bold.ttf");
        second.Write(DiscoveryTestFonts.Font("Brand"), "Brand-Regular-Copy.ttf");

        // Act
        var faces = FontDirectoryScanner.Scan(new[] { first.Path, second.Path }, cancellationToken: TestContext.Current.CancellationToken);
        var bold = SystemFontCatalog.FindInFamily(faces, "brand", bold: true, italic: false);
        var boldItalic = SystemFontCatalog.FindInFamily(faces, "Brand", bold: true, italic: true);
        var regular = SystemFontCatalog.FindInFamily(faces, "Brand", bold: false, italic: false);

        // Assert: the exact style; the closest style (bold, one flag off, before the regulars, two flags off); and the
        // first of two equal regular faces, in the order of the roots
        Assert.Multiple(
            () => Assert.Equal(3, faces.Count),
            () => Assert.Equal("Brand-Bold.ttf", bold?.FileName),
            () => Assert.Equal("Brand-Bold.ttf", boldItalic?.FileName),
            () => Assert.Equal("Brand-Regular.ttf", regular?.FileName));
    }

    /// <summary>
    ///     Validates the build of a catalog from roots followed by the two tiers of the match: an exact family from the
    ///     scanned faces, and a generic sans-serif family when the requested family is not installed.
    /// </summary>
    [Fact]
    public void FontDiscovery_SystemFonts_CatalogBuildThenMatch_UsesTheScannerAndBothTiers()
    {
        // Arrange: a root that holds a unique family, a well-known generic family, and a damaged file, next to a root
        // that does not exist
        using var root = new TempFontDirectory();
        root.Write(DiscoveryTestFonts.Font("Unique Family"), "Unique.ttf");
        root.Write(DiscoveryTestFonts.Font("Liberation Sans"), "Generic.ttf");
        root.Write(new byte[] { 0x00, 0x01 }, "Damaged.otf");
        var missing = Path.Join(root.Path, "missing");

        // Act
        var catalog = SystemFontCatalog.BuildCatalogFromRoots(new[] { missing, root.Path });
        var exact = SystemFontCatalog.FindBestMatchCore(catalog, "Unique Family", false, false, false, false);
        var generic = SystemFontCatalog.FindBestMatchCore(catalog, "Not Installed", false, false, false, false);
        var none = SystemFontCatalog.FindBestMatchCore(catalog, "Not Installed", false, false, false, true);

        // Assert: both readable fonts are listed, the exact family wins, the generic tier finds the well-known family,
        // and a monospace request finds nothing because no monospace family is present
        Assert.Multiple(
            () => Assert.Equal(2, catalog.Count),
            () => Assert.Equal("Unique.ttf", exact?.FileName),
            () => Assert.Equal("Generic.ttf", generic?.FileName),
            () => Assert.Null(none));
    }

    /// <summary>
    ///     Validates that the embedding permission read by the scan reaches the matching: faces that forbid embedding
    ///     (restricted license, bitmap only) are found without the option and skipped with it, in a collection too.
    /// </summary>
    [Fact]
    public void FontDiscovery_SystemFonts_EmbeddableOnly_ScannedFacesThatForbidEmbeddingAreSkipped()
    {
        // Arrange: a collection of a restricted face and an open face of the same family
        using var root = new TempFontDirectory();
        var restricted = DiscoveryTestFonts.Font("Pair", bold: true, fsType: 0x0002);
        var open = DiscoveryTestFonts.Font("Pair");
        root.Write(SyntheticFontBuilder.Ttc(new[] { restricted, open }), "Pair.ttc");

        // Act
        var catalog = SystemFontCatalog.BuildCatalogFromRoots(new[] { root.Path });
        var anyStyle = SystemFontCatalog.FindInFamily(catalog, "Pair", bold: true, italic: false);
        var embeddable = SystemFontCatalog.FindInFamily(catalog, "Pair", bold: true, italic: false, embeddableOnly: true);

        // Assert: the restricted face is the exact match; with the option the open face of the collection is chosen
        Assert.Multiple(
            () => Assert.Equal(2, catalog.Count),
            () => Assert.Equal(0, anyStyle?.FaceIndex),
            () => Assert.False(anyStyle?.IsEmbeddable),
            () => Assert.Equal(1, embeddable?.FaceIndex),
            () => Assert.True(embeddable?.IsEmbeddable));
    }

    /// <summary>
    ///     Validates that a hostile tree - a link back to the root, a damaged collection header that declares millions of
    ///     faces, garbage with a font extension, and more fonts than the bound allows - is read within its bounds and
    ///     never fails.
    /// </summary>
    [Fact]
    public void FontDiscovery_Directories_HostileTree_IsBoundedAndNeverFails()
    {
        // Arrange
        using var root = new TempFontDirectory();
        root.Write(DiscoveryTestFonts.Font("Good"), "a-good.ttf");
        root.Write(new byte[] { (byte)'t', (byte)'t', (byte)'c', (byte)'f', 0, 1, 0, 0, 0xFF, 0xFF, 0xFF, 0xFF }, "b-huge.ttc");
        root.Write(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04 }, "c-garbage.ttf");
        for (var index = 0; index < 5; index++)
        {
            root.Write(DiscoveryTestFonts.Font("Many"), $"d-many-{index}.ttf");
        }

        // The link is created where the platform allows it; the scan must terminate either way
        DiscoveryTestFonts.TryCreateDirectoryLink(Path.Join(root.Path, "loop"), root.Path);

        // Act
        var all = FontDirectoryScanner.Scan(new[] { root.Path }, trustLinkedFiles: true, cancellationToken: TestContext.Current.CancellationToken);
        var bounded = FontDirectoryScanner.Scan(
            new[] { root.Path },
            new FontScanLimits { MaxFontFiles = 3 },
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert: the damaged files cost nothing but their slot, and the bound keeps the first files in order
        Assert.Multiple(
            () => Assert.Equal(6, all.Count),
            () => Assert.Equal("a-good.ttf", all[0].FileName),
            () => Assert.Equal(new[] { "a-good.ttf" }, bounded.Select(face => face.FileName).ToArray()));
    }
}
