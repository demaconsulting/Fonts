using System.Reflection;

namespace DemaConsulting.Fonts.Montserrat;

/// <summary>
///     The Montserrat fonts (version 7.222): Light, Regular, Bold, ExtraBold, Italic, and Bold Italic, six TrueType
///     faces embedded unmodified in this assembly, as the upstream project publishes them.
/// </summary>
/// <remarks>
///     <para>
///         Each face is a static property, and <see cref="Collection"/> holds all six with the license text and the
///         provenance document. The faces are metadata only until a font file is requested (see
///         <see cref="FontFace.Open"/>), so touching this class reads no font data. The static members are initialized
///         once by the runtime's type initializer, which is thread-safe, and are immutable afterwards.
///     </para>
///     <para>
///         The font files are the static files of the upstream tag <c>v7.222</c>, byte for byte; the provenance
///         document records the source, the tag, the commit, and the checksums. The weights are 300 (Light), 400
///         (Regular and Italic), 700 (Bold and Bold Italic), and 800 (ExtraBold). Light is not bold and ExtraBold is
///         bold, so the bold flag alone cannot tell Bold from ExtraBold: select a face by weight with
///         <see cref="FontCollection.Find(string, int, bool)"/>. The fonts are licensed under the SIL Open Font License
///         1.1 (SPDX <c>OFL-1.1-no-RFN</c>), which requires the license text to accompany redistributed fonts: use
///         <c>Collection.LicenseText</c> or the <c>licenses/</c> folder of the package.
///     </para>
/// </remarks>
public static class MontserratFonts
{
    /// <summary>
    ///     The family name of the faces: "Montserrat".
    /// </summary>
    public const string Family = "Montserrat";

    /// <summary>
    ///     The SPDX license identifier of the fonts.
    /// </summary>
    private const string LicenseId = "OFL-1.1-no-RFN";

    /// <summary>
    ///     The manifest resource name prefix of the embedded font files.
    /// </summary>
    private const string FontResourcePrefix = "DemaConsulting.Fonts.Montserrat.Fonts.";

    /// <summary>
    ///     The weight of the Light face.
    /// </summary>
    private const int LightWeight = 300;

    /// <summary>
    ///     The weight of the Regular and Italic faces.
    /// </summary>
    private const int RegularWeight = 400;

    /// <summary>
    ///     The weight of the Bold and Bold Italic faces.
    /// </summary>
    private const int BoldWeight = 700;

    /// <summary>
    ///     The weight of the ExtraBold face.
    /// </summary>
    private const int ExtraBoldWeight = 800;

    // The faces are declared before the collection: static initializers run in textual order, and the collection is
    // built from the faces.

    /// <summary>
    ///     Gets the Montserrat Light face (weight 300).
    /// </summary>
    public static FontFace Light { get; } = Create(Family, LightWeight, false, "Montserrat-Light.ttf");

    /// <summary>
    ///     Gets the Montserrat Regular face (weight 400).
    /// </summary>
    public static FontFace Regular { get; } = Create(Family, RegularWeight, false, "Montserrat-Regular.ttf");

    /// <summary>
    ///     Gets the Montserrat Bold face (weight 700).
    /// </summary>
    public static FontFace Bold { get; } = Create(Family, BoldWeight, false, "Montserrat-Bold.ttf");

    /// <summary>
    ///     Gets the Montserrat ExtraBold face (weight 800).
    /// </summary>
    public static FontFace ExtraBold { get; } = Create(Family, ExtraBoldWeight, false, "Montserrat-ExtraBold.ttf");

    /// <summary>
    ///     Gets the Montserrat Italic face (weight 400, italic).
    /// </summary>
    public static FontFace Italic { get; } = Create(Family, RegularWeight, true, "Montserrat-Italic.ttf");

    /// <summary>
    ///     Gets the Montserrat Bold Italic face (weight 700, italic).
    /// </summary>
    public static FontFace BoldItalic { get; } = Create(Family, BoldWeight, true, "Montserrat-BoldItalic.ttf");

    /// <summary>
    ///     Gets the collection of the six Montserrat faces, with the license text and the provenance document.
    /// </summary>
    /// <remarks>
    ///     The faces are listed in the order Light, Regular, Bold, ExtraBold, Italic, Bold Italic. Use
    ///     <see cref="FontCollection.Find(string, int, bool)"/> with <see cref="Family"/> to select a face by weight
    ///     (300, 400, 700, or 800) and style; <see cref="FontCollection.Find(string, bool, bool)"/> returns Bold and
    ///     Regular (and the Italic faces) for the bold flag, because 700 and 400 are the weights nearest to the flag.
    /// </remarks>
    public static FontCollection Collection { get; } = new FontCollection(
        "Montserrat Fonts",
        new[] { Light, Regular, Bold, ExtraBold, Italic, BoldItalic },
        typeof(MontserratFonts).Assembly,
        "DemaConsulting.Fonts.Montserrat.License.txt",
        "DemaConsulting.Fonts.Montserrat.Provenance.md");

    /// <summary>
    ///     Creates a face for a font file that is embedded in this assembly.
    /// </summary>
    /// <param name="family">The family name.</param>
    /// <param name="weight">The weight, 1 to 1000.</param>
    /// <param name="italic">Whether the face is italic.</param>
    /// <param name="fileName">The font file name, which is also the end of the resource name.</param>
    /// <returns>The face; the font data is not read.</returns>
    private static FontFace Create(string family, int weight, bool italic, string fileName)
    {
        Assembly assembly = typeof(MontserratFonts).Assembly;
        return new FontFace(assembly, FontResourcePrefix + fileName, family, weight, italic, fileName, LicenseId);
    }
}
