namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for <see cref="FontResolver"/>, <see cref="FontResolverOptions"/>, <see cref="ResolvedFont"/> and
///     <see cref="FontSource"/>. The fallback chain, the additional directories, and (through the internal seam) the
///     installed fonts are synthetic fonts in memory or in temporary directories, so no test depends on what happens to be
///     installed on the machine that runs the tests.
/// </summary>
public class FontResolverTests
{
    /// <summary>The synthetic standard chain, built once: it is immutable.</summary>
    private static readonly FontFallbackChain Chain = SelectionTestFonts.StandardChain();

    /// <summary>
    ///     Proves that no, an empty and a blank family list resolve to the default sans-serif face of the chain in the
    ///     requested style, without a failure, and that the CSS generic keywords resolve to the face of their design.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_DefaultAndGenericKeywords_UseTheChain()
    {
        // Arrange: a resolver over the chain and the default face of each design
        var resolver = new FontResolver(Chain);
        var sans = Chain.FindDefault(false, false, false, false);
        var serif = Chain.FindDefault(true, false, false, false);
        var mono = Chain.FindDefault(false, true, false, false);

        // Act / Assert: each list without a usable family, and each sans-serif keyword, resolves to the sans face
        foreach (var list in new string?[] { null, string.Empty, "  ", " , ", "sans-serif", "system-ui", "cursive", "fantasy", "'SANS-SERIF', serif" })
        {
            var resolved = resolver.Resolve(list, false, false, out var failure);

            Assert.Null(failure);
            Assert.Same(sans, resolved.Face);
            Assert.Equal(("Liberation Sans", FontSource.Bundled, false, false), (resolved.Family, resolved.Source, resolved.Bold, resolved.Italic));
        }

        // Act: resolve the serif and monospace keywords
        var serifResolved = resolver.Resolve("ui-serif", false, false, out var serifFailure);
        var monoResolved = resolver.Resolve("Missing, 'monospace'", false, false, out var monoFailure);

        // Assert: each resolves to the face of its design
        Assert.Same(serif, serifResolved.Face);
        Assert.Equal("Liberation Serif", serifResolved.Family);
        Assert.Same(mono, monoResolved.Face);
        Assert.Equal("Liberation Mono", monoResolved.Family);
        Assert.Null(serifFailure);
        Assert.Null(monoFailure);
    }

    /// <summary>
    ///     Proves that the requested bold and italic flags select the style variant and are reported, and that asking again
    ///     returns the same resolution.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_BoldAndItalic_SelectTheStyleVariant()
    {
        // Arrange: a resolver over the chain
        var resolver = new FontResolver(Chain);

        // Act: resolve the serif family in two styles, the second one twice
        var regular = resolver.Resolve("serif", false, false, out _);
        var boldItalic = resolver.Resolve("serif", true, true, out _);
        var again = resolver.Resolve("serif", true, true, out _);

        // Assert: each style selects its variant, and the repeat is the same resolution
        Assert.Same(Chain.FindDefault(true, false, false, false), regular.Face);
        Assert.Same(Chain.FindDefault(true, false, true, true), boldItalic.Face);
        Assert.Equal((true, true), (boldItalic.Bold, boldItalic.Italic));
        Assert.Same(boldItalic, again);
    }

    /// <summary>
    ///     Proves that a family that is found nowhere is reported as a failure and falls to the default face, that a later
    ///     family in the list that is met clears the failure, and that the common aliases are looked up like any other name
    ///     unless the options map them.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_UnknownFamily_FallsBackToSansAndReportsWhyOnlyWhenNothingWasMet()
    {
        // Arrange: a resolver over the chain
        var resolver = new FontResolver(Chain);
        var sans = Chain.FindDefault(false, false, true, false);

        // Act: resolve an unknown family, an unknown family followed by a known one, and an alias
        var unknown = resolver.Resolve("No Such Family", true, false, out var unknownFailure);
        var rescued = resolver.Resolve("No Such Family, serif", false, false, out var rescuedFailure);
        var arial = resolver.Resolve("Arial", true, false, out var arialFailure);

        // Assert: only the unknown family and the unmapped alias report a failure
        Assert.Same(sans, unknown.Face);
        Assert.Equal("no such font family was found", unknownFailure);
        Assert.Equal("Liberation Serif", rescued.Family);
        Assert.Null(rescuedFailure);
        Assert.Same(sans, arial.Face);
        Assert.Equal("no such font family was found", arialFailure);
    }

