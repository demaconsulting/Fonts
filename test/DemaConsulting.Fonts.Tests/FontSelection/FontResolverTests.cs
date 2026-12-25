using DemaConsulting.Fonts.TestSupport;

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
    ///     a source (the italic state first, then the weight), with the first face found winning a tie.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_NamedFamily_SearchesDirectoriesThenSystemThenTheChain()
    {
        // Arrange: two directories and an installed-font list; for bold italic the italic face wins, whatever the
        // order of the directories (the italic state is matched first), and for plain bold two equal faces tie, so the
        // first directory wins
        using var first = new TempFontDirectory();
        using var second = new TempFontDirectory();
        first.Write(SelectionTestFonts.Font("Liberation Serif", bold: true, serif: true), "bold.ttf");
        second.Write(SelectionTestFonts.Font("Liberation Serif", italic: true, serif: true), "italic.ttf");
        second.Write(SelectionTestFonts.Font("Liberation Serif", bold: true, serif: true), "bold-second.ttf");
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
        var boldFirst = directoriesFirst.Resolve("Liberation Serif", true, false, out _);
        var boldSecond = directoriesSecond.Resolve("Liberation Serif", true, false, out _);
        var installed = systemOnly.Resolve("Liberation Mono", false, false, out var systemFailure);
        var installedAbsent = systemOnly.Resolve("Liberation Sans", false, false, out _);
        var bundledName = bundledOnly.Resolve("Liberation Mono", true, false, out var bundledFailure);

        // Assert: directories come first, the italic state is matched first, and the first of two equal faces in the
        // order of the directories wins
        Assert.Equal((FontSource.AdditionalDirectory, false, true), (fromFirst.Source, fromFirst.Bold, fromFirst.Italic));
        Assert.Null(firstFailure);
        Assert.Equal((FontSource.AdditionalDirectory, false, true), (fromSecond.Source, fromSecond.Bold, fromSecond.Italic));
        Assert.Equal((FontSource.AdditionalDirectory, false, true), (exactItalic.Source, exactItalic.Bold, exactItalic.Italic));
        Assert.Equal(Path.GetFullPath(first.Path), Path.GetDirectoryName(boldFirst.Face.FilePath));
        Assert.Equal(Path.GetFullPath(second.Path), Path.GetDirectoryName(boldSecond.Face.FilePath));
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
    ///     Proves that additional faces are found by their family name (ignoring case, in the closest style, through an
    ///     alias given by <see cref="FontFace.WithFamily"/>) and are never the default: the generic keywords, the aliases,
    ///     the empty list, and an unknown family still resolve to the faces of the chain.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_AdditionalFaces_AreFoundByNameAndNeverTheDefault()
    {
        // Arrange: a regular and a bold brand face whose fonts declare another family, found under the alias; and a face
        // that is called "serif"
        var regular = SelectionTestFonts.Face("Brand Sans Pro", name: "brand.ttf", codePoints: [0x4E2D]).WithFamily("Brand");
        var bold = SelectionTestFonts.Face("Brand Sans Pro", bold: true, name: "brand-bold.ttf", codePoints: [0x4E2D]).WithFamily("Brand");
        var keyword = SelectionTestFonts.Face("serif", name: "serif.ttf").WithFamily("serif");
        var resolver = new FontResolver(
            Chain,
            new FontResolverOptions { AdditionalFaces = [regular, bold, keyword], MapCommonAliasesToBundled = true });

        // Act: resolve the alias in two styles, in a list with a keyword, and by the name that the font declares
        var brand = resolver.Resolve("Brand", false, false, out var brandFailure);
        var brandBold = resolver.Resolve("bRAND", true, false, out _);
        var inList = resolver.Resolve("Brand, serif", false, true, out var listFailure);
        var declared = resolver.Resolve("Brand Sans Pro", false, false, out var declaredFailure);

        // Assert: found by the alias, in the closest style, from the additional faces
        Assert.Same(regular, brand.Face);
        Assert.Equal((FontSource.AdditionalFace, "Brand", false, false), (brand.Source, brand.Family, brand.Bold, brand.Italic));
        Assert.Null(brandFailure);
        Assert.Same(bold, brandBold.Face);
        Assert.Equal((FontSource.AdditionalFace, true), (brandBold.Source, brandBold.Bold));
        Assert.Same(regular, inList.Face);
        Assert.Null(listFailure);
        Assert.Equal("Liberation Sans", declared.Family);
        Assert.Equal("no such font family was found", declaredFailure);

        // Act / Assert: the generic keywords, an alias, the default, and an unknown family are the faces of the chain
        foreach (var (list, design) in new[]
        {
            ("serif", Chain.FindDefault(true, false, false, false)),
            ("sans-serif", Chain.FindDefault(false, false, false, false)),
            ("monospace", Chain.FindDefault(false, true, false, false)),
            ("Times New Roman", Chain.FindDefault(true, false, false, false)),
            ("Unknown Family", Chain.FindDefault(false, false, false, false)),
            ("", Chain.FindDefault(false, false, false, false)),
        })
        {
            var resolved = resolver.Resolve(list, false, false, out _);

            Assert.Same(design, resolved.Face);
            Assert.Equal(FontSource.Bundled, resolved.Source);
        }

        Assert.Same(Chain.FindDefault(true, false, false, false), resolver.Resolve("serif, Brand", false, false, out _).Face);
    }

    /// <summary>
    ///     Proves the order of the sources: the additional faces come before the additional directories, the installed
    ///     fonts, and the faces of the chain, even for a family that all of them have, while the generic keywords still
    ///     resolve to the chain.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_AdditionalFaces_AreSearchedBeforeDirectoriesSystemAndChain()
    {
        // Arrange: the name "Brand" in a directory and among the installed fonts, and "Liberation Serif" (a family of the
        // chain) among the additional faces
        using var directory = new TempFontDirectory();
        directory.Write(SelectionTestFonts.Font("Brand"), "brand-directory.ttf");
        var systemFaces = new[] { SelectionTestFonts.Face("Brand", name: "brand-system.ttf") };
        var brand = SelectionTestFonts.Face("Brand", name: "brand-face.ttf");
        var chainName = SelectionTestFonts.Face("Liberation Serif", serif: true, name: "own-serif.ttf");
        var resolver = new FontResolver(
            Chain,
            new FontResolverOptions
            {
                AdditionalFaces = [brand, chainName],
                AdditionalDirectories = [directory.Path],
                UseSystemFonts = true,
            },
            default,
            () => systemFaces);
        var withoutFaces = new FontResolver(
            Chain,
            new FontResolverOptions { AdditionalDirectories = [directory.Path], UseSystemFonts = true },
            default,
            () => systemFaces);

        // Act
        var named = resolver.Resolve("Brand", false, false, out _);
        var withoutNamed = withoutFaces.Resolve("Brand", false, false, out _);
        var chainFamily = resolver.Resolve("liberation serif", false, false, out _);
        var keyword = resolver.Resolve("serif", false, false, out _);

        // Assert: the additional face wins over the directory, the installed font, and the family of the chain, and the
        // keyword is still the face of the chain
        Assert.Same(brand, named.Face);
        Assert.Equal(FontSource.AdditionalFace, named.Source);
        Assert.Equal(FontSource.AdditionalDirectory, withoutNamed.Source);
        Assert.Same(chainName, chainFamily.Face);
        Assert.Equal(FontSource.AdditionalFace, chainFamily.Source);
        Assert.Same(Chain.FindDefault(true, false, false, false), keyword.Face);
        Assert.Equal(FontSource.Bundled, keyword.Source);
    }

    /// <summary>
    ///     Proves that <see cref="FontResolverOptions.EmbeddableOnly"/> does not filter the additional faces (the caller
    ///     supplied them and reports the problem: a face that forbids embedding is used, and the face says so), while a
    ///     face of an additional directory that forbids embedding is still skipped.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_AdditionalFaces_AreNotFilteredByEmbeddableOnly()
    {
        // Arrange: a locked and an open brand face, and a locked face in a directory
        using var directory = new TempFontDirectory();
        directory.Write(SelectionTestFonts.Font("Locked Directory", fsType: 0x0002), "locked-directory.ttf");
        var locked = SelectionTestFonts.Face("Locked Brand", fsType: 0x0002, name: "locked.ttf");
        var open = SelectionTestFonts.Face("Open Brand", fsType: 0x0000, name: "open.ttf");
        var any = new FontResolver(Chain, new FontResolverOptions { AdditionalFaces = [locked, open] });
        var embeddable = new FontResolver(
            Chain,
            new FontResolverOptions { AdditionalFaces = [locked, open], AdditionalDirectories = [directory.Path], EmbeddableOnly = true });

        // Act
        var lockedAny = any.Resolve("Locked Brand, serif", false, false, out _);
        var lockedEmbeddable = embeddable.Resolve("Locked Brand, serif", false, false, out var lockedFailure);
        var openEmbeddable = embeddable.Resolve("Open Brand", false, false, out var openFailure);
        var lockedDirectory = embeddable.Resolve("Locked Directory", false, false, out var directoryFailure);

        // Assert: the locked additional face is used with and without the option, the locked directory face is not
        Assert.Same(locked, lockedAny.Face);
        Assert.Same(locked, lockedEmbeddable.Face);
        Assert.Equal(FontSource.AdditionalFace, lockedEmbeddable.Source);
        Assert.False(lockedEmbeddable.Face.IsEmbeddable);
        Assert.Null(lockedFailure);
        Assert.Same(open, openEmbeddable.Face);
        Assert.Null(openFailure);
        Assert.Equal((FontSource.Bundled, "Liberation Sans"), (lockedDirectory.Source, lockedDirectory.Family));
        Assert.Equal("no such font family was found", directoryFailure);
    }

    /// <summary>
    ///     Proves that a face that the caller put into the additional faces under the name of a common alias wins over the
    ///     alias map, that the other aliases and the generic keywords are not affected, and that a generic keyword still
    ///     wins over a face of that name.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_AdditionalFaceNamedLikeAnAlias_WinsOverTheAliasMap()
    {
        // Arrange: a real Segoe UI among the additional faces, and a face that is called "monospace"
        var segoe = SelectionTestFonts.Face("Segoe UI", name: "segoe-ui.ttf", codePoints: ['x']);
        var monospace = SelectionTestFonts.Face("monospace", name: "mono.ttf");
        var resolver = new FontResolver(
            Chain,
            new FontResolverOptions { AdditionalFaces = [segoe, monospace], MapCommonAliasesToBundled = true });
        var withoutFace = new FontResolver(Chain, new FontResolverOptions { MapCommonAliasesToBundled = true });

        // Act
        var explicitFace = resolver.Resolve("Segoe UI", false, false, out var failure);
        var otherAlias = resolver.Resolve("Arial", false, false, out _);
        var keyword = resolver.Resolve("monospace", false, false, out _);
        var aliasOnly = withoutFace.Resolve("segoe ui", false, false, out _);

        // Assert: the explicit face wins, the alias applies without it, and the keyword is the chain
        Assert.Same(segoe, explicitFace.Face);
        Assert.Equal(FontSource.AdditionalFace, explicitFace.Source);
        Assert.Null(failure);
        Assert.Equal(("Liberation Sans", FontSource.Bundled), (otherAlias.Family, otherAlias.Source));
        Assert.Equal("Liberation Mono", keyword.Family);
        Assert.Equal(("Liberation Sans", FontSource.Bundled), (aliasOnly.Family, aliasOnly.Source));
    }

    /// <summary>
    ///     Proves that a face of the chain whose family is the name of a common alias (a font that the caller appended
    ///     to the chain) wins over the alias map, in the closest style, and that the alias still applies without it.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_ChainFaceNamedLikeAnAlias_WinsOverTheAliasMap()
    {
        // Arrange: a regular and a bold Segoe UI appended to the chain
        var regular = SelectionTestFonts.Face("Segoe UI", name: "segoe-ui.ttf", codePoints: ['x']);
        var bold = SelectionTestFonts.Face("Segoe UI", bold: true, name: "segoe-ui-bold.ttf", codePoints: ['x']);
        var chain = Chain.Append([regular, bold]);
        var options = new FontResolverOptions { MapCommonAliasesToBundled = true };
        var resolver = new FontResolver(chain, options);
        var plain = new FontResolver(Chain, options);

        // Act
        var found = resolver.Resolve("Segoe UI", false, false, out var failure);
        var foundBold = resolver.Resolve("segoe ui", true, false, out _);
        var otherAlias = resolver.Resolve("Helvetica", false, false, out _);
        var withoutFace = plain.Resolve("Segoe UI", false, false, out _);
        var withoutAliases = new FontResolver(chain).Resolve("Segoe UI", false, false, out _);

        // Assert: the appended face is found by its name (also without the alias map), and the alias applies otherwise
        Assert.Same(regular, found.Face);
        Assert.Equal(FontSource.Bundled, found.Source);
        Assert.Null(failure);
        Assert.Same(bold, foundBold.Face);
        Assert.Equal("Liberation Sans", otherAlias.Family);
        Assert.Equal("Liberation Sans", withoutFace.Family);
        Assert.Same(regular, withoutAliases.Face);
    }

    /// <summary>
    ///     Proves that the style override of a face is what the resolver matches: two files that are restyled as the bold
    ///     and the italic slot are found for the style that they were given, and <see cref="ResolvedFont.Bold"/> and
    ///     <see cref="ResolvedFont.Italic"/> report it.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_AdditionalFacesWithStyleOverride_AreMatchedByTheOverride()
    {
        // Arrange: two regular files that fill the bold and the italic slots of a theme
        var bold = SelectionTestFonts.Face("Brand Sans Pro", name: "heavy.ttf").WithFamily("Brand").WithStyle(bold: true, italic: false);
        var italic = SelectionTestFonts.Face("Brand Sans Pro", name: "slanted.ttf").WithStyle(bold: false, italic: true).WithFamily("Brand");
        var resolver = new FontResolver(Chain, new FontResolverOptions { AdditionalFaces = [bold, italic] });

        // Act
        var boldResolved = resolver.Resolve("Brand", true, false, out _);
        var italicResolved = resolver.Resolve("Brand", false, true, out _);

        // Assert
        Assert.Same(bold, boldResolved.Face);
        Assert.Equal((true, false), (boldResolved.Bold, boldResolved.Italic));
        Assert.Same(italic, italicResolved.Face);
        Assert.Equal((false, true), (italicResolved.Bold, italicResolved.Italic));
    }

    /// <summary>
    ///     Proves the contract with the glyph fallback: a named face that the resolver returned is the primary face and is
    ///     tried first, the chain supplies the characters that it lacks, and a named face that was not requested is not
    ///     a fallback unless the caller appends it to the chain.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_AdditionalFaces_TakePartInGlyphFallbackOnlyAsThePrimaryFaceOrWhenAppended()
    {
        // Arrange: a brand face that covers a CJK character and Z, and a resolver with it
        var brand = SelectionTestFonts.Face("Brand", name: "brand.ttf", codePoints: [0x4E2D, 'Z']);
        var resolver = new FontResolver(Chain, new FontResolverOptions { AdditionalFaces = [brand] });
        var requested = resolver.Resolve("Brand", false, false, out _).Face;
        var defaultFace = resolver.Resolve("serif", false, false, out _).Face;

        // Act
        var primaryFirst = GlyphFallback.Resolve(requested, 'Z', Chain);
        var fromChain = GlyphFallback.Resolve(requested, 0x221D, Chain);
        var notRequested = GlyphFallback.Resolve(defaultFace, 0x4E2D, Chain);
        var appended = GlyphFallback.Resolve(defaultFace, 0x4E2D, Chain.Append([brand]));

        // Assert: the requested face is tried first, the chain supplies the rest, and only an appended face is a fallback
        Assert.Equal((brand, true), (primaryFirst.Face, primaryFirst.IsCovered));
        Assert.Equal(("Noto Sans Math", true), (fromChain.Face.Family, fromChain.IsCovered));
        Assert.False(notRequested.IsCovered);
        Assert.Equal((brand, true), (appended.Face, appended.IsCovered));
    }

    /// <summary>
    ///     Proves that the resolver validates and copies the additional faces: a null list or face is refused when it is
    ///     created, two faces of the same family (ignoring case) and style are accepted and the first one wins, a family
    ///     in several styles and one font under two aliases are accepted, and a list that changes afterwards has no effect.
    /// </summary>
    [Fact]
    public void FontResolver_Constructor_AdditionalFaces_AreValidatedAndCopied()
    {
        // Arrange
        var regular = SelectionTestFonts.Face("Brand", name: "regular.ttf", codePoints: [0x41]);
        var bold = SelectionTestFonts.Face("Brand", bold: true, name: "bold.ttf", codePoints: [0x41]);
        var list = new List<FontFace> { regular };
        var resolver = new FontResolver(Chain, new FontResolverOptions { AdditionalFaces = list });
        list.Add(bold);

        // Act
        var resolved = resolver.Resolve("Brand", true, false, out _);

        // Assert: the copied list holds only the regular face
        Assert.Same(regular, resolved.Face);
        Assert.Throws<ArgumentNullException>(() => new FontResolver(Chain, new FontResolverOptions { AdditionalFaces = null! }));
        Assert.Throws<ArgumentException>(() => new FontResolver(Chain, new FontResolverOptions { AdditionalFaces = [regular, null!] }));
        Assert.Empty(new FontResolverOptions().AdditionalFaces);

        // Assert: several styles of a family, and one font under two names, are accepted
        var styles = new FontResolver(Chain, new FontResolverOptions { AdditionalFaces = [regular, bold] });
        var twoNames = new FontResolver(Chain, new FontResolverOptions { AdditionalFaces = [regular, regular.WithFamily("Other")] });
        Assert.Same(bold, styles.Resolve("Brand", true, false, out _).Face);
        Assert.Equal("Other", twoNames.Resolve("Other", false, false, out _).Family);
        Assert.True(regular.IsSameData(twoNames.Resolve("Other", false, false, out _).Face));
    }

    /// <summary>
    ///     Proves that two additional faces of one family (ignoring case) and style are not an error and that the first
    ///     one in the list wins, also when the same face is listed twice.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_AdditionalFacesWithSameFamilyAndStyle_FirstWins()
    {
        // Arrange: two different fonts of one family and style, in both orders, and one face listed twice
        var first = SelectionTestFonts.Face("Brand", name: "first.ttf", codePoints: [0x41]);
        var second = SelectionTestFonts.Face("BRAND", name: "second.ttf", codePoints: [0x42]);
        var firstWins = new FontResolver(Chain, new FontResolverOptions { AdditionalFaces = [first, second] });
        var secondWins = new FontResolver(Chain, new FontResolverOptions { AdditionalFaces = [second, first] });
        var twice = new FontResolver(Chain, new FontResolverOptions { AdditionalFaces = [first, first] });

        // Act / Assert
        Assert.Same(first, firstWins.Resolve("brand", false, false, out _).Face);
        Assert.Same(second, secondWins.Resolve("brand", false, false, out _).Face);
        Assert.Same(first, twice.Resolve("Brand", false, false, out _).Face);
    }

    /// <summary>
    ///     Proves that the request cache never holds more than <see cref="FontResolverOptions.MaxCachedRequests"/> entries,
    ///     however many distinct requests are resolved, and that the default capacity is 1,024.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_ManyDistinctRequests_KeepTheCacheWithinItsCapacity()
    {
        // Arrange: a resolver with a small capacity and one with the default capacity
        var small = new FontResolver(Chain, new FontResolverOptions { MaxCachedRequests = 16 });
        var standard = new FontResolver(Chain);
        var largest = 0;

        // Act: resolve far more distinct family lists than either capacity
        for (var index = 0; index < 3000; index++)
        {
            small.Resolve($"Family {index}, serif", index % 2 == 0, index % 3 == 0, out _);
            standard.Resolve($"Family {index}", false, false, out _);
            largest = Math.Max(largest, small.CachedRequestCount);
        }

        // Assert: the caches are full and were never over their capacity
        Assert.Equal(1024, new FontResolverOptions().MaxCachedRequests);
        Assert.Equal(16, largest);
        Assert.Equal(16, small.CachedRequestCount);
        Assert.Equal(1024, standard.CachedRequestCount);
    }

    /// <summary>
    ///     Proves that a full cache drops the entry that was used least recently, and that a request that is used again
    ///     stays while the others turn over.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_FullCache_DropsTheLeastRecentlyUsedRequest()
    {
        // Arrange: a cache of two entries
        var resolver = new FontResolver(Chain, new FontResolverOptions { MaxCachedRequests = 2 });

        // Act: fill the cache with A and B, use A again, and add C; then ask for A and for B
        var a1 = resolver.Resolve("A, serif", false, false, out _);
        var b1 = resolver.Resolve("B, serif", false, false, out _);
        var a2 = resolver.Resolve("A, serif", false, false, out _);
        resolver.Resolve("C, serif", false, false, out _);
        var a3 = resolver.Resolve("A, serif", false, false, out _);
        var b2 = resolver.Resolve("B, serif", false, false, out _);

        // Assert: A stayed (the hot entry is the same object), B was dropped and is resolved afresh with the same value
        Assert.Same(a1, a2);
        Assert.Same(a1, a3);
        Assert.NotSame(b1, b2);
        Assert.Equal(b1, b2);
        Assert.Equal(2, resolver.CachedRequestCount);
    }

    /// <summary>
    ///     Proves that the request cache changes no result: with the cache disabled, of one entry, of two entries, and of
    ///     the default size, every request gives the same face, source, style, and failure reason, in a first and a repeated
    ///     pass that make the small caches turn over, and that a disabled cache keeps nothing.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_AnyCacheSize_GivesTheSameResultsAsNoCache()
    {
        // Arrange: resolvers that differ only in the size of the cache, over a chain with a named face
        var brand = SelectionTestFonts.Face("Brand", name: "brand.ttf", codePoints: [0x41]);
        var sizes = new[] { 0, 1, 2, 1024 };
        var resolvers = sizes
            .Select(size => new FontResolver(
                Chain,
                new FontResolverOptions { MaxCachedRequests = size, AdditionalFaces = [brand], MapCommonAliasesToBundled = true }))
            .ToArray();
        var lists = new string?[]
        {
            null, string.Empty, "serif", "Brand", "brand, monospace", "Arial", "Times New Roman, serif", "Missing",
            "Missing, Also Missing", "Missing, 'Liberation Mono'", "'Noto Sans Math'", "\"unterminated",
        };

        // Act / Assert: each pass compares every resolver with the uncached one
        for (var pass = 0; pass < 2; pass++)
        {
            foreach (var list in lists)
            {
                foreach (var (bold, italic) in new[] { (false, false), (true, false), (false, true), (true, true) })
                {
                    var expected = resolvers[0].Resolve(list, bold, italic, out var expectedFailure);
                    foreach (var resolver in resolvers.Skip(1))
                    {
                        var actual = resolver.Resolve(list, bold, italic, out var actualFailure);
                        Assert.Equal(expected, actual);
                        Assert.Equal(expectedFailure, actualFailure);
                    }
                }
            }
        }

        // Assert: the disabled cache kept nothing, the others stayed within their sizes (null and empty are one request)
        Assert.Equal(0, resolvers[0].CachedRequestCount);
        Assert.Equal(1, resolvers[1].CachedRequestCount);
        Assert.Equal(2, resolvers[2].CachedRequestCount);
        Assert.Equal((lists.Length - 1) * 4, resolvers[3].CachedRequestCount);
        Assert.NotSame(
            resolvers[0].Resolve("serif", false, false, out _),
            resolvers[0].Resolve("serif", false, false, out _));
    }

    /// <summary>
    ///     Proves that a family list longer than the documented limit is resolved correctly but never cached, so that one
    ///     huge string cannot pin memory, and that a list of exactly the limit is cached.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_VeryLongFamilyList_IsResolvedButNotCached()
    {
        // Arrange: a list of exactly the limit and one that is a character longer, both naming an unknown family
        var resolver = new FontResolver(Chain);
        var atLimit = new string('a', FontResolver.MaxCachedListLength);
        var overLimit = new string('a', FontResolver.MaxCachedListLength + 1);

        // Act: resolve the two lists, a long list that ends with a keyword, and the long list again
        var cached = resolver.Resolve(atLimit, false, false, out var atLimitFailure);
        var countAfterLimit = resolver.CachedRequestCount;
        var notCached = resolver.Resolve(overLimit, false, false, out var overLimitFailure);
        var notCachedAgain = resolver.Resolve(overLimit, false, false, out _);
        var keyword = resolver.Resolve(overLimit + ", serif", false, false, out var keywordFailure);

        // Assert: the long lists resolve as any list does, and only the list of the limit was kept
        Assert.Equal(1, countAfterLimit);
        Assert.Equal(1, resolver.CachedRequestCount);
        Assert.Equal(4096, FontResolver.MaxCachedListLength);
        Assert.Equal("no such font family was found", atLimitFailure);
        Assert.Equal("no such font family was found", overLimitFailure);
        Assert.Equal(cached, notCached);
        Assert.NotSame(notCached, notCachedAgain);
        Assert.Equal("Liberation Serif", keyword.Family);
        Assert.Null(keywordFailure);
    }

    /// <summary>
    ///     Proves that a resolver with a small cache gives the right results for every request when many threads resolve
    ///     overlapping lists at once, and that the cache stays within its capacity.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_ConcurrentRequestsOverASmallCache_AreCorrectAndBounded()
    {
        // Arrange: a resolver with a cache of eight entries, and the answers of an uncached resolver
        var resolver = new FontResolver(Chain, new FontResolverOptions { MaxCachedRequests = 8 });
        var reference = new FontResolver(Chain, new FontResolverOptions { MaxCachedRequests = 0 });
        var lists = Enumerable.Range(0, 100).Select(index => index % 5 == 0 ? $"Family {index}, monospace" : $"Family {index}").ToArray();
        var expected = lists.Select(list => (Resolved: reference.Resolve(list, false, false, out var failure), Failure: failure)).ToArray();
        var mismatches = new System.Collections.Concurrent.ConcurrentBag<string>();

        // Act: resolve the lists from many threads, most of them repeatedly
        Parallel.For(0, 4000, index =>
        {
            var which = (index * 7) % lists.Length;
            var actual = resolver.Resolve(lists[which], false, false, out var failure);
            if (!actual.Equals(expected[which].Resolved) || failure != expected[which].Failure)
            {
                mismatches.Add(lists[which]);
            }
        });

        // Assert: every answer was right and the cache is full and not over capacity
        Assert.Empty(mismatches);
        Assert.Equal(8, resolver.CachedRequestCount);
    }

    /// <summary>
    ///     Proves that the cache size is validated when the resolver is created: a negative size is refused, zero disables
    ///     the cache, and a size of one is accepted.
    /// </summary>
    [Fact]
    public void FontResolver_Constructor_MaxCachedRequests_IsValidated()
    {
        // Act / Assert: a negative size is refused with the argument and the value, zero and one are accepted
        var negative = Assert.Throws<ArgumentOutOfRangeException>("options", () => new FontResolver(Chain, new FontResolverOptions { MaxCachedRequests = -1 }));
        Assert.Throws<ArgumentOutOfRangeException>("options", () => new FontResolver(Chain, new FontResolverOptions { MaxCachedRequests = int.MinValue }));
        Assert.Equal(-1, negative.ActualValue);
        Assert.Contains("MaxCachedRequests", negative.Message, StringComparison.Ordinal);
        Assert.Equal("Liberation Sans", new FontResolver(Chain, new FontResolverOptions { MaxCachedRequests = 0 }).Resolve(null, false, false, out _).Family);
        Assert.Equal("Liberation Sans", new FontResolver(Chain, new FontResolverOptions { MaxCachedRequests = 1 }).Resolve(null, false, false, out _).Family);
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

    /// <summary>
    ///     Builds the faces of a theme family "Brand" of the weights 300, 400, 700, 800, and an italic 400, each labeled by
    ///     <see cref="FontFace.WithStyle(int, bool)"/>.
    /// </summary>
    /// <returns>The faces, in the order light, regular, bold, extra bold, italic.</returns>
    private static FontFace[] BrandFaces() =>
    [
        SelectionTestFonts.Face("Original", name: "brand-300.ttf", codePoints: [0x61]).WithFamily("Brand").WithStyle(300, false),
        SelectionTestFonts.Face("Original", name: "brand-400.ttf", codePoints: [0x62]).WithFamily("Brand").WithStyle(400, false),
        SelectionTestFonts.Face("Original", name: "brand-700.ttf", codePoints: [0x63]).WithFamily("Brand").WithStyle(700, false),
        SelectionTestFonts.Face("Original", name: "brand-800.ttf", codePoints: [0x64]).WithFamily("Brand").WithStyle(800, false),
        SelectionTestFonts.Face("Original", name: "brand-400i.ttf", codePoints: [0x65]).WithFamily("Brand").WithStyle(400, true),
    ];

    /// <summary>
    ///     Proves that a weight selects, within the family that was found, the face that the matching order of the weights
    ///     picks, in every source of faces: the additional faces, the additional directories, the installed fonts, and the
    ///     chain, and for the generic keywords and the common aliases that resolve to the chain.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_Weight_ChoosesTheNearestWeightOfTheFamily()
    {
        // Arrange: the family Brand as additional faces; as installed faces; in a directory (weight classes 300 and 800);
        // appended to the chain; and the standard chain for the keywords
        var brand = BrandFaces();
        using var directory = new TempFontDirectory();
        foreach (var weightClass in new[] { 300, 800 })
        {
            var builder = SyntheticFontBuilder.MinimalValid();
            builder.AddTable("name", SyntheticFontBuilder.Name(new[]
            {
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Folder"),
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, "Regular"),
            }));
            builder.AddTable("OS/2", SyntheticFontBuilder.Os2(weightClass, weightClass >= 600 ? 0x20 : 0x40));
            builder.AddTable("post", SyntheticFontBuilder.Post(0));
            directory.Write(builder.Build(), $"folder-{weightClass}.ttf");
        }

        var named = new FontResolver(Chain, new FontResolverOptions { AdditionalFaces = brand });
        var installed = new FontResolver(Chain, new FontResolverOptions { UseSystemFonts = true }, default, () => brand);
        var fromDirectory = new FontResolver(Chain, new FontResolverOptions { AdditionalDirectories = [directory.Path] });
        var inChain = new FontResolver(Chain.Append(brand));
        var aliased = new FontResolver(Chain.Append(brand), new FontResolverOptions { MapCommonAliasesToBundled = true });

        // Act / Assert: the additional faces and the installed fonts give the matching order of the weights
        foreach (var resolver in new[] { named, installed, inChain })
        {
            Assert.Multiple(
                () => Assert.Equal(300, resolver.Resolve("Brand", 300, false, out _).Weight),
                () => Assert.Equal(400, resolver.Resolve("brand", 400, false, out _).Weight),
                () => Assert.Equal(400, resolver.Resolve("Brand", 500, false, out _).Weight),
                () => Assert.Equal(700, resolver.Resolve("Brand", 600, false, out _).Weight),
                () => Assert.Equal(800, resolver.Resolve("Brand", 900, false, out _).Weight),
                () => Assert.Equal(300, resolver.Resolve("Brand", 100, false, out _).Weight),
                () => Assert.Equal((400, true), (resolver.Resolve("Brand", 800, true, out _).Weight, resolver.Resolve("Brand", 800, true, out _).Italic)));
        }

        // Assert: the directory faces have the weights that the fonts declare; the generic keyword resolves to the chain
        Assert.Multiple(
            () => Assert.Equal(300, fromDirectory.Resolve("Folder", 400, false, out _).Weight),
            () => Assert.Equal(800, fromDirectory.Resolve("Folder", 700, false, out _).Weight),
            () => Assert.Equal(FontSource.AdditionalDirectory, fromDirectory.Resolve("Folder", 700, false, out _).Source),
            () => Assert.Equal(400, new FontResolver(Chain).Resolve("serif", 300, false, out _).Weight),
            () => Assert.Equal(700, new FontResolver(Chain).Resolve("sans-serif", 900, false, out _).Weight),
            () => Assert.Equal(700, aliased.Resolve("Arial", 600, false, out _).Weight),
            () => Assert.Equal(300, aliased.Resolve("Brand", 300, false, out _).Weight));
    }

    /// <summary>
    ///     Proves that the weight of the face that was chosen is reported as the weight of the result, which may differ
    ///     from the weight that was requested, together with the bold flag that follows it.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_Weight_ReportsTheWeightOfTheChosenFace()
    {
        // Arrange
        var resolver = new FontResolver(Chain, new FontResolverOptions { AdditionalFaces = BrandFaces() });

        // Act
        var exact = resolver.Resolve("Brand", 800, false, out var exactFailure);
        var other = resolver.Resolve("Brand", 650, false, out _);
        var light = resolver.Resolve("Brand", 300, false, out _);

        // Assert: the result carries the weight of its face, the flag of the face, and no failure
        Assert.Multiple(
            () => Assert.Equal((800, true), (exact.Weight, exact.Bold)),
            () => Assert.Null(exactFailure),
            () => Assert.Equal(exact.Face.Weight, exact.Weight),
            () => Assert.Equal((700, true), (other.Weight, other.Bold)),
            () => Assert.Equal((300, false), (light.Weight, light.Bold)),
            () => Assert.Equal(FontSource.AdditionalFace, light.Source));
    }

    /// <summary>
    ///     Proves that for the families of the standard chain, which have one face of each bold and italic combination,
    ///     the calls with the bold flag and the calls with the weights 700 and 400 resolve to the same faces, for every
    ///     list, flag, and weight that stands for the flag.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_WeightAndBoldFlag_GiveTheSameResultsForSingleWeightFamilies()
    {
        // Arrange: lists that name the keywords, a family of the chain, an alias, an unknown family, and nothing
        var resolver = new FontResolver(Chain, new FontResolverOptions { MapCommonAliasesToBundled = true });
        var lists = new string?[] { null, "serif", "monospace", "Liberation Serif", "Arial, sans-serif", "Missing, Liberation Mono", "Noto Sans" };

        foreach (var list in lists)
        {
            foreach (var bold in new[] { false, true })
            {
                foreach (var italic in new[] { false, true })
                {
                    // Act
                    var byFlag = resolver.Resolve(list, bold, italic, out var flagFailure);
                    var byWeight = resolver.Resolve(list, bold ? 700 : 400, italic, out var weightFailure);

                    // Assert: the same resolution and the same failure
                    Assert.Equal(byFlag, byWeight);
                    Assert.Equal(flagFailure, weightFailure);
                }
            }
        }
    }

    /// <summary>
    ///     Proves that a request with a bold flag and the same request with the weight 700 (400 without the flag) share one
    ///     entry of the request cache, and that other weights have entries of their own.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_BoldFlagAndEquivalentWeight_ShareOneCacheEntry()
    {
        // Arrange
        var resolver = new FontResolver(Chain, new FontResolverOptions { AdditionalFaces = BrandFaces() });

        // Act / Assert: bold true and 700 are one request, false and 400 are one request, 300 is another
        resolver.Resolve("Brand", true, false, out _);
        Assert.Equal(1, resolver.CachedRequestCount);
        resolver.Resolve("Brand", 700, false, out _);
        Assert.Equal(1, resolver.CachedRequestCount);
        resolver.Resolve("Brand", false, false, out _);
        resolver.Resolve("Brand", 400, false, out _);
        Assert.Equal(2, resolver.CachedRequestCount);
        resolver.Resolve("Brand", 300, false, out _);
        resolver.Resolve("Brand", 301, false, out _);
        Assert.Equal(4, resolver.CachedRequestCount);
    }

    /// <summary>
    ///     Proves that a weight outside 1 to 1000 is refused with ArgumentOutOfRangeException, also when the cache is
    ///     disabled or the list is empty, and that the bounds are accepted.
    /// </summary>
    [Fact]
    public void FontResolver_Resolve_InvalidWeight_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var cached = new FontResolver(Chain);
        var uncached = new FontResolver(Chain, new FontResolverOptions { MaxCachedRequests = 0 });

        // Act / Assert
        Assert.Multiple(
            () => Assert.Throws<ArgumentOutOfRangeException>(() => cached.Resolve("serif", 0, false, out _)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => cached.Resolve(null, 1001, false, out _)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => uncached.Resolve("Brand", -1, true, out _)),
            () => Assert.Equal(0, cached.CachedRequestCount),
            () => Assert.Equal("Liberation Sans", cached.Resolve(null, 1, false, out _).Family),
            () => Assert.Equal("Liberation Sans", uncached.Resolve(null, 1000, false, out _).Family));
    }
}
