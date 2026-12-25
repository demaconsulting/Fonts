using System.Reflection;

namespace DemaConsulting.Fonts.NotoSans;

/// <summary>
///     The Noto Sans Regular font (version 2.015), one TrueType face embedded in this assembly: a static instance of
///     the upstream variable font (weight 400, width 100), otherwise unmodified.
/// </summary>
/// <remarks>
///     <para>
///         The face is a static property, and <see cref="Collection"/> holds it with the license text and the
///         provenance document. The face is metadata only until the font file is requested (see
///         <see cref="FontFace.Open"/>), so touching this class reads no font data. The static members are initialized
///         once by the runtime's type initializer, which is thread-safe, and are immutable afterwards.
///     </para>
///     <para>
///         The font file is derived: Noto Sans is published upstream as a variable font, and this file was cut from it
///         with the fontTools instancer. The instancer output cannot be reproduced bit for bit (the <c>head</c> table
///         carries a timestamp), so the file is kept as it is and the provenance document records the exact command and
///         the checksum. The font is licensed under the SIL Open Font License 1.1 (SPDX <c>OFL-1.1-no-RFN</c>), which
///         requires the license text to accompany redistributed fonts: use <c>Collection.LicenseText</c> or the
///         <c>licenses/</c> folder of the package.
///     </para>
/// </remarks>
public static class NotoSansFonts
{
    /// <summary>
    ///     The family name of the face: "Noto Sans".
    /// </summary>
    public const string Family = "Noto Sans";

    /// <summary>
    ///     The SPDX license identifier of the font.
    /// </summary>
    private const string LicenseId = "OFL-1.1-no-RFN";

    /// <summary>
    ///     The manifest resource name prefix of the embedded font files.
    /// </summary>
    private const string FontResourcePrefix = "DemaConsulting.Fonts.NotoSans.Fonts.";

    // The face is declared before the collection: static initializers run in textual order, and the collection is
    // built from the face.

    /// <summary>
    ///     Gets the Noto Sans Regular face (version 2.015).
    /// </summary>
    public static FontFace Regular { get; } = Create(Family, "NotoSans-Regular.ttf");

    /// <summary>
    ///     Gets the collection of the Noto Sans faces (one), with the license text and the provenance document.
    /// </summary>
    /// <remarks>
    ///     Use <see cref="FontCollection.Find(string, bool, bool)"/> with <see cref="Family"/> to select the face; it exists in the Regular
    ///     style only.
    /// </remarks>
    public static FontCollection Collection { get; } = new FontCollection(
        "Noto Sans Fonts",
        new[] { Regular },
        typeof(NotoSansFonts).Assembly,
        "DemaConsulting.Fonts.NotoSans.License.txt",
        "DemaConsulting.Fonts.NotoSans.Provenance.md");

    /// <summary>
    ///     Creates a Regular face for a font file that is embedded in this assembly.
    /// </summary>
    /// <param name="family">The family name.</param>
    /// <param name="fileName">The font file name, which is also the end of the resource name.</param>
    /// <returns>The face; the font data is not read.</returns>
    private static FontFace Create(string family, string fileName)
    {
        Assembly assembly = typeof(NotoSansFonts).Assembly;
        return new FontFace(assembly, FontResourcePrefix + fileName, family, false, false, fileName, LicenseId);
    }
}
