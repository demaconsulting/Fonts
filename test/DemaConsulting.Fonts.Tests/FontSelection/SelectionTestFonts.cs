using System.Reflection;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Synthetic fonts, faces, collections, and chains for the tests of the FontSelection subsystem, so that no unit test
///     depends on a font package or on what is installed on the machine that runs it.
/// </summary>
internal static class SelectionTestFonts
{
    /// <summary>The <c>OS/2</c> <c>fsSelection</c> bit of an italic face.</summary>
    private const int SelectionItalic = 0x01;

    /// <summary>The <c>OS/2</c> <c>fsSelection</c> bit of a bold face.</summary>
    private const int SelectionBold = 0x20;

    /// <summary>The <c>OS/2</c> <c>fsSelection</c> bit of a regular face.</summary>
    private const int SelectionRegular = 0x40;

    /// <summary>The IBM family class of a serif design (oldstyle serifs).</summary>
    private const int ClassSerif = 0x0100;

    /// <summary>The IBM family class of a sans-serif design.</summary>
    private const int ClassSans = 0x0800;

    /// <summary>
    ///     Builds a complete synthetic font file whose character map covers the given code points.
    /// </summary>
    /// <param name="family">The family name.</param>
    /// <param name="bold">Whether the face is bold.</param>
    /// <param name="italic">Whether the face is italic.</param>
    /// <param name="fixedPitch">Whether the face is fixed pitch.</param>
    /// <param name="serif"><see langword="true"/> for a serif design, <see langword="false"/> for sans-serif, <see langword="null"/> when the font does not say.</param>
    /// <param name="fsType">The <c>OS/2</c> embedding permission bits.</param>
    /// <param name="codePoints">The code points that the <c>cmap</c> maps (Basic Multilingual Plane only).</param>
    /// <returns>The font file.</returns>
    public static byte[] Font(
        string family,
        bool bold = false,
        bool italic = false,
        bool fixedPitch = false,
        bool? serif = false,
        int fsType = 0,
        int[]? codePoints = null)
    {
        var subfamily = bold ? "Bold" : "Regular";
        if (italic)
        {
            subfamily = bold ? "Bold Italic" : "Italic";
        }

        var selection = (bold ? SelectionBold : 0) | (italic ? SelectionItalic : 0);
        if (!bold && !italic)
        {
            selection = SelectionRegular;
        }

        var familyClass = 0;
        if (serif == true)
        {
            familyClass = ClassSerif;
        }
        else if (serif == false)
        {
            familyClass = ClassSans;
        }

        var builder = SyntheticFontBuilder.MinimalValid();
        builder.AddTable("name", SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, family),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, subfamily),
        }));
        builder.AddTable("OS/2", SyntheticFontBuilder.Os2(bold ? 700 : 400, selection, fsType, familyClass));
        builder.AddTable("post", SyntheticFontBuilder.Post(fixedPitch ? 1 : 0));
        var mappings = (codePoints ?? Array.Empty<int>()).Select((codePoint, index) => (codePoint, index + 1)).ToList();
        builder.AddTable("cmap", SyntheticFontBuilder.CmapFormat4(3, 1, mappings));
        return builder.Build();
    }

    /// <summary>
    ///     Builds a synthetic face in memory.
    /// </summary>
    /// <param name="family">The family name.</param>
    /// <param name="bold">Whether the face is bold.</param>
    /// <param name="italic">Whether the face is italic.</param>
    /// <param name="fixedPitch">Whether the face is fixed pitch.</param>
    /// <param name="serif">The design: serif, sans-serif, or unknown.</param>
    /// <param name="fsType">The <c>OS/2</c> embedding permission bits.</param>
    /// <param name="name">The file name of the face; it identifies the face in an assertion.</param>
    /// <param name="codePoints">The code points that the face covers.</param>
    /// <returns>The face.</returns>
    public static FontFace Face(
        string family,
        bool bold = false,
        bool italic = false,
        bool fixedPitch = false,
        bool? serif = false,
        int fsType = 0,
        string name = "face.ttf",
        int[]? codePoints = null) =>
        FontFace.FromBytes(Font(family, bold, italic, fixedPitch, serif, fsType, codePoints), name);

    /// <summary>
    ///     Builds a collection over faces; the license and provenance resources do not exist and are never read.
    /// </summary>
    /// <param name="name">The name of the collection.</param>
    /// <param name="faces">The faces.</param>
    /// <returns>The collection.</returns>
    public static FontCollection Collection(string name, params FontFace[] faces) =>
        new(name, faces, typeof(SelectionTestFonts).GetTypeInfo().Assembly, "license.txt", "provenance.md");

    /// <summary>
    ///     Builds the three Liberation families (sans-serif, serif, monospace) in regular, bold, italic, and bold italic,
    ///     each covering the given code points.
    /// </summary>
    /// <param name="codePoints">The code points that every face covers.</param>
    /// <returns>The twelve faces, named like the real files.</returns>
    public static FontCollection Liberation(params int[] codePoints)
    {
        var faces = new List<FontFace>();
        foreach (var (family, serif, fixedPitch, file) in new[]
        {
            ("Liberation Sans", false, false, "LiberationSans"),
            ("Liberation Serif", true, false, "LiberationSerif"),
            ("Liberation Mono", false, true, "LiberationMono"),
        })
        {
            foreach (var (bold, italic, style) in new[]
            {
                (false, false, "Regular"), (true, false, "Bold"), (false, true, "Italic"), (true, true, "BoldItalic"),
            })
            {
                faces.Add(Face(family, bold, italic, fixedPitch, serif, 0, $"{file}-{style}.ttf", codePoints));
            }
        }

        return Collection("Liberation Fonts", faces.ToArray());
    }

    /// <summary>
    ///     Builds a collection of one regular face.
    /// </summary>
    /// <param name="family">The family name.</param>
    /// <param name="serif">The design.</param>
    /// <param name="codePoints">The code points that the face covers.</param>
    /// <returns>The collection.</returns>
    public static FontCollection Single(string family, bool? serif, params int[] codePoints) =>
        Collection(family, Face(family, serif: serif, name: family.Replace(' ', '-') + ".ttf", codePoints: codePoints));

    /// <summary>
    ///     Builds a synthetic version of the standard chain: every standard family, each covering only the code points that
    ///     the real font of that family is the first in the chain to cover among the characters that the tests use.
    /// </summary>
    /// <returns>The collections, in the order of the standard chain.</returns>
    public static IReadOnlyList<FontCollection> StandardCollections() =>
    [
        Liberation('A', 'a', 0x00FC, 0x2211),
        Single("Noto Sans", false, 0x2011, 0x0394),
        Single("Noto Sans Math", null, 0x221D, 0x226B, 0x2713),
        Single("Noto Sans Symbols", false, 0x2160),
        Single("Noto Sans Symbols 2", null, 0x2717, 0x2603),
        Single("Noto Emoji", false, 0x274C, 0x2603),
    ];

    /// <summary>
    ///     Builds the synthetic standard chain.
    /// </summary>
    /// <returns>The chain.</returns>
    public static FontFallbackChain StandardChain() => FontFallbackChain.CreateStandard(StandardCollections());
}