    /// <summary>
    ///     Proves that with <see cref="FontResolverOptions.MapCommonAliasesToBundled"/> the common aliases resolve to the
    ///     face of their design in the chain, before any additional directory is consulted, and that without it the same
    ///     name is found in the directory.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_CommonAliases_AreMappedBeforeDirectoriesOnlyWhenRequested()
    {
        // Arrange: a directory holding a Liberation Serif face, and resolvers with and without the alias mapping
        using var directory = new TempFontDirectory();
        directory.Write(SelectionTestFonts.Font("Liberation Serif", bold: true, serif: true), "LiberationSerif-Bold.ttf");
        var mapped = new FontResolver(Chain, new FontResolverOptions { AdditionalDirectories = [directory.Path], MapCommonAliasesToBundled = true });
        var unmapped = new FontResolver(Chain, new FontResolverOptions { AdditionalDirectories = [directory.Path] });

        // Act: "Liberation Serif" and "Times New Roman" are aliases of the serif design; the directory holds the former
        var liberation = mapped.Resolve("Liberation Serif", true, false, out _);
        var times = mapped.Resolve("Times New Roman", false, false, out var timesFailure);
        var fromDirectory = unmapped.Resolve("Liberation Serif", false, false, out _);

        // Assert: the mapped aliases resolve to the chain; the unmapped name is found in the directory
        Assert.Equal(FontSource.Bundled, liberation.Source);
        Assert.Equal(FontSource.Bundled, times.Source);
        Assert.Equal("Liberation Serif", times.Family);
        Assert.Null(timesFailure);
        Assert.Equal(FontSource.AdditionalDirectory, fromDirectory.Source);
    }

    /// <summary>
    ///     Proves the order of the lookup for a named family: the additional directories (in the order given), then the
    ///     installed fonts (only when enabled), then the family names of the chain - and that the closest style wins within
    ///     a source, with the first face found winning a tie.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_NamedFamily_SearchesDirectoriesThenSystemThenTheChain()
    {
        // Arrange: two directories and an installed-font list; bold italic is one flag from either serif face, so the
        // first directory wins the tie
        using var first = new TempFontDirectory();
        using var second = new TempFontDirectory();
        first.Write(SelectionTestFonts.Font("Liberation Serif", bold: true, serif: true), "bold.ttf");
        second.Write(SelectionTestFonts.Font("Liberation Serif", italic: true, serif: true), "italic.ttf");
        var systemFaces = new[]
        {
            SelectionTestFonts.Face("Liberation Serif", italic: true, serif: true, name: "system-italic.ttf"),
            SelectionTestFonts.Face("Liberation Mono", fixedPitch: true, name: "system-mono.ttf"),
        };

        var directoriesFirst = new FontResolver(
            Chain,
            new FontResolverOptions { AdditionalDirectories = [first.Path, second.Path], UseSystemFonts = true },
            default,
            () => systemFaces);
        var directoriesSecond = new FontResolver(
            Chain,
            new FontResolverOptions { AdditionalDirectories = [second.Path, first.Path] },
            default,
            () => systemFaces);
        var systemOnly = new FontResolver(Chain, new FontResolverOptions { UseSystemFonts = true }, default, () => systemFaces);
        var bundledOnly = new FontResolver(Chain, new FontResolverOptions { UseSystemFonts = false }, default, () => systemFaces);

        // Act: resolve names through each combination of sources
        var fromFirst = directoriesFirst.Resolve("liberation serif", true, true, out var firstFailure);
        var fromSecond = directoriesSecond.Resolve("Liberation Serif", true, true, out _);
        var exactItalic = directoriesFirst.Resolve("Liberation Serif", false, true, out _);
        var installed = systemOnly.Resolve("Liberation Mono", false, false, out var systemFailure);
        var installedAbsent = systemOnly.Resolve("Liberation Sans", false, false, out _);
        var bundledName = bundledOnly.Resolve("Liberation Mono", true, false, out var bundledFailure);

        // Assert: directories come first in the order given, then the installed fonts
        Assert.Equal((FontSource.AdditionalDirectory, true, false), (fromFirst.Source, fromFirst.Bold, fromFirst.Italic));
        Assert.Null(firstFailure);
        Assert.Equal((FontSource.AdditionalDirectory, false, true), (fromSecond.Source, fromSecond.Bold, fromSecond.Italic));
        Assert.Equal((FontSource.AdditionalDirectory, false, true), (exactItalic.Source, exactItalic.Bold, exactItalic.Italic));
        Assert.Equal((FontSource.System, "Liberation Mono"), (installed.Source, installed.Family));
        Assert.True(installed.Face.IsFixedPitch);
        Assert.Same(systemFaces[1], installed.Face);
        Assert.Null(systemFailure);

        // Assert: a family that no source has but that is a family of the chain resolves to the face of the chain
        Assert.Equal((FontSource.Bundled, "Liberation Sans"), (installedAbsent.Source, installedAbsent.Family));
        Assert.Equal((FontSource.Bundled, "Liberation Mono", true, false), (bundledName.Source, bundledName.Family, bundledName.Bold, bundledName.Italic));
        Assert.Same(Chain.FindDefault(false, true, true, false), bundledName.Face);
        Assert.Null(bundledFailure);
    }

