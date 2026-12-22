using System.Runtime.InteropServices;

namespace DemaConsulting.Fonts;

/// <summary>
///     Provides opt-in discovery of the fonts installed on the host operating system (<see cref="Faces"/>) and
///     best-effort name and style matching against them (<see cref="FindBestMatch"/>, <see cref="FindInFamily"/>).
/// </summary>
/// <remarks>
///     <para>
///         <b>System fonts are opt-in.</b> Nothing in this library looks at the fonts of the machine on its own: the
///         bundled font packages and the fonts you add yourself (see <see cref="FontFace.FromFile"/> and
///         <see cref="FontDirectoryScanner"/>) give the same result on every machine. The font directories of the
///         operating system are scanned only when your code first touches a member of this class, so a program that
///         never calls it never pays for the scan and never depends on what is installed. A document that is meant to
///         look the same everywhere should not use system fonts, and one that embeds the fonts it uses should pass
///         <c>embeddableOnly: true</c> so that a font whose license forbids embedding is never chosen.
///     </para>
///     <para>
///         <b>Which directories are scanned.</b> Exactly these, each with all of its subdirectories (a directory that is
///         a link is never followed, but a root or a font file that is a link is accepted, because system font
///         directories commonly use links), in this order, system directories first and per-user directories last. A
///         directory that does not exist is skipped.
///     </para>
///     <list type="bullet">
///         <item>
///             <description>
///                 <b>Windows</b>: the system Fonts folder (<c>Environment.GetFolderPath(SpecialFolder.Fonts)</c>,
///                 normally <c>C:\Windows\Fonts</c>), then <c>%LOCALAPPDATA%\Microsoft\Windows\Fonts</c> (the fonts that
///                 a user installed for themselves; skipped when <c>LOCALAPPDATA</c> is not set).
///             </description>
///         </item>
///         <item>
///             <description>
///                 <b>macOS</b>: <c>/System/Library/Fonts</c>, <c>/Library/Fonts</c>, then <c>~/Library/Fonts</c>,
///                 where <c>~</c> is the user profile folder.
///             </description>
///         </item>
///         <item>
///             <description>
///                 <b>Linux and every other platform</b>: <c>/usr/share/fonts</c>, <c>/usr/local/share/fonts</c>, then
///                 <c>~/.local/share/fonts</c> and <c>~/.fonts</c>, where <c>~</c> is the user profile folder (the home
///                 directory).
///             </description>
///         </item>
///     </list>
///     <para>
///         No other location is consulted: not the directories that a font configuration file or the
///         <c>XDG_DATA_HOME</c> and <c>XDG_DATA_DIRS</c> variables add, not fonts that an application ships, and not
///         fonts on network or removable media. A font that is installed elsewhere is not in <see cref="Faces"/>; add
///         it with <see cref="FontDirectoryScanner"/> or <see cref="FontFace.FromFile"/>. The scan keeps the default
///         limit on the size of one font file (<see cref="FontScanLimits.MaxFileBytes"/>) and otherwise generous bounds
///         on the number of directories, entries, files and faces.
///     </para>
///     <para>
///         <c>SystemFontCatalog</c> is a format-agnostic building block: it knows nothing about any particular
///         document format's font-naming conventions (for example a PDF subset tag or a Standard-14 name) - a caller is
///         responsible for cleaning up a format-specific font name into a plain family-name hint before calling
///         <see cref="FindBestMatch"/>. It never consults the bundled fonts: composing "system match, else bundled
///         font" is the caller's responsibility.
///     </para>
///     <para>
///         <see cref="Faces"/> is built exactly once per process, the first time it is accessed, and is never scanned
///         again - installing or removing a font on the host machine while the process is running is not detected. The
///         scan is deliberately tolerant of failure: a missing or inaccessible directory, a malformed font file, or
///         a single corrupt face within an otherwise well-formed collection is silently skipped rather than aborting
///         the whole catalog build (see <see cref="FontDirectoryScanner"/>). An empty catalog (for example on a minimal
///         container image) is a valid outcome. Each face describes a font file on disk, so its
///         <see cref="FontFace.License"/> is <c>NOASSERTION</c>; the license of a system font is the business of its
///         owner and of the user, which is why <see cref="FontFace.IsEmbeddable"/> is available to honor the embedding
///         permission that the font itself declares.
///     </para>
///     <para>
///         <b>Thread safety</b>: every member of this class is safe to call concurrently from multiple threads, with no
///         external synchronization. <see cref="Faces"/> is backed by a <see cref="Lazy{T}"/> constructed with
///         <see cref="LazyThreadSafetyMode.ExecutionAndPublication"/> - concurrent first-time callers block until a
///         single winning thread finishes the directory scan, after which every caller observes that same published
///         result; the scan is never run more than once per process, and no caller can observe a partially built
///         catalog. <see cref="FindBestMatch"/> and <see cref="FindInFamily"/> only read immutable data.
///     </para>
/// </remarks>
/// <example>
///     Opt into system fonts: look for Arial, or the closest sans-serif font that is installed, and use it only if its
///     license allows embedding.
///     <code language="csharp">
/// using System;
/// using DemaConsulting.Fonts;
///
/// // This line is the opt-in: the operating system's font directories are scanned now, once per process
/// FontFace? face = SystemFontCatalog.FindBestMatch(
///     "Arial", bold: false, italic: false, serif: false, fixedPitch: false, embeddableOnly: true);
///
/// Console.WriteLine(face is null
///     ? "No suitable system font; use a bundled font instead."
///     : $"{face.Family} {face.SubfamilyName} from {face.FilePath}");
/// </code>
/// </example>
public static class SystemFontCatalog
{
    /// <summary>
    ///     The well-known family names searched, in order, when no exact family match is found and a "generic
    ///     sans-serif" font is requested (<see cref="FindBestMatch"/>'s second tier) - the first of these actually
    ///     present in the catalog wins.
    /// </summary>
    private static readonly string[] GenericSansFamilies =
    [
        "Arial", "Helvetica", "Liberation Sans", "DejaVu Sans", "Nimbus Sans", "Segoe UI",
    ];

