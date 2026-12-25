namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Real-filesystem integration tests for <see cref="SystemFontCatalog"/>: unconditional on every CI runner
///     (Windows, Linux, macOS), never skipped, but "conditionally strengthen the assertion" - each test asserts a
///     property that is always true regardless of how many (or how few) fonts happen to be installed on the machine
///     actually running the test.
/// </summary>
public class SystemFontCatalogRealDiscoveryTests
{
    /// <summary>
    ///     Validates that scanning this operating system's real, well-known font directories completes without throwing,
    ///     and that every discovered face has a path that genuinely exists on disk, a non-empty family name, and one of
    ///     the four supported font-file extensions - regardless of whether the catalog turns out to be empty (for example
    ///     a minimal container image with no fonts installed) or populated.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_RealFilesystem_ScanKnownOsDirectories_DiscoversFontsOrIsGracefullyEmpty()
    {
        // Act: this is the real, unmocked scan
        var faces = SystemFontCatalog.Faces;

        // Assert: the scan completed (no exception), and every reported face satisfies the documented invariants
        Assert.NotNull(faces);
        foreach (var face in faces)
        {
            Assert.NotNull(face.FilePath);
            Assert.True(File.Exists(face.FilePath), $"Reported font path '{face.FilePath}' does not exist.");
            Assert.False(string.IsNullOrEmpty(face.Family), $"Reported font '{face.FilePath}' has an empty family name.");
            Assert.True(face.FaceIndex >= 0);
            var extension = Path.GetExtension(face.FilePath);
            Assert.True(
                extension.Equals(".ttf", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".ttc", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".otf", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".otc", StringComparison.OrdinalIgnoreCase),
                $"Reported font path '{face.FilePath}' does not end in .ttf, .ttc, .otf, or .otc.");
        }
    }

    /// <summary>
    ///     Validates the strongest property that can be asserted without depending on what is actually installed: if a
    ///     documented platform-typical family (Arial on Windows, Liberation Sans or DejaVu Sans on Linux, Helvetica on
    ///     macOS) is present in <see cref="SystemFontCatalog.Faces"/>, then
    ///     <see cref="SystemFontCatalog.FindBestMatch(string?, bool, bool, bool, bool, bool)"/> resolves to that real system font; if none of those families
    ///     are installed, the weaker (always-true) property is asserted instead: the match for an unrelated, made-up
    ///     family name is <see langword="null"/>. With the embeddable-only option, a match is always embeddable.
    /// </summary>
    [Fact]
    public void SystemFontCatalog_RealFilesystem_KnownPlatformFontFamily_ResolvesToRealFontWhenInstalled()
    {
        // Arrange: the same well-known generic-sans family list that FindBestMatch itself searches, so "installed" here is
        // always consistent with what a made-up-name query would actually resolve to
        string[] platformTypicalSansFamilies =
        [
            "Arial", "Helvetica", "Liberation Sans", "DejaVu Sans", "Nimbus Sans", "Segoe UI",
        ];

        var installedFamily = platformTypicalSansFamilies.FirstOrDefault(
            family => SystemFontCatalog.Faces.Any(
                f => string.Equals(f.Family, family, StringComparison.OrdinalIgnoreCase)));

        if (installedFamily is not null)
        {
            // Act: look up the installed family by its own exact name
            var match = SystemFontCatalog.FindBestMatch(
                installedFamily, bold: false, italic: false, serif: false, fixedPitch: false);

            // Assert: strong assertion: a real system font resolves for its own exact family name
            Assert.NotNull(match);
            Assert.Equal(installedFamily, match.Family, ignoreCase: true);

            // Act / Assert: the option can only narrow the choice
            var embeddable = SystemFontCatalog.FindBestMatch(
                installedFamily, bold: false, italic: false, serif: false, fixedPitch: false, embeddableOnly: true);
            Assert.True(embeddable is null || embeddable.IsEmbeddable);
        }
        else
        {
            // Act: look up a made-up name
            var match = SystemFontCatalog.FindBestMatch(
                "Totally-Unlikely-Font-Name-Nonexistent", bold: false, italic: false, serif: false, fixedPitch: false);

            // Assert: weaker, always-true assertion: nothing in the OS-only catalog matches a made-up name
            Assert.Null(match);
        }
    }
}
