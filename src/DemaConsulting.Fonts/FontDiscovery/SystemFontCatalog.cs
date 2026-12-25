using System.Runtime.InteropServices;

namespace DemaConsulting.Fonts;

/// <summary>
///     Provides opt-in discovery of the fonts installed on the host operating system (<see cref="Faces"/>) and
///     best-effort name and style matching against them (<c>FindBestMatch</c>, <c>FindInFamily</c>; each with a bold flag or a weight).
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
///         <see cref="FindBestMatch(string?, int, bool, bool, bool, bool)"/>. It never consults the bundled fonts: composing "system match, else bundled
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
///         catalog. The <c>FindBestMatch</c> and <c>FindInFamily</c> methods only read immutable data.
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
    ///     sans-serif" font is requested (the second tier of <c>FindBestMatch</c>) - the first of these actually
    ///     present in the catalog wins.
    /// </summary>
    private static readonly string[] GenericSansFamilies =
    [
        "Arial", "Helvetica", "Liberation Sans", "DejaVu Sans", "Nimbus Sans", "Segoe UI",
    ];

    /// <summary>
    ///     The well-known family names searched, in order, when no exact family match is found and a "generic serif"
    ///     font is requested (the second tier of <c>FindBestMatch</c>) - the first of these actually present in the
    ///     catalog wins.
    /// </summary>
    private static readonly string[] GenericSerifFamilies =
    [
        "Times New Roman", "Times", "Liberation Serif", "DejaVu Serif", "Nimbus Roman",
    ];

    /// <summary>
    ///     The well-known family names searched, in order, when no exact family match is found and a "generic
    ///     monospace" font is requested (the second tier of <c>FindBestMatch</c>) - the first of these actually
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
        FindBestMatchCore(
            Faces,
            familyNameHint,
            bold ? FontFace.BoldWeight : FontFace.RegularWeight,
            italic,
            serif,
            fixedPitch,
            embeddableOnly);

    /// <summary>
    ///     Finds the closest-matching face in <see cref="Faces"/> for a requested family-name hint, weight, and italic
    ///     flag, by the same two-tier strategy as <see cref="FindBestMatch(string?, bool, bool, bool, bool, bool)"/>: an
    ///     exact (case-insensitive) family-name match first, then the first well-known generic-family name that is
    ///     installed.
    /// </summary>
    /// <param name="familyNameHint">
    ///     A plain font family name to match, already cleaned of any format-specific decoration by the caller. A
    ///     <see langword="null"/> hint has no exact family match and goes straight to the generic tier.
    /// </param>
    /// <param name="weight">The requested weight from 1 to 1000 (400 regular, 700 bold, 300 light, 800 extra bold).</param>
    /// <param name="italic">Whether an italic style is requested.</param>
    /// <param name="serif">Whether a serif design is requested - consulted only for the generic tier.</param>
    /// <param name="fixedPitch">
    ///     Whether a fixed-pitch (monospace) design is requested - consulted only for the generic tier; wins over
    ///     <paramref name="serif"/>.
    /// </param>
    /// <param name="embeddableOnly">
    ///     <see langword="true"/> to consider only faces whose font license allows embedding (see
    ///     <see cref="FontFace.IsEmbeddable"/>); <see langword="false"/> (the default) to consider every face.
    /// </param>
    /// <returns>
    ///     The best-matching face within the family that was found (see
    ///     <see cref="FindInFamily(IReadOnlyList{FontFace}, string, int, bool, bool)"/> for the order), or
    ///     <see langword="null"/> when there is no match. This method never consults the bundled fonts.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="weight"/> is less than 1 or more than 1000.</exception>
    /// <remarks>
    ///     The weight overload of <see cref="FindBestMatch(string?, bool, bool, bool, bool, bool)"/>, which delegates here
    ///     with weight 700 for <c>bold: true</c> and 400 for <c>bold: false</c>. Safe to call concurrently from any number
    ///     of threads.
    /// </remarks>
    public static FontFace? FindBestMatch(
        string? familyNameHint,
        int weight,
        bool italic,
        bool serif,
        bool fixedPitch,
        bool embeddableOnly = false)
    {
        FontFace.RequireWeight(weight, nameof(weight));
        return FindBestMatchCore(Faces, familyNameHint, weight, italic, serif, fixedPitch, embeddableOnly);
    }

    /// <summary>
    ///     Finds the face of <paramref name="faces"/> whose family name equals <paramref name="family"/>
    ///     (case-insensitively, exactly - no generic-family substitution) in the closest style.
    /// </summary>
    /// <param name="faces">
    ///     The faces to search, for example <see cref="Faces"/> or the result of <see cref="FontDirectoryScanner.Scan"/>.
    /// </param>
    /// <param name="family">The family name to match.</param>
    /// <param name="bold">Whether a bold style is requested (weight 700; <see langword="false"/> is weight 400).</param>
    /// <param name="italic">Whether an italic style is requested.</param>
    /// <param name="embeddableOnly">
    ///     <see langword="true"/> to skip faces whose font license forbids embedding (see
    ///     <see cref="FontFace.IsEmbeddable"/>); <see langword="false"/> (the default) to consider every face.
    /// </param>
    /// <returns>
    ///     The same face as <see cref="FindInFamily(IReadOnlyList{FontFace}, string, int, bool, bool)"/> returns for the
    ///     weight 700 (<paramref name="bold"/>) or 400, or <see langword="null"/> when no face has the family.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="faces"/> or <paramref name="family"/> is <see langword="null"/>.
    /// </exception>
    /// <remarks>
    ///     Safe to call concurrently from any number of threads: it only reads <paramref name="faces"/>. For a family
    ///     with at most one face of each bold and italic combination (every family of the font packages that ship one
    ///     weight of a style) the result is the face with the fewest differing flags, as it always was. A family that
    ///     has several faces of one combination gives the one whose weight is nearest to 400 or 700, not the first one
    ///     found; and an italic request is met by an italic face first, even when a non-italic face has the requested
    ///     bold flag (see the remarks of <see cref="FindInFamily(IReadOnlyList{FontFace}, string, int, bool, bool)"/>).
    /// </remarks>
    public static FontFace? FindInFamily(
        IReadOnlyList<FontFace> faces,
        string family,
        bool bold,
        bool italic,
        bool embeddableOnly = false) =>
        FindInFamilyCore(faces, family, bold ? FontFace.BoldWeight : FontFace.RegularWeight, italic, embeddableOnly);

    /// <summary>
    ///     Finds the face of <paramref name="faces"/> whose family name equals <paramref name="family"/>
    ///     (case-insensitively, exactly - no generic-family substitution) whose weight and italic style are the closest
    ///     to the request, by the font matching of CSS Fonts Level 4.
    /// </summary>
    /// <param name="faces">
    ///     The faces to search, for example <see cref="Faces"/> or the result of <see cref="FontDirectoryScanner.Scan"/>.
    /// </param>
    /// <param name="family">The family name to match.</param>
    /// <param name="weight">The requested weight from 1 to 1000 (400 regular, 700 bold, 300 light, 800 extra bold).</param>
    /// <param name="italic">Whether an italic style is requested.</param>
    /// <param name="embeddableOnly">
    ///     <see langword="true"/> to skip faces whose font license forbids embedding (see
    ///     <see cref="FontFace.IsEmbeddable"/>); <see langword="false"/> (the default) to consider every face.
    /// </param>
    /// <returns>
    ///     The best face of the family, or <see langword="null"/> when no face has the family (or none passes
    ///     <paramref name="embeddableOnly"/>). The first of two faces of the same weight and style in
    ///     <paramref name="faces"/> wins.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="faces"/> or <paramref name="family"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="weight"/> is less than 1 or more than 1000.</exception>
    /// <remarks>
    ///     <para>
    ///     The order is that of the font matching algorithm of CSS Fonts Level 4 (section 5.2), within the one family.
    ///     <b>Italic first</b>: when an italic face is requested and the family has italic faces, only those are
    ///     candidates; when it is not requested and the family has non-italic faces, only those are. A family that lacks
    ///     the requested italic state is used as it is (all its faces are candidates), so a request is always met by
    ///     some face of the family. <b>Then the weight</b>, nearest first: for a request from 400 to 500, the weights
    ///     from the request up to 500 in ascending order, then the weights below the request in descending order, then
    ///     the weights above 500 in ascending order; for a request below 400, the weights at or below it in descending
    ///     order, then the weights above it in ascending order; for a request above 500, the weights at or above it in
    ///     ascending order, then the weights below it in descending order.
    ///     </para>
    ///     <para>
    ///     Safe to call concurrently from any number of threads: it only reads <paramref name="faces"/>.
    ///     </para>
    /// </remarks>
    /// <example>
    ///     <code language="csharp">
    /// using DemaConsulting.Fonts;
    ///
    /// // A family with the weights 300, 400, and 700 has no 600 (semibold): the heavier weights are tried first, so a
    /// // request for 600 is met by the 700 face, and a request for 200 by the 300 face
    /// FontFace? semibold = SystemFontCatalog.FindInFamily(SystemFontCatalog.Faces, "Segoe UI", 600, italic: false);
    /// </code>
    /// </example>
    public static FontFace? FindInFamily(
        IReadOnlyList<FontFace> faces,
        string family,
        int weight,
        bool italic,
        bool embeddableOnly = false)
    {
        FontFace.RequireWeight(weight, nameof(weight));
        return FindInFamilyCore(faces, family, weight, italic, embeddableOnly);
    }

    /// <summary>
    ///     Finds the face of the family that is closest to a weight and an italic flag, with the weight already validated.
    /// </summary>
    /// <param name="faces">The faces to search.</param>
    /// <param name="family">The family name, compared ignoring case.</param>
    /// <param name="weight">The requested weight, 1 to 1000.</param>
    /// <param name="italic">Whether italic is requested.</param>
    /// <param name="embeddableOnly">Whether a face that forbids embedding is skipped.</param>
    /// <returns>The best face, or <see langword="null"/> when no face of the family passes.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="faces"/> or <paramref name="family"/> is null.</exception>
    /// <remarks>
    ///     The one place that filters a family out of a list of faces, shared by the bool and the weight overloads and by
    ///     the selection units, so that every selection of the library matches a family the same way.
    /// </remarks>
    internal static FontFace? FindInFamilyCore(
        IReadOnlyList<FontFace> faces,
        string family,
        int weight,
        bool italic,
        bool embeddableOnly)
    {
        ArgumentNullException.ThrowIfNull(faces);
        ArgumentNullException.ThrowIfNull(family);

        // Only the faces of the family (that may be embedded, if that is asked) take part in the matching
        var candidates = faces.Where(candidate =>
            string.Equals(candidate.Family, family, StringComparison.OrdinalIgnoreCase)
            && (!embeddableOnly || candidate.IsEmbeddable));
        return SelectNearest(candidates, weight, italic);
    }

    /// <summary>
    ///     Chooses the face that is nearest to a weight and an italic flag among candidates (one family, or one design of a
    ///     stage), by the font matching of CSS Fonts Level 4: the italic state first, then the weight.
    /// </summary>
    /// <param name="candidates">The faces to choose from; may be empty.</param>
    /// <param name="weight">The requested weight, 1 to 1000; validated by the callers.</param>
    /// <param name="italic">Whether italic is requested.</param>
    /// <returns>
    ///     The best face; the first of two equally good faces in <paramref name="candidates"/>; <see langword="null"/>
    ///     when there is no candidate.
    /// </returns>
    /// <remarks>
    ///     <para>
    ///     The single home of the matching algorithm: <see cref="FontCollection"/>, <see cref="FontFallbackChain"/>, and
    ///     <see cref="FontResolver"/> reach it through <see cref="FindInFamilyCore"/> or directly, so that no selection has
    ///     a private variant. The steps are described at
    ///     <see cref="FindInFamily(IReadOnlyList{FontFace}, string, int, bool, bool)"/>.
    ///     </para>
    ///     <para>
    ///     Each candidate gets a rank (the tier of the CSS order and the position in the tier), and the smallest rank
    ///     wins; a candidate wins over an equal one only when its rank is smaller, which keeps the first of equals.
    ///     </para>
    /// </remarks>
    internal static FontFace? SelectNearest(IEnumerable<FontFace> candidates, int weight, bool italic)
    {
        var all = candidates.ToList();
        if (all.Count == 0)
        {
            return null;
        }

        // Italic first: the italic state of the request narrows the candidates, unless the family has no face of that
        // state, in which case the family is used as it is
        var sameItalic = all.Where(candidate => candidate.IsItalic == italic).ToList();
        var pool = sameItalic.Count > 0 ? sameItalic : all;

        // Then the nearest weight in the order of the CSS Fonts Level 4 table
        var best = pool[0];
        var bestRank = WeightRank(best.Weight, weight);
        foreach (var candidate in pool.Skip(1))
        {
            var rank = WeightRank(candidate.Weight, weight);
            if (rank < bestRank)
            {
                best = candidate;
                bestRank = rank;
            }
        }

        return best;
    }

    /// <summary>
    ///     Ranks a face weight for a requested weight in the order of CSS Fonts Level 4: the smaller the rank, the earlier
    ///     the weight is tried.
    /// </summary>
    /// <param name="faceWeight">The weight of a candidate face, 1 to 1000.</param>
    /// <param name="requested">The requested weight, 1 to 1000.</param>
    /// <returns>A rank that orders the weights as the matching table does; equal weights have equal ranks.</returns>
    /// <remarks>
    ///     The rank is the tier (the group of weights that is tried as a whole) times 2,000, plus the position in the
    ///     tier: the weight itself for a tier that is tried in ascending order, and 1,000 minus the weight for a tier that
    ///     is tried in descending order.
    /// </remarks>
    private static int WeightRank(int faceWeight, int requested)
    {
        const int TierSize = 2000;

        if (requested is >= 400 and <= 500)
        {
            // From the request up to 500 ascending, then below the request descending, then above 500 ascending
            if (faceWeight >= requested && faceWeight <= 500)
            {
                return faceWeight;
            }

            return faceWeight < requested
                ? TierSize + (FontFace.MaxWeight - faceWeight)
                : (2 * TierSize) + faceWeight;
        }

        if (requested < 400)
        {
            // At or below the request descending, then above it ascending
            return faceWeight <= requested
                ? FontFace.MaxWeight - faceWeight
                : TierSize + faceWeight;
        }

        // Above 500: at or above the request ascending, then below it descending
        return faceWeight >= requested
            ? faceWeight
            : TierSize + (FontFace.MaxWeight - faceWeight);
    }

    /// <summary>
    ///     The test seam of <see cref="FindBestMatch(string?, bool, bool, bool, bool, bool)"/>: the same search over an
    ///     injectable candidate list (see the weight overload), so its tier-1/tier-2/no-match correctness can be tested
    ///     without depending on what happens to be installed on the machine running the tests. A bold flag stands for
    ///     the weight 700, and no bold flag for 400.
    /// </summary>
    /// <param name="candidates">The font catalog to search (in production, <see cref="Faces"/>).</param>
    /// <param name="familyNameHint">See <see cref="FindBestMatch(string?, bool, bool, bool, bool, bool)"/>.</param>
    /// <param name="bold">See <see cref="FindBestMatch(string?, bool, bool, bool, bool, bool)"/>.</param>
    /// <param name="italic">See <see cref="FindBestMatch(string?, bool, bool, bool, bool, bool)"/>.</param>
    /// <param name="serif">See <see cref="FindBestMatch(string?, bool, bool, bool, bool, bool)"/>.</param>
    /// <param name="fixedPitch">See <see cref="FindBestMatch(string?, bool, bool, bool, bool, bool)"/>.</param>
    /// <param name="embeddableOnly">See <see cref="FindBestMatch(string?, bool, bool, bool, bool, bool)"/>.</param>
    /// <returns>See <see cref="FindBestMatch(string?, bool, bool, bool, bool, bool)"/>.</returns>
    internal static FontFace? FindBestMatchCore(
        IReadOnlyList<FontFace> candidates,
        string? familyNameHint,
        bool bold,
        bool italic,
        bool serif,
        bool fixedPitch,
        bool embeddableOnly = false) =>
        FindBestMatchCore(
            candidates,
            familyNameHint,
            bold ? FontFace.BoldWeight : FontFace.RegularWeight,
            italic,
            serif,
            fixedPitch,
            embeddableOnly);

    /// <summary>
    ///     The <see cref="FindBestMatch(string?, int, bool, bool, bool, bool)"/> scoring algorithm, exposed over an
    ///     injectable candidate list so its tier-1/tier-2/no-match correctness can be tested without depending on what
    ///     happens to be installed on the machine running the tests.
    /// </summary>
    /// <param name="candidates">The font catalog to search (in production, <see cref="Faces"/>).</param>
    /// <param name="familyNameHint">See <see cref="FindBestMatch(string?, int, bool, bool, bool, bool)"/>.</param>
    /// <param name="weight">The requested weight, 1 to 1000; validated by the callers.</param>
    /// <param name="italic">See <see cref="FindBestMatch(string?, int, bool, bool, bool, bool)"/>.</param>
    /// <param name="serif">See <see cref="FindBestMatch(string?, int, bool, bool, bool, bool)"/>.</param>
    /// <param name="fixedPitch">See <see cref="FindBestMatch(string?, int, bool, bool, bool, bool)"/>.</param>
    /// <param name="embeddableOnly">See <see cref="FindBestMatch(string?, int, bool, bool, bool, bool)"/>.</param>
    /// <returns>See <see cref="FindBestMatch(string?, int, bool, bool, bool, bool)"/>.</returns>
    internal static FontFace? FindBestMatchCore(
        IReadOnlyList<FontFace> candidates,
        string? familyNameHint,
        int weight,
        bool italic,
        bool serif,
        bool fixedPitch,
        bool embeddableOnly = false)
    {
        // A null hint (tolerated, as before FindInFamily existed) simply has no exact family match
        var exactMatch = familyNameHint is null ? null : FindInFamilyCore(candidates, familyNameHint, weight, italic, embeddableOnly);
        if (exactMatch is not null)
        {
            return exactMatch;
        }

        var proportionalFamilies = serif ? GenericSerifFamilies : GenericSansFamilies;
        var genericFamilies = fixedPitch ? GenericMonospaceFamilies : proportionalFamilies;

        foreach (var genericFamily in genericFamilies)
        {
            var bucketMatch = FindInFamilyCore(candidates, genericFamily, weight, italic, embeddableOnly);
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
