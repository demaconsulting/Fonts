using System.Reflection;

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
    ///     Determines whether another source describes the same font file: the same embedded resource, the same path, or
    ///     the same private copy of a byte array.
    /// </summary>
    /// <param name="other">The other source.</param>
    /// <returns><see langword="true"/> when both sources open the same font file.</returns>
    /// <remarks>
    ///     Used by the font selection to recognize that a face of a fallback chain is the face that the caller chose, even
    ///     when the two objects were created separately.
    /// </remarks>
    bool IsSameData(IFontDataSource other);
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
    ///     Initializes a new instance of the <see cref="ResourceFontSource"/> class.
    /// </summary>
    /// <param name="assembly">The assembly that holds the resource. Must not be null.</param>
    /// <param name="resourceName">The manifest resource name. Must not be null or empty.</param>
    public ResourceFontSource(Assembly assembly, string resourceName)
    {
        _assembly = assembly;
        _resourceName = resourceName;
    }

    /// <inheritdoc/>
    public Stream Open() => FontFace.OpenResource(_assembly, _resourceName);

    /// <inheritdoc/>
    public long MaxReadBytes => FontDataLimits.MaxArrayBytes;

    /// <inheritdoc/>
    public bool IsSameData(IFontDataSource other) =>
        other is ResourceFontSource resource
        && ReferenceEquals(_assembly, resource._assembly)
        && string.Equals(_resourceName, resource._resourceName, StringComparison.Ordinal);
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
    public bool IsSameData(IFontDataSource other) =>
        other is FileFontSource file && string.Equals(_path, file._path, StringComparison.Ordinal);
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
    ///     Initializes a new instance of the <see cref="BytesFontSource"/> class.
    /// </summary>
    /// <param name="data">The font file. The source keeps this array, so the caller passes its own copy.</param>
    public BytesFontSource(byte[] data)
    {
        _data = data;
    }

    /// <inheritdoc/>
    public Stream Open()
    {
        // A non-writable memory stream over the copy: the caller can read and seek but cannot change the font
        return new MemoryStream(_data, false);
    }

    /// <inheritdoc/>
    public long MaxReadBytes => FontDataLimits.MaxArrayBytes;

    /// <inheritdoc/>
    public bool IsSameData(IFontDataSource other) => other is BytesFontSource bytes && ReferenceEquals(_data, bytes._data);
}
