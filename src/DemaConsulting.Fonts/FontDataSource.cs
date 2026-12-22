using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace DemaConsulting.Fonts;

/// <summary>
///     Where the bytes of a font file come from: an embedded resource, a file, or a private copy of a byte array.
/// </summary>
/// <remarks>
///     <para>
///     <see cref="FontFace"/> is one public type over three kinds of storage. The source is the single place that knows
///     how to open the storage, so that the face does not branch on where it came from: the header reader, the coverage
///     reader, <see cref="FontFace.Open"/>, <see cref="FontFace.Length"/>, and <see cref="FontFace.Sha256"/> all ask the
///     source for a new stream. The three implementations are <see cref="ResourceFontSource"/>,
///     <see cref="FileFontSource"/>, and <see cref="BytesFontSource"/>.
///     </para>
///     <para>
///     A source is immutable and safe to share between threads and between the faces of one collection file; every call
///     to <see cref="Open"/> returns a stream of its own.
///     </para>
/// </remarks>
internal interface IFontDataSource
{
    /// <summary>
    ///     Opens a new, independent, seekable, read-only stream over the whole font file.
    /// </summary>
    /// <returns>The stream, positioned at the start of the file; the caller owns it and must dispose it.</returns>
    /// <exception cref="InvalidOperationException">Thrown by an embedded source when the resource does not exist.</exception>
    /// <exception cref="IOException">Thrown by a file source when the file cannot be opened or read.</exception>
    Stream Open();

    /// <summary>
    ///     Gets the largest number of bytes that <see cref="FontFace.ReadAllBytes"/> may allocate an array for.
    /// </summary>
    /// <remarks>
    ///     Exists so that reading a whole font into memory is bounded by the same limit that admitted the file (the scan
    ///     limit of a face found by <see cref="FontDirectoryScanner"/>), and never by what the file happens to hold at
    ///     the moment of the read; every source is also bounded by what a .NET array can hold.
    /// </remarks>
    long MaxReadBytes { get; }

    /// <summary>
    ///     Gets the identity of the font file: a string that is equal for two sources exactly when they describe the same
    ///     font file, and different otherwise. It is the base of <see cref="FontFace.DataKey"/>.
    /// </summary>
    /// <remarks>
    ///     <c>resource:{assembly full name}!{resource name}</c> for an embedded font, <c>file:{normalized full path}</c> for
    ///     a file (folded to upper case where the platform ignores case in paths), and
    ///     <c>bytes:{SHA-256 of the content}:{length}</c> for a private copy of bytes. Computed once on first use and kept;
    ///     reading it never throws, and for a file it never reads the file.
    /// </remarks>
    string Identity { get; }

    /// <summary>
    ///     Determines whether another source describes the same font file: the same embedded resource, the same path, or
    ///     bytes with the same content.
    /// </summary>
    /// <param name="other">The other source.</param>
    /// <returns><see langword="true"/> when both sources have the same <see cref="Identity"/>.</returns>
    /// <remarks>
    ///     Used by <see cref="FontFace.Equals(FontFace)"/>. It rejects without computing a checksum whenever it can (two
    ///     sources of different kinds, or two byte copies of different lengths), and two faces of one source are the
    ///     same source without any computation.
    /// </remarks>
    bool IsSameData(IFontDataSource other);
}

/// <summary>
///     How font file paths are compared: the one rule of the library to decide that two paths name the same file.
/// </summary>
internal static class FontPathIdentity
{
    /// <summary>
    ///     Gets a value indicating whether paths are compared ignoring case: true on Windows and macOS, whose file systems
    ///     are case-insensitive by default, false everywhere else.
    /// </summary>
    internal static bool IgnoreCase { get; } =
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows) || RuntimeInformation.IsOSPlatform(OSPlatform.OSX);

    /// <summary>
    ///     Gets the comparer of two absolute, normalized paths: ordinal, ignoring case where <see cref="IgnoreCase"/>.
    /// </summary>
    internal static StringComparer Comparer { get; } = IgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    /// <summary>
    ///     Gets the form of an absolute, normalized path in which an ordinal comparison gives the result of
    ///     <see cref="Comparer"/>.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>The path folded to upper case (invariant) where case is ignored, otherwise the path itself.</returns>
    internal static string Fold(string path) => IgnoreCase ? path.ToUpperInvariant() : path;
}

/// <summary>
///     The size limits of reading a font file into memory.
/// </summary>
internal static class FontDataLimits
{
    /// <summary>
    ///     The largest number of bytes that a .NET array can hold (the value of <c>Array.MaxLength</c>, which .NET
    ///     Standard 2.0 does not have): no font file of more bytes can be read into an array, whatever limit a caller
    ///     allows.
    /// </summary>
    internal const long MaxArrayBytes = 0x7FFFFFC7;
}

/// <summary>
///     A font file that is embedded as a manifest resource of an assembly.
/// </summary>
internal sealed class ResourceFontSource : IFontDataSource
{
    /// <summary>
    ///     The assembly that holds the resource.
    /// </summary>
    private readonly Assembly _assembly;

    /// <summary>
    ///     The manifest resource name.
    /// </summary>
    private readonly string _resourceName;

    /// <summary>
    ///     The identity of the resource, computed on first use.
    /// </summary>
    private readonly Lazy<string> _identity;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ResourceFontSource"/> class.
    /// </summary>
    /// <param name="assembly">The assembly that holds the resource. Must not be null.</param>
    /// <param name="resourceName">The manifest resource name. Must not be null or empty.</param>
    public ResourceFontSource(Assembly assembly, string resourceName)
    {
        _assembly = assembly;
        _resourceName = resourceName;
        _identity = new Lazy<string>(() => "resource:" + assembly.FullName + "!" + resourceName);
    }

