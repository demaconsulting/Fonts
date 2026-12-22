using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace DemaConsulting.Fonts;

/// <summary>
///     Describes one font face (a family in one style, such as Liberation Sans Bold Italic) whose font file is
///     embedded as a resource of an assembly, and gives read-only access to the bytes of that file.
/// </summary>
/// <remarks>
///     <para>
///         A font face is only metadata until the data is requested: constructing a face never reads the font file,
///         and <see cref="Length"/> and <see cref="Sha256"/> are computed on first use and then cached. The font file
///         is always returned unmodified, exactly as it was embedded, so <see cref="Sha256"/> can be compared with the
///         checksum recorded in the provenance document of the package that provides the font.
///     </para>
///     <para>
///         Instances are immutable after construction and safe to share between threads. Every call to
///         <see cref="Open"/> returns a new, independent stream.
///     </para>
/// </remarks>
/// <example>
///     Embed a face in a PDF: a PDF library takes the font file as bytes (<see cref="ReadAllBytes"/>) or as a stream
///     (<see cref="Open"/>), and the face supplies the metadata for the font name, the style, and your own notices
///     (<see cref="Family"/>, <see cref="IsBold"/>, <see cref="IsItalic"/>, <see cref="FileName"/>,
///     <see cref="Sha256"/>, and <see cref="License"/>).
///     <code language="csharp">
/// using System;
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.Liberation;
///
/// FontFace face = LiberationFonts.SansBold;
/// byte[] fontBytes = face.ReadAllBytes();   // or: using Stream stream = face.Open();
/// string name = $"{face.Family}{(face.IsBold ? " Bold" : "")}{(face.IsItalic ? " Italic" : "")}";
/// Console.WriteLine($"Embed {face.FileName} as {name}: {fontBytes.Length} bytes, SHA-256 {face.Sha256}, license {face.License}");
/// // pdf.AddTrueTypeFont(fontBytes, name);  // the call of your PDF library
/// </code>
/// </example>
public sealed class FontFace
{
    /// <summary>
    ///     The assembly that holds the embedded font file.
    /// </summary>
    private readonly Assembly _assembly;

    /// <summary>
    ///     The manifest resource name of the embedded font file.
    /// </summary>
    private readonly string _resourceName;

    /// <summary>
    ///     The length of the font file in bytes, computed once on first use.
    /// </summary>
    private readonly Lazy<long> _length;

    /// <summary>
    ///     The lowercase hexadecimal SHA-256 checksum of the font file, computed once on first use.
    /// </summary>
    private readonly Lazy<string> _sha256;

    /// <summary>
    ///     Initializes a new instance of the <see cref="FontFace"/> class.
    /// </summary>
    /// <param name="assembly">The assembly that holds the embedded font file. Must not be null.</param>
    /// <param name="resourceName">
    ///     The manifest resource name of the embedded font file. Must not be null or empty; the resource is not looked
    ///     up until the data is requested.
    /// </param>
    /// <param name="family">The font family name, such as "Liberation Sans". Must not be null or empty.</param>
    /// <param name="isBold"><see langword="true"/> when the face is a bold face.</param>
    /// <param name="isItalic"><see langword="true"/> when the face is an italic (or oblique) face.</param>
    /// <param name="fileName">The original file name of the font, such as "LiberationSans-Bold.ttf". Must not be null or empty.</param>
    /// <param name="license">The SPDX license identifier of the font, such as "OFL-1.1". Must not be null or empty.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="assembly"/>, <paramref name="resourceName"/>, <paramref name="family"/>,
    ///     <paramref name="fileName"/>, or <paramref name="license"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when <paramref name="resourceName"/>, <paramref name="family"/>, <paramref name="fileName"/>, or
    ///     <paramref name="license"/> is an empty string.
    /// </exception>
    /// <remarks>
    ///     The font packages call this constructor for each embedded font; an application only needs it to describe
    ///     a font file that it embeds itself. The arguments are validated here so that an invalid description is
    ///     refused at construction rather than failing later, when the font data is first requested.
    /// </remarks>
    public FontFace(
        Assembly assembly,
        string resourceName,
        string family,
        bool isBold,
        bool isItalic,
        string fileName,
        string license)
    {
        // Reject missing arguments up front so that a face is never created in a state that cannot work
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentException.ThrowIfNullOrEmpty(resourceName);
        ArgumentException.ThrowIfNullOrEmpty(family);
        ArgumentException.ThrowIfNullOrEmpty(fileName);
        ArgumentException.ThrowIfNullOrEmpty(license);

        _assembly = assembly;
        _resourceName = resourceName;
        Family = family;
        IsBold = isBold;
        IsItalic = isItalic;
        FileName = fileName;
        License = license;

        // Length and checksum are computed on demand: constructing every face of a collection must stay cheap, and
        // Lazy guarantees that concurrent first requests compute each value only once
        _length = new Lazy<long>(ComputeLength);
        _sha256 = new Lazy<string>(ComputeSha256);
    }

