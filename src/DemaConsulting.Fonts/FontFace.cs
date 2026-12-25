using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace DemaConsulting.Fonts;

/// <summary>
///     Describes one font face (a family in one style, such as Liberation Sans Bold Italic) and gives read-only access to
///     the bytes of its font file. A face is embedded as a resource of an assembly, read from a file
///     (<see cref="FromFile"/>, <see cref="ReadFaces(string)"/>), or read from a byte array (<see cref="FromBytes"/>,
///     <see cref="ReadFaces(byte[], string)"/>).
/// </summary>
/// <remarks>
///     <para>
///         A face from a font package is only metadata until the data is requested: constructing a face never reads the
///         font file, and <see cref="Length"/> and <see cref="Sha256"/> are computed on first use and then cached. The
///         font file is always returned unmodified, exactly as it was embedded, so <see cref="Sha256"/> can be compared
///         with the checksum recorded in the provenance document of the package that provides the font.
///     </para>
///     <para>
///         The descriptive properties that come from the font itself (<see cref="SubfamilyName"/>,
///         <see cref="WeightClass"/>, <see cref="IsFixedPitch"/>, <see cref="IsSerif"/>, <see cref="FsType"/>, and
///         <see cref="IsEmbeddable"/>) and the character coverage (<see cref="Covers"/>) are read from the header tables
///         of the font (<c>head</c>, <c>maxp</c>, <c>name</c>, <c>OS/2</c>, <c>post</c>, and <c>cmap</c>), never from the
///         glyph data. A face that is read from a file or from bytes reads its header at once, so a file that is not a
///         usable font is refused by the factory method; an embedded face reads it on first use and caches it.
///     </para>
///     <para>
///         Font files are untrusted input. A font whose data is malformed is reported as
///         <see cref="InvalidDataException"/> and as nothing else, whatever the damage; a bad argument is reported with the
///         usual argument exceptions, and a file that cannot be read with the exceptions of <see cref="FileStream"/>.
///     </para>
///     <para>
///         Instances are immutable after construction and safe to share between threads. Every call to
///         <see cref="Open"/> returns a new, independent stream.
///     </para>
///     <para>
///         <b>Identity.</b> A face is a value: two faces are equal (<see cref="Equals(FontFace)"/>,
///         <see cref="GetHashCode"/>, <see cref="IEquatable{T}"/>) when they have the same face index, the same
///         <see cref="Family"/> (compared ignoring case), the same <see cref="Weight"/> and <see cref="IsItalic"/>
///         (so the same <see cref="IsBold"/>), and the same font data. What "the same data" means depends on where the
///         face comes from: an embedded
///         face is the same resource of the same assembly; a face from a file is the same file (the absolute, normalized
///         path, compared ignoring case on Windows and macOS and exactly elsewhere; the file is never read to decide
///         it); a face from bytes is the same content (the same length and the same SHA-256 checksum, computed once for
///         the data and kept), whichever array the bytes were in. A face from a file and a face from bytes are never
///         equal, even when the file holds the same bytes: deciding it would mean reading the file, and a file can
///         change. The family and the style are part of the identity, so a face and the same face under another family
///         or style (<see cref="WithFamily"/>, <see cref="WithStyle(bool, bool)"/>) are different values over the same font data; a
///         renderer that caches one object for each font file can key its cache by the face when it makes its faces the
///         same way each time (two <see cref="FromBytes"/> calls with the same bytes and the same alias give equal
///         faces). The hash code uses the face index, the family, and the style only, so it never reads a file or
///         computes a checksum.
///     </para>
///     <para>
///         <b>Weight.</b> <see cref="Weight"/> is the effective weight of the face from 1 to 1000 (400 is regular, 700 is
///         bold), the value that selection matches; <see cref="IsBold"/> is always <c>Weight &gt;= 600</c>. A face
///         from a file or from bytes takes it from the font (<see cref="WeightClass"/>); an embedded face takes it from
///         its constructor, so a family can hold several weights (Light 300, Regular 400, Bold 700, ExtraBold 800) and
///         a selection can ask for one of them. <see cref="WeightClass"/> stays what the font itself declares.
///     </para>
///     <para>
///         <b>Family, weight, and style override.</b> Selection (<see cref="FontCollection.Find(string, bool, bool)"/>,
///         <see cref="FontResolver"/>, <see cref="FontFallbackChain"/>,
///         <see cref="SystemFontCatalog.FindInFamily(IReadOnlyList{FontFace}, string, bool, bool, bool)"/>) goes by
///         <see cref="Family"/>, <see cref="Weight"/> (<see cref="IsBold"/>), and <see cref="IsItalic"/>. They are what
///         the font declares, unless <see cref="WithFamily"/> or <see cref="WithStyle(bool, bool)"/> /
///         <see cref="WithStyle(int, bool)"/> gave the face another name, weight, or style (a theme assigns the
///         style by its slot, whatever the font file says); <see cref="OriginalFamily"/> keeps the name that the face
///         was created with. All of these return a face over the same data, which shares everything that was read from it.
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
///     Describe a font file of your own, such as a brand font, and test which characters it covers.
///     <code language="csharp">
/// using System;
/// using DemaConsulting.Fonts;
///
/// // Every readable face of a font file (several for a .ttc collection; FaceIndex addresses each one)
/// foreach (FontFace face in FontFace.ReadFaces("brand.ttf"))
/// {
///     Console.WriteLine($"{face.Family} {face.SubfamilyName}: weight {face.WeightClass}, embeddable {face.IsEmbeddable}");
///     Console.WriteLine($"Covers U+221E: {face.Covers(0x221E)}");
/// }
/// </code>
///     Give a brand font the family name and the style that a style sheet uses, and keep one renderer object for each
///     face: faces that are made from the same bytes in the same way are equal, so a dictionary keyed by the face finds
///     the object again.
///     <code language="csharp">
/// using System.Collections.Generic;
/// using DemaConsulting.Fonts;
///
/// byte[] bytes = System.IO.File.ReadAllBytes("fonts/Brand-Bold.ttf");   // for example through your own sandbox
/// FontFace brand = FontFace.FromBytes(bytes, "Brand-Bold.ttf").WithFamily("Brand").WithStyle(bold: true, italic: false);
/// // brand.Family is "Brand"; brand.OriginalFamily is the family name that the font declares
///
/// var renderers = new Dictionary&lt;FontFace, object&gt;();   // your renderer font objects, one for each face
/// renderers[brand] = new object();
/// FontFace again = FontFace.FromBytes(bytes, "Brand-Bold.ttf").WithFamily("Brand").WithStyle(bold: true, italic: false);
/// bool cached = renderers.ContainsKey(again);   // true: the same data, family, and style
/// </code>
/// </example>
public sealed class FontFace : IEquatable<FontFace>
{
    /// <summary>
    ///     The license identifier of a face that is read from a file or from bytes: SPDX <c>NOASSERTION</c>, because
    ///     nothing in the font file reliably states the license (the license text in the <c>name</c> table is free text).
    /// </summary>
    private const string UnknownLicense = "NOASSERTION";

    /// <summary>
    ///     The largest number of faces that <c>ReadFaces</c> returns for one font file. A collection header can declare
    ///     millions of faces in a few bytes, so the work and the memory of reading a file must not depend on what it
    ///     declares; no real collection comes near the bound (the largest system collections hold a few dozen faces).
    /// </summary>
    internal const int MaxFacesPerFile = 1024;

    /// <summary>
    ///     The smallest weight: the lower bound of the <c>usWeightClass</c> scale (1) that every weight argument accepts.
    /// </summary>
    internal const int MinWeight = 1;