    /// <inheritdoc/>
    public Stream Open() => FontFace.OpenResource(_assembly, _resourceName);

    /// <inheritdoc/>
    public long MaxReadBytes => FontDataLimits.MaxArrayBytes;

    /// <inheritdoc/>
    public string Identity => _identity.Value;

    /// <inheritdoc/>
    public bool IsSameData(IFontDataSource other) =>
        other is ResourceFontSource resource
        && (ReferenceEquals(this, resource) || string.Equals(Identity, resource.Identity, StringComparison.Ordinal));
}

/// <summary>
///     A font file on disk, identified by its absolute path.
/// </summary>
internal sealed class FileFontSource : IFontDataSource
{
    /// <summary>
    ///     The size of the buffer of the file stream. The header readers seek and read small ranges, so a buffer of one
    ///     page keeps each read cheap without reading ahead through a large font file.
    /// </summary>
    private const int BufferSize = 4096;

    /// <summary>
    ///     The absolute path of the file.
    /// </summary>
    private readonly string _path;

    /// <summary>
    ///     The largest number of bytes that <see cref="FontFace.ReadAllBytes"/> may allocate an array for.
    /// </summary>
    private readonly long _maxReadBytes;

    /// <summary>
    ///     The identity of the file, computed on first use (from the path only; the file is never read).
    /// </summary>
    private readonly Lazy<string> _identity;

    /// <summary>
    ///     Initializes a new instance of the <see cref="FileFontSource"/> class.
    /// </summary>
    /// <param name="path">The absolute path of the font file. Must not be null or empty.</param>
    /// <param name="maxReadBytes">
    ///     The largest file that <see cref="FontFace.ReadAllBytes"/> reads into an array; the scan limit
    ///     <see cref="FontScanLimits.MaxFileBytes"/> for a face that a scan found, and the size of a .NET array
    ///     otherwise. A value above what an array can hold is reduced to that.
    /// </param>
    public FileFontSource(string path, long maxReadBytes = FontDataLimits.MaxArrayBytes)
    {
        _path = path;
        _maxReadBytes = Math.Min(maxReadBytes, FontDataLimits.MaxArrayBytes);
        _identity = new Lazy<string>(() => "file:" + FontPathIdentity.Fold(path));
    }

    /// <inheritdoc/>
    public long MaxReadBytes => _maxReadBytes;

    /// <inheritdoc/>
    public Stream Open()
    {
        // Other programs may keep the file open or replace it while the font is in use, so sharing is permissive; the
        // access pattern of the header readers is random, which the operating system is told about
        return new FileStream(
            _path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            BufferSize,
            FileOptions.RandomAccess);
    }

    /// <inheritdoc/>
    public string Identity => _identity.Value;

    /// <inheritdoc/>
    public bool IsSameData(IFontDataSource other) =>
        other is FileFontSource file
        && (ReferenceEquals(this, file) || string.Equals(Identity, file.Identity, StringComparison.Ordinal));
}

/// <summary>
///     A font file held in memory, as a private copy that nobody else can change.
/// </summary>
internal sealed class BytesFontSource : IFontDataSource
{
    /// <summary>
    ///     The private copy of the font file.
    /// </summary>
    private readonly byte[] _data;

    /// <summary>
    ///     The SHA-256 checksum of the copy (lowercase hexadecimal), computed once on first use. The copy never changes,
    ///     so the value never goes stale.
    /// </summary>
    private readonly Lazy<string> _sha256;

    /// <summary>
    ///     The identity of the copy, computed on first use.
    /// </summary>
    private readonly Lazy<string> _identity;

    /// <summary>
    ///     Initializes a new instance of the <see cref="BytesFontSource"/> class.
    /// </summary>
    /// <param name="data">The font file. The source keeps this array, so the caller passes its own copy.</param>
    public BytesFontSource(byte[] data)
    {
        _data = data;
        _sha256 = new Lazy<string>(() =>
        {
            using var sha256 = SHA256.Create();
            return FontFace.ToHex(sha256.ComputeHash(data));
        });
        _identity = new Lazy<string>(() => "bytes:" + _sha256.Value + ":" + data.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>
    ///     Gets the SHA-256 checksum of the copy as 64 lowercase hexadecimal characters, computed once.
    /// </summary>
    public string Sha256 => _sha256.Value;

    /// <summary>
    ///     Gets a value indicating whether the checksum has been computed yet: a seam that lets a test prove that a
    ///     comparison did not compute it, and that it is computed only once.
    /// </summary>
    internal bool IsSha256Computed => _sha256.IsValueCreated;

    /// <inheritdoc/>
    public Stream Open()
    {
        // A non-writable memory stream over the copy: the caller can read and seek but cannot change the font
        return new MemoryStream(_data, false);
    }

    /// <inheritdoc/>
    public long MaxReadBytes => FontDataLimits.MaxArrayBytes;

    /// <inheritdoc/>
    public string Identity => _identity.Value;

    /// <inheritdoc/>
    public bool IsSameData(IFontDataSource other)
    {
        // The same source needs no computation, and a different length is a different font; only equal lengths of two
        // copies are compared by checksum, and each copy computes its checksum once, whatever the number of comparisons
        return other is BytesFontSource bytes
            && (ReferenceEquals(this, bytes)
                || (_data.Length == bytes._data.Length && string.Equals(Sha256, bytes.Sha256, StringComparison.Ordinal)));
    }
}
