using System.Reflection;

namespace DemaConsulting.Fonts.NotoSymbols;

/// <summary>
///     The Noto Sans Symbols (version 2.003) and Noto Sans Symbols 2 (version 2.008) Regular fonts, two TrueType faces
///     embedded unmodified in this assembly.
/// </summary>
/// <remarks>
///     <para>
///         Each face is a static property, and <see cref="Collection"/> holds both with the license text and the
///         provenance document. The faces are metadata only until a font file is requested (see
///         <see cref="FontFace.Open"/>), so touching this class reads no font data. The static members are initialized
///         once by the runtime's type initializer, which is thread-safe, and are immutable afterwards.
///     </para>
///     <para>
///         The two fonts cover different symbols, so a character has to be looked up across the collection: Noto Sans
///         Symbols 2 has the check marks (U+2713, U+2714, U+2717, U+2718), the warning sign (U+26A0), and the ballot
///         boxes (U+2610, U+2611, U+2612); Noto Sans Symbols does not have any of them. The fonts are licensed under
///         the SIL Open Font License 1.1 (SPDX <c>OFL-1.1-no-RFN</c>), which requires the license text to accompany
///         redistributed fonts: use <c>Collection.LicenseText</c> or the <c>licenses/</c> folder of the package.
///     </para>
/// </remarks>
public static class NotoSymbolsFonts
{
    /// <summary>
    ///     The family name of the first face: "Noto Sans Symbols".
    /// </summary>
    public const string SymbolsFamily = "Noto Sans Symbols";

    /// <summary>
    ///     The family name of the second face: "Noto Sans Symbols 2".
    /// </summary>
    public const string Symbols2Family = "Noto Sans Symbols 2";

    /// <summary>
    ///     The SPDX license identifier of the fonts.
    /// </summary>
    private const string LicenseId = "OFL-1.1-no-RFN";

    /// <summary>
    ///     The manifest resource name prefix of the embedded font files.
    /// </summary>
    private const string FontResourcePrefix = "DemaConsulting.Fonts.NotoSymbols.Fonts.";

    // The faces are declared before the collection: static initializers run in textual order, and the collection is
    // built from the faces.

    /// <summary>
    ///     Gets the Noto Sans Symbols Regular face (version 2.003).
    /// </summary>
    public static FontFace Symbols { get; } = Create(SymbolsFamily, "NotoSansSymbols-Regular.ttf");

    /// <summary>
    ///     Gets the Noto Sans Symbols 2 Regular face (version 2.008), which has the check marks, the warning sign, and
    ///     the ballot boxes.
    /// </summary>
    public static FontFace Symbols2 { get; } = Create(Symbols2Family, "NotoSansSymbols2-Regular.ttf");

    /// <summary>
    ///     Gets the collection of both Noto Symbols faces, with the license text and the provenance document.
    /// </summary>
    /// <remarks>
    ///     The faces are listed in the order Symbols, Symbols 2. Use <see cref="FontCollection.Find(string, bool, bool)"/> with one of the
    ///     family constants to select a face; both exist in the Regular style only.
    /// </remarks>
    public static FontCollection Collection { get; } = new FontCollection(
        "Noto Symbols Fonts",
        new[] { Symbols, Symbols2 },
        typeof(NotoSymbolsFonts).Assembly,
        "DemaConsulting.Fonts.NotoSymbols.License.txt",
        "DemaConsulting.Fonts.NotoSymbols.Provenance.md");

    /// <summary>
    ///     Creates a Regular face for a font file that is embedded in this assembly.
    /// </summary>
    /// <param name="family">The family name.</param>
    /// <param name="fileName">The font file name, which is also the end of the resource name.</param>
    /// <returns>The face; the font data is not read.</returns>
    private static FontFace Create(string family, string fileName)
    {
        Assembly assembly = typeof(NotoSymbolsFonts).Assembly;
        return new FontFace(assembly, FontResourcePrefix + fileName, family, false, false, fileName, LicenseId);
    }
}