    /// <summary>
    ///     The largest weight: the upper bound of the <c>usWeightClass</c> scale (1000) that every weight argument accepts.
    /// </summary>
    internal const int MaxWeight = 1000;

    /// <summary>
    ///     The weight of a regular face (400), and the weight that a non-bold flag stands for.
    /// </summary>
    internal const int RegularWeight = 400;

    /// <summary>
    ///     The weight of a bold face (700), and the weight that a bold flag stands for.
    /// </summary>
    internal const int BoldWeight = 700;

    /// <summary>
    ///     The lowest weight that makes a face bold (600, the semibold of CSS): <see cref="IsBold"/> is
    ///     <c>Weight &gt;= BoldThreshold</c>.
    /// </summary>
    internal const int BoldThreshold = 600;

    /// <summary>
    ///     Where the bytes of the font file come from.
    /// </summary>
    private readonly IFontDataSource _source;

    /// <summary>
    ///     The header metadata of the face: known at once for a face from a file or from bytes, read on first use for an
    ///     embedded face. The value is computed once; a malformed font keeps throwing <see cref="InvalidDataException"/>.
    /// </summary>
    private readonly Lazy<SfntFaceInfo> _header;

    /// <summary>
    ///     The length of the font file in bytes, computed on the first successful use and then kept. A failed first use is
    ///     not kept: the next use tries again.
    /// </summary>
    private readonly Lazy<long> _length;

    /// <summary>
    ///     The lowercase hexadecimal SHA-256 checksum of the font file, computed on the first successful use and then kept.
    ///     A failed first use is not kept: the next use tries again.
    /// </summary>
    private readonly Lazy<string> _sha256;

    /// <summary>
    ///     The parsed <c>cmap</c> table of the face and the lock that guards its creation, shared by the faces that
    ///     <see cref="WithFamily"/> makes of one face (they describe the same font, so the table is read once).
    /// </summary>
    private readonly CmapCache _cmapCache;

    /// <summary>
    ///     Initializes a new instance of the <see cref="FontFace"/> class.
    /// </summary>
    /// <param name="assembly">The assembly that holds the embedded font file. Must not be null.</param>
    /// <param name="resourceName">
    ///     The manifest resource name of the embedded font file. Must not be null or empty; the resource is not looked
    ///     up until the data is requested.
    /// </param>
    /// <param name="family">The font family name, such as "Liberation Sans". Must not be null or empty.</param>
    /// <param name="isBold"><see langword="true"/> when the face is a bold face (weight 700); <see langword="false"/> for a regular face (weight 400).</param>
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
    ///     a font file that it embeds itself. The weight of the face is 700 for a bold face and 400 for any other; use the
    ///     constructor that takes a weight for any other weight (Light, ExtraBold). The arguments are validated here so that an invalid description is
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
        : this(
            CreateResourceSource(assembly, resourceName, family, isBold ? BoldWeight : RegularWeight, fileName, license),
            0,
            family,
            isBold ? BoldWeight : RegularWeight,
            isItalic,
            fileName,
            license,
            null,
            null)
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="FontFace"/> class for an embedded font of any weight, such as a
    ///     Light (300) or ExtraBold (800) face that the two-flag constructor cannot describe.
    /// </summary>
    /// <param name="assembly">The assembly that holds the embedded font file. Must not be null.</param>
    /// <param name="resourceName">
    ///     The manifest resource name of the embedded font file. Must not be null or empty; the resource is not looked
    ///     up until the data is requested.
    /// </param>
    /// <param name="family">The font family name, such as "Montserrat". Must not be null or empty.</param>
    /// <param name="weight">
    ///     The weight of the face from 1 to 1000 (the scale of the <c>usWeightClass</c> field: 400 is regular, 700 is
    ///     bold). It becomes <see cref="Weight"/>, and <see cref="IsBold"/> is true when it is 600 or more.
    /// </param>
    /// <param name="isItalic"><see langword="true"/> when the face is an italic (or oblique) face.</param>
    /// <param name="fileName">The original file name of the font, such as "Montserrat-Light.ttf". Must not be null or empty.</param>
    /// <param name="license">The SPDX license identifier of the font, such as "OFL-1.1". Must not be null or empty.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="assembly"/>, <paramref name="resourceName"/>, <paramref name="family"/>,
    ///     <paramref name="fileName"/>, or <paramref name="license"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when <paramref name="resourceName"/>, <paramref name="family"/>, <paramref name="fileName"/>, or
    ///     <paramref name="license"/> is an empty string.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <paramref name="weight"/> is less than 1 or more than 1000.
    /// </exception>
    /// <remarks>
    ///     A family that ships several weights of one style needs this constructor, because a bold flag cannot tell
    ///     Bold from ExtraBold. The weight is declared, not read from the font, so constructing a face never reads the
    ///     font file; the tests of each font package prove that the declared weight is the weight of the font
    ///     (<see cref="WeightClass"/>).
    /// </remarks>
    public FontFace(
        Assembly assembly,
        string resourceName,
        string family,
        int weight,
        bool isItalic,
        string fileName,
        string license)
        : this(
            CreateResourceSource(assembly, resourceName, family, weight, fileName, license),
            0,
            family,
            weight,
            isItalic,
            fileName,
            license,
            null,
            null)
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="FontFace"/> class over any kind of font data source.
    /// </summary>
    /// <param name="source">Where the bytes of the font file come from.</param>
    /// <param name="faceIndex">The zero-based index of the face in the font file.</param>
    /// <param name="family">The font family name.</param>
    /// <param name="weight">The effective weight, 1 to 1000; <see cref="IsBold"/> is derived from it.</param>
    /// <param name="isItalic">Whether the face is italic.</param>
    /// <param name="fileName">The file name of the font.</param>
    /// <param name="license">The license identifier.</param>
    /// <param name="filePath">The absolute path of the font file, or <see langword="null"/> when it is not a file.</param>
    /// <param name="header">
    ///     The header metadata when it has been read already (a face from a file or from bytes), or
    ///     <see langword="null"/> to read it from the source on first use (an embedded face).
    /// </param>
    /// <remarks>
    ///     The one place that sets the fields, so that the embedded constructors and the factory methods cannot diverge.
    ///     The arguments have been validated by the callers.
    /// </remarks>
    private FontFace(
        IFontDataSource source,
        int faceIndex,
        string family,
        int weight,
        bool isItalic,
        string fileName,
        string license,
        string? filePath,
        SfntFaceInfo? header)
    {
        _source = source;
        FaceIndex = faceIndex;
        Family = family;
        OriginalFamily = family;
        Weight = weight;
        IsItalic = isItalic;
        FileName = fileName;
        License = license;
        FilePath = filePath;
        _cmapCache = new CmapCache();

        // The header of an embedded face is read on demand: constructing every face of a collection must stay cheap, and
        // Lazy guarantees that concurrent first requests read it only once
        _header = header is { } known
            ? new Lazy<SfntFaceInfo>(() => known)
            : new Lazy<SfntFaceInfo>(() => ReadHeader(source, faceIndex));

        // Length and checksum are computed on demand for the same reason. PublicationOnly does not cache an exception:
        // a first call that fails (for example a file that is briefly missing) is retried by the next call, while a
        // value that was computed is kept
        _length = new Lazy<long>(ComputeLength, LazyThreadSafetyMode.PublicationOnly);
        _sha256 = new Lazy<string>(ComputeSha256, LazyThreadSafetyMode.PublicationOnly);
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="FontFace"/> class as the same font data under another family name,
    ///     weight, and style.
    /// </summary>
    /// <param name="original">The face to copy. It has been validated.</param>
    /// <param name="family">The family name of the new face. It has been validated.</param>
    /// <param name="weight">The effective weight of the new face, 1 to 1000. It has been validated.</param>
    /// <param name="isItalic">The italic flag of the new face.</param>
    /// <remarks>
    ///     Shares everything that describes the font data (the source, the header, the length, the checksum, and the
    ///     character map) with the original, so nothing is read or computed twice, and keeps the original family name.
    /// </remarks>
    private FontFace(FontFace original, string family, int weight, bool isItalic)
    {
        _source = original._source;
        FaceIndex = original.FaceIndex;
        Family = family;
        OriginalFamily = original.OriginalFamily;
        Weight = weight;
        IsItalic = isItalic;
        FileName = original.FileName;
        License = original.License;
        FilePath = original.FilePath;
        _header = original._header;
        _length = original._length;
        _sha256 = original._sha256;
        _cmapCache = original._cmapCache;
    }

    /// <summary>
    ///     Reads a font file from disk and describes one of its faces.
    /// </summary>
    /// <param name="path">The path of a TrueType or OpenType font file (<c>.ttf</c>, <c>.otf</c>, or a <c>.ttc</c> collection). Must not be null or empty.</param>
    /// <param name="faceIndex">
    ///     The zero-based index of the face in a collection; <c>0</c> (the default) for a file that holds one face.
    /// </param>
    /// <returns>
    ///     A face that is read from the file: its <see cref="FilePath"/> is the absolute path, its
    ///     <see cref="FileName"/> the file name, its <see cref="Family"/> the family name of the font (or the file name
    ///     without its extension when the font has none), and its <see cref="License"/> is <c>NOASSERTION</c>.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when <paramref name="path"/> is empty or is not a valid path (for example it contains a character that is
    ///     not allowed in a path on this platform).
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="faceIndex"/> is negative.</exception>
    /// <exception cref="InvalidDataException">
    ///     Thrown when the file is not a usable TrueType or OpenType font: its headers are malformed or truncated, a table
    ///     that a font needs is missing, or <paramref name="faceIndex"/> is not a face of the file. No other exception
    ///     reports malformed font data.
    /// </exception>
    /// <exception cref="FileNotFoundException">Thrown when the file does not exist.</exception>
    /// <exception cref="DirectoryNotFoundException">Thrown when a directory of the path does not exist.</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not read the file.</exception>
    /// <exception cref="IOException">Thrown when the file cannot be read, or the path is too long.</exception>
    /// <exception cref="NotSupportedException">Thrown when the format of the path is not supported.</exception>
    /// <exception cref="System.Security.SecurityException">Thrown when the caller lacks the permission to read the file.</exception>
    /// <remarks>
    ///     The header of the face is read at once, so a malformed file fails here and not at a later call; the glyph data
    ///     is never read. The font bytes stay on disk: <see cref="Open"/> and <see cref="ReadAllBytes"/> read the file
    ///     again on every call, while <see cref="Length"/> and <see cref="Sha256"/> are computed on the first successful
    ///     use and then cached (a use that fails, for example because the file is gone, is not cached and is tried again
    ///     by the next one). For a collection they describe
    ///     the whole collection file, and <see cref="FaceIndex"/> says which member this face is. The file is opened with
    ///     read sharing for other readers, writers, and for deleting the file, and is not held open afterwards.
    /// </remarks>
    /// <example>
    ///     Describe a brand font and check that it may be embedded and has the character that the text needs.
    ///     <code language="csharp">
    /// using System;
    /// using DemaConsulting.Fonts;
    ///
    /// FontFace face = FontFace.FromFile("brand.ttf");
    /// Console.WriteLine($"{face.Family} {face.SubfamilyName} (weight {face.WeightClass}), embeddable: {face.IsEmbeddable}");
    /// Console.WriteLine($"Has the euro sign: {face.Covers(0x20AC)}");
    /// </code>
    /// </example>
    public static FontFace FromFile(string path, int faceIndex = 0)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        RequireFaceIndex(faceIndex);

        // The absolute path identifies the face independently of the current directory, which can change later
        var fullPath = Path.GetFullPath(path);
        var source = new FileFontSource(fullPath);
        SfntFaceInfo info;
        using (var stream = source.Open())
        {
            info = SfntHeaderReader.ReadFace(stream, faceIndex);
        }

        return Create(source, faceIndex, info, Path.GetFileName(fullPath), fullPath);
    }

