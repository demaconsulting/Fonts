using System.Reflection;
using System.Text;

namespace DemaConsulting.Fonts;

/// <summary>
///     A named, immutable set of <see cref="FontFace"/> instances that belong together, with the license text and the
///     provenance document that came with the fonts.
/// </summary>
/// <remarks>
///     <para>
///         Each font package exposes its fonts as one collection (for example the twelve Liberation faces). A
///         collection finds a face by family and style but never synthesizes one: asking for bold when only regular
///         exists returns <see langword="null"/>, so that the caller decides how to fall back.
///     </para>
///     <para>
///         The license text and the provenance are embedded resources of the package's assembly, read on first access and
///         cached afterwards. Instances are immutable after construction and safe to share between threads.
///     </para>
/// </remarks>
public sealed class FontCollection
{
    /// <summary>
    ///     The assembly that holds the license and provenance resources.
    /// </summary>
    private readonly Assembly _assembly;

    /// <summary>
    ///     The license text, read once on first use.
    /// </summary>
    private readonly Lazy<string> _licenseText;

    /// <summary>
    ///     The provenance document, read once on first use.
    /// </summary>
    private readonly Lazy<string> _provenance;

    /// <summary>
    ///     Initializes a new instance of the <see cref="FontCollection"/> class.
    /// </summary>
    /// <param name="name">The display name of the collection, such as "Liberation Fonts". Must not be null or empty.</param>
    /// <param name="faces">
    ///     The faces of the collection. Must not be null, must contain at least one face, must not contain a null face,
    ///     and must not contain two faces with the same family (compared ignoring case), bold flag, and italic flag.
    /// </param>
    /// <param name="assembly">The assembly that holds the license and provenance resources. Must not be null.</param>
    /// <param name="licenseResourceName">The manifest resource name of the license text. Must not be null or empty.</param>
    /// <param name="provenanceResourceName">The manifest resource name of the provenance document. Must not be null or empty.</param>
    /// <exception cref="ArgumentNullException">Thrown when any argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when a string argument is empty, when <paramref name="faces"/> is empty or contains a null face, or
    ///     when two faces have the same family and style.
    /// </exception>
    /// <remarks>
    ///     Validation happens here so that <see cref="Find"/> is unambiguous: a family and style identify at most one
    ///     face. The resources are not looked up until the license text or the provenance is requested.
    /// </remarks>
    public FontCollection(
        string name,
        IEnumerable<FontFace> faces,
        Assembly assembly,
        string licenseResourceName,
        string provenanceResourceName)
    {
        // Reject missing arguments first
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(faces);
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentException.ThrowIfNullOrEmpty(licenseResourceName);
        ArgumentException.ThrowIfNullOrEmpty(provenanceResourceName);

        // Copy the faces so that later changes to the caller's sequence cannot change the collection, and check each
        // one: a null face or a duplicate style would make Find ambiguous or fail
        var copy = new List<FontFace>();
        foreach (var face in faces)
        {
            if (face is null)
            {
                throw new ArgumentException("The faces must not contain a null face.", nameof(faces));
            }

            if (copy.Exists(existing => IsSameStyle(existing, face.Family, face.IsBold, face.IsItalic)))
            {
                throw new ArgumentException(
                    $"The faces contain more than one face of family '{face.Family}' with the same style.",
                    nameof(faces));
            }

            copy.Add(face);
        }

        if (copy.Count == 0)
        {
            throw new ArgumentException("The collection must contain at least one face.", nameof(faces));
        }

        Name = name;
        Faces = copy.AsReadOnly();
        _assembly = assembly;

        // The text resources are read on demand; Lazy guarantees a single read even when threads ask at the same time
        _licenseText = new Lazy<string>(() => ReadText(licenseResourceName));
        _provenance = new Lazy<string>(() => ReadText(provenanceResourceName));
    }

    /// <summary>
    ///     Gets the display name of the collection, such as "Liberation Fonts".
    /// </summary>
    public string Name { get; }

    /// <summary>
    ///     Gets the faces of the collection, in the order in which they were supplied.
    /// </summary>
    public IReadOnlyList<FontFace> Faces { get; }

    /// <summary>
    ///     Gets the text of the license that covers the fonts of the collection.
    /// </summary>
    /// <remarks>
    ///     Read from the embedded license resource on first access and cached afterwards. Redistributing the fonts
    ///     normally requires including this text. It is the license text of the fonts of the collection (the SIL Open
    ///     Font License 1.1 for the font packages), not the MIT license of this core package; the SPDX identifier of
    ///     one font is <see cref="FontFace.License"/>.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Thrown when the embedded license resource does not exist.</exception>
    public string LicenseText => _licenseText.Value;

    /// <summary>
    ///     Gets the provenance document of the fonts: where each font file came from, its version, and its SHA-256 checksum.
    /// </summary>
    /// <remarks>
    ///     Read from the embedded provenance resource on first access and cached afterwards. The document names the
    ///     upstream project, the version and the source of each font file and records the SHA-256 checksum of every
    ///     file, the same value as <see cref="FontFace.Sha256"/>.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Thrown when the embedded provenance resource does not exist.</exception>
    public string Provenance => _provenance.Value;

    /// <summary>
    ///     Finds the face with the given family and style.
    /// </summary>
    /// <param name="family">The family name to look for; compared ignoring case. Must not be null or empty.</param>
    /// <param name="bold"><see langword="true"/> to look for a bold face, <see langword="false"/> for a non-bold face.</param>
    /// <param name="italic"><see langword="true"/> to look for an italic face, <see langword="false"/> for a non-italic face.</param>
    /// <returns>
    ///     The face whose family and style match exactly, or <see langword="null"/> when the collection has no such face.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="family"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="family"/> is an empty string.</exception>
    /// <remarks>
    ///     The style must match exactly and no face is synthesized or substituted, so the caller can tell that a style
    ///     is missing and choose its own fallback.
    /// </remarks>
    public FontFace? Find(string family, bool bold, bool italic)
    {
        ArgumentException.ThrowIfNullOrEmpty(family);

        // The faces are few, so a linear scan is the simplest correct lookup; the constructor guarantees at most one match
        return Faces.FirstOrDefault(face => IsSameStyle(face, family, bold, italic));
    }

    /// <summary>
    ///     Determines whether a face has the given family and style.
    /// </summary>
    /// <param name="face">The face to test.</param>
    /// <param name="family">The family name, compared ignoring case.</param>
    /// <param name="bold">The bold flag to match.</param>
    /// <param name="italic">The italic flag to match.</param>
    /// <returns><see langword="true"/> when the family (ignoring case) and both style flags match.</returns>
    private static bool IsSameStyle(FontFace face, string family, bool bold, bool italic)
    {
        return face.IsBold == bold
            && face.IsItalic == italic
            && string.Equals(face.Family, family, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Reads an embedded text resource as UTF-8 text.
    /// </summary>
    /// <param name="resourceName">The manifest resource name.</param>
    /// <returns>The text of the resource.</returns>
    private string ReadText(string resourceName)
    {
        // A byte order mark is honored when present; otherwise the text is UTF-8
        using var stream = FontFace.OpenResource(_assembly, resourceName);
        using var reader = new StreamReader(stream, Encoding.UTF8, true);
        return reader.ReadToEnd();
    }
}