    /// <summary>
    ///     Proves that the family names of the whole chain are looked up, not only those of the first stage, and that the
    ///     style that the face really has is reported even when it is not the style that was requested.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_FamilyOfALaterStage_IsFoundInTheChainWithItsActualStyle()
    {
        // Arrange: a resolver over the chain
        var resolver = new FontResolver(Chain);

        // Act: resolve a family of a later stage, in a style it does not have
        var math = resolver.Resolve("noto sans math", true, true, out var failure);

        // Assert: the face of the chain is found, with the style it actually has
        Assert.Null(failure);
        Assert.Equal((FontSource.Bundled, "Noto Sans Math"), (math.Source, math.Family));
        Assert.Equal((false, false), (math.Bold, math.Italic));
        Assert.Same(Chain.Faces.First(face => face.Family == "Noto Sans Math"), math.Face);
    }

    /// <summary>
    ///     Proves that the installed fonts are not even asked for when they are disabled, and are not consulted for a
    ///     generic keyword.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_SystemFontsDisabled_NeverAsksForTheInstalledFaces()
    {
        // Arrange: resolvers whose installed-face source throws when it is read
        var resolver = new FontResolver(
            Chain,
            new FontResolverOptions { UseSystemFonts = false },
            default,
            () => throw new InvalidOperationException("The installed faces must not be read."));
        var generic = new FontResolver(
            Chain,
            new FontResolverOptions { UseSystemFonts = true },
            default,
            () => throw new InvalidOperationException("The installed faces must not be read."));

        // Act: resolve a named family with system fonts disabled, and a keyword with them enabled
        var named = resolver.Resolve("Some Family", false, false, out var failure);
        var keyword = generic.Resolve("monospace", false, false, out _);

        // Assert: neither resolution read the installed faces
        Assert.Equal(FontSource.Bundled, named.Source);
        Assert.Equal("no such font family was found", failure);
        Assert.Equal("Liberation Mono", keyword.Family);
    }

    /// <summary>
    ///     Proves that with <see cref="FontResolverOptions.EmbeddableOnly"/> a directory face and an installed face that
    ///     forbid embedding behave as not found (the resolver goes on to the next family), that without it they are used,
    ///     and that an installed face that allows embedding is used.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_EmbeddableOnly_SkipsFacesThatForbidEmbedding()
    {
        // Arrange: a directory face and installed faces that forbid embedding, and an installed face that allows it
        using var directory = new TempFontDirectory();
        directory.Write(SelectionTestFonts.Font("Locked Directory Font", fsType: 0x0002), "locked.ttf");
        var systemFaces = new[]
        {
            SelectionTestFonts.Face("Locked System Font", fsType: 0x0002, name: "locked-system.ttf"),
            SelectionTestFonts.Face("Open System Font", fsType: 0x0000, name: "open-system.ttf"),
            SelectionTestFonts.Face("Bitmap System Font", fsType: 0x0200, name: "bitmap-system.ttf"),
        };
        const string Families = "Locked Directory Font, Locked System Font, Bitmap System Font, Open System Font";
        var options = new FontResolverOptions { AdditionalDirectories = [directory.Path], UseSystemFonts = true };

        // Act: resolve the families with and without the option
        var any = new FontResolver(Chain, options, default, () => systemFaces).Resolve(Families, false, false, out var anyFailure);
        var embeddable = new FontResolver(Chain, options with { EmbeddableOnly = true }, default, () => systemFaces)
            .Resolve(Families, false, false, out var embeddableFailure);
        var onlyLocked = new FontResolver(Chain, options with { EmbeddableOnly = true }, default, () => systemFaces)
            .Resolve("Locked Directory Font, Locked System Font", false, false, out var lockedFailure);

        // Assert: the faces that forbid embedding are used only without the option
        Assert.Equal((FontSource.AdditionalDirectory, "Locked Directory Font"), (any.Source, any.Family));
        Assert.Null(anyFailure);
        Assert.Equal((FontSource.System, "Open System Font"), (embeddable.Source, embeddable.Family));
        Assert.Null(embeddableFailure);
        Assert.Equal((FontSource.Bundled, "Liberation Sans"), (onlyLocked.Source, onlyLocked.Family));
        Assert.Equal("no such font family was found", lockedFailure);
    }

