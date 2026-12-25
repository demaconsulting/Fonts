using System.Reflection;

namespace DemaConsulting.Fonts.Liberation;

/// <summary>
///     The Liberation fonts 2.1.5 (Liberation Sans, Liberation Serif, and Liberation Mono; Regular, Bold, Italic, and
///     Bold Italic of each, twelve TrueType faces), embedded unmodified in this assembly.
/// </summary>
/// <remarks>
///     <para>
///         Each face is a static property, and <see cref="Collection"/> holds all twelve with the license text and the
///         provenance document. The faces are metadata only until a font file is requested (see
///         <see cref="FontFace.Open"/>), so touching this class reads no font data. The static members are initialized
///         once by the runtime's type initializer, which is thread-safe, and are immutable afterwards.
///     </para>
///     <para>
///         The fonts are metric-compatible with Arial (Sans), Times New Roman (Serif), and Courier New (Mono). They
///         are licensed under the SIL Open Font License 1.1 (SPDX <c>OFL-1.1-RFN</c>), which requires the license
///         text to accompany redistributed fonts: use <c>Collection.LicenseText</c> or the <c>licenses/</c> folder of
///         the package.
///     </para>
/// </remarks>
public static class LiberationFonts
{
    /// <summary>
    ///     The family name of the sans-serif faces: "Liberation Sans".
    /// </summary>
    public const string SansFamily = "Liberation Sans";

    /// <summary>
    ///     The family name of the serif faces: "Liberation Serif".
    /// </summary>
    public const string SerifFamily = "Liberation Serif";

    /// <summary>
    ///     The family name of the monospaced faces: "Liberation Mono".
    /// </summary>
    public const string MonoFamily = "Liberation Mono";

    /// <summary>
    ///     The SPDX license identifier of the fonts.
    /// </summary>
    private const string LicenseId = "OFL-1.1-RFN";

    /// <summary>
    ///     The manifest resource name prefix of the embedded font files.
    /// </summary>
    private const string FontResourcePrefix = "DemaConsulting.Fonts.Liberation.Fonts.";

    // The faces are declared before the collection: static initializers run in textual order, and the collection is
    // built from the faces.

    /// <summary>
    ///     Gets the Liberation Sans Regular face.
    /// </summary>
    public static FontFace SansRegular { get; } = Create(SansFamily, false, false, "LiberationSans-Regular.ttf");

    /// <summary>
    ///     Gets the Liberation Sans Bold face.
    /// </summary>
    public static FontFace SansBold { get; } = Create(SansFamily, true, false, "LiberationSans-Bold.ttf");

    /// <summary>
    ///     Gets the Liberation Sans Italic face.
    /// </summary>
    public static FontFace SansItalic { get; } = Create(SansFamily, false, true, "LiberationSans-Italic.ttf");

    /// <summary>
    ///     Gets the Liberation Sans Bold Italic face.
    /// </summary>
    public static FontFace SansBoldItalic { get; } = Create(SansFamily, true, true, "LiberationSans-BoldItalic.ttf");

    /// <summary>
    ///     Gets the Liberation Serif Regular face.
    /// </summary>
    public static FontFace SerifRegular { get; } = Create(SerifFamily, false, false, "LiberationSerif-Regular.ttf");

    /// <summary>
    ///     Gets the Liberation Serif Bold face.
    /// </summary>
    public static FontFace SerifBold { get; } = Create(SerifFamily, true, false, "LiberationSerif-Bold.ttf");

    /// <summary>
    ///     Gets the Liberation Serif Italic face.
    /// </summary>
    public static FontFace SerifItalic { get; } = Create(SerifFamily, false, true, "LiberationSerif-Italic.ttf");

    /// <summary>
    ///     Gets the Liberation Serif Bold Italic face.
    /// </summary>
    public static FontFace SerifBoldItalic { get; } = Create(SerifFamily, true, true, "LiberationSerif-BoldItalic.ttf");

    /// <summary>
    ///     Gets the Liberation Mono Regular face.
    /// </summary>
    public static FontFace MonoRegular { get; } = Create(MonoFamily, false, false, "LiberationMono-Regular.ttf");

    /// <summary>
    ///     Gets the Liberation Mono Bold face.
    /// </summary>
    public static FontFace MonoBold { get; } = Create(MonoFamily, true, false, "LiberationMono-Bold.ttf");

    /// <summary>
    ///     Gets the Liberation Mono Italic face.
    /// </summary>
    public static FontFace MonoItalic { get; } = Create(MonoFamily, false, true, "LiberationMono-Italic.ttf");

    /// <summary>
    ///     Gets the Liberation Mono Bold Italic face.
    /// </summary>
    public static FontFace MonoBoldItalic { get; } = Create(MonoFamily, true, true, "LiberationMono-BoldItalic.ttf");

    /// <summary>
    ///     Gets the collection of all twelve Liberation faces, with the license text and the provenance document.
    /// </summary>
    /// <remarks>
    ///     The faces are listed in the order Sans, Serif, Mono, each as Regular, Bold, Italic, Bold Italic. Use
    ///     <see cref="FontCollection.Find(string, bool, bool)"/> with one of the family constants to select a face by style.
    /// </remarks>
    public static FontCollection Collection { get; } = new FontCollection(
        "Liberation Fonts",
        new[]
        {
            SansRegular, SansBold, SansItalic, SansBoldItalic,
            SerifRegular, SerifBold, SerifItalic, SerifBoldItalic,
            MonoRegular, MonoBold, MonoItalic, MonoBoldItalic,
        },
        typeof(LiberationFonts).Assembly,
        "DemaConsulting.Fonts.Liberation.License.txt",
        "DemaConsulting.Fonts.Liberation.Provenance.md");

    /// <summary>
    ///     Creates a face for a font file that is embedded in this assembly.
    /// </summary>
    /// <param name="family">The family name.</param>
    /// <param name="bold">Whether the face is bold.</param>
    /// <param name="italic">Whether the face is italic.</param>
    /// <param name="fileName">The font file name, which is also the end of the resource name.</param>
    /// <returns>The face; the font data is not read.</returns>
    private static FontFace Create(string family, bool bold, bool italic, string fileName)
    {
        Assembly assembly = typeof(LiberationFonts).Assembly;
        return new FontFace(assembly, FontResourcePrefix + fileName, family, bold, italic, fileName, LicenseId);
    }
}
