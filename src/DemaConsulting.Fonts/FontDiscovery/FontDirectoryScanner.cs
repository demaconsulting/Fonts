using System.Runtime.InteropServices;
using System.Security;

namespace DemaConsulting.Fonts;

/// <summary>
///     Scans directory trees for font files and describes every well-formed face they hold, reading only each font's
///     headers (the glyph data is never read).
/// </summary>
/// <remarks>
///     <para>
///         The scan is deterministic, whatever order the file system lists entries in. Within a root it
///         visits a directory's own font files first, in path order, and then descends into its
///         subdirectories, in path order (depth first), so a font file in a directory always precedes those
///         of its subdirectories; path order is ordinal ignoring case, with the case-sensitive ordinal order
///         as a tie-break. The same tree therefore always yields the same faces in the same order. The
///         bounds of <see cref="FontScanLimits"/> are applied in that traversal order, and every bound stops the
///         scan as soon as its counter reaches the limit: the directory, font file, or face that reaches it is
///         still used, and nothing after it is. The entries of a directory are counted
///         against <see cref="FontScanLimits.MaxEntries"/> as a whole - when the remaining budget cannot cover
///         them, none of that directory is used (and the entries a failing listing did yield are charged) - so
///         the part of an oversized tree that is read is always the
///         same part. Roots are scanned in the order given, and a file reachable from more than one root is
///         reported once, under the path through which the traversal first reached it. Two paths are the same file
///         when their absolute, normalized forms are equal, compared ignoring case on Windows and macOS and
///         case-sensitively elsewhere: so <c>fonts</c>, <c>fonts/</c>, <c>./fonts</c>, and (on Windows and macOS)
///         <c>FONTS</c> as roots name the same files. The library has no portable file identity, so a hard link, a bind
///         mount, a trusted link, or a Windows short (8.3) name that reaches a file by a different path is not
///         recognized as the same file, and the file is reported (and counted against the bounds) once for each path.
///     </para>
///     <para>
///         The scan recognizes the <c>.ttf</c>, <c>.otf</c>, <c>.ttc</c> and <c>.otc</c> extensions in
///         any case. A font file larger than <see cref="FontScanLimits.MaxFileBytes"/> is skipped without being opened.
///         The scan is tolerant of failure: a missing or malformed root, an unreadable directory, an
///         malformed font file, or one corrupt face of an otherwise well-formed collection is skipped,
///         never an error. An empty result is a valid outcome.
///     </para>
///     <para>
///         A subdirectory that is a link (a symbolic link, junction, or other reparse point) is never
///         followed, because a link can point anywhere, including back at an ancestor of the scan. A root
///         that is a link, and a font file that is a link, are skipped unless the caller passes
///         <c>trustLinkedFiles</c>: <see langword="true"/>, for directories it controls or whose layout is
///         known to use links (for example a system font directory).
///     </para>
///     <para>
///         <b>Security</b>: the scan is not a security boundary against someone who can write to the scanned
///         directories while it runs. .NET has no portable way to open a file without following links or to inspect the
///         object that was opened, so the link checks cannot be made atomic with the open: the link status of an entry
///         is read when its directory is listed and read again just before the directory is listed or the file is
///         opened, and a file can still be replaced by a link in the instant between that check and the open. What the
///         checks do guarantee is that a link that exists when the scan examines it is not followed, and the size
///         bound is checked on the stream that was actually opened. What they do not guarantee is that a hostile local
///         process cannot redirect the scan to another file, or to a file outside the root, by replacing entries during
///         the scan; only the final path component of a root, a directory, or a file is checked, never the
///         directories above a root. Scan only directories that untrusted users cannot write to, or treat every
///         face as untrusted input (the font readers are written for that: damaged data is reported as invalid data,
///         and no read is sized from a value in the file).
///     </para>
///     <para>
///         Each face found is a <see cref="FontFace"/> that is read from its file (see
///         <see cref="FontFace.FromFile"/>): its <see cref="FontFace.FilePath"/> is the absolute path, its
///         <see cref="FontFace.License"/> is <c>NOASSERTION</c>, and its header metadata is already known. A face
///         whose headers are valid but whose glyph data is corrupt is listed, because only the headers are read; the
///         scan does not keep the files open. The size bound of the scan also holds for the later use of a face:
///         <see cref="FontFace.ReadAllBytes"/> refuses (with an <see cref="IOException"/>) to read a file that is larger
///         than <see cref="FontScanLimits.MaxFileBytes"/>, including a file that has grown since the scan, and a face
///         opens its file by path again on every use, so a file that was replaced after the scan is read as it is
///         then. Fonts are untrusted input, so use <see cref="FontFace.IsEmbeddable"/>
///         to honor the embedding permission of a font before embedding it in a document.
///     </para>
///     <para>
///         <b>Thread safety</b>: <see cref="Scan"/> keeps all of its state in local variables and reads
///         the file system only, so it may be called concurrently from any number of threads.
///     </para>
/// </remarks>
/// <example>
///     Describe every font of a folder of brand fonts, including its subfolders.
///     <code language="csharp">
/// using System;
/// using DemaConsulting.Fonts;
///
/// foreach (FontFace face in FontDirectoryScanner.Scan(new[] { "brand-fonts" }))
/// {
///     Console.WriteLine($"{face.Family} {face.SubfamilyName}: {face.FilePath}");
/// }
/// </code>
/// </example>
public static class FontDirectoryScanner
{
    /// <summary>
    ///     The order paths are visited and reported in: ordinal ignoring case, so that the order matches the
    ///     alphabetical listing of the case-insensitive file systems of Windows and macOS (a font file named
    ///     <c>arial.ttf</c> before <c>Calibri.ttf</c>, as a directory listing there would give it), with the
    ///     case-sensitive ordinal order breaking a tie so the order is total and identical on every platform.
    /// </summary>
    private static readonly Comparer<string> PathOrder = Comparer<string>.Create(
        static (left, right) =>
        {
            var order = string.Compare(left, right, StringComparison.OrdinalIgnoreCase);
            return order != 0 ? order : string.CompareOrdinal(left, right);
        });

