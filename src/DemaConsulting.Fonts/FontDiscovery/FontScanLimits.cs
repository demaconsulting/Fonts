namespace DemaConsulting.Fonts;

/// <summary>
///     The bounds <see cref="FontDirectoryScanner.Scan"/> keeps one scan within, so a huge or hostile
///     directory tree cannot make it run for an unbounded time or build an unbounded result.
/// </summary>
/// <remarks>
///     <para>
///         The scan stops at the first count bound it reaches (directories, entries, font files, faces) and keeps what it
///         found before that point: the part of a tree it reads is deterministic, because directories and files are
///         visited in a fixed order (see <see cref="FontDirectoryScanner"/>). Reaching a bound is not an error. The size
///         bound <see cref="MaxFileBytes"/> is different in kind: it does not end the scan, it excludes the one font file
///         that is too large, and the scan goes on with the next one.
///     </para>
///     <para>
///         <b>Thread safety</b>: instances are immutable once constructed (the properties are
///         <see langword="init"/>-only), so one instance may be shared freely between threads.
///     </para>
/// </remarks>
/// <example>
///     Scan a folder of brand fonts, but never look at more than 50 font files.
///     <code language="csharp">
/// using System;
/// using DemaConsulting.Fonts;
///
/// var limits = new FontScanLimits { MaxFontFiles = 50 };
/// foreach (FontFace face in FontDirectoryScanner.Scan(new[] { "brand-fonts" }, limits))
/// {
///     Console.WriteLine($"{face.Family} {face.SubfamilyName}");
/// }
/// </code>
/// </example>
public sealed record FontScanLimits
{
    /// <summary>The default value of <see cref="MaxDirectories"/>.</summary>
    private const int DefaultMaxDirectories = 10_000;

    /// <summary>The default value of <see cref="MaxEntries"/>.</summary>
    private const int DefaultMaxEntries = 200_000;

    /// <summary>The default value of <see cref="MaxFontFiles"/>.</summary>
    private const int DefaultMaxFontFiles = 5_000;

    /// <summary>The default value of <see cref="MaxFaces"/>.</summary>
    private const int DefaultMaxFaces = 20_000;

    /// <summary>The default value of <see cref="MaxFileBytes"/>: 256 MiB.</summary>
    private const long DefaultMaxFileBytes = 256L * 1024 * 1024;

    /// <summary>Backs <see cref="MaxDirectories"/>.</summary>
    private readonly int _maxDirectories = DefaultMaxDirectories;

    /// <summary>Backs <see cref="MaxEntries"/>.</summary>
    private readonly int _maxEntries = DefaultMaxEntries;

    /// <summary>Backs <see cref="MaxFontFiles"/>.</summary>
    private readonly int _maxFontFiles = DefaultMaxFontFiles;

    /// <summary>Backs <see cref="MaxFaces"/>.</summary>
    private readonly int _maxFaces = DefaultMaxFaces;

    /// <summary>Backs <see cref="MaxFileBytes"/>.</summary>
    private readonly long _maxFileBytes = DefaultMaxFileBytes;

    /// <summary>
    ///     Gets the largest number of directories one scan lists, across all of its roots (default 10,000).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when set to less than one.</exception>
    public int MaxDirectories
    {
        get => _maxDirectories;
        init => _maxDirectories = RequireAtLeastOne(value, nameof(MaxDirectories));
    }

    /// <summary>
    ///     Gets the largest number of directory entries (files and subdirectories) one scan examines,
    ///     across all of its roots (default 200,000). The entries of a directory count as a whole: a
    ///     directory whose entries would exceed what is left is not used at all.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when set to less than one.</exception>
    public int MaxEntries
    {
        get => _maxEntries;
        init => _maxEntries = RequireAtLeastOne(value, nameof(MaxEntries));
    }

    /// <summary>
    ///     Gets the largest number of font files one scan accepts, across all of its roots (default 5,000).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when set to less than one.</exception>
    public int MaxFontFiles
    {
        get => _maxFontFiles;
        init => _maxFontFiles = RequireAtLeastOne(value, nameof(MaxFontFiles));
    }

    /// <summary>
    ///     Gets the largest number of faces (a collection file holds several) one scan examines, across
    ///     all of its roots (default 20,000).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when set to less than one.</exception>
    public int MaxFaces
    {
        get => _maxFaces;
        init => _maxFaces = RequireAtLeastOne(value, nameof(MaxFaces));
    }

    /// <summary>
    ///     Gets the largest size in bytes of one font file that a scan accepts (default 268,435,456, which is 256 MiB).
    /// </summary>
    /// <remarks>
    ///     A font file that is larger is skipped as if it were not a font, without being opened; the scan goes on with
    ///     the next file (this bound excludes one file, it does not end the scan like the count bounds do). The length
    ///     is checked when the file is listed and again on the stream that the scan opens, so a file that grows in
    ///     between is not accepted either. The same bound applies to the faces that the scan returns: their
    ///     <see cref="FontFace.ReadAllBytes"/> refuses to allocate for a file that is larger (see there), so the bound
    ///     holds for the later use of a face, not only for the scan. The default is generous because large CJK font
    ///     collections are tens of megabytes to over a hundred, and ordinary fonts are far smaller; a caller that scans
    ///     an untrusted tree can lower it. A file of more than 2,147,483,591 bytes can never be read into an array, so a
    ///     higher value does not make <see cref="FontFace.ReadAllBytes"/> succeed for such a file.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when set to less than one.</exception>
    public long MaxFileBytes
    {
        get => _maxFileBytes;
        init => _maxFileBytes = value >= 1
            ? value
            : throw new ArgumentOutOfRangeException(nameof(MaxFileBytes), value, "The bound must be at least 1.");
    }

    /// <summary>
    ///     Checks that a bound is at least one.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="value"/> is less than one.</exception>
    private static int RequireAtLeastOne(int value, string name) =>
        value >= 1
            ? value
            : throw new ArgumentOutOfRangeException(name, value, "The bound must be at least 1.");
}