    /// <summary>
    ///     Describes one face of a font file that is held in memory.
    /// </summary>
    /// <param name="data">The bytes of a TrueType or OpenType font file or collection. Must not be null.</param>
    /// <param name="name">
    ///     A name for the data, normally the file name, such as "Brand-Regular.ttf". It becomes <see cref="FileName"/> and,
    ///     without its extension, the <see cref="Family"/> of a font that has no family name. Must not be null or empty.
    /// </param>
    /// <param name="faceIndex">
    ///     The zero-based index of the face in a collection; <c>0</c> (the default) for data that holds one face.
    /// </param>
    /// <returns>
    ///     A face over a private copy of the data: its <see cref="FilePath"/> is <see langword="null"/> and its
    ///     <see cref="License"/> is <c>NOASSERTION</c>.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="data"/> or <paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="faceIndex"/> is negative.</exception>
    /// <exception cref="InvalidDataException">
    ///     Thrown when the data is not a usable TrueType or OpenType font: its headers are malformed or truncated, a table
    ///     that a font needs is missing, or <paramref name="faceIndex"/> is not a face of the data. No other exception
    ///     reports malformed font data.
    /// </exception>
    /// <remarks>
    ///     The array is copied, so the face stays the same whatever the caller does with the array afterwards (the
    ///     identity of the face is computed once from these bytes and would be wrong if they could
    ///     change; this is why there is no overload that takes ownership of the array); the header is read at once.
    ///     <see cref="Open"/> returns a read-only stream over the copy. Two faces made from arrays with the same content
    ///     and the same <paramref name="faceIndex"/> have the same font data, and they are equal
    ///     (<see cref="Equals(FontFace)"/>) when they also have the same family and style (the family comes from the font,
    ///     not from <paramref name="name"/>, unless the font has none).
    /// </remarks>
    public static FontFace FromBytes(byte[] data, string name, int faceIndex = 0)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrEmpty(name);
        RequireFaceIndex(faceIndex);

        // The face owns a private copy, so that the immutability of the face does not depend on the caller
        var source = new BytesFontSource((byte[])data.Clone());
        SfntFaceInfo info;
        using (var stream = source.Open())
        {
            info = SfntHeaderReader.ReadFace(stream, faceIndex);
        }

