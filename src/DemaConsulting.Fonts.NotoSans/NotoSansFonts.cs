using System.Reflection;

namespace DemaConsulting.Fonts.NotoSans;

/// <summary>
///     The Noto Sans fonts (version 2.015): Regular, Bold, Italic, and Bold Italic, four TrueType faces embedded
///     unmodified in this assembly, as the upstream project publishes them.
/// </summary>
/// <remarks>
///     <para>
///         Each face is a static property, and <see cref="Collection"/> holds all four with the license text and the
///         provenance document. The faces are metadata only until a font file is requested (see
///         <see cref="FontFace.Open"/>), so touching this class reads no font data. The static members are initialized
///         once by the runtime's type initializer, which is thread-safe, and are immutable afterwards.
///     </para>
///     <para>
///         The font files are the static <c>full/ttf</c> files of the upstream release <c>NotoSans-v2.015</c>, byte for
///         byte; the provenance document records the release, the path of each file in the release archive, and the
///         checksums. The weights are 400 (Regular and Italic) and 700 (Bold and Bold Italic). The fonts are licensed
///         under the SIL Open Font License 1.1 (SPDX <c>OFL-1.1-no-RFN</c>), which requires the license text to
///         accompany redistributed fonts: use <c>Collection.LicenseText</c> or the <c>licenses/</c> folder of the
///         package.
///     </para>
/// </remarks>
public static class NotoSansFonts
{
    /// <summary>
    ///     The family name of the faces: "Noto Sans".
    /// </summary>
    public const string Family = "Noto Sans";

    /// <summary>
    ///     The SPDX license identifier of the fonts.
    /// </summary>
    private const string LicenseId = "OFL-1.1-no-RFN";

    /// <summary>
    ///     The manifest resource name prefix of the embedded font files.
    /// </summary>
    private const string FontResourcePrefix = "DemaConsulting.Fonts.NotoSans.Fonts.";

    /// <summary>
    ///     The weight of the Regular and Italic faces.
    /// </summary>
    private const int RegularWeight = 400;

    /// <summary>
    ///     The weight of the Bold and Bold Italic faces.
    /// </summary>
    private const int BoldWeight = 700;

    // The faces are declared before the collection: static initializers run in textual order, and the collection is
    // built from the faces.

    /// <summary>
    ///     Gets the Noto Sans Regular face (weight 400).
    /// </summary>
    public static FontFace Regular { get; } = Create(Family, RegularWeight, false, "NotoSans-Regular.ttf");

    /// <summary>
    ///     Gets the Noto Sans Bold face (weight 700).
    /// </summary>
    public static FontFace Bold { get; } = Create(Family, BoldWeight, false, "NotoSans-Bold.ttf");

    /// <summary>
    ///     Gets the Noto Sans Italic face (weight 400, italic).
    /// </summary>
    public static FontFace Italic { get; } = Create(Family, RegularWeight, true, "NotoSans-Italic.ttf");

    /// <summary>
    ///     Gets the Noto Sans Bold Italic face (weight 700, italic).
    /// </summary>
    public static FontFace BoldItalic { get; } = Create(Family, BoldWeight, true, "NotoSans-BoldItalic.ttf");

    /// <summary>
    ///     Gets the collection of the four Noto Sans faces, with the license text and the provenance document.
    /// </summary>
    /// <remarks>
    ///     The faces are listed in the order Regular, Bold, Italic, Bold Italic. Use
    ///     <see cref="FontCollection.Find(string, int, bool)"/> or <see cref="FontCollection.Find(string, bool, bool)"/>
    ///     with <see cref="Family"/> to select a face by weight (400 or 700) and style.
    /// </remarks>
    public static FontCollection Collection { get; } = new FontCollection(
        "Noto Sans Fonts",
        new[] { Regular, Bold, Italic, BoldItalic },
        typeof(NotoSansFonts).Assembly,
        "DemaConsulting.Fonts.NotoSans.License.txt",
        "DemaConsulting.Fonts.NotoSans.Provenance.md");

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
        Assembly assembly = typeof(NotoSansFonts).Assembly;
        return new FontFace(assembly, FontResourcePrefix + fileName, family, weight, italic, fileName, LicenseId);
    }
}