    /// <summary>
    ///     The well-known family names searched, in order, when no exact family match is found and a "generic serif"
    ///     font is requested (<see cref="FindBestMatch"/>'s second tier) - the first of these actually present in the
    ///     catalog wins.
    /// </summary>
    private static readonly string[] GenericSerifFamilies =
    [
        "Times New Roman", "Times", "Liberation Serif", "DejaVu Serif", "Nimbus Roman",
    ];

    /// <summary>
    ///     The well-known family names searched, in order, when no exact family match is found and a "generic
    ///     monospace" font is requested (<see cref="FindBestMatch"/>'s second tier) - the first of these actually
    ///     present in the catalog wins.
    /// </summary>
    private static readonly string[] GenericMonospaceFamilies =
    [
        "Courier New", "Courier", "Liberation Mono", "DejaVu Sans Mono", "Consolas",
    ];

    /// <summary>
    ///     The bounds of the scan behind <see cref="Faces"/>: far more generous than the defaults of
    ///     <see cref="FontScanLimits"/>, since this scan reads only the headers of the host operating system's own font
    ///     directories and exists to keep a pathological tree from running without end, not to cut a normal
    ///     installation short.
    /// </summary>
    private static readonly FontScanLimits CatalogScanLimits = new()
    {
        MaxDirectories = 100_000,
        MaxEntries = 2_000_000,
        MaxFontFiles = 50_000,
        MaxFaces = 200_000,
    };