    /// <summary>
    ///     Gets the font family name, such as "Liberation Sans".
    /// </summary>
    public string Family { get; }

    /// <summary>
    ///     Gets a value indicating whether this face is a bold face.
    /// </summary>
    public bool IsBold { get; }

    /// <summary>
    ///     Gets a value indicating whether this face is an italic (or oblique) face.
    /// </summary>
    public bool IsItalic { get; }

    /// <summary>
    ///     Gets the original file name of the font, such as "LiberationSans-Bold.ttf".
    /// </summary>
    public string FileName { get; }

    /// <summary>
    ///     Gets the SPDX license identifier of the font, such as "OFL-1.1".
    /// </summary>
    /// <remarks>
    ///     The identifier names the license of the font file, not the license of this core package (which is MIT and
    ///     contains no font data). The font packages use <c>OFL-1.1-RFN</c> (Liberation) and <c>OFL-1.1-no-RFN</c> (the
    ///     Noto fonts), both the SIL Open Font License 1.1; the license text itself is
    ///     <see cref="FontCollection.LicenseText"/> and the source of the font is recorded in
    ///     <see cref="FontCollection.Provenance"/>.
    /// </remarks>
    public string License { get; }

    /// <summary>
    ///     Gets the length of the font file in bytes.
    /// </summary>
    /// <remarks>
    ///     Computed from the embedded resource on first access and cached afterwards.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Thrown when the embedded font resource does not exist.</exception>
    public long Length => _length.Value;

    /// <summary>
    ///     Gets the SHA-256 checksum of the font file as 64 lowercase hexadecimal characters.
    /// </summary>
    /// <remarks>
    ///     Computed from the embedded resource on first access and cached afterwards. Compare it with the checksum in
    ///     the provenance document of the font package to prove that the font is the unmodified upstream file.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Thrown when the embedded font resource does not exist.</exception>
    public string Sha256 => _sha256.Value;

    /// <summary>
    ///     Opens a new read-only stream over the font file.
    /// </summary>
    /// <returns>A new, independent, seekable, read-only stream positioned at the start of the font file.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the embedded font resource does not exist.</exception>
    /// <remarks>
    ///     The caller owns the stream and must dispose it. Each call returns a stream of its own, so several readers
    ///     can read the same face at the same time.
    /// </remarks>
    public Stream Open()
    {
        return OpenResource(_assembly, _resourceName);
    }

    /// <summary>
    ///     Reads the whole font file into a new byte array.
    /// </summary>
    /// <returns>A new array that holds the font file; the caller may modify it freely.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the embedded font resource does not exist.</exception>
    /// <remarks>
    ///     The array holds exactly the bytes that <see cref="Open"/> streams, so its length equals
    ///     <see cref="Length"/> and its SHA-256 checksum equals <see cref="Sha256"/>. Every call reads the resource
    ///     again and returns a new array, so a caller that changes the array does not affect later callers; the whole
    ///     font is held in memory, so prefer <see cref="Open"/> to read a large font incrementally.
    /// </remarks>
    public byte[] ReadAllBytes()
    {
        // Copy through a memory stream so the result does not depend on the stream type of the assembly resource
        using var stream = Open();
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    /// <summary>
    ///     Opens an embedded resource of an assembly.
    /// </summary>
    /// <param name="assembly">The assembly that holds the resource.</param>
    /// <param name="resourceName">The manifest resource name.</param>
    /// <returns>The read-only resource stream.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the assembly has no resource of that name.</exception>
    /// <remarks>
    ///     Shared with <see cref="FontCollection"/> for its license and provenance resources, so that a missing
    ///     resource is reported the same way everywhere, naming both the resource and the assembly.
    /// </remarks>
    internal static Stream OpenResource(Assembly assembly, string resourceName)
    {
        // A missing resource is a packaging defect, not a caller error, so it is reported as an invalid operation
        var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            throw new InvalidOperationException(
                $"The embedded resource '{resourceName}' was not found in assembly '{assembly.GetName().Name}'.");
        }

        return stream;
    }

    /// <summary>
    ///     Computes the length of the embedded font file.
    /// </summary>
    /// <returns>The length in bytes.</returns>
    private long ComputeLength()
    {
        using var stream = Open();
        return stream.Length;
    }

    /// <summary>
    ///     Computes the SHA-256 checksum of the embedded font file.
    /// </summary>
    /// <returns>The checksum as lowercase hexadecimal text.</returns>
    private string ComputeSha256()
    {
        // Hash the stream and render each byte as two lowercase hexadecimal digits, the format of the provenance documents
        using var stream = Open();
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(stream);
        var text = new StringBuilder(hash.Length * 2);
        foreach (var value in hash)
        {
            text.Append(value.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
        }

        return text.ToString();
    }
}