        return Create(source, faceIndex, info, name, null);
    }

    /// <summary>
    ///     Reads a font file from disk and describes every face that it holds.
    /// </summary>
    /// <param name="path">The path of a TrueType or OpenType font file or collection. Must not be null or empty.</param>
    /// <returns>
    ///     One face for a font file that holds one face, or one face for each readable member of a collection (<c>.ttc</c>
    ///     or <c>.otc</c>), in the order of the collection; <see cref="FaceIndex"/> of each face is its position in the
    ///     collection. At most 1024 faces are returned, however many the collection declares.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="path"/> is empty or is not a valid path.</exception>
    /// <exception cref="InvalidDataException">
    ///     Thrown when the file is not a font file or the header of its collection is malformed, when a file of one face is
    ///     malformed, and when none of the members of a collection can be read. A member of a collection whose own tables are
    ///     malformed is otherwise skipped, so one damaged member does not hide the others. No other exception reports
    ///     malformed font data.
    /// </exception>
    /// <exception cref="FileNotFoundException">Thrown when the file does not exist.</exception>
    /// <exception cref="DirectoryNotFoundException">Thrown when a directory of the path does not exist.</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not read the file.</exception>
    /// <exception cref="IOException">Thrown when the file cannot be read, or the path is too long.</exception>
    /// <exception cref="NotSupportedException">Thrown when the format of the path is not supported.</exception>
    /// <exception cref="System.Security.SecurityException">Thrown when the caller lacks the permission to read the file.</exception>
    /// <remarks>
    ///     All faces describe the same file, so for a collection <see cref="Open"/>, <see cref="Length"/>, and
    ///     <see cref="Sha256"/> describe the whole collection file. The headers are read at once; the glyph data is never
    ///     read. See <see cref="FromFile"/> for the properties of a face from a file.
    /// </remarks>
    public static IReadOnlyList<FontFace> ReadFaces(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        var fullPath = Path.GetFullPath(path);
        var source = new FileFontSource(fullPath);
        using var stream = source.Open();
        return ReadMembers(stream, source, Path.GetFileName(fullPath), fullPath);
    }

    /// <summary>
    ///     Describes every face of a font file that is held in memory.
    /// </summary>
    /// <param name="data">The bytes of a TrueType or OpenType font file or collection. Must not be null.</param>
    /// <param name="name">A name for the data, normally the file name. Must not be null or empty. See <see cref="FromBytes"/>.</param>
    /// <returns>
    ///     One face for data that holds one face, or one face for each readable member of a collection, in the order of the
    ///     collection; <see cref="FaceIndex"/> of each face is its position in the collection. At most 1024 faces are
    ///     returned, however many the collection declares. All faces share one private copy of the data.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="data"/> or <paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is empty.</exception>
    /// <exception cref="InvalidDataException">
    ///     Thrown when the data is not a font or the header of its collection is malformed, when data of one face is
    ///     malformed, and when none of the members of a collection can be read. A member of a collection whose own tables are
    ///     malformed is otherwise skipped. No other exception reports malformed font data.
    /// </exception>
    public static IReadOnlyList<FontFace> ReadFaces(byte[] data, string name)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentException.ThrowIfNullOrEmpty(name);

        var source = new BytesFontSource((byte[])data.Clone());
        using var stream = source.Open();
        return ReadMembers(stream, source, name, null);
    }

    /// <summary>
    ///     Gets the zero-based index of this face in its font file: the member number of a face of a collection, and
    ///     <c>0</c> for every other face.
    /// </summary>
    public int FaceIndex { get; }

    /// <summary>
    ///     Gets the absolute path of the font file of a face that was read from a file, or <see langword="null"/> for an
    ///     embedded face and a face that was read from bytes.
    /// </summary>
    public string? FilePath { get; }

    /// <summary>
    ///     Gets the subfamily (style) name that the font declares, such as "Bold Italic", or an empty string when the font
    ///     has none.
    /// </summary>
    /// <remarks>
    ///     Read from the <c>name</c> table of the font; an embedded face reads it on first use and caches it.
    /// </remarks>
    /// <exception cref="InvalidDataException">Thrown when the font data of an embedded face is malformed.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the embedded font resource does not exist.</exception>
    public string SubfamilyName => _header.Value.SubfamilyName ?? string.Empty;

    /// <summary>
    ///     Gets the weight class of the font from 1 to 1000, where 400 is regular and 700 is bold.
    /// </summary>
    /// <remarks>
    ///     The <c>usWeightClass</c> field of the <c>OS/2</c> table; for a font without an <c>OS/2</c> table, or with a
    ///     weight outside 1 to 1000, 400 (700 when the face is bold).
    /// </remarks>
    /// <exception cref="InvalidDataException">Thrown when the font data of an embedded face is malformed.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the embedded font resource does not exist.</exception>
    public int WeightClass => _header.Value.WeightClass;

    /// <summary>
    ///     Gets a value indicating whether the font declares itself as fixed pitch (monospaced): every glyph has the same
    ///     advance width.
    /// </summary>
    /// <remarks>
    ///     True when the <c>isFixedPitch</c> field of the <c>post</c> table is not zero.
    /// </remarks>
    /// <exception cref="InvalidDataException">Thrown when the font data of an embedded face is malformed.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the embedded font resource does not exist.</exception>
    public bool IsFixedPitch => _header.Value.FixedPitch;

    /// <summary>
    ///     Gets whether the font is a serif design, or <see langword="null"/> when the font does not say.
    /// </summary>
    /// <remarks>
    ///     Derived from the <c>OS/2</c> table: the IBM font class (families 1 to 5 and 7 are serif, 8 is sans serif), and,
    ///     when that is not set, the PANOSE classification of a Latin text font (serif styles 2 to 10 are serif, 11 to 15
    ///     are sans serif). A font with neither, such as a symbol or math font, has no answer.
    /// </remarks>
    /// <exception cref="InvalidDataException">Thrown when the font data of an embedded face is malformed.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the embedded font resource does not exist.</exception>
    public bool? IsSerif => _header.Value.Serif;

    /// <summary>
    ///     Gets the raw embedding permission bits (<c>fsType</c>) of the font, or <c>0</c> (no restriction) for a font
    ///     without an <c>OS/2</c> table.
    /// </summary>
    /// <remarks>
    ///     <see cref="IsEmbeddable"/> interprets the bits that matter most (including the rule that the least restrictive
    ///     of the usage permissions applies); the raw value is here for callers that apply a
    ///     stricter policy (for example the preview-and-print or the editable-embedding levels).
    /// </remarks>
    /// <exception cref="InvalidDataException">Thrown when the font data of an embedded face is malformed.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the embedded font resource does not exist.</exception>
    public ushort FsType => _header.Value.FsType;

    /// <summary>
    ///     Gets a value indicating whether the font license permits embedding the font in a document.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///     Applies the OpenType rule for the usage permissions (<see cref="FsType"/> bits 1 to 3: restricted license,
    ///     preview and print, editable): when several are set, the least restrictive one applies. The value is
    ///     <see langword="false"/> when the restricted-license bit (<c>0x0002</c>) is set and neither the preview-and-print
    ///     bit (<c>0x0004</c>) nor the editable bit (<c>0x0008</c>) is (so <c>fsType</c> 2 and 3 forbid embedding, while 6,
    ///     10, and 14, which some fonts use, allow it), and <see langword="false"/> when the bitmap-only bit
    ///     (<c>0x0200</c>) is set, because no outline may be embedded then; it is <see langword="true"/> otherwise. The
    ///     reserved bit 0 and the no-subsetting bit (<c>0x0100</c>) do not change the result: a font that forbids
    ///     subsetting may be embedded, but as a whole (check <c>(FsType &amp; 0x0100) != 0</c> when you subset).
    ///     </para>
    ///     <para>
    ///     The flag reflects what the font declares and is not legal advice: the license
    ///     of the font file (<see cref="License"/>) is what governs its use.
    ///     </para>
    /// </remarks>
    /// <exception cref="InvalidDataException">Thrown when the font data of an embedded face is malformed.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the embedded font resource does not exist.</exception>
    public bool IsEmbeddable => _header.Value.IsEmbeddable;

    /// <summary>
    ///     Reports whether the font has a glyph for a Unicode code point.
    /// </summary>
    /// <param name="codePoint">
    ///     The Unicode code point. Any value is accepted; a value that is not a Unicode scalar value (negative, above
    ///     U+10FFFF, or a surrogate) is not covered.
    /// </param>
    /// <returns>
    ///     <see langword="true"/> when the character map (<c>cmap</c>) of the font maps the code point to a glyph other than
    ///     <c>.notdef</c>; <see langword="false"/> when it does not, when the font has no usable character map, and when
    ///     the font data cannot be read.
    /// </returns>
    /// <remarks>
    ///     <para>
    ///     This method never throws. A fallback decision should not fail because one candidate font is damaged or has
    ///     gone away, so every failure to read the character map counts as "not covered".
    ///     </para>
    ///     <para>
    ///     The character map is read from the font on the first call and cached; only that one table is read, never the
    ///     glyph data. A failure that is certain to repeat (malformed data) is cached; one that may go away (a file that is
    ///     locked or temporarily missing) is retried by the next call. Safe to call from several threads at once.
    ///     </para>
    /// </remarks>
    /// <example>
    ///     Choose the first face of a list that can draw a character (a simple fallback; the faces are yours to order).
    ///     <code language="csharp">
    /// using System.Collections.Generic;
    /// using System.Linq;
    /// using DemaConsulting.Fonts;
    /// using DemaConsulting.Fonts.Liberation;
    /// using DemaConsulting.Fonts.NotoMath;
    ///
    /// var candidates = new List&lt;FontFace&gt; { LiberationFonts.SansRegular, NotoMathFonts.Math };
    /// FontFace? face = candidates.FirstOrDefault(candidate => candidate.Covers(0x221D));   // U+221D, proportional to
    /// </code>
    /// </example>
    public bool Covers(int codePoint)
    {
        return GetCmapTable().Covers(codePoint);
    }

    /// <summary>
    ///     Gets the font family name, such as "Liberation Sans": the name by which selection finds the face.
    /// </summary>
    /// <remarks>
    ///     For an embedded face the name that the font package declared; for a face from a file or from bytes the family
    ///     name of the font (the file name without its extension when the font has none); and, for a face that
    ///     <see cref="WithFamily"/> returned, the name that was given there. <see cref="OriginalFamily"/> is the name the
    ///     face was created with. Part of the identity of the face (<see cref="Equals(FontFace)"/>), compared ignoring case.
    /// </remarks>
    public string Family { get; }

    /// <summary>
    ///     Gets the family name that this face was created with, before any <see cref="WithFamily"/>: the family that the
    ///     package declared for an embedded face, and the family of the font (or the file name without its extension) for
    ///     a face from a file or from bytes.
    /// </summary>
    /// <remarks>
    ///     Equal to <see cref="Family"/> for a face that has no alias; it stays the same through any number of
    ///     <see cref="WithFamily"/> and <c>WithStyle</c> calls. It is not part of the identity of the face.
    /// </remarks>
    public string OriginalFamily { get; }

    /// <summary>
    ///     Returns this face under another family name: a new face over the same font data, with the same index, style,
    ///     metadata, file name, and license, whose <see cref="Family"/> is <paramref name="family"/>.
    /// </summary>
    /// <param name="family">
    ///     The family name by which selection finds the face, such as "Brand" for a font file whose name table says
    ///     "Brand Sans Pro". Used exactly as given (not trimmed); it is compared ignoring case, like every family name.
    ///     Must not be <see langword="null"/>, empty, or white space.
    /// </param>
    /// <returns>
    ///     A face with the family <paramref name="family"/>, <see cref="OriginalFamily"/> and the style unchanged; this
    ///     face itself when <paramref name="family"/> is already the family of this face (compared exactly). The new face
    ///     shares the font data, the header, the checksum, and the character map with this face, so nothing is read or
    ///     computed again, and it does not read a file. It is not <see cref="Equals(FontFace)"/> to this face (another
    ///     family) unless the names differ in case only, but it has the same font data.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="family"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="family"/> is empty or contains only white space.</exception>
    /// <remarks>
    ///     <para>
    ///     Use it for a font file whose own family name is not the name that a document uses (a theme font that a style
    ///     sheet calls "Brand"), and for faces that came from <see cref="ReadFaces(string)"/>,
    ///     <see cref="FontDirectoryScanner"/> or a <see cref="FontCollection"/>. Add the result to
    ///     <see cref="FontResolverOptions.AdditionalFaces"/> (or to a <see cref="FontFallbackChain"/>) to make a
    ///     <see cref="FontResolver"/> find it under that name. It can be combined with <see cref="WithStyle(bool, bool)"/> in either
    ///     order, with the same result.
    ///     </para>
    ///     <para>
    ///     A list of faces that must not contain the same font twice (a <see cref="FontFallbackChain"/>) compares the font
    ///     data only, so it keeps the first of a face and its aliases. The uniqueness rule of
    ///     <see cref="FontCollection"/> (one face of a family and style) uses <see cref="Family"/>, so a face and its
    ///     alias can both be in a collection, and two different fonts with one alias and one style cannot.
    ///     </para>
    /// </remarks>
    /// <example>
    ///     <code language="csharp">
    /// using DemaConsulting.Fonts;
    ///
    /// FontFace file = FontFace.FromFile("fonts/BrandSansPro-Regular.ttf");   // the font declares "Brand Sans Pro"
    /// FontFace brand = file.WithFamily("Brand");
    /// // brand.Family is "Brand", brand.OriginalFamily is "Brand Sans Pro", and brand.Equals(file) is false
    /// </code>
    /// </example>
    public FontFace WithFamily(string family)
    {
        ArgumentException.ThrowIfNullOrEmpty(family);
        if (string.IsNullOrWhiteSpace(family))
        {
            throw new ArgumentException("The family name must not be white space.", nameof(family));
        }

        return string.Equals(family, Family, StringComparison.Ordinal) ? this : new FontFace(this, family, Weight, IsItalic);
    }

    /// <summary>
    ///     Returns this face with another bold and italic style: a new face over the same font data, with the same index,
    ///     family, metadata, file name, and license, whose <see cref="IsBold"/> and <see cref="IsItalic"/> are the given
    ///     flags.
    /// </summary>
    /// <param name="bold"><see langword="true"/> to treat the face as a bold face.</param>
    /// <param name="italic"><see langword="true"/> to treat the face as an italic (or oblique) face.</param>
    /// <returns>
    ///     A face with the given style and <see cref="Family"/> and <see cref="OriginalFamily"/> unchanged; this face
    ///     itself when it has that style already. When <paramref name="bold"/> differs from <see cref="IsBold"/>, the
    ///     <see cref="Weight"/> of the new face is 700 (bold) or 400 (not bold); when it agrees, the weight is kept (so
    ///     a Light face (300) stays 300 for <c>bold: false</c>, and an ExtraBold face (800) stays 800 for
    ///     <c>bold: true</c>). The new face shares the font data, the header, the checksum, and the character map with
    ///     this face and does not read a file.
    /// </returns>
    /// <remarks>
    ///     <para>
    ///     Use it when the style does not come from the font file but from the place where the face is used, for example
    ///     the regular, bold, italic, and bold italic slots of a theme (<see cref="WithStyle(int, bool)"/> labels a
    ///     face with any weight). The override is what every selection sees:
    ///     <see cref="FontCollection.Find(string, bool, bool)"/>,
    ///     <see cref="SystemFontCatalog.FindInFamily(IReadOnlyList{FontFace}, string, bool, bool, bool)"/>, a
    ///     <see cref="FontResolver"/> (its additional faces, directories, and chain), and the choice of a stage of a
    ///     <see cref="FontFallbackChain"/> for the style of a primary face all read <see cref="Weight"/>,
    ///     <see cref="IsBold"/>, and <see cref="IsItalic"/>. The properties that describe the font data itself
    ///     (<see cref="SubfamilyName"/>, <see cref="WeightClass"/>, <see cref="IsFixedPitch"/>, <see cref="IsSerif"/>,
    ///     <see cref="FsType"/>) are not changed, and nothing is synthesized: the glyphs are those of the font.
    ///     </para>
    ///     <para>
    ///     The style is part of the identity of the face (<see cref="Equals(FontFace)"/>), so a face and the same face with
    ///     another style are different values over the same font data. It can be combined with
    ///     <see cref="WithFamily"/> in either order, with the same result.
    ///     </para>
    /// </remarks>
    /// <example>
    ///     <code language="csharp">
    /// using DemaConsulting.Fonts;
    ///
    /// // The file of the bold slot of a theme is found as "Brand" in the bold style, whatever the file declares
    /// FontFace bold = FontFace.FromFile("fonts/Brand-Heavy.ttf").WithFamily("Brand").WithStyle(bold: true, italic: false);
    /// // bold.Family is "Brand", bold.IsBold is true, bold.IsItalic is false
    /// </code>
    /// </example>
    public FontFace WithStyle(bool bold, bool italic)
    {
        // A flag that agrees with the face keeps its weight: only a flag that changes needs the weight of the new style
        var weight = Weight;
        if (bold != IsBold)
        {
            weight = bold ? BoldWeight : RegularWeight;
        }

        return weight == Weight && italic == IsItalic ? this : new FontFace(this, Family, weight, italic);
    }

    /// <summary>
    ///     Returns this face with another weight and italic style: a new face over the same font data, with the same index,
    ///     family, metadata, file name, and license, whose <see cref="Weight"/> and <see cref="IsItalic"/> are the given
    ///     values.
    /// </summary>
    /// <param name="weight">
    ///     The weight by which selection finds the face, from 1 to 1000 (400 is regular, 700 is bold, 300 is light,
    ///     800 is extra bold). <see cref="IsBold"/> of the new face is true when it is 600 or more.
    /// </param>
    /// <param name="italic"><see langword="true"/> to treat the face as an italic (or oblique) face.</param>
    /// <returns>
    ///     A face with the given weight and style and <see cref="Family"/> and <see cref="OriginalFamily"/> unchanged;
    ///     this face itself when it has that weight and style already. The new face shares the font data, the header,
    ///     the checksum, and the character map with this face and does not read a file.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="weight"/> is less than 1 or more than 1000.</exception>
    /// <remarks>
    ///     The weight overload of <see cref="WithStyle(bool, bool)"/>, for a theme that has more than the four slots
    ///     regular, bold, italic, and bold italic (a light or a black font). Like the flag overload it changes only what
    ///     selection sees: <see cref="WeightClass"/> is still what the font declares, and nothing is synthesized.
    /// </remarks>
    /// <example>
    ///     <code language="csharp">
    /// using DemaConsulting.Fonts;
    ///
    /// // The light font file of a theme is found as "Brand" at weight 300
    /// FontFace light = FontFace.FromFile("fonts/Brand-Light.ttf").WithFamily("Brand").WithStyle(weight: 300, italic: false);
    /// // light.Weight is 300, light.IsBold is false
    /// </code>
    /// </example>
    public FontFace WithStyle(int weight, bool italic)
    {
        RequireWeight(weight, nameof(weight));
        return weight == Weight && italic == IsItalic ? this : new FontFace(this, Family, weight, italic);
    }

    /// <summary>
    ///     Determines whether another face is equal to this face: the same face index, the same family (ignoring case),
    ///     the same weight and italic flag, and the same font data.
    /// </summary>
    /// <param name="other">The other face; may be <see langword="null"/>.</param>
    /// <returns>
    ///     <see langword="true"/> when the faces are the same object, or have the same <see cref="FaceIndex"/>,
    ///     <see cref="Family"/> (compared ignoring case), <see cref="Weight"/>, and <see cref="IsItalic"/>, and the same
    ///     font data: the same resource of the same assembly, the same file (the same normalized absolute path), or bytes
    ///     of the same length and the same SHA-256 checksum. <see langword="false"/> for another face index of the same
    ///     file, for a face under another family, weight, or style (<see cref="WithFamily"/>,
    ///     <see cref="WithStyle(bool, bool)"/>, <see cref="WithStyle(int, bool)"/>), for a face
    ///     from a file and a face from bytes (even with the same content), and for <see langword="null"/>.
    /// </returns>
    /// <remarks>
    ///     Cheap and thread-safe: faces of one source (the faces of one collection file) are compared without computing
    ///     anything, a face from a file is compared by its path without reading the file, and a face from bytes is
    ///     compared by length and then by the checksum of its bytes, which is computed on the first comparison of two
    ///     copies, once for the data, and kept. The font selection does not use this equality to skip a face
    ///     of the caller in a fallback chain: it compares the font data alone, so an alias or a restyled copy of the
    ///     primary face is still recognized as the primary face.
    /// </remarks>
    public bool Equals(FontFace? other)
    {
        return other is not null
            && (ReferenceEquals(this, other)
                || (FaceIndex == other.FaceIndex
                    && Weight == other.Weight
                    && IsItalic == other.IsItalic
                    && string.Equals(Family, other.Family, StringComparison.OrdinalIgnoreCase)
                    && _source.IsSameData(other._source)));
    }

    /// <summary>
    ///     Determines whether an object is a face that is equal to this face.
    /// </summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns><see langword="true"/> when <paramref name="obj"/> is a <see cref="FontFace"/> that <see cref="Equals(FontFace)"/> accepts.</returns>
    public override bool Equals(object? obj) => Equals(obj as FontFace);

    /// <summary>
    ///     Gets a hash code that agrees with <see cref="Equals(FontFace)"/>: the same for equal faces.
    /// </summary>
    /// <returns>
    ///     A hash code of <see cref="FaceIndex"/>, <see cref="Family"/> (ignoring case), <see cref="Weight"/>, and
    ///     <see cref="IsItalic"/>; it is not stable between processes.
    /// </returns>
    /// <remarks>
    ///     Never reads a file, never computes a checksum, and never throws: the font data is not part of the hash code, so
    ///     faces of one family and style over different data share a hash code and are told apart by
    ///     <see cref="Equals(FontFace)"/>.
    /// </remarks>
    public override int GetHashCode()
    {
        // System.HashCode does not exist on .NET Standard 2.0 and .NET Framework, so the same kind of combination is
        // written out (a fixed multiplier, as the usual hand-written hash codes use)
        unchecked
        {
            var hash = 17;
            hash = (hash * 31) + FaceIndex;
            hash = (hash * 31) + StringComparer.OrdinalIgnoreCase.GetHashCode(Family);
            hash = (hash * 31) + Weight;
            hash = (hash * 31) + (IsItalic ? 1 : 0);
            return hash;
        }
    }

    /// <summary>
    ///     Determines whether another face is the same face index of the same font data, whatever the family and the
    ///     style.
    /// </summary>
    /// <param name="other">The other face. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     <see langword="true"/> when the face index and the font data are the same, so that a face and its
    ///     <see cref="WithFamily"/> or <c>WithStyle</c> copies are the same data.
    /// </returns>
    /// <remarks>
    ///     The check that the font selection uses to skip the primary face in a fallback chain and not to add the same font
    ///     to a chain twice: a copy under another name or style has the same glyphs.
    /// </remarks>
    internal bool IsSameData(FontFace other) =>
        ReferenceEquals(this, other) || (FaceIndex == other.FaceIndex && _source.IsSameData(other._source));

    /// <summary>
    ///     Gets a value indicating whether the checksum of the bytes of this face has been computed: a seam that lets a test
    ///     prove that hashing and a comparison that the family or the style decides do not compute it. Always false for a
    ///     face that is not made from bytes.
    /// </summary>
    internal bool IsChecksumComputed => _source is BytesFontSource { IsSha256Computed: true };

    /// <summary>
    ///     Gets a value indicating whether this face is a bold face.
    /// </summary>
    /// <remarks>
    ///     What the font declares, unless <see cref="WithStyle(bool, bool)"/> or <see cref="WithStyle(int, bool)"/> gave the
    ///     face another style. Always <c>Weight &gt;= 600</c>. Selection and <see cref="Equals(FontFace)"/> use
    ///     <see cref="Weight"/>, of which this flag is the summary.
    /// </remarks>
    public bool IsBold => Weight >= BoldThreshold;

    /// <summary>
    ///     Gets the effective weight of this face from 1 to 1000, where 400 is regular and 700 is bold: the weight by which
    ///     selection finds the face.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///     For an embedded face the weight that its package declared (700 or 400 for the constructor with a bold flag, the
    ///     argument of the constructor with a weight); for a face from a file or from bytes the weight class of the font
    ///     (<see cref="WeightClass"/>), which is corrected to 700 when the font is flagged bold with a lighter weight class,
    ///     so that <see cref="IsBold"/> is always <c>Weight &gt;= 600</c>; and for a face that
    ///     <see cref="WithStyle(bool, bool)"/> or <see cref="WithStyle(int, bool)"/> returned, the weight that was given
    ///     there. Part of the identity of the face (<see cref="Equals(FontFace)"/>).
    ///     </para>
    ///     <para>
    ///     Unlike <see cref="WeightClass"/>, which is what the font file declares and never changes, this is the label
    ///     that selection uses, so it can be set by <see cref="WithStyle(int, bool)"/>. Reading it never reads the font.
    ///     </para>
    /// </remarks>
    public int Weight { get; }

    /// <summary>
    ///     Gets a value indicating whether this face is an italic (or oblique) face.
    /// </summary>
    /// <remarks>
    ///     What the font declares, unless <see cref="WithStyle(bool, bool)"/> gave the face another style. Selection and
    ///     <see cref="Equals(FontFace)"/> use this value.
    /// </remarks>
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
    ///     Gets the length of the font file in bytes. For a face of a collection this is the length of the whole
    ///     collection file.
    /// </summary>
    /// <remarks>
    ///     Computed from the font data on the first successful access and cached afterwards; an access that fails is not
    ///     cached, so the next one tries again.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Thrown when the embedded font resource does not exist.</exception>
    /// <exception cref="IOException">Thrown when the font file of a face that was read from a file cannot be opened any more.</exception>
    public long Length => _length.Value;

    /// <summary>
    ///     Gets the SHA-256 checksum of the font file as 64 lowercase hexadecimal characters.
    /// </summary>
    /// <remarks>
    ///     Computed from the font data on the first successful access and cached afterwards (an access that fails is not
    ///     cached, so the next one tries again). Compare it with the checksum in
    ///     the provenance document of the font package to prove that the font is the unmodified upstream file.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Thrown when the embedded font resource does not exist.</exception>
    /// <exception cref="IOException">Thrown when the font file of a face that was read from a file cannot be opened any more.</exception>
    public string Sha256 => _sha256.Value;

    /// <summary>
    ///     Opens a new read-only stream over the font file.
    /// </summary>
    /// <returns>A new, independent, seekable, read-only stream positioned at the start of the font file.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the embedded font resource does not exist.</exception>
    /// <exception cref="IOException">Thrown when the font file of a face that was read from a file cannot be opened any more.</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when the font file of a face that was read from a file may not be read any more.</exception>
    /// <remarks>
    ///     The caller owns the stream and must dispose it. Each call returns a stream of its own, so several readers
    ///     can read the same face at the same time. For a face of a collection the stream holds the whole collection file.
    ///     A face that was read from a file opens the file again on every call, so the stream shows the file as it is then.
    /// </remarks>
    public Stream Open()
    {
        return _source.Open();
    }

    /// <summary>
    ///     Reads the whole font file into a new byte array.
    /// </summary>
    /// <returns>A new array that holds the font file; the caller may modify it freely.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the embedded font resource does not exist.</exception>
    /// <exception cref="IOException">
    ///     Thrown when the font file of a face that was read from a file cannot be read any more, and when the font file
    ///     is larger than this method will allocate an array for: the scan limit
    ///     <see cref="FontScanLimits.MaxFileBytes"/> for a face that <see cref="FontDirectoryScanner"/> returned, and
    ///     2,147,483,591 bytes (the largest .NET array) for every other face. The check is made on the length of the
    ///     stream that is opened for this call, before anything is allocated, so a file that has grown since it was
    ///     scanned cannot make this method allocate more than the limit; use <see cref="Open"/> to read such a file
    ///     incrementally.
    /// </exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when the font file of a face that was read from a file may not be read any more.</exception>
    /// <remarks>
    ///     The array holds exactly the bytes that <see cref="Open"/> streams, so its length equals
    ///     <see cref="Length"/> and its SHA-256 checksum equals <see cref="Sha256"/>. Every call reads the data
    ///     again and returns a new array, so a caller that changes the array does not affect later callers; the whole
    ///     font is held in memory, so prefer <see cref="Open"/> to read a large font incrementally.
    /// </remarks>
    public byte[] ReadAllBytes()
    {
        // The length of the opened stream decides, before anything is allocated: a file that is too large for the
        // limit of this face (or for an array) is refused, and the array is sized exactly, never grown by doubling
        using var stream = Open();
        var length = stream.Length;
        if (length > _source.MaxReadBytes)
        {
            throw new IOException(
                $"The font file '{FileName}' has {length} bytes, which is more than the {_source.MaxReadBytes} bytes that ReadAllBytes reads; use Open to read it incrementally.");
        }

        var data = new byte[(int)length];
        stream.ReadExactly(data, 0, data.Length);
        return data;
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
    ///     Validates the arguments of the embedded constructors and creates the source of the embedded font file.
    /// </summary>
    /// <param name="assembly">The assembly that holds the font file.</param>
    /// <param name="resourceName">The manifest resource name.</param>
    /// <param name="family">The family name, validated only.</param>
    /// <param name="weight">The weight, validated only.</param>
    /// <param name="fileName">The file name, validated only.</param>
    /// <param name="license">The license identifier, validated only.</param>
    /// <returns>The source of the embedded font file.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when a string argument is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="weight"/> is outside 1 to 1000.</exception>
    private static IFontDataSource CreateResourceSource(
        Assembly assembly, string resourceName, string family, int weight, string fileName, string license)
    {
        // Reject missing arguments up front so that a face is never created in a state that cannot work
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentException.ThrowIfNullOrEmpty(resourceName);
        ArgumentException.ThrowIfNullOrEmpty(family);
        RequireWeight(weight, nameof(weight));
        ArgumentException.ThrowIfNullOrEmpty(fileName);
        ArgumentException.ThrowIfNullOrEmpty(license);

        return new ResourceFontSource(assembly, resourceName);
    }

    /// <summary>
    ///     Rejects a weight outside 1 to 1000, the scale of the <c>usWeightClass</c> field.
    /// </summary>
    /// <param name="weight">The weight to check.</param>
    /// <param name="paramName">The name of the argument, for the exception.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the weight is less than 1 or more than 1000.</exception>
    /// <remarks>
    ///     Shared with the selection units (<see cref="SystemFontCatalog"/>, <see cref="FontCollection"/>,
    ///     <see cref="FontFallbackChain"/>, <see cref="FontResolver"/>) so that every weight argument of the library is
    ///     refused the same way: a weight outside the scale is a programming error, like a null argument.
    /// </remarks>
    internal static void RequireWeight(int weight, string paramName)
    {
        if (weight < MinWeight || weight > MaxWeight)
        {
            throw new ArgumentOutOfRangeException(
                paramName, weight, $"The weight must be from {MinWeight} to {MaxWeight}.");
        }
    }

    /// <summary>
    ///     Rejects a negative face index.
    /// </summary>
    /// <param name="faceIndex">The face index to check.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the index is negative.</exception>
    private static void RequireFaceIndex(int faceIndex)
    {
        if (faceIndex < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(faceIndex), faceIndex, "The face index must not be negative.");
        }
    }

    /// <summary>
    ///     Reads the header metadata of one face from a font data source.
    /// </summary>
    /// <param name="source">The source of the font file.</param>
    /// <param name="faceIndex">The zero-based index of the face.</param>
    /// <returns>The metadata of the face.</returns>
    /// <exception cref="InvalidDataException">Thrown when the font data is malformed.</exception>
    private static SfntFaceInfo ReadHeader(IFontDataSource source, int faceIndex)
    {
        using var stream = source.Open();
        return SfntHeaderReader.ReadFace(stream, faceIndex);
    }

    /// <summary>
    ///     Creates the face of a font file whose header has been read.
    /// </summary>
    /// <param name="source">The source of the font file.</param>
    /// <param name="faceIndex">The zero-based index of the face.</param>
    /// <param name="info">The header metadata of the face.</param>
    /// <param name="fileName">The file name, or the name that the caller gave to the data.</param>
    /// <param name="filePath">The absolute path, or <see langword="null"/> for data in memory.</param>
    /// <returns>The face.</returns>
    /// <remarks>
    ///     Internal so that <see cref="FontDirectoryScanner"/> can describe the faces of a file whose stream it has open
    ///     already, with one stream per file and a bound on the number of faces read.
    /// </remarks>
    internal static FontFace Create(IFontDataSource source, int faceIndex, SfntFaceInfo info, string fileName, string? filePath)
    {
        // A font without a family name is still addressable by the name of its file
        var familyName = info.FamilyName;
        var family = familyName is null || familyName.Trim().Length == 0 ? NameWithoutExtension(fileName) : familyName;

        // The effective weight is the weight class of the font, corrected so that IsBold (which comes from the bold bit
        // of the font as well as from its weight class) is always Weight >= 600: a bold-flagged font with a light class
        // is 700, and a non-bold font with a heavy class cannot exist, but is 400 if it ever does
        var weight = info.WeightClass;
        if (info.Bold && weight < BoldThreshold)
        {
            weight = BoldWeight;
        }
        else if (!info.Bold && weight >= BoldThreshold)
        {
            weight = RegularWeight;
        }

        return new FontFace(source, faceIndex, family, weight, info.Italic, fileName, UnknownLicense, filePath, info);
    }

    /// <summary>
    ///     Describes every readable face of a font file.
    /// </summary>
    /// <param name="stream">A stream over the font file.</param>
    /// <param name="source">The source that the faces keep, which opens the same data.</param>
    /// <param name="fileName">The file name, or the name that the caller gave to the data.</param>
    /// <param name="filePath">The absolute path, or <see langword="null"/> for data in memory.</param>
    /// <returns>The faces, at most <see cref="MaxFacesPerFile"/>, in the order of the font file; never empty.</returns>
    /// <exception cref="InvalidDataException">
    ///     Thrown when the font file is malformed or no face of a collection can be read.
    /// </exception>
    private static IReadOnlyList<FontFace> ReadMembers(Stream stream, IFontDataSource source, string fileName, string? filePath)
    {
        // The count is checked against the size of the file by the reader, and capped here, so that what the header
        // declares does not decide how much work is done
        var count = Math.Min(SfntHeaderReader.GetFaceCount(stream), MaxFacesPerFile);
        var faces = new List<FontFace>();
        InvalidDataException? firstFailure = null;
        for (var index = 0; index < count; index++)
        {
            try
            {
                faces.Add(Create(source, index, SfntHeaderReader.ReadFace(stream, index), fileName, filePath));
            }
            catch (InvalidDataException exception) when (count > 1)
            {
                // One damaged member of a collection does not hide the others, but the first failure is kept to explain
                // an empty result
                firstFailure ??= exception;
            }
        }

        if (faces.Count == 0)
        {
            throw new InvalidDataException("No face of the font collection can be read: " + firstFailure!.Message, firstFailure);
        }

        return faces.AsReadOnly();
    }

    /// <summary>
    ///     Gets the name of a file without its directory and its extension, without validating it as a path.
    /// </summary>
    /// <param name="name">The file name.</param>
    /// <returns>The name without extension; the whole name when removing the extension would leave nothing.</returns>
    private static string NameWithoutExtension(string name)
    {
        // The name is only a label for data in memory, so it is not checked as a path (a path check would throw on
        // characters that are legal in a label)
        var start = Math.Max(name.LastIndexOf('/'), name.LastIndexOf('\\')) + 1;
        var dot = name.LastIndexOf('.');
        var result = dot > start ? name.Substring(start, dot - start) : name.Substring(start);
        return result.Length == 0 ? name : result;
    }

    /// <summary>
    ///     Gets the parsed <c>cmap</c> table of the face, reading it on first use.
    /// </summary>
    /// <returns>The table; the empty table (no coverage) when the face has none or it cannot be read.</returns>
    private CmapTable GetCmapTable()
    {
        // Fast path: the table is published once and never changes
        var cache = _cmapCache;
        var table = cache.Table;
        if (table is not null)
        {
            return table;
        }

        lock (cache.Lock)
        {
            table = cache.Table;
            if (table is not null)
            {
                return table;
            }

            try
            {
                using var stream = _source.Open();
                table = SfntHeaderReader.ReadCmapTable(stream, FaceIndex);
            }
            catch (InvalidDataException)
            {
                // The data itself is malformed, so asking again would give the same answer: cache "no coverage"
                table = CmapTable.Empty;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                or InvalidOperationException or NotSupportedException or System.Security.SecurityException)
            {
                // The data could not be read (a locked or removed file, a missing resource): coverage is unknown now, but
                // may be known later, so this failure is not cached
                return CmapTable.Empty;
            }

            cache.Table = table;
            return table;
        }
    }

    /// <summary>
    ///     Computes the length of the font file.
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
        // The copy of a face from bytes has hashed itself already for the identity of the face (or does it now, once, for
        // both uses)
        if (_source is BytesFontSource bytes)
        {
            return bytes.Sha256;
        }

        using var stream = Open();
        using var sha256 = SHA256.Create();
        return ToHex(sha256.ComputeHash(stream));
    }

    /// <summary>
    ///     Renders a hash as lowercase hexadecimal text, each byte as two digits (the format of the provenance documents).
    /// </summary>
    /// <param name="hash">The hash.</param>
    /// <returns>The text.</returns>
    internal static string ToHex(byte[] hash)
    {
        var text = new StringBuilder(hash.Length * 2);
        foreach (var value in hash)
        {
            text.Append(value.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
        }

        return text.ToString();
    }

    /// <summary>
    ///     The parsed <c>cmap</c> table of a font and the lock that guards its creation.
    /// </summary>
    private sealed class CmapCache
    {
        /// <summary>
        ///     Guards the creation of <see cref="Table"/>, so that concurrent first calls of <see cref="Covers"/> read
        ///     the table once.
        /// </summary>
        internal readonly object Lock = new();

        /// <summary>
        ///     The parsed table, or <see langword="null"/> until the first <see cref="Covers"/> call has read it. It is
        ///     published after it is complete, and is never cached when reading failed for a reason that may go away.
        /// </summary>
        internal volatile CmapTable? Table;
    }
}