    /// <summary>
    ///     Backs <see cref="Faces"/> - built once per process, on first access, and never scanned again. Uses
    ///     <see cref="LazyThreadSafetyMode.ExecutionAndPublication"/> so concurrent first-time accessors block on a
    ///     single winning thread's scan rather than each independently (and redundantly) scanning, and so no thread can
    ///     ever observe a partially built catalog - see the class remarks' "Thread safety" section.
    /// </summary>
    private static readonly Lazy<IReadOnlyList<FontFace>> LazyFaces =
        new(BuildCatalog, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    ///     Gets every face (for a <c>.ttc</c> collection, every member) discovered by scanning this operating system's
    ///     well-known font directories, built exactly once per process on first access.
    /// </summary>
    /// <remarks>
    ///     Reading this property is the opt-in to system fonts. It never throws: a missing or inaccessible scan
    ///     directory, or a candidate file that fails to parse as a font, is silently skipped rather than aborting the
    ///     scan. The faces are in a deterministic order for a given set of installed fonts (see
    ///     <see cref="FontDirectoryScanner"/>). An empty result (for example on a minimal container image with no fonts
    ///     installed at all) is a valid, expected outcome, not an error. Safe to call concurrently from any number of
    ///     threads - see the class remarks' "Thread safety" section.
    /// </remarks>
    public static IReadOnlyList<FontFace> Faces => LazyFaces.Value;

    /// <summary>
    ///     Finds the closest-matching face in <see cref="Faces"/> for a requested family-name hint and style, following
    ///     a two-tier strategy: an exact (case-insensitive) family-name match first, then - only when no exact family
    ///     match exists - a search of a small, hand-maintained list of well-known generic-family names
    ///     (sans-serif, serif, monospace) for the first one actually present on this system.
    /// </summary>
    /// <param name="familyNameHint">
    ///     A plain font family name to match, already cleaned of any format-specific decoration (for example a PDF
    ///     subset tag or a <c>,Bold</c>/<c>-Italic</c>-style suffix) by the caller. A <see langword="null"/> hint has no
    ///     exact family match and goes straight to the generic tier.
    /// </param>
    /// <param name="bold">Whether a bold style is requested.</param>
    /// <param name="italic">Whether an italic style is requested.</param>
    /// <param name="serif">
    ///     Whether a serif design is requested - consulted only for the generic tier, and mutually exclusive with
    ///     <paramref name="fixedPitch"/> in this model (<paramref name="fixedPitch"/> takes priority when both are
    ///     <see langword="true"/>).
    /// </param>
    /// <param name="fixedPitch">
    ///     Whether a fixed-pitch (monospace) design is requested - consulted only for the generic tier.
    /// </param>
    /// <param name="embeddableOnly">
    ///     <see langword="true"/> to consider only faces whose font license allows embedding (see
    ///     <see cref="FontFace.IsEmbeddable"/>), so a face that forbids embedding behaves as if it were not installed;
    ///     <see langword="false"/> (the default) to consider every face.
    /// </param>
    /// <returns>
    ///     The best-matching face, or <see langword="null"/> when <see cref="Faces"/> is empty, or genuinely has no
    ///     exact family match and no generic-bucket match either. This method never consults the bundled fonts. Safe to
    ///     call concurrently from any number of threads - see the class remarks' "Thread safety" section.
    /// </returns>
    /// <example>
    ///     <code language="csharp">
    /// using DemaConsulting.Fonts;
    ///
    /// // Opts into system fonts; a monospaced face for code, bold if possible
    /// FontFace? mono = SystemFontCatalog.FindBestMatch(
    ///     "Cascadia Mono", bold: true, italic: false, serif: false, fixedPitch: true);
    /// </code>
    /// </example>
    public static FontFace? FindBestMatch(
        string? familyNameHint,
        bool bold,
        bool italic,
        bool serif,
        bool fixedPitch,
        bool embeddableOnly = false) =>
        FindBestMatchCore(Faces, familyNameHint, bold, italic, serif, fixedPitch, embeddableOnly);

    /// <summary>
    ///     Finds the face of <paramref name="faces"/> whose family name equals <paramref name="family"/>
    ///     (case-insensitively, exactly - no generic-family substitution) in the closest style.
    /// </summary>
    /// <param name="faces">
    ///     The faces to search, for example <see cref="Faces"/> or the result of <see cref="FontDirectoryScanner.Scan"/>.
    /// </param>
    /// <param name="family">The family name to match.</param>
    /// <param name="bold">Whether a bold style is requested.</param>
    /// <param name="italic">Whether an italic style is requested.</param>
    /// <param name="embeddableOnly">
    ///     <see langword="true"/> to skip faces whose font license forbids embedding (see
    ///     <see cref="FontFace.IsEmbeddable"/>); <see langword="false"/> (the default) to consider every face.
    /// </param>
    /// <returns>
    ///     The face with the fewest differing bold/italic flags (the first one in <paramref name="faces"/> wins a tie),
    ///     or <see langword="null"/> when no face has the family.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="faces"/> or <paramref name="family"/> is <see langword="null"/>.
    /// </exception>
    /// <remarks>
    ///     Safe to call concurrently from any number of threads: it only reads <paramref name="faces"/>.
    /// </remarks>
    public static FontFace? FindInFamily(
        IReadOnlyList<FontFace> faces,
        string family,
        bool bold,
        bool italic,
        bool embeddableOnly = false)
    {
        ArgumentNullException.ThrowIfNull(faces);
        ArgumentNullException.ThrowIfNull(family);

        FontFace? best = null;
        var bestScore = int.MaxValue;
        foreach (var candidate in faces)
        {
            if (!string.Equals(candidate.Family, family, StringComparison.OrdinalIgnoreCase)
                || (embeddableOnly && !candidate.IsEmbeddable))
            {
                continue;
            }

            var score = (candidate.IsBold != bold ? 1 : 0) + (candidate.IsItalic != italic ? 1 : 0);
            if (score < bestScore)
            {
                best = candidate;
                bestScore = score;
            }
        }

        return best;
    }

    /// <summary>
    ///     The <see cref="FindBestMatch"/> scoring algorithm, exposed over an injectable candidate list so its
    ///     tier-1/tier-2/no-match correctness can be tested without depending on what happens to be installed on the
    ///     machine running the tests.
    /// </summary>
    /// <param name="candidates">The font catalog to search (in production, <see cref="Faces"/>).</param>
    /// <param name="familyNameHint">See <see cref="FindBestMatch"/>.</param>
    /// <param name="bold">See <see cref="FindBestMatch"/>.</param>
    /// <param name="italic">See <see cref="FindBestMatch"/>.</param>
    /// <param name="serif">See <see cref="FindBestMatch"/>.</param>
    /// <param name="fixedPitch">See <see cref="FindBestMatch"/>.</param>
    /// <param name="embeddableOnly">See <see cref="FindBestMatch"/>.</param>
    /// <returns>See <see cref="FindBestMatch"/>.</returns>
    internal static FontFace? FindBestMatchCore(
        IReadOnlyList<FontFace> candidates,
        string? familyNameHint,
        bool bold,
        bool italic,
        bool serif,
        bool fixedPitch,
        bool embeddableOnly = false)
    {
        // A null hint (tolerated, as before FindInFamily existed) simply has no exact family match
        var exactMatch = familyNameHint is null ? null : FindInFamily(candidates, familyNameHint, bold, italic, embeddableOnly);
        if (exactMatch is not null)
        {
            return exactMatch;
        }

        var proportionalFamilies = serif ? GenericSerifFamilies : GenericSansFamilies;
        var genericFamilies = fixedPitch ? GenericMonospaceFamilies : proportionalFamilies;

        foreach (var genericFamily in genericFamilies)
        {
            var bucketMatch = FindInFamily(candidates, genericFamily, bold, italic, embeddableOnly);
            if (bucketMatch is not null)
            {
                return bucketMatch;
            }
        }

        return null;
    }

    /// <summary>
    ///     Builds a catalog by scanning an explicit, caller-supplied set of directory roots, exposed separately from
    ///     the scan behind <see cref="Faces"/> so this scan/tolerance logic (a missing root, an inaccessible
    ///     subdirectory, or a malformed candidate file are all silently skipped) can be tested against controlled
    ///     temporary directories, without depending on what happens to be installed on the machine running the tests.
    ///     Linked font files and linked roots are accepted (a system font directory commonly uses them); linked
    ///     subdirectories are never followed.
    /// </summary>
    /// <param name="roots">The directory roots to scan.</param>
    /// <returns>Every well-formed font face discovered.</returns>
    internal static IReadOnlyList<FontFace> BuildCatalogFromRoots(IEnumerable<string> roots) =>
        FontDirectoryScanner.Scan(roots, CatalogScanLimits, trustLinkedFiles: true);

    /// <summary>
    ///     Builds the catalog behind <see cref="Faces"/>: scans every well-known font directory of this operating
    ///     system with <see cref="FontDirectoryScanner"/> (header-level metadata only; the fonts are not fully read).
    /// </summary>
    /// <returns>Every well-formed font face discovered.</returns>
    private static IReadOnlyList<FontFace> BuildCatalog() => BuildCatalogFromRoots(GetScanRoots());

    /// <summary>
    ///     Reports this process's well-known font-directory scan roots for the current operating system, per
    ///     <see cref="RuntimeInformation.IsOSPlatform"/>.
    /// </summary>
    /// <returns>The roots, system directories first and per-user directories last.</returns>
    private static IEnumerable<string> GetScanRoots()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            yield return Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

            var localAppData = Environment.GetEnvironmentVariable("LOCALAPPDATA");
            if (!string.IsNullOrEmpty(localAppData))
            {
                yield return Path.Join(localAppData, "Microsoft", "Windows", "Fonts");
            }

            yield break;
        }

        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            yield return "/System/Library/Fonts";
            yield return "/Library/Fonts";

            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(home))
            {
                yield return Path.Join(home, "Library", "Fonts");
            }

            yield break;
        }

        // Linux (and any other non-Windows/non-macOS platform): the FreeDesktop-conventional system, local, and
        // per-user font directories.
        yield return "/usr/share/fonts";
        yield return "/usr/local/share/fonts";

        var homeDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrEmpty(homeDirectory))
        {
            yield return Path.Join(homeDirectory, ".local", "share", "fonts");
            yield return Path.Join(homeDirectory, ".fonts");
        }
    }
}
