using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Differential tests of <see cref="FontFace"/>: for every bundled font, the metadata and the character coverage that
///     the face reports are compared with the independent test reader <see cref="TrueTypeReader"/> and with the in-memory
///     readers of the SfntReading subsystem.
/// </summary>
/// <remarks>
///     <para>
///     The test reader shares no code with the library (it was written first, to prove that the fonts of the packages are
///     what they claim to be), so agreement is evidence that the library reads the header tables correctly and not only
///     consistently. Every source of a face is compared: the embedded face (the resource stream path), a face over a copy of
///     the bytes (the memory stream path), and a face over a file (the file stream path); the in-memory path of the readers
///     (<see cref="SfntContainer"/> and <see cref="CmapTable"/> over the byte array) is compared on coverage.
///     </para>
///     <para>
///     Coverage is compared for every code point of the Basic Multilingual Plane and the Supplementary Multilingual Plane
///     (0 to 0x1FFFF), for every 997th code point above that, and for the values that are not Unicode scalar values.
///     </para>
/// </remarks>
public class FontFaceDifferentialTests
{
    /// <summary>
    ///     The step between the code points above the second plane that are compared (a prime, so that the samples do not
    ///     line up with the block boundaries).
    /// </summary>
    private const int UpperPlaneStep = 997;

    /// <summary>
    ///     The most mismatches that are listed in an assertion message.
    /// </summary>
    private const int MaxListedMismatches = 10;

    /// <summary>
    ///     Validates that the metadata and the coverage of every bundled font, read through every source of a face, equal
    ///     what the independent reader reports.
    /// </summary>
    [Fact(Timeout = 180_000)]
    public void FontFace_Differential_BundledFonts_MatchIndependentReader()
    {
        // Arrange: the code points to compare, a directory for the font files, and the list of mismatches
        var codePoints = BuildCodePoints();
        var mismatches = new List<string>();
        var directory = Path.Join(Path.GetTempPath(), "FontFaceDifferential-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (var embedded in BundledFontData.Faces)
            {
                TestContext.Current.CancellationToken.ThrowIfCancellationRequested();
                // Act: read the font with the independent reader, then describe it through the three sources of a face
                var data = embedded.ReadAllBytes();
                var oracle = new TrueTypeReader(data);
                var expectedCoverage = codePoints.Select(oracle.HasGlyph).ToArray();
                var path = Path.Join(directory, embedded.FileName);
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
                    CompareMetadata(embedded, oracle, source, face, mismatches);
                    CompareCoverage(embedded.FileName, source, codePoints, expectedCoverage, face.Covers, mismatches);
                }

                // The in-memory path of the readers: the same coverage from the byte array
                var container = SfntContainer.Parse(data);
                Assert.True(container.TryGetTable("cmap", out var range), embedded.FileName + " has a cmap table");
                var cmap = CmapTable.Parse(data, range.Offset, range.Length);
                CompareCoverage(embedded.FileName, "in-memory", codePoints, expectedCoverage, cmap.Covers, mismatches);
            }
        }
        finally
        {
            Directory.Delete(directory, true);
        }

