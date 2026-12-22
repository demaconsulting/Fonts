using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Differential tests of <see cref="FontFace.IsSerif"/>: the serif design that a face reports is compared with the
///     independent test reader <see cref="TrueTypeReader"/>, which decodes the <c>OS/2</c> family class and PANOSE bytes
///     itself, for every bundled font through every source of a face, and for synthetic fonts that cover each decision of
///     the rule (the cases where the two decisions of the table disagree, and the cases where the table says nothing).
/// </summary>
public class FontFaceSerifDifferentialTests
{
    /// <summary>
    ///     Validates that the serif design of every bundled font, read through the embedded, byte, and file sources of a
    ///     face, equals what the independent reader decodes, and that the comparison is not vacuous.
    /// </summary>
    [Fact]
    public void FontFace_Differential_BundledFonts_IsSerifMatchesIndependentReader()
    {
        // Arrange: a directory for the font files
        var directory = Path.Combine(Path.GetTempPath(), "FontFaceSerifDifferential-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var mismatches = new List<string>();
        var expectedValues = new List<bool?>();
        try
        {
            foreach (var embedded in BundledFontData.Faces)
            {
                // Act: decode the serif design independently, then read it through the three sources of a face
                var data = embedded.ReadAllBytes();
                var expected = new TrueTypeReader(data).IsSerif;
                expectedValues.Add(expected);
                var path = Path.Combine(directory, embedded.FileName);
                File.WriteAllBytes(path, data);
                var faces = new[]
                {
                    ("embedded", embedded),
                    ("bytes", FontFace.FromBytes(data, embedded.FileName)),
                    ("file", FontFace.FromFile(path)),
                };

                // Assert (collected): every source agrees with the independent reader
                foreach (var (source, face) in faces)
                {
                    if (face.IsSerif != expected)
                    {
                        mismatches.Add($"{embedded.FileName} ({source}): IsSerif expected '{Show(expected)}' but was '{Show(face.IsSerif)}'");
                    }
                }
            }
        }
        finally
        {
            Directory.Delete(directory, true);
        }

        // Assert: nothing differs, and the bundled fonts include both a serif and a sans serif design
        Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches));
        Assert.Contains(true, expectedValues);
        Assert.Contains(false, expectedValues);
    }

    /// <summary>
    ///     Validates that the library and the independent reader agree on synthetic fonts that exercise every decision of
    ///     the serif rule, and that both give the value that the OpenType specification gives.
    /// </summary>
    /// <param name="familyClass">The <c>sFamilyClass</c> value (the class in the high byte).</param>
    /// <param name="panoseFamilyType">The PANOSE <c>bFamilyType</c> byte.</param>
    /// <param name="panoseSerifStyle">The PANOSE <c>bSerifStyle</c> byte.</param>
    /// <param name="expected">The serif design that the table states, or <see langword="null"/> for none.</param>
    [Theory]
    [InlineData(0x0100, 0, 0, true)] // oldstyle serifs
    [InlineData(0x0200, 0, 0, true)] // transitional serifs
    [InlineData(0x0300, 0, 0, true)] // modern serifs
    [InlineData(0x0400, 0, 0, true)] // clarendon serifs
    [InlineData(0x0500, 0, 0, true)] // slab serifs
    [InlineData(0x0701, 0, 0, true)] // freeform serifs (with a subclass)
    [InlineData(0x0800, 0, 0, false)] // sans serif
    [InlineData(0x0801, 2, 2, false)] // the family class decides over a disagreeing PANOSE serif style
    [InlineData(0x0100, 2, 11, true)] // the family class decides over a disagreeing PANOSE sans style
    [InlineData(0x0000, 2, 2, true)] // no class: PANOSE cove serifs
    [InlineData(0x0000, 2, 10, true)] // no class: PANOSE triangle serifs
    [InlineData(0x0000, 2, 11, false)] // no class: PANOSE normal sans
    [InlineData(0x0000, 2, 15, false)] // no class: PANOSE rounded sans
    [InlineData(0x0900, 2, 6, true)] // decorative says nothing, PANOSE square serifs
    [InlineData(0x0A00, 2, 13, false)] // scripts say nothing, PANOSE perpendicular sans
    [InlineData(0x0C00, 0, 0, null)] // symbolic says nothing and PANOSE says nothing
    [InlineData(0x0000, 0, 0, null)] // nothing at all
    [InlineData(0x0000, 2, 0, null)] // PANOSE any serif style
    [InlineData(0x0000, 2, 1, null)] // PANOSE no fit
    [InlineData(0x0000, 2, 16, null)] // PANOSE value beyond the defined styles
    [InlineData(0x0000, 3, 2, null)] // PANOSE family type is not Latin text
    [InlineData(0x0F00, 0, 0, null)] // reserved class
    public void FontFace_Differential_SyntheticFonts_IsSerifMatchesIndependentReader(
        int familyClass, int panoseFamilyType, int panoseSerifStyle, bool? expected)
    {
        // Arrange: a font whose OS/2 table has the given family class and PANOSE bytes
        var panose = new byte[10];
        panose[0] = (byte)panoseFamilyType;
        panose[1] = (byte)panoseSerifStyle;
        var data = SyntheticFontBuilder.MinimalValid()
            .AddTable("OS/2", SyntheticFontBuilder.Os2(400, 0, 0, familyClass, panose))
            .Build();

        // Act: decode it independently and through the library
        var independent = new TrueTypeReader(data).IsSerif;
        var face = FontFace.FromBytes(data, "synthetic.ttf");

        // Assert: both give the value of the specification
        Assert.Equal(expected, independent);
        Assert.Equal(expected, face.IsSerif);
    }

    /// <summary>
    ///     Validates that a font without an <c>OS/2</c> table says nothing about serifs, for both readers.
    /// </summary>
    [Fact]
    public void FontFace_Differential_SyntheticFontWithoutOs2_IsSerifIsUnknown()
    {
        // Arrange: a font with no OS/2 table
        var data = SyntheticFontBuilder.MinimalValid().Build();

        // Act: decode it independently and through the library
        var independent = new TrueTypeReader(data).IsSerif;
        var face = FontFace.FromBytes(data, "synthetic.ttf");

        // Assert: neither knows
        Assert.Null(independent);
        Assert.Null(face.IsSerif);
    }

    /// <summary>
    ///     Formats an optional flag for a message.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    private static string Show(bool? value) => value?.ToString() ?? "unknown";
}
