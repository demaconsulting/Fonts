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
///         collection finds a face by family and style (<see cref="Find(string, bool, bool)"/>) or by family and exact
///         weight (<see cref="Find(string, int, bool)"/>) but never synthesizes one: asking for bold when only regular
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
    ///     and must not contain two faces with the same family (compared ignoring case), <see cref="FontFace.Weight"/>,
    ///     and italic flag (a family may hold several weights of one style, such as Light and Regular).
    /// </param>
    /// <param name="assembly">The assembly that holds the license and provenance resources. Must not be null.</param>
    /// <param name="licenseResourceName">The manifest resource name of the license text. Must not be null or empty.</param>
    /// <param name="provenanceResourceName">The manifest resource name of the provenance document. Must not be null or empty.</param>
    /// <exception cref="ArgumentNullException">Thrown when any argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when a string argument is empty, when <paramref name="faces"/> is empty or contains a null face, or
    ///     when two faces have the same family, weight, and italic flag.
    /// </exception>
    /// <remarks>
    ///     Validation happens here so that <see cref="Find(string, int, bool)"/> is unambiguous: a family, a weight, and an
    ///     italic flag identify at most one face. The resources are not looked up until the license text or the
    ///     provenance is requested.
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

            if (copy.Exists(existing => IsSameWeight(existing, face.Family, face.Weight, face.IsItalic)))
            {
                throw new ArgumentException(
                    $"The faces contain more than one face of family '{face.Family}' with the same weight and italic flag.",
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
    ///     Finds the face with the given family and style flags.
    /// </summary>
    /// <param name="family">The family name to look for; compared ignoring case. Must not be null or empty.</param>
    /// <param name="bold"><see langword="true"/> to look for a bold face, <see langword="false"/> for a non-bold face.</param>
    /// <param name="italic"><see langword="true"/> to look for an italic face, <see langword="false"/> for a non-italic face.</param>
    /// <returns>
    ///     The face whose family, <see cref="FontFace.IsBold"/> and <see cref="FontFace.IsItalic"/> match exactly, or
    ///     <see langword="null"/> when the collection has no such face. When several faces of the family have that
    ///     bold flag and italic flag (a family with Bold and ExtraBold, or Light and Regular), the face nearest to the
    ///     weight that the flag stands for wins: 700 for <c>bold: true</c>, 400 for <c>bold: false</c>, in the order of
    ///     CSS Fonts Level 4 (see <see cref="Find(string, int, bool)"/> for an exact weight).
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="family"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="family"/> is an empty string.</exception>
    /// <remarks>
    ///     The flags must match exactly and no face is synthesized or substituted, so the caller can tell that a style
    ///     is missing and choose its own fallback. For a collection with one face of each flag combination (every
    ///     collection of the font packages before weights were added) the result is the one face that has the flags.
    /// </remarks>
    public FontFace? Find(string family, bool bold, bool italic)
    {
        ArgumentException.ThrowIfNullOrEmpty(family);

        // Only the faces of the exact flags are candidates; among several of them the weight that the flag stands for
        // decides, with the matching order of the selection units, and the first of equals wins
        var candidates = Faces.Where(face => face.IsBold == bold
            && face.IsItalic == italic
            && string.Equals(face.Family, family, StringComparison.OrdinalIgnoreCase));
        return SystemFontCatalog.SelectNearest(candidates, bold ? FontFace.BoldWeight : FontFace.RegularWeight, italic);
    }

    /// <summary>
    ///     Finds the face with the given family, weight, and italic flag.
    /// </summary>
    /// <param name="family">The family name to look for; compared ignoring case. Must not be null or empty.</param>
    /// <param name="weight">The exact weight to look for, from 1 to 1000 (400 regular, 700 bold, 300 light, 800 extra bold).</param>
    /// <param name="italic"><see langword="true"/> to look for an italic face, <see langword="false"/> for a non-italic face.</param>
    /// <returns>
    ///     The face whose <see cref="FontFace.Family"/>, <see cref="FontFace.Weight"/>, and
    ///     <see cref="FontFace.IsItalic"/> match exactly, or <see langword="null"/> when the collection has no such
    ///     face: there is no nearest-weight substitution (the matching of <see cref="SystemFontCatalog"/> is the place
    ///     for that).
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="family"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="family"/> is an empty string.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="weight"/> is less than 1 or more than 1000.</exception>
    /// <remarks>
    ///     The exact lookup of a collection, such as the six faces of Montserrat (Light 300, Regular 400, Bold 700,
    ///     ExtraBold 800, and the two italics). It never synthesizes or substitutes a face, so the caller can tell that
    ///     a weight is missing and choose its own fallback. The constructor guarantees at most one match.
    /// </remarks>
    public FontFace? Find(string family, int weight, bool italic)
    {
        ArgumentException.ThrowIfNullOrEmpty(family);
        FontFace.RequireWeight(weight, nameof(weight));

        // The faces are few, so a linear scan is the simplest correct lookup; the constructor guarantees at most one match
        return Faces.FirstOrDefault(face => IsSameWeight(face, family, weight, italic));
    }

    /// <summary>
    ///     Determines whether a face has the given family, weight, and italic flag.
    /// </summary>
    /// <param name="face">The face to test.</param>
    /// <param name="family">The family name, compared ignoring case.</param>
    /// <param name="weight">The weight to match.</param>
    /// <param name="italic">The italic flag to match.</param>
    /// <returns><see langword="true"/> when the family (ignoring case), the weight, and the italic flag match.</returns>
    private static bool IsSameWeight(FontFace face, string family, int weight, bool italic)
    {
        return face.Weight == weight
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