        // Assert: nothing differs, and there were 26 fonts to compare
        Assert.True(mismatches.Count == 0, Describe(mismatches));
        Assert.Equal(26, BundledFontData.Faces.Count);
    }

    /// <summary>
    ///     Validates that the values that are not Unicode scalar values are never covered, by any bundled font.
    /// </summary>
    [Fact]
    public void FontFace_Differential_BundledFonts_NonScalarValuesAreNeverCovered()
    {
        // Arrange: negative values, the surrogates, and the values above U+10FFFF
        var values = new[] { -1, int.MinValue, 0xD800, 0xDBFF, 0xDC00, 0xDFFF, 0x110000, int.MaxValue };

        // Act: ask every bundled face
        var covered = BundledFontData.Faces
            .SelectMany(face => values.Where(face.Covers).Select(value => face.FileName + " U+" + value.ToString("X")))
            .ToList();

        // Assert
        Assert.True(covered.Count == 0, string.Join(", ", covered));
    }

    /// <summary>
    ///     Compares the metadata of a face with the independent reader.
    /// </summary>
    /// <param name="declared">The embedded face, whose declared style is the reference for the style flags.</param>
    /// <param name="oracle">The independent reader of the same font.</param>
    /// <param name="source">The name of the source of the face, for the message.</param>
    /// <param name="face">The face to check.</param>
    /// <param name="mismatches">Receives a description of each difference.</param>
    private static void CompareMetadata(
        FontFace declared, TrueTypeReader oracle, string source, FontFace face, List<string> mismatches)
    {
        var name = declared.FileName + " (" + source + ")";
        // The library prefers the typographic subfamily (name ID 17) to the legacy one (name ID 2), as Montserrat Light
        // and ExtraBold need: their name ID 2 is "Regular" and name ID 17 is "Light" and "ExtraBold"
        Check(mismatches, name, "SubfamilyName", oracle.GetName(17) ?? oracle.StyleName ?? string.Empty, face.SubfamilyName);
        Check(mismatches, name, "WeightClass", oracle.WeightClass, face.WeightClass);
        Check(mismatches, name, "FsType", oracle.EmbeddingFlags, (int)face.FsType);
        Check(mismatches, name, "IsEmbeddable", (oracle.EmbeddingFlags & 0x0200) == 0 && !((oracle.EmbeddingFlags & 0x0002) != 0 && (oracle.EmbeddingFlags & 0x000C) == 0), face.IsEmbeddable);
        Check(mismatches, name, "IsFixedPitch", oracle.IsFixedPitch, face.IsFixedPitch);
        Check(mismatches, name, "IsBold", declared.IsBold, face.IsBold);
        Check(mismatches, name, "IsItalic", declared.IsItalic, face.IsItalic);
        Check(mismatches, name, "Family", declared.Family, face.Family);
        Check(mismatches, name, "FaceIndex", 0, face.FaceIndex);
    }

    /// <summary>
    ///     Compares a coverage function with the expected coverage.
    /// </summary>
    /// <param name="fontName">The font file name, for the message.</param>
    /// <param name="source">The name of the source, for the message.</param>
    /// <param name="codePoints">The code points that were compared.</param>
    /// <param name="expected">The expected coverage of each code point.</param>
    /// <param name="covers">The coverage function to check.</param>
    /// <param name="mismatches">Receives a description of the differences (the first one per font and source).</param>
    private static void CompareCoverage(
        string fontName,
        string source,
        IReadOnlyList<int> codePoints,
        bool[] expected,
        Func<int, bool> covers,
        List<string> mismatches)
    {
        var differing = 0;
        var first = -1;
        for (var index = 0; index < codePoints.Count; index++)
        {
            if (covers(codePoints[index]) != expected[index])
            {
                differing++;
                if (first < 0)
                {
                    first = codePoints[index];
                }
            }
        }

        if (differing > 0)
        {
            mismatches.Add($"{fontName} ({source}): coverage differs for {differing} code point(s), first U+{first:X}");
        }
    }

    /// <summary>
    ///     Records a difference between an expected and an actual value.
    /// </summary>
    /// <typeparam name="T">The type of the values.</typeparam>
    /// <param name="mismatches">Receives the description.</param>
    /// <param name="name">The font and source, for the message.</param>
    /// <param name="property">The property, for the message.</param>
    /// <param name="expected">The expected value.</param>
    /// <param name="actual">The actual value.</param>
    private static void Check<T>(List<string> mismatches, string name, string property, T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            mismatches.Add($"{name}: {property} expected '{expected}' but was '{actual}'");
        }
    }

    /// <summary>
    ///     Builds the code points that are compared.
    /// </summary>
    /// <returns>Every code point from 0 to 0x1FFFF, then every 997th one up to U+10FFFF.</returns>
    private static IReadOnlyList<int> BuildCodePoints()
    {
        var codePoints = new List<int>(Enumerable.Range(0, 0x20000));
        for (var codePoint = 0x20000; codePoint <= 0x10FFFF; codePoint += UpperPlaneStep)
        {
            codePoints.Add(codePoint);
        }

        return codePoints;
    }

    /// <summary>
    ///     Formats the mismatches of a test for an assertion message.
    /// </summary>
    /// <param name="mismatches">The mismatches.</param>
    /// <returns>The message.</returns>
    private static string Describe(IReadOnlyList<string> mismatches) =>
        mismatches.Count == 0
            ? "no mismatches"
            : $"{mismatches.Count} mismatch(es); first: " + string.Join(Environment.NewLine, mismatches.Take(MaxListedMismatches));
}
