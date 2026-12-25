using System.Reflection;
#if NET
using System.Runtime.Loader;
#endif
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for <see cref="SystemFontCatalog"/>. The scoring tests (exact family match, generic-bucket fallback, no
///     match, and the embeddable-only option) exercise the matching over a fully synthetic, injected candidate list, so
///     they never depend on what is installed on the machine running the tests. The scan-tolerance tests exercise the
///     catalog build against controlled temporary directories, likewise never depending on the real font directories of
///     the host. The opt-in and first-access tests load a fresh copy of the library, because the catalog is built once
///     per process.
/// </summary>
public class SystemFontCatalogTests
{
    /// <summary>
    ///     Validates that a subdirectory link that cycles back to an ancestor directory does not cause font scanning to
    ///     hang, and that a sibling real font file is still discovered. Returns early (rather than failing) when the
    ///     current process lacks the privilege to create a directory link.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_Faces_LinkCycleInScanDirectory_DoesNotHangAndSiblingFontStillFound()
    {
        // Arrange: root/Valid.ttf plus root/loop -> root (a linked subdirectory cycling back to its own ancestor)
        using var root = new TempFontDirectory();
        root.Write(DiscoveryTestFonts.Font(), "Valid.ttf");
        if (!DiscoveryTestFonts.TryCreateDirectoryLink(Path.Join(root.Path, "loop"), root.Path))
        {
            // This process/environment cannot create directory links: nothing more to verify here
            return;
        }

        // Act
        var result = SystemFontCatalog.BuildCatalogFromRoots(new[] { root.Path });

        // Assert: the scan terminated and the real font sibling to the link was still discovered
        Assert.Equal(Path.Join(root.Path, "Valid.ttf"), Assert.Single(result).FilePath);
    }

    /// <summary>
    ///     Validates that an exact (case-insensitive) family-name match is found and preferred over any generic-bucket
    ///     candidate, even when the case of the query and the catalog entry differ.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindBestMatch_ExactFamilyNameCaseInsensitive_ReturnsMatch()
    {
        // Arrange: a regular face of another family and a bold face of the requested family
        var candidates = new[]
        {
            DiscoveryTestFonts.Face("Some Other Family", name: "other.ttf"),
            DiscoveryTestFonts.Face("My Custom Font", bold: true, name: "custom-bold.ttf"),
        };

        // Act: look up the family in a different case
        var match = SystemFontCatalog.FindBestMatchCore(
            candidates, "my custom font", bold: true, italic: false, serif: false, fixedPitch: false);

        // Assert: the exact family match is returned
        Assert.Equal("custom-bold.ttf", match?.FileName);
    }

    /// <summary>
    ///     Validates that, among multiple style variants of the same exactly matched family, the variant minimizing
    ///     mismatched bold/italic flags is preferred, even when no variant is an exact style match.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindBestMatch_ExactFamilyStyleMismatch_PrefersClosestStyleVariant()
    {
        // Arrange: only Regular and Bold variants exist; Bold Italic is requested
        var candidates = new[]
        {
            DiscoveryTestFonts.Face("My Custom Font", name: "custom-regular.ttf"),
            DiscoveryTestFonts.Face("My Custom Font", bold: true, name: "custom-bold.ttf"),
        };

        // Act: look up Bold Italic (Bold mismatches by one flag, Regular by two)
        var match = SystemFontCatalog.FindBestMatchCore(
            candidates, "My Custom Font", bold: true, italic: true, serif: false, fixedPitch: false);

        // Assert: the closest variant is returned
        Assert.Equal("custom-bold.ttf", match?.FileName);
    }

    /// <summary>
    ///     Validates that, when no exact family match exists, the generic sans-serif bucket's well-known family list is
    ///     searched and the first one actually present is returned.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindBestMatch_NoExactFamily_FallsBackToGenericSansBucket()
    {
        // Arrange: an unrelated family and two well-known sans-serif families
        var candidates = new[]
        {
            DiscoveryTestFonts.Face("Some Unrelated Family", name: "unrelated.ttf"),
            DiscoveryTestFonts.Face("DejaVu Sans", name: "second-choice.ttf"),
            DiscoveryTestFonts.Face("Arial", name: "arial.ttf"),
        };

        // Act: look up an unknown family
        var match = SystemFontCatalog.FindBestMatchCore(
            candidates, "Totally Unknown Font", bold: false, italic: false, serif: false, fixedPitch: false);

        // Assert: Arial comes first in the list of well-known sans-serif families, whatever the order of the candidates
        Assert.Equal("arial.ttf", match?.FileName);
    }

    /// <summary>
    ///     Validates that, when a serif design is requested and no exact family match exists, the generic serif bucket's
    ///     well-known family list is searched.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindBestMatch_NoExactFamily_FallsBackToGenericSerifBucket()
    {
        // Arrange: an unrelated family and a well-known serif family
        var candidates = new[]
        {
            DiscoveryTestFonts.Face("Some Unrelated Family", name: "unrelated.ttf"),
            DiscoveryTestFonts.Face("Times New Roman", name: "times.ttf"),
        };

        // Act: look up an unknown family as a serif design
        var match = SystemFontCatalog.FindBestMatchCore(
            candidates, "Totally Unknown Font", bold: false, italic: false, serif: true, fixedPitch: false);

        // Assert: the serif family is returned
        Assert.Equal("times.ttf", match?.FileName);
    }

    /// <summary>
    ///     Validates that, when a fixed-pitch design is requested and no exact family match exists, the generic monospace
    ///     bucket's well-known family list is searched, and that fixed pitch takes priority over serif.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindBestMatch_NoExactFamily_FallsBackToGenericFixedPitchBucket()
    {
        // Arrange: an unrelated family, a serif family, and a fixed-pitch family
        var candidates = new[]
        {
            DiscoveryTestFonts.Face("Some Unrelated Family", name: "unrelated.ttf"),
            DiscoveryTestFonts.Face("Times New Roman", name: "times.ttf"),
            DiscoveryTestFonts.Face("Courier New", fixedPitch: true, name: "courier.ttf"),
        };

        // Act: look up an unknown family as a serif, fixed-pitch design
        var match = SystemFontCatalog.FindBestMatchCore(
            candidates, "Totally Unknown Font", bold: false, italic: false, serif: true, fixedPitch: true);

        // Assert: the fixed-pitch family is returned
        Assert.Equal("courier.ttf", match?.FileName);
    }

    /// <summary>
    ///     Validates that an empty candidate list always returns <see langword="null"/>.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindBestMatch_EmptyCandidateList_ReturnsNull()
    {
        // Arrange: an empty candidate list
        // Act: look up a family
        var match = SystemFontCatalog.FindBestMatchCore(
            Array.Empty<FontFace>(), "Anything", bold: false, italic: false, serif: false, fixedPitch: false);

        // Assert: nothing is found
        Assert.Null(match);
    }

    /// <summary>
    ///     Validates that a <see langword="null"/> family-name hint still resolves through the generic tier instead of
    ///     throwing.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindBestMatch_NullFamilyHint_FallsThroughToGenericBucket()
    {
        // Arrange: an unrelated family and a well-known sans-serif family
        var candidates = new[]
        {
            DiscoveryTestFonts.Face("Some Wholly Unrelated Family", name: "unrelated.ttf"),
            DiscoveryTestFonts.Face("Arial", name: "arial.ttf"),
        };

        // Act: look up a null family name
        var match = SystemFontCatalog.FindBestMatchCore(candidates, null, false, false, false, false);

        // Assert: the generic tier answers, and an empty list still gives nothing
        Assert.Equal("arial.ttf", match?.FileName);
        Assert.Null(SystemFontCatalog.FindBestMatchCore(Array.Empty<FontFace>(), null, false, false, false, false));
    }

    /// <summary>
    ///     Validates that the public <see cref="SystemFontCatalog.FindBestMatch(string?, bool, bool, bool, bool, bool)"/> accepts a <see langword="null"/> hint
    ///     (the parameter is nullable) and answers exactly as for a hint that matches no family.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindBestMatch_NullFamilyHint_BehavesLikeUnknownFamily()
    {
        // Act: look up a null hint and a family that no system has
        var nullHint = SystemFontCatalog.FindBestMatch(null, bold: false, italic: false, serif: false, fixedPitch: false);
        var unknown = SystemFontCatalog.FindBestMatch(
            "Totally-Unlikely-Font-Name-Nonexistent", bold: false, italic: false, serif: false, fixedPitch: false);

        // Assert: both skip the exact tier and reach the same generic answer, without throwing
        Assert.Equal(unknown?.FilePath, nullHint?.FilePath);
        Assert.Equal(unknown?.FaceIndex, nullHint?.FaceIndex);
    }

    /// <summary>
    ///     Validates that a non-empty candidate list with no exact family match and no generic-bucket match either (none
    ///     of the well-known bucket family names are present) returns <see langword="null"/>.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindBestMatch_NoFamilyAndNoBucketMatch_ReturnsNull()
    {
        // Arrange: a single unrelated family
        var candidates = new[] { DiscoveryTestFonts.Face("Some Wholly Unrelated Family") };

        // Act: look up an unknown family
        var match = SystemFontCatalog.FindBestMatchCore(
            candidates, "Totally Unknown Font", bold: false, italic: false, serif: false, fixedPitch: false);

        // Assert: nothing is found
        Assert.Null(match);
    }

    /// <summary>
    ///     Validates that a face that forbids embedding is ignored when only embeddable faces are wanted: an exact family
    ///     match falls back to another embeddable face of the family, and a family whose faces all forbid embedding is
    ///     treated as not installed.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindInFamily_EmbeddableOnly_SkipsFacesThatForbidEmbedding()
    {
        // Arrange: a restricted bold face and an embeddable regular face of one family, and a restricted-only family
        var candidates = new[]
        {
            DiscoveryTestFonts.Face("Alpha", bold: true, fsType: 0x0002, name: "alpha-bold-restricted.ttf"),
            DiscoveryTestFonts.Face("Alpha", name: "alpha-regular.ttf"),
            DiscoveryTestFonts.Face("Beta", fsType: 0x0200, name: "beta-bitmap-only.ttf"),
        };

        // Act / Assert: without the option the restricted face is the exact style match; with it, the closest
        // embeddable face wins
        Assert.Equal("alpha-bold-restricted.ttf", SystemFontCatalog.FindInFamily(candidates, "Alpha", true, false)?.FileName);
        Assert.Equal("alpha-regular.ttf", SystemFontCatalog.FindInFamily(candidates, "Alpha", true, false, embeddableOnly: true)?.FileName);
        Assert.Equal("beta-bitmap-only.ttf", SystemFontCatalog.FindInFamily(candidates, "Beta", false, false)?.FileName);
        Assert.Null(SystemFontCatalog.FindInFamily(candidates, "Beta", false, false, embeddableOnly: true));
    }

    /// <summary>
    ///     Validates that the embeddable-only option applies to both tiers of the best-match search: a restricted exact
    ///     match is passed over for the generic bucket, and a restricted generic family is passed over for the next one.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindBestMatch_EmbeddableOnly_AppliesToBothTiers()
    {
        // Arrange: a restricted exact family, a restricted generic family, and an embeddable generic family
        var candidates = new[]
        {
            DiscoveryTestFonts.Face("Custom", fsType: 0x0002, name: "custom-restricted.ttf"),
            DiscoveryTestFonts.Face("Arial", fsType: 0x0002, name: "arial-restricted.ttf"),
            DiscoveryTestFonts.Face("Helvetica", name: "helvetica.ttf"),
        };

        // Act / Assert: the restricted faces are used unless only embeddable faces are wanted
        Assert.Equal(
            "custom-restricted.ttf",
            SystemFontCatalog.FindBestMatchCore(candidates, "Custom", false, false, false, false)?.FileName);
        Assert.Equal(
            "helvetica.ttf",
            SystemFontCatalog.FindBestMatchCore(candidates, "Custom", false, false, false, false, embeddableOnly: true)?.FileName);
        Assert.Null(SystemFontCatalog.FindBestMatchCore(
            new[] { candidates[0], candidates[1] }, "Custom", false, false, false, false, embeddableOnly: true));
    }

    /// <summary>
    ///     Validates that scanning a set of roots including a nonexistent directory does not throw, and that a sibling,
    ///     existing root's fonts are still discovered normally.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_Faces_MissingScanDirectory_SkippedWithoutThrowing()
    {
        // Arrange: a valid root and a nonexistent one
        using var valid = new TempFontDirectory();
        valid.Write(DiscoveryTestFonts.Font(), "Valid.ttf");
        var missing = Path.Join(Path.GetTempPath(), "fonts-test-missing-" + Guid.NewGuid());

        // Act: build the catalog from both roots
        var result = SystemFontCatalog.BuildCatalogFromRoots(new[] { missing, valid.Path });

        // Assert: the valid root's font is found
        Assert.Contains(result, f => f.FilePath == Path.Join(valid.Path, "Valid.ttf"));
    }

    /// <summary>
    ///     Validates that a malformed candidate file (garbage bytes with a recognized font extension) is silently
    ///     skipped, while a sibling valid font file in the same directory is still discovered.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_Faces_MalformedCandidateFile_SkippedWithoutThrowing()
    {
        // Arrange: a garbage file and a valid font
        using var root = new TempFontDirectory();
        root.Write(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04 }, "Garbage.ttf");
        root.Write(DiscoveryTestFonts.Font(), "Valid.ttf");

        // Act: build the catalog
        var result = SystemFontCatalog.BuildCatalogFromRoots(new[] { root.Path });

        // Assert: only the valid font is found
        Assert.Equal(Path.Join(root.Path, "Valid.ttf"), Assert.Single(result).FilePath);
    }

    /// <summary>
    ///     Validates that truncated and structurally inconsistent fonts are skipped by the catalog build.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_Faces_TruncatedAndInconsistentHeaders_AreSkipped()
    {
        // Arrange: truncated, empty, and inconsistent fonts and a valid font
        using var root = new TempFontDirectory();
        var valid = DiscoveryTestFonts.Font();
        root.Write(valid.Take(40).ToArray(), "Truncated.ttf");
        root.Write(SyntheticFontBuilder.Ttc(new[] { valid }).Take(14).ToArray(), "TruncatedTtc.ttc");
        root.Write(Array.Empty<byte>(), "Empty.otf");
        var ottoWithoutCff = (byte[])valid.Clone();
        ottoWithoutCff[0] = (byte)'O';
        ottoWithoutCff[1] = (byte)'T';
        ottoWithoutCff[2] = (byte)'T';
        ottoWithoutCff[3] = (byte)'O';
        root.Write(ottoWithoutCff, "OttoWithoutCff.otf");
        root.Write(valid, "Valid.ttf");

        // Act: build the catalog
        var result = SystemFontCatalog.BuildCatalogFromRoots(new[] { root.Path });

        // Assert: only the valid font is found
        Assert.Equal(Path.Join(root.Path, "Valid.ttf"), Assert.Single(result).FilePath);
    }

    /// <summary>
    ///     Validates that the catalog build does not filter by the embedding permission: a face that forbids embedding is
    ///     listed and says so, so that the caller decides.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_Faces_FaceThatForbidsEmbedding_IsListedAndReportsIt()
    {
        // Arrange: a font that forbids embedding and one that allows it
        using var root = new TempFontDirectory();
        root.Write(DiscoveryTestFonts.Font("Restricted", fsType: 0x0002), "Restricted.ttf");
        root.Write(DiscoveryTestFonts.Font("Open"), "Open.ttf");

        // Act: build the catalog
        var result = SystemFontCatalog.BuildCatalogFromRoots(new[] { root.Path });

        // Assert: both are listed, each reporting its permission
        Assert.Equal(2, result.Count);
        Assert.False(Assert.Single(result, f => f.Family == "Restricted").IsEmbeddable);
        Assert.True(Assert.Single(result, f => f.Family == "Open").IsEmbeddable);
    }

    /// <summary>
    ///     Validates that the metadata of the faces that the catalog build reports (headers only) is the same as that of
    ///     the faces of the same files read directly, for synthetic faces and both faces of a collection.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_Faces_HeaderOnlyScan_MatchesDirectReadForSyntheticFacesAndCollections()
    {
        // Arrange: a single font and a collection of two faces
        using var root = new TempFontDirectory();
        var regular = DiscoveryTestFonts.Font("Alpha");
        var boldItalic = DiscoveryTestFonts.Font("Beta", bold: true, italic: true, fixedPitch: true);
        root.Write(regular, "Single.ttf");
        root.Write(SyntheticFontBuilder.Ttc(new[] { regular, boldItalic }), "Collection.ttc");

        // Act: build the catalog
        var result = SystemFontCatalog.BuildCatalogFromRoots(new[] { root.Path });

        // Assert: every entry matches the face read directly from the same file
        Assert.Equal(3, result.Count);
        foreach (var entry in result)
        {
            var direct = FontFace.FromFile(entry.FilePath!, entry.FaceIndex);
            Assert.Equal(direct.Family, entry.Family);
            Assert.Equal(direct.SubfamilyName, entry.SubfamilyName);
            Assert.Equal(direct.IsBold, entry.IsBold);
            Assert.Equal(direct.IsItalic, entry.IsItalic);
            Assert.Equal(direct.IsFixedPitch, entry.IsFixedPitch);
            Assert.Equal(direct.WeightClass, entry.WeightClass);
        }

        Assert.Contains(result, e => e.Family == "Beta" && e.FaceIndex == 1 && e.IsBold && e.IsItalic && e.IsFixedPitch);
    }

    /// <summary>
    ///     Validates that the catalog build reports exactly the metadata that the bundled fonts declare, for every real
    ///     bundled font written to a directory.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_Faces_HeaderOnlyScan_MatchesBundledFonts()
    {
        // Arrange: every bundled font written to a directory
        using var root = new TempFontDirectory();
        foreach (var bundled in BundledFontData.Faces)
        {
            root.Write(bundled.ReadAllBytes(), bundled.FileName);
        }

        // Act: build the catalog
        var result = SystemFontCatalog.BuildCatalogFromRoots(new[] { root.Path });

        // Assert: every entry reports the metadata of the bundled face
        Assert.Equal(BundledFontData.Faces.Count, result.Count);
        foreach (var bundled in BundledFontData.Faces)
        {
            var entry = Assert.Single(result, f => f.FileName == bundled.FileName);
            Assert.Equal(bundled.Family, entry.Family);
            Assert.Equal(bundled.SubfamilyName, entry.SubfamilyName);
            Assert.Equal(bundled.IsBold, entry.IsBold);
            Assert.Equal(bundled.IsItalic, entry.IsItalic);
            Assert.Equal(bundled.IsFixedPitch, entry.IsFixedPitch);
            Assert.Equal(bundled.WeightClass, entry.WeightClass);
            Assert.Equal(bundled.IsSerif, entry.IsSerif);
            Assert.Equal(bundled.FsType, entry.FsType);
            Assert.Equal(bundled.Sha256, entry.Sha256);
        }
    }

    /// <summary>
    ///     Validates that <see cref="SystemFontCatalog.FindInFamily(IReadOnlyList{FontFace}, string, bool, bool, bool)"/> matches the family exactly and case-insensitively,
    ///     and finds the exact style, and otherwise a face of the right italic state in the nearest weight.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindInFamily_ExactFamilyClosestStyle_FirstWinsTie()
    {
        // Arrange: faces of one family in several styles, in different cases, and another family
        var faces = new[]
        {
            DiscoveryTestFonts.Face("Other", name: "other.ttf"),
            DiscoveryTestFonts.Face("Alpha", bold: true, italic: true, name: "alpha-bi.ttf"),
            DiscoveryTestFonts.Face("Alpha", bold: true, name: "alpha-b.ttf"),
            DiscoveryTestFonts.Face("ALPHA", italic: true, name: "alpha-i.ttf"),
        };

        // Act / Assert: the exact style, then the closest style, are found
        Assert.Equal("alpha-bi.ttf", SystemFontCatalog.FindInFamily(faces, "alpha", true, true)?.FileName);
        Assert.Equal("alpha-b.ttf", SystemFontCatalog.FindInFamily(faces, "Alpha", true, false)?.FileName);

        // Regular is wanted but absent: the italic state is matched first, so the only non-italic face (Bold) wins and
        // not the Italic face, which would also differ by one flag
        Assert.Equal("alpha-b.ttf", SystemFontCatalog.FindInFamily(faces, "Alpha", false, false)?.FileName);
    }

    /// <summary>
    ///     Validates that <see cref="SystemFontCatalog.FindInFamily(IReadOnlyList{FontFace}, string, bool, bool, bool)"/> never substitutes another family, and rejects
    ///     <see langword="null"/> arguments.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_FindInFamily_UnknownFamilyOrEmptyList_ReturnsNullAndNullArgumentsThrow()
    {
        // Arrange: a single face of one family
        var faces = new[] { DiscoveryTestFonts.Face("Arial", name: "arial.ttf") };

        // Act / Assert: another family is never substituted, and null arguments are rejected
        Assert.Null(SystemFontCatalog.FindInFamily(faces, "Helvetica", false, false));
        Assert.Null(SystemFontCatalog.FindInFamily(Array.Empty<FontFace>(), "Arial", false, false));
        Assert.Throws<ArgumentNullException>(() => SystemFontCatalog.FindInFamily(null!, "Arial", false, false));
        Assert.Throws<ArgumentNullException>(() => SystemFontCatalog.FindInFamily(faces, null!, false, false));
    }

    /// <summary>
    ///     Validates that <see cref="SystemFontCatalog.Faces"/> is built exactly once per process and the same cached
    ///     instance is returned on every subsequent access.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_Faces_IsLazilyBuiltOnceAndCachedForProcessLifetime()
    {
        // Arrange: nothing to prepare, the catalog is process-wide
        // Act: read the catalog twice
        var first = SystemFontCatalog.Faces;
        var second = SystemFontCatalog.Faces;

        // Assert: both reads return the same cached instance
        Assert.Same(first, second);
    }

    /// <summary>
    ///     Validates the opt-in: in a fresh copy of the library, whose static members have not run yet, initializing the
    ///     catalog type does not scan the font directories, and the first read of <c>Faces</c> from several threads at the
    ///     same moment scans once and gives every thread the same list.
    /// </summary>
    [Fact]
    public async Task SystemFontCatalog_Faces_FreshCopy_IsNotScannedUntilReadAndScansOnce()
    {
        // Arrange: a copy of the library with its own static state; the field is read through reflection, which runs
        // the static initializer of the catalog type but must not run the scan
        var catalogType = LoadFreshCatalogType();
        var lazyField = catalogType.GetField("LazyFaces", BindingFlags.NonPublic | BindingFlags.Static)!;
        var lazy = lazyField.GetValue(null)!;
        var isValueCreated = lazy.GetType().GetProperty("IsValueCreated")!;
        var faces = catalogType.GetProperty("Faces", BindingFlags.Public | BindingFlags.Static)!;
        Assert.False((bool)isValueCreated.GetValue(lazy)!);

        // Act: the first access, from several threads that start together
        const int threads = 8;
        var token = TestContext.Current.CancellationToken;
        var values = new object?[threads];
        using var start = new ManualResetEventSlim(false);
        var tasks = Enumerable.Range(0, threads)
            .Select(index => Task.Factory.StartNew(
                () =>
                {
                    start.Wait(token);
                    values[index] = faces.GetValue(null);
                },
                token,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default))
            .ToArray();
        start.Set();
        await Task.WhenAll(tasks);

        // Assert: the scan ran (once) and everybody saw the one published list
        Assert.True((bool)isValueCreated.GetValue(lazy)!);
        Assert.NotNull(values[0]);
        Assert.All(values, value => Assert.Same(values[0], value));
    }

    /// <summary>
    ///     Loads a second copy of the library and returns its catalog type, whose static state is fresh.
    /// </summary>
    /// <returns>The <see cref="SystemFontCatalog"/> type of the fresh copy.</returns>
    private static Type LoadFreshCatalogType()
    {
        var path = typeof(SystemFontCatalog).Assembly.Location;
#if NET
        var context = new AssemblyLoadContext("fresh-catalog-" + Guid.NewGuid().ToString("N"));
        using var stream = File.OpenRead(path);
        var assembly = context.LoadFromStream(stream);
#else
        var assembly = Assembly.Load(File.ReadAllBytes(path));
#endif
        return assembly.GetType(typeof(SystemFontCatalog).FullName!, throwOnError: true)!;
    }
}