    /// <summary>
    ///     Proves that the scan of the additional directories is bounded by <see cref="FontResolverOptions.ScanLimits"/>
    ///     and that a missing directory or a file that is not a font is skipped.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_AdditionalDirectories_AreScannedWithTheLimitsAndSkipUnusableInput()
    {
        // Arrange: two font files, a file that is not a font, and a missing directory; one resolver with a one-file bound
        using var directory = new TempFontDirectory();
        directory.Write(SelectionTestFonts.Font("Liberation Serif", bold: true, serif: true), "a.ttf");
        directory.Write(SelectionTestFonts.Font("Liberation Serif", italic: true, serif: true), "b.ttf");
        directory.Write(System.Text.Encoding.ASCII.GetBytes("not a font"), "c.ttf");
        var missing = Path.Join(directory.Path, "missing");

        var unbounded = new FontResolver(Chain, new FontResolverOptions { AdditionalDirectories = [missing, directory.Path] });
        var oneFile = new FontResolver(Chain, new FontResolverOptions
        {
            AdditionalDirectories = [missing, directory.Path],
            ScanLimits = new FontScanLimits { MaxFontFiles = 1 },
        });

        // Act: resolve the italic face with each resolver
        var all = unbounded.Resolve("Liberation Serif", false, true, out _);
        var limited = oneFile.Resolve("Liberation Serif", false, true, out _);

        // Assert: with both files the italic face is exact; with one file only the first (bold) face was scanned
        Assert.Equal((FontSource.AdditionalDirectory, true), (all.Source, all.Italic));
        Assert.Equal((FontSource.AdditionalDirectory, false, true), (limited.Source, limited.Italic, limited.Bold));
    }

    /// <summary>
    ///     Proves that a canceled token stops the scan with <see cref="OperationCanceledException"/>, that the canceled scan
    ///     is not kept, and that a resolver with no additional directory never scans (so never throws).
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_CanceledToken_StopsTheScanOnlyWhenThereIsOneToDo()
    {
        // Arrange: a directory with a font, a canceled token, and resolvers with and without a directory to scan
        using var directory = new TempFontDirectory();
        directory.Write(SelectionTestFonts.Font("Liberation Serif", bold: true, serif: true), "a.ttf");
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var scanning = new FontResolver(Chain, new FontResolverOptions { AdditionalDirectories = [directory.Path] }, cts.Token);
        var notScanning = new FontResolver(Chain, null, cts.Token);

        // Act / Assert: a named family needs the scan, which is canceled each time because it is not kept
        Assert.Throws<OperationCanceledException>(() => scanning.Resolve("Some Directory Family", false, false, out _));
        Assert.Throws<OperationCanceledException>(() => scanning.Resolve("Some Directory Family", false, false, out _));

        // Act / Assert: a keyword never needs the directories
        Assert.Equal("Liberation Serif", scanning.Resolve("serif", false, false, out _).Family);
        Assert.Equal("Liberation Sans", notScanning.Resolve("Whatever", false, false, out _).Family);
    }

