using DemaConsulting.Fonts.Liberation;
using DemaConsulting.Fonts.Montserrat;
using DemaConsulting.Fonts.NotoEmoji;
using DemaConsulting.Fonts.NotoMath;
using DemaConsulting.Fonts.NotoSans;
using DemaConsulting.Fonts.NotoSymbols;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     The 26 fonts of the six font packages, as real font data for the tests that damage fonts or compare the readers
///     with an independent reader.
/// </summary>
/// <remarks>
///     The core test project references the font packages only for this purpose: the unit tests of the core library use
///     synthetic fonts and the sample files, and never depend on a package.
/// </remarks>
internal static class BundledFontData
{
    /// <summary>
    ///     The faces of all six font packages, in package order (Liberation, Noto Symbols, Noto Math, Noto Sans, Noto Emoji,
    ///     Montserrat).
    /// </summary>
    public static IReadOnlyList<FontFace> Faces { get; } = new[]
    {
        LiberationFonts.Collection,
        NotoSymbolsFonts.Collection,
        NotoMathFonts.Collection,
        NotoSansFonts.Collection,
        NotoEmojiFonts.Collection,
        MontserratFonts.Collection,
    }.SelectMany(collection => collection.Faces).ToList();

    /// <summary>
    ///     Reads the file name and the bytes of every bundled font.
    /// </summary>
    /// <returns>The name and bytes of each font; each call reads the fonts again, so the caller may damage the arrays.</returns>
    public static IReadOnlyList<(string Name, byte[] Data)> ReadAll()
    {
        return Faces.Select(face => (face.FileName, face.ReadAllBytes())).ToList();
    }
}
