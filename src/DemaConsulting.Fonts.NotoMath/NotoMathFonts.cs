using System.Reflection;

namespace DemaConsulting.Fonts.NotoMath;

/// <summary>
///     The Noto Sans Math Regular font (version 3.000), one TrueType face embedded unmodified in this assembly.
/// </summary>
/// <remarks>
///     <para>
///         The face is a static property, and <see cref="Collection"/> holds it with the license text and the
///         provenance document. The face is metadata only until the font file is requested (see
///         <see cref="FontFace.Open"/>), so touching this class reads no font data. The static members are initialized
///         once by the runtime's type initializer, which is thread-safe, and are immutable afterwards.
///     </para>
///     <para>
///         The font covers the mathematical operators and symbols, for example the summation sign (U+2211), the
///         integral (U+222B), and the comparisons (U+2264 and U+2265), and has an OpenType MATH table. It is licensed
///         under the SIL Open Font License 1.1 (SPDX <c>OFL-1.1-no-RFN</c>), which requires the license text to
///         accompany redistributed fonts: use <c>Collection.LicenseText</c> or the <c>licenses/</c> folder of the
///         package.
///     </para>
/// </remarks>
public static class NotoMathFonts
{
    /// <summary>
    ///     The family name of the face: "Noto Sans Math".
    /// </summary>
    public const string MathFamily = "Noto Sans Math";

    /// <summary>
    ///     The SPDX license identifier of the font.
    /// </summary>
    private const string LicenseId = "OFL-1.1-no-RFN";

    /// <summary>
    ///     The manifest resource name prefix of the embedded font files.
    /// </summary>
    private const string FontResourcePrefix = "DemaConsulting.Fonts.NotoMath.Fonts.";

    // The face is declared before the collection: static initializers run in textual order, and the collection is
    // built from the face.

    /// <summary>
    ///     Gets the Noto Sans Math Regular face (version 3.000).
    /// </summary>
    public static FontFace Math { get; } = Create(MathFamily, "NotoSansMath-Regular.ttf");

    /// <summary>
    ///     Gets the collection of the Noto Math faces (one), with the license text and the provenance document.
    /// </summary>
    /// <remarks>
    ///     Use <see cref="FontCollection.Find(string, bool, bool)"/> with <see cref="MathFamily"/> to select the face; it exists in the
    ///     Regular style only.
    /// </remarks>
    public static FontCollection Collection { get; } = new FontCollection(
        "Noto Math Fonts",
        new[] { Math },
        typeof(NotoMathFonts).Assembly,
        "DemaConsulting.Fonts.NotoMath.License.txt",
        "DemaConsulting.Fonts.NotoMath.Provenance.md");

    /// <summary>
    ///     Creates a Regular face for a font file that is embedded in this assembly.
    /// </summary>
    /// <param name="family">The family name.</param>
    /// <param name="fileName">The font file name, which is also the end of the resource name.</param>
    /// <returns>The face; the font data is not read.</returns>
    private static FontFace Create(string family, string fileName)
    {
        Assembly assembly = typeof(NotoMathFonts).Assembly;
        return new FontFace(assembly, FontResourcePrefix + fileName, family, false, false, fileName, LicenseId);
    }
}