    /// <summary>
    ///     Proves that the resolver copies the directory list it is given, rejects options with null members and a null or
    ///     empty chain, and that the options have the documented defaults.
    /// </summary>
    [Fact]
    public void FontResolver_Constructor_CopiesDirectoriesAndRejectsInvalidArguments()
    {
        // Arrange: a directory with a font, and a list that gains the directory only after the resolver was created
        using var directory = new TempFontDirectory();
        directory.Write(SelectionTestFonts.Font("Liberation Serif", bold: true, serif: true), "a.ttf");
        var directories = new List<string>();
        var resolver = new FontResolver(Chain, new FontResolverOptions { AdditionalDirectories = directories });
        directories.Add(directory.Path);

        // Act: resolve a family that the directory holds
        var resolved = resolver.Resolve("Liberation Serif", true, false, out _);

        // Assert: the copied (empty) list is used, invalid arguments are rejected, and the defaults are the documented ones
        Assert.Equal(FontSource.Bundled, resolved.Source);
        Assert.Throws<ArgumentNullException>("bundled", () => new FontResolver(null!));
        Assert.Throws<ArgumentException>("bundled", () => new FontResolver(FontFallbackChain.Empty));
        Assert.Throws<ArgumentNullException>(() => new FontResolver(Chain, new FontResolverOptions { AdditionalDirectories = null! }));
        Assert.Throws<ArgumentNullException>(() => new FontResolver(Chain, new FontResolverOptions { ScanLimits = null! }));
        var defaults = new FontResolverOptions();
        Assert.False(defaults.UseSystemFonts);
        Assert.False(defaults.MapCommonAliasesToBundled);
        Assert.False(defaults.EmbeddableOnly);
        Assert.Empty(defaults.AdditionalDirectories);
        Assert.Equal(new FontScanLimits(), defaults.ScanLimits);
    }

    /// <summary>
    ///     Proves that the faces of an additional directory are scanned once by a resolver and shared by its requests, and
    ///     not shared with another resolver over the same directory.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_DirectoryFaces_AreScannedPerResolver()
    {
        // Arrange: a directory with a font and two resolvers over it
        using var directory = new TempFontDirectory();
        directory.Write(SelectionTestFonts.Font("Liberation Serif", bold: true, serif: true), "a.ttf");
        var options = new FontResolverOptions { AdditionalDirectories = [directory.Path] };
        var first = new FontResolver(Chain, options);
        var second = new FontResolver(Chain, options);

        // Act: resolve the family twice with one resolver and once with the other
        var one = first.Resolve("Liberation Serif", true, false, out _);
        var sameFace = first.Resolve("missing, 'liberation serif'", true, false, out _);
        var other = second.Resolve("Liberation Serif", true, false, out _);

        // Assert: one resolver shares its scanned face, and the other resolver has its own
        Assert.Equal(FontSource.AdditionalDirectory, one.Source);
        Assert.NotSame(one, sameFace);
        Assert.Same(one.Face, sameFace.Face);
        Assert.NotSame(one.Face, other.Face);
    }

    /// <summary>
    ///     Proves that concurrent requests for one family list share one scan and one result face.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_ConcurrentRequests_ShareOneResultFace()
    {
        // Arrange: a directory with a font and a resolver over it
        using var directory = new TempFontDirectory();
        directory.Write(SelectionTestFonts.Font("Liberation Serif", bold: true, serif: true), "a.ttf");
        var resolver = new FontResolver(Chain, new FontResolverOptions { AdditionalDirectories = [directory.Path] });

        // Act: resolve the family from many threads
        var faces = new FontFace[64];
        Parallel.For(0, faces.Length, index => faces[index] = resolver.Resolve("Liberation Serif", true, false, out _).Face);

        // Assert: every request got the same face
        Assert.All(faces, face => Assert.Same(faces[0], face));
    }

    /// <summary>
    ///     Proves that a face that was prepended to the chain becomes the default face of the resolver, and that a chain
    ///     with one face is enough for a resolver.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_PrependedFace_BecomesTheDefault()
    {
        // Arrange: a themed face prepended to the chain, and a chain of one face
        var theme = SelectionTestFonts.Face("Theme Sans", name: "theme.ttf");
        var resolver = new FontResolver(Chain.Prepend([theme]));
        var minimal = new FontResolver(new FontFallbackChain([SelectionTestFonts.Single("Only Font", true)]));

        // Act / Assert: the prepended face is the default, and the single face serves every request
        Assert.Same(theme, resolver.Resolve(null, false, false, out _).Face);
        Assert.Equal("Only Font", minimal.Resolve("monospace", true, true, out _).Family);
    }

    /// <summary>
    ///     Proves that the resolved font record has value equality by its members.
    /// </summary>
    [Fact]
    public void ResolvedFont_Equality_ComparesAllMembers()
    {
        // Arrange: a face
        var face = SelectionTestFonts.Face("Some Font");

        // Act / Assert: equal members compare equal, and a different source does not
        Assert.Equal(new ResolvedFont(face, "Some Font", FontSource.System, false, true), new ResolvedFont(face, "Some Font", FontSource.System, false, true));
        Assert.NotEqual(new ResolvedFont(face, "Some Font", FontSource.System, false, true), new ResolvedFont(face, "Some Font", FontSource.Bundled, false, true));
    }
}