    /// <summary>
    ///     How two paths are compared to decide that they name the same file: ordinal ignoring case on Windows and macOS,
    ///     whose file systems are case-insensitive by default, and ordinal (case-sensitive) everywhere else.
    /// </summary>
    /// <remarks>
    ///     The platform decides, because the library cannot ask a directory whether it is case-sensitive in a portable
    ///     way. A case-sensitive volume on Windows or macOS (or a case-insensitive one on Linux) is therefore not
    ///     recognized: on the first, two files whose names differ only in case count as one and the later is not
    ///     reported; on the second, case variants of one file count as two. The paths that are compared are absolute and
    ///     normalized (<see cref="Path.GetFullPath(string)"/>), so a trailing separator, a <c>.</c> or <c>..</c> segment, or
    ///     a doubled separator in a root does not make a file a different one.
    /// </remarks>
    private static readonly StringComparer PathIdentity =
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows) || RuntimeInformation.IsOSPlatform(OSPlatform.OSX)
            ? StringComparer.OrdinalIgnoreCase
            : StringComparer.Ordinal;

    /// <summary>
    ///     Scans directory trees for fonts.
    /// </summary>
    /// <param name="directories">The roots to scan, in order; a missing, empty or malformed entry contributes nothing.</param>
    /// <param name="limits">
    ///     The bounds of the scan (directories, entries, font files, faces, and the size of one font file);
    ///     <see langword="null"/> means the defaults of <see cref="FontScanLimits"/>.
    /// </param>
    /// <param name="trustLinkedFiles">
    ///     <see langword="true"/> to also accept a root that is a link and font files that are links
    ///     (subdirectories that are links are never followed); <see langword="false"/> (the default) to skip them.
    /// </param>
    /// <param name="cancellationToken">A token that cancels the scan.</param>
    /// <returns>
    ///     Every well-formed face found, with <see cref="FontFace.FilePath"/> an absolute path; the
    ///     <see cref="FontFace.Family"/> is the file name without its extension for a face with no usable <c>name</c>
    ///     table.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="directories"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is canceled.</exception>
    public static IReadOnlyList<FontFace> Scan(
        IEnumerable<string> directories,
        FontScanLimits? limits = null,
        bool trustLinkedFiles = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(directories);

        var budget = new ScanBudget(limits ?? new FontScanLimits());
        var faces = new List<FontFace>();

        // The files accepted so far: a file reachable from several roots is accepted (and counted against the
        // bounds) once; paths are compared the way the file system of the platform compares them
        var seen = new HashSet<string>(PathIdentity);
        foreach (var directory in directories)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // The files come back in traversal order (see the class remarks), which is already deterministic
            var files = CollectFontFiles(directory, trustLinkedFiles, seen, budget, cancellationToken);
            foreach (var file in files)
            {
                if (budget.FacesStopped)
                {
                    break;
                }

                AddFaces(file, faces, budget, trustLinkedFiles, cancellationToken);
            }

            // A bound that is reached ends the scan: what was found before it stays, and the remaining roots
            // are not even enumerated
            if (budget.CollectionStopped || budget.FacesStopped)
            {
                break;
            }
        }

        return faces.AsReadOnly();
    }

    /// <summary>
    ///     Collects the font files of a root and of its subdirectories (except links), skipping what cannot be read.
    /// </summary>
    /// <param name="root">The root; nothing is collected when it does not exist (or is a link and links are not trusted).</param>
    /// <param name="trustLinkedFiles">Whether a root that is a link and linked font files are accepted.</param>
    /// <param name="seen">The files accepted so far by the scan, which a file is added to when it is accepted.</param>
    /// <param name="budget">The bounds of the scan.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The new font files, in traversal order.</returns>
    private static List<string> CollectFontFiles(
        string? root,
        bool trustLinkedFiles,
        HashSet<string> seen,
        ScanBudget budget,
        CancellationToken cancellationToken)
    {
        var files = new List<string>();
        if (string.IsNullOrEmpty(root) || budget.CollectionStopped)
        {
            return files;
        }

        string start;
        try
        {
            if (!Directory.Exists(root))
            {
                return files;
            }

            start = Path.GetFullPath(root);
            if (!trustLinkedFiles && IsLink(new DirectoryInfo(start)))
            {
                return files;
            }
        }
        catch (Exception ex) when (IsFileSystemFailure(ex))
        {
            // A path that cannot be examined (malformed, too long, not permitted) contributes nothing
            return files;
        }

        var pending = new Stack<string>();
        pending.Push(start);
        while (pending.Count > 0 && !budget.CollectionStopped)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var directory = pending.Pop();

            // The link check of the enumeration is repeated right before the directory is listed: a directory that was
            // replaced by a link in between is not followed (a root that is a link is followed only when links are
            // trusted). This narrows the window of a replacement, it does not close it (see the class remarks)
            if ((!trustLinkedFiles || directory != start) && IsLink(new DirectoryInfo(directory)))
            {
                continue;
            }

            if (!budget.TryCountDirectory())
            {
                break;
            }

            ListDirectory(directory, trustLinkedFiles, files, seen, pending, budget, cancellationToken);
        }

        return files;
    }

    /// <summary>
    ///     Lists one directory: adds its font files (in path order) to the result and its subdirectories (except
    ///     links) to the pending stack, so a directory's own font files precede those of its subdirectories.
    /// </summary>
    /// <remarks>
    ///     The entries of a directory are counted against the entry bound as a whole: when the remaining budget
    ///     cannot cover them all, none of them is used and the collection stops, so that what was kept is always
    ///     made of complete directories, whatever order the file system lists the entries in.
    /// </remarks>
    /// <param name="directory">The directory.</param>
    /// <param name="trustLinkedFiles">Whether linked font files are accepted.</param>
    /// <param name="files">The list to add the font files to.</param>
    /// <param name="seen">The files accepted so far by the scan; one already in it is skipped without being counted.</param>
    /// <param name="pending">The stack to push the subdirectories on, so that the first in <see cref="PathOrder"/> is popped first.</param>
    /// <param name="budget">The bounds of the scan.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    private static void ListDirectory(
        string directory,
        bool trustLinkedFiles,
        List<string> files,
        HashSet<string> seen,
        Stack<string> pending,
        ScanBudget budget,
        CancellationToken cancellationToken)
    {
        var fonts = new List<string>();
        var subdirectories = new List<string>();
        var entries = 0;
        try
        {
            foreach (var entry in new DirectoryInfo(directory).EnumerateFileSystemInfos())
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Never examine more than the budget allows, however large the directory is
                if (++entries > budget.RemainingEntries)
                {
                    budget.StopCollection();
                    return;
                }

                if (entry.Attributes.HasFlag(FileAttributes.Directory))
                {
                    // A link can point back at an ancestor, so a linked directory is never followed
                    if (!IsLink(entry))
                    {
                        subdirectories.Add(entry.FullName);
                    }
                }
                else if (IsFontFile(entry.Name)
                    && (trustLinkedFiles || !IsLink(entry))
                    && !ExceedsSizeBound(entry, budget.MaxFileBytes))
                {
                    fonts.Add(entry.FullName);
                }
            }
        }
        catch (Exception ex) when (IsFileSystemFailure(ex))
        {
            // A directory that cannot be listed (removed meanwhile, not permitted, ...) contributes nothing, but
            // the entries it did yield were examined and are charged to the budget
            budget.CountEntries(entries);
            return;
        }

        budget.CountEntries(entries);

        fonts.Sort(PathOrder);
        foreach (var font in fonts)
        {
            // A file already accepted through an earlier root (or a repeated one) is not counted again
            if (seen.Contains(font))
            {
                continue;
            }

            if (!budget.TryCountFontFile())
            {
                break;
            }

            seen.Add(font);
            files.Add(font);
        }

        // Pushed in reverse so that the first subdirectory in path order is visited first
        subdirectories.Sort(PathOrder);
        for (var i = subdirectories.Count - 1; i >= 0; i--)
        {
            pending.Push(subdirectories[i]);
        }
    }

    /// <summary>
    ///     Reads every face of one font file, skipping the whole file (or just the one face of a collection) that
    ///     does not parse.
    /// </summary>
    /// <remarks>
    ///     Only the font's headers are read, through one stream per file, via <see cref="SfntHeaderReader"/>: a face
    ///     whose headers are valid but whose glyph data is corrupt is listed. The stream is closed when the file has
    ///     been read; each face keeps only the path, and opens the file again when its data is requested. The
    ///     conditions of the enumeration are checked again at the moment of opening, as far as that is cheap: when links
    ///     are not trusted the file is skipped if it has become a link, and the length of the opened stream (which is
    ///     the length of the file that is really read) must be within the size bound. That narrows the window in which
    ///     a file can be swapped, it does not close it (see the class remarks).
    /// </remarks>
    /// <param name="path">The font file.</param>
    /// <param name="faces">The list to add the faces to.</param>
    /// <param name="budget">The bounds of the scan.</param>
    /// <param name="trustLinkedFiles">Whether a font file that is a link is accepted.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    private static void AddFaces(
        string path,
        List<FontFace> faces,
        ScanBudget budget,
        bool trustLinkedFiles,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            // The link policy of the enumeration, checked again right before the open
            if (!trustLinkedFiles && IsLink(new FileInfo(path)))
            {
                return;
            }

            var source = new FileFontSource(path, budget.MaxFileBytes);
            using var stream = source.Open();

            // The size bound, checked on the file that was really opened (it may have grown since it was listed, and
            // the listing does not see through a link)
            if (stream.Length > budget.MaxFileBytes)
            {
                return;
            }

            var faceCount = SfntHeaderReader.GetFaceCount(stream);
            for (var faceIndex = 0; faceIndex < faceCount; faceIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!budget.TryCountFace())
                {
                    return;
                }

                if (TryReadFace(stream, faceIndex, out var info))
                {
                    faces.Add(FontFace.Create(source, faceIndex, info, Path.GetFileName(path), path));
                }
            }
        }
        catch (Exception ex) when (IsSkippable(ex))
        {
            // The file could not be opened (or vanished or was locked meanwhile) or its face count is unreadable
        }
    }

    /// <summary>
    ///     Reads the metadata of one face, reporting a face that does not parse as absent.
    /// </summary>
    /// <param name="stream">The font file.</param>
    /// <param name="faceIndex">The face index.</param>
    /// <param name="info">The metadata when the face parses.</param>
    /// <returns><see langword="true"/> when the face parses.</returns>
    private static bool TryReadFace(Stream stream, int faceIndex, out SfntFaceInfo info)
    {
        try
        {
            info = SfntHeaderReader.ReadFace(stream, faceIndex);
            return true;
        }
        catch (Exception ex) when (IsSkippable(ex))
        {
            info = default;
            return false;
        }
    }

    /// <summary>
    ///     Reports whether a font file is larger than the size bound, or its length cannot be read.
    /// </summary>
    /// <param name="entry">The entry, which is a file.</param>
    /// <param name="maxBytes">The largest accepted size in bytes.</param>
    /// <returns>
    ///     <see langword="true"/> when the file is to be skipped. The length of a link may be the length of the link and
    ///     not of its target on some platforms; the stream that is opened for the file is checked again (see
    ///     <see cref="AddFaces"/>), so the bound holds for what is really read.
    /// </returns>
    private static bool ExceedsSizeBound(FileSystemInfo entry, long maxBytes)
    {
        try
        {
            return entry is FileInfo file && file.Length > maxBytes;
        }
        catch (Exception ex) when (IsFileSystemFailure(ex))
        {
            return true;
        }
    }

    /// <summary>
    ///     Reports whether a file system entry is a link: a symbolic link, junction, or other reparse point.
    /// </summary>
    /// <remarks>
    ///     This is the reparse-point <em>attribute</em>, deliberately: it also covers reparse points that
    ///     link-target properties do not report, so no kind of redirection can reopen a cycle, and it exists
    ///     on every target framework.
    /// </remarks>
    /// <param name="entry">The entry.</param>
    /// <returns><see langword="true"/> when the entry is a link, or cannot be inspected.</returns>
    private static bool IsLink(FileSystemInfo entry)
    {
        try
        {
            return entry.Attributes.HasFlag(FileAttributes.ReparsePoint);
        }
        catch (Exception ex) when (IsFileSystemFailure(ex))
        {
            return true;
        }
    }

    /// <summary>
    ///     Reports whether a file name has the extension of a font file the font reader supports.
    /// </summary>
    /// <param name="file">The file name or path.</param>
    /// <returns><see langword="true"/> for <c>.ttf</c>, <c>.otf</c>, <c>.ttc</c> and <c>.otc</c> in any case.</returns>
    private static bool IsFontFile(string file)
    {
        var extension = Path.GetExtension(file);
        return string.Equals(extension, ".ttf", StringComparison.OrdinalIgnoreCase)
            || string.Equals(extension, ".otf", StringComparison.OrdinalIgnoreCase)
            || string.Equals(extension, ".ttc", StringComparison.OrdinalIgnoreCase)
            || string.Equals(extension, ".otc", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Reports whether an exception means that a path or directory cannot be examined or listed.
    /// </summary>
    /// <param name="ex">The exception.</param>
    /// <returns><see langword="true"/> when the path should be skipped rather than the scan failed.</returns>
    private static bool IsFileSystemFailure(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or SecurityException;

    /// <summary>
    ///     Reports whether an exception means that a font file is missing, unreadable or damaged.
    /// </summary>
    /// <param name="ex">The exception.</param>
    /// <returns><see langword="true"/> when the file should be skipped rather than the scan failed.</returns>
    private static bool IsSkippable(Exception ex) =>
        ex is InvalidDataException or OverflowException || IsFileSystemFailure(ex);

    /// <summary>
    ///     Counts the work of one scan against the bounds.
    /// </summary>
    /// <param name="limits">The bounds.</param>
    private sealed class ScanBudget(FontScanLimits limits)
    {
        /// <summary>The directories listed so far.</summary>
        private int _directories;

        /// <summary>The directory entries examined so far.</summary>
        private int _entries;

        /// <summary>The font files accepted so far.</summary>
        private int _fontFiles;

        /// <summary>The faces examined so far.</summary>
        private int _faces;

        /// <summary>Gets a value indicating whether a bound on directories, entries or font files was reached, so no more is collected.</summary>
        public bool CollectionStopped { get; private set; }

        /// <summary>Gets a value indicating whether the bound on faces was reached, so no more is read.</summary>
        public bool FacesStopped { get; private set; }

        /// <summary>Gets the largest size in bytes of one accepted font file.</summary>
        public long MaxFileBytes => limits.MaxFileBytes;

        /// <summary>Gets the number of directory entries the scan may still examine.</summary>
        public int RemainingEntries => limits.MaxEntries - _entries;

        /// <summary>Counts a directory to be listed.</summary>
        /// <returns><see langword="false"/> when the bound is reached.</returns>
        public bool TryCountDirectory() => CountCollected(ref _directories, limits.MaxDirectories);

        /// <summary>Counts the entries of a directory that were examined; the collection stops once the bound is reached.</summary>
        /// <param name="count">The number of entries.</param>
        public void CountEntries(int count)
        {
            _entries += count;
            if (_entries >= limits.MaxEntries)
            {
                CollectionStopped = true;
            }
        }

        /// <summary>Stops the collection of files, because a directory's entries exceed the entry bound.</summary>
        public void StopCollection() => CollectionStopped = true;

        /// <summary>Counts a font file to be accepted.</summary>
        /// <returns><see langword="false"/> when the bound was already reached.</returns>
        public bool TryCountFontFile() => CountCollected(ref _fontFiles, limits.MaxFontFiles);

        /// <summary>Counts a face to be read; the reading stops once the bound is reached.</summary>
        /// <returns><see langword="false"/> when the bound was already reached.</returns>
        public bool TryCountFace()
        {
            if (_faces >= limits.MaxFaces)
            {
                FacesStopped = true;
                return false;
            }

            _faces++;

            // The face just counted is still read; it is the last one
            if (_faces >= limits.MaxFaces)
            {
                FacesStopped = true;
            }

            return true;
        }

        /// <summary>Counts one unit against a collection bound, stopping the collection when it is reached.</summary>
        /// <param name="counter">The counter.</param>
        /// <param name="limit">The bound.</param>
        /// <returns><see langword="false"/> when the bound was already reached.</returns>
        private bool CountCollected(ref int counter, int limit)
        {
            if (counter >= limit)
            {
                CollectionStopped = true;
                return false;
            }

            counter++;

            // The unit just counted is still used; it is the last one
            if (counter >= limit)
            {
                CollectionStopped = true;
            }

            return true;
        }
    }
}
