using System.Text;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Fuzz.Seeds;

/// <summary>
///     Regenerates the starting seeds of the fuzz corpora from the font files of the repository and from synthetic fonts.
/// </summary>
/// <remarks>
///     <para>
///         Seeds are the files of <c>fuzz/corpus/{target}/{name}.seed</c>. The seeds named <c>regression-*</c> (the
///         minimized inputs of fixed findings) and any other file are never touched. Nothing is downloaded and nothing is
///         random: every damaged variant comes from a fixed pseudo-random sequence, so that regenerating the seeds changes
///         no file.
///     </para>
///     <para>
///         The 26 bundled fonts are too big to commit and too slow to fuzz (a million bytes, mostly outlines that the
///         library never reads), so each one is <em>stripped</em>: the tables that the library reads (<c>head</c>,
///         <c>maxp</c>, <c>hhea</c>, <c>name</c>, <c>OS/2</c>, <c>post</c>, <c>cmap</c>) are kept byte for byte, and the
///         outline and metrics tables (<c>hmtx</c>, <c>loca</c>, <c>glyf</c>) are replaced by four-byte stubs so that the
///         font still passes the header checks. A stripped font is a real font as far as the library can tell, and is
///         accepted by it; the generator checks that, so a seed that silently stopped being valid cannot be committed.
///     </para>
/// </remarks>
internal static class SeedGenerator
{
    /// <summary>The tables that a stripped font keeps byte for byte.</summary>
    private static readonly string[] KeptTables = ["head", "maxp", "hhea", "name", "OS/2", "post", "cmap"];

    /// <summary>The tables that a stripped font keeps as a four-byte stub (the header checks need them to exist).</summary>
    private static readonly string[] StubTables = ["hmtx", "loca", "glyf"];

    /// <summary>The stripped fonts that are also damaged: truncated and with flipped bytes. A few, of different designs.</summary>
    private static readonly string[] DamagedFonts =
        ["LiberationSans-Regular", "LiberationMono-BoldItalic", "NotoSansMath-Regular", "NotoEmoji-Regular"];

    /// <summary>The selectors that the <c>collection</c> target reads (the low three bits are the face index).</summary>
    private static readonly byte[] CollectionSelectors = [0, 1, 2, 5, 7];

    /// <summary>The CSS font-family lists that start the <c>families</c> corpus: ordinary lists, quotes, escapes, and breakage.</summary>
    private static readonly (string Name, string Text)[] FamilyLists =
    [
        ("plain", "Helvetica Neue, Arial, sans-serif"),
        ("quoted", "\"Helvetica Neue\", 'Times New Roman', serif"),
        ("generic-keywords", "system-ui, ui-sans-serif, ui-serif, ui-monospace, cursive, fantasy, monospace"),
        ("aliases", "Segoe UI, Georgia, Consolas, Liberation Sans, Liberation Serif, Liberation Mono"),
        ("single-name", "serif"),
        ("empty-names", ",,a,,b,, ,"),
        ("quoted-comma", "'A, B', \"C, D\", E"),
        ("escaped-quote", "\"Say \\\"hi\\\"\", 'It\\'s', serif"),
        ("escaped-comma", "Acme\\, Sans, serif"),
        ("hex-escape", "\\41 cme, \"\\000041cme\", \\e9, \\110000, \\0, \\D800"),
        ("hex-escape-newline", "\"\\41\r\ncme\", \"\\41\tcme\", \"\\41\u00A0cme\""),
        ("line-continuation", "\"Foo\\\nBar\", 'A\\\r\nB', \"C\\\fD\""),
        ("invalid-continuation", "Foo\\\nBar, serif"),
        ("trailing-backslash", "abc\\"),
        ("unterminated-quote", "\"Helvetica, Arial, serif"),
        ("only-quotes", "\"\" '' \"'\" '\"'"),
        ("white-space", " \t\r\n\f "),
        ("nul-and-controls", "a\0b, \u0001\u0002, \u007F"),
        ("non-ascii", "Noto Sans \u4E2D\u6587, \u00C9cole, \uD83D\uDE00 Emoji"),
        ("lone-surrogate", "a\uD800b, \uDC00, \uD83D"),
        ("long-list", string.Join(", ", Enumerable.Range(0, 64).Select(index => "Family" + index))),
        ("deep-escapes", string.Concat(Enumerable.Repeat("\\\\\\\"\\'\\,", 32))),
    ];

    /// <summary>
    ///     Writes the seeds.
    /// </summary>
    /// <param name="repositoryRoot">The root folder of the repository, which holds the font files.</param>
    /// <param name="corpusRoot">The folder that holds the corpus folder of each target.</param>
    /// <returns>The number of seed files written.</returns>
    internal static int Generate(string repositoryRoot, string corpusRoot)
    {
        var stripped = ReadStrippedFonts(repositoryRoot);
        var synthetic = SyntheticFonts();
        var damaged = DamagedVariants(stripped);
        var collections = Collections(stripped, synthetic);

        var count = 0;

        // face: every font, the damaged variants, and the first face of the collections
        foreach (var (name, data) in stripped.Concat(synthetic).Concat(damaged).Concat(collections))
        {
            count += Write(corpusRoot, "face", name, data);
        }

        // file: the same readers over a file stream; the whole fonts and the collections, and a damaged variant of each
        // kind (the fuzzer mutates the rest)
        foreach (var (name, data) in stripped.Concat(synthetic).Concat(collections).Concat(damaged.Where(IsHeaderDamage)))
        {
            count += Write(corpusRoot, "file", name, data);
        }

        // collection: a selector byte, then the font file; the collections with each selector, the single fonts with
        // selector 0 and one beyond the face count
        foreach (var (name, data) in collections)
        {
            foreach (var selector in CollectionSelectors)
            {
                count += Write(corpusRoot, "collection", $"{name}-index{selector}", Prefix(selector, data));
            }
        }

        foreach (var (name, data) in stripped.Where((_, index) => index % 4 == 0).Concat(synthetic.Take(4)).Concat(damaged.Where(IsHeaderDamage)))
        {
            count += Write(corpusRoot, "collection", $"{name}-index0", Prefix(0, data));
            count += Write(corpusRoot, "collection", $"{name}-index1", Prefix(1, data));
        }

        // families: CSS font-family lists, as UTF-8 text and a few as UTF-16 (little endian)
        foreach (var (name, text) in FamilyLists)
        {
            count += Write(corpusRoot, "families", name, Encoding.UTF8.GetBytes(text));
        }

        foreach (var (name, text) in FamilyLists.Take(6))
        {
            count += Write(corpusRoot, "families", $"{name}-utf16", Encoding.Unicode.GetBytes(text));
        }

        return count;
    }

    /// <summary>
    ///     Reads the bundled fonts and strips them.
    /// </summary>
    /// <param name="repositoryRoot">The root folder of the repository.</param>
    /// <returns>The name (the file name without extension) and the bytes of each stripped font, in name order.</returns>
    /// <exception cref="InvalidDataException">Thrown when a font cannot be stripped into a font that the library accepts.</exception>
    private static List<(string Name, byte[] Data)> ReadStrippedFonts(string repositoryRoot)
    {
        var result = new List<(string Name, byte[] Data)>();
        var files = Directory.EnumerateFiles(Path.Join(repositoryRoot, "src"), "*.ttf", SearchOption.AllDirectories)
            .Where(path => path.Contains("thirdparty", StringComparison.Ordinal))
            .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal);
        foreach (var file in files)
        {
            var name = Path.GetFileNameWithoutExtension(file);
            var strippedFont = Strip(File.ReadAllBytes(file));
            Require(name, strippedFont);
            result.Add((name, strippedFont));
        }

        if (result.Count == 0)
        {
            throw new InvalidDataException("No bundled font was found under src; run the command from the repository root.");
        }

        return result;
    }

    /// <summary>
    ///     Strips a font file to the tables that the library reads.
    /// </summary>
    /// <param name="font">The complete font file.</param>
    /// <returns>The stripped font.</returns>
    private static byte[] Strip(byte[] font)
    {
        var builder = new SyntheticFontBuilder().WithSfntVersion(ReadUInt32(font, 0));
        var tableCount = ReadUInt16(font, 4);
        for (var index = 0; index < tableCount; index++)
        {
            var entry = 12 + (index * 16);
            var tag = Encoding.ASCII.GetString(font, entry, 4);
            var offset = (int)ReadUInt32(font, entry + 8);
            var length = (int)ReadUInt32(font, entry + 12);
            if (KeptTables.Contains(tag, StringComparer.Ordinal))
            {
                builder.AddTable(tag, font.AsSpan(offset, length).ToArray());
            }
            else if (StubTables.Contains(tag, StringComparer.Ordinal))
            {
                builder.AddTable(tag, new byte[4]);
            }
        }

        return builder.Build();
    }

    /// <summary>
    ///     Checks that the library accepts a seed that is meant to be a valid font.
    /// </summary>
    /// <param name="name">The name of the seed, for the message.</param>
    /// <param name="data">The font file.</param>
    /// <exception cref="InvalidDataException">Thrown when the library rejects the font.</exception>
    private static void Require(string name, byte[] data)
    {
        try
        {
            _ = FontFace.FromBytes(data, name + ".ttf");
        }
        catch (InvalidDataException exception)
        {
            throw new InvalidDataException($"The seed '{name}' is not accepted by the library: {exception.Message}", exception);
        }
    }

    /// <summary>
    ///     Makes the synthetic fonts: the shapes of valid fonts that the bundled fonts do not have.
    /// </summary>
    /// <returns>The name and the bytes of each font.</returns>
    private static List<(string Name, byte[] Data)> SyntheticFonts()
    {
        var ascii = Enumerable.Range(0x20, 95).ToList();
        var result = new List<(string Name, byte[] Data)>
        {
            ("synthetic-latin", SyntheticFontBuilder.BuildFace(codePoints: ascii)),
            ("synthetic-serif-bold-italic", SyntheticFontBuilder.BuildFace("Synthetic Serif", "Bold Italic", 700, 0x21, false, ascii)),
            ("synthetic-mono", SyntheticFontBuilder.BuildFace("Synthetic Mono", "Regular", 400, 0, true, ascii)),
            ("synthetic-no-name", SyntheticFontBuilder.BuildFace(null, codePoints: ascii)),
            ("synthetic-no-os2", SyntheticFontBuilder.BuildFace(weightClass: null, codePoints: ascii)),
            ("synthetic-no-cmap", SyntheticFontBuilder.BuildFace()),
            ("synthetic-sparse", SyntheticFontBuilder.BuildFace(codePoints: [0x41, 0x100, 0x3A9, 0x20AC, 0xFFFD])),
            ("synthetic-otto-cff", WithTables(SyntheticFontBuilder.MinimalValid(0, true), ascii, "Synthetic CFF")),
            ("synthetic-mac-style-bold", WithTables(SyntheticFontBuilder.MinimalValid(3), ascii, "Synthetic Mac Style")),
            ("synthetic-true-version", WithTables(SyntheticFontBuilder.MinimalValid().WithSfntVersion(SyntheticFontBuilder.MacTrueVersion), ascii, "Synthetic True")),
        };

        result.Add(("synthetic-cmap-format12", Format12Font()));
        result.Add(("synthetic-cmap-symbol", SymbolFont()));
        result.Add(("synthetic-cmap-mac", MacFont(ascii)));
        result.Add(("synthetic-names-many", ManyNamesFont(ascii)));
        foreach (var size in new[] { 68, 78, 86, 96, 100 })
        {
            result.Add(($"synthetic-os2-{size}", Os2SizedFont(ascii, size)));
        }

        var latin = result[0].Data;
        result.Add(("synthetic-empty", []));
        result.Add(("synthetic-zero-12", new byte[12]));
        result.Add(("synthetic-otto-only", Encoding.ASCII.GetBytes("OTTO")));
        result.Add(("synthetic-ttcf-only", Encoding.ASCII.GetBytes("ttcf")));
        result.Add(("synthetic-latin-truncated-directory", latin.AsSpan(0, 40).ToArray()));
        result.Add(("synthetic-latin-huge-table-count", Patch(latin, 4, 0xFF, 0xFF)));
        result.Add(("synthetic-latin-table-offset-beyond", Patch(latin, 12 + 8, 0x7F, 0xFF, 0xFF, 0xFF)));
        result.Add(("synthetic-latin-cmap-truncated", TruncateTable(latin, "cmap", 18)));
        result.Add(("synthetic-latin-name-truncated", TruncateTable(latin, "name", 20)));
        result.Add(("synthetic-latin-os2-truncated", TruncateTable(latin, "OS/2", 30)));
        return result;
    }

    /// <summary>
    ///     Adds the descriptive tables to a minimal font.
    /// </summary>
    /// <param name="builder">The builder of a minimal font.</param>
    /// <param name="codePoints">The code points that the character map covers.</param>
    /// <param name="family">The family name.</param>
    /// <returns>The font file.</returns>
    private static byte[] WithTables(SyntheticFontBuilder builder, List<int> codePoints, string family)
    {
        builder.AddTable("name", SyntheticFontBuilder.Name([new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, family), new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, "Regular")]));
        builder.AddTable("OS/2", SyntheticFontBuilder.Os2(400, 0x40));
        builder.AddTable("post", SyntheticFontBuilder.Post(0));
        builder.AddTable("cmap", SyntheticFontBuilder.CmapFormat4(3, 1, Mappings(codePoints)));
        return builder.Build();
    }

    /// <summary>
    ///     Makes a font with a format 12 character map that covers supplementary planes.
    /// </summary>
    /// <returns>The font file.</returns>
    private static byte[] Format12Font()
    {
        var builder = SyntheticFontBuilder.MinimalValid();
        builder.AddTable("name", SyntheticFontBuilder.Name([new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Synthetic Plane"), new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, "Regular")]));
        builder.AddTable("OS/2", SyntheticFontBuilder.Os2(400, 0x40));
        builder.AddTable("post", SyntheticFontBuilder.Post(0));
        builder.AddTable("cmap", SyntheticFontBuilder.CmapFormat12(3, 10, [(0x20u, 0x7Eu, 1u), (0x1D400u, 0x1D7FFu, 100u), (0x1F300u, 0x1F64Fu, 1200u), (0x10FFF0u, 0x10FFFFu, 2000u)]));
        return builder.Build();
    }

    /// <summary>
    ///     Makes a font with a symbol character map (platform 3, encoding 0), which maps at U+F000 and above.
    /// </summary>
    /// <returns>The font file.</returns>
    private static byte[] SymbolFont()
    {
        var builder = SyntheticFontBuilder.MinimalValid();
        builder.AddTable("name", SyntheticFontBuilder.Name([new SyntheticFontBuilder.NameRecord(3, 0, 0x0409, 1, "Synthetic Symbol"), new SyntheticFontBuilder.NameRecord(3, 0, 0x0409, 2, "Regular")]));
        builder.AddTable("OS/2", SyntheticFontBuilder.Os2(400, 0x40));
        builder.AddTable("post", SyntheticFontBuilder.Post(0));
        builder.AddTable("cmap", SyntheticFontBuilder.CmapFormat4(3, 0, Mappings(Enumerable.Range(0xF020, 95).ToList())));
        return builder.Build();
    }

    /// <summary>
    ///     Makes a font that has Macintosh records only: a Macintosh character map and Macintosh names.
    /// </summary>
    /// <param name="codePoints">The code points that the character map covers.</param>
    /// <returns>The font file.</returns>
    private static byte[] MacFont(List<int> codePoints)
    {
        var builder = SyntheticFontBuilder.MinimalValid();
        builder.AddTable("name", SyntheticFontBuilder.Name([new SyntheticFontBuilder.NameRecord(1, 0, 0, 1, "Synthetic Mac"), new SyntheticFontBuilder.NameRecord(1, 0, 0, 2, "Bold")]));
        builder.AddTable("OS/2", SyntheticFontBuilder.Os2(700, 0x20));
        builder.AddTable("post", SyntheticFontBuilder.Post(0));
        builder.AddTable("cmap", SyntheticFontBuilder.CmapFormat4(1, 0, Mappings(codePoints)));
        return builder.Build();
    }

    /// <summary>
    ///     Makes a font whose <c>name</c> table has records of every platform and the typographic family and subfamily.
    /// </summary>
    /// <param name="codePoints">The code points that the character map covers.</param>
    /// <returns>The font file.</returns>
    private static byte[] ManyNamesFont(List<int> codePoints)
    {
        var builder = SyntheticFontBuilder.MinimalValid();
        builder.AddTable("name", SyntheticFontBuilder.Name(
        [
            new SyntheticFontBuilder.NameRecord(0, 3, 0, 1, "Unicode Family"),
            new SyntheticFontBuilder.NameRecord(1, 0, 0, 1, "Mac Family"),
            new SyntheticFontBuilder.NameRecord(1, 0, 0, 2, "Bold"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Windows Family"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, "Regular"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 4, "Windows Family Regular"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 6, "WindowsFamily-Regular"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 16, "Typographic Family"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 17, "Display"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0407, 1, "German Family"),
            new SyntheticFontBuilder.NameRecord(3, 10, 0x0409, 1, "Astral \U0001F600 Family"),
        ]));
        builder.AddTable("OS/2", SyntheticFontBuilder.Os2(300, 0x40, 0x0008, 0x0100, new byte[] { 2, 2, 5, 0, 0, 0, 0, 0, 0, 0 }));
        builder.AddTable("post", SyntheticFontBuilder.Post(0, -12.5));
        builder.AddTable("cmap", SyntheticFontBuilder.CmapFormat4(3, 1, Mappings(codePoints)));
        return builder.Build();
    }

    /// <summary>
    ///     Makes a font whose <c>OS/2</c> table has a given size (the size depends on the table version).
    /// </summary>
    /// <param name="codePoints">The code points that the character map covers.</param>
    /// <param name="size">The size of the table in bytes.</param>
    /// <returns>The font file.</returns>
    private static byte[] Os2SizedFont(List<int> codePoints, int size)
    {
        var version = size switch { < 78 => 0, < 86 => 0, < 96 => 1, < 100 => 4, _ => 5 };
        var os2 = new byte[size];
        Array.Copy(SyntheticFontBuilder.Os2(500, 0x40, 0x0004, 0x0201, new byte[] { 2, 11, 6, 3, 3, 4, 3, 2, 2, 4 }), os2, Math.Min(size, 78));
        os2[0] = 0;
        os2[1] = (byte)version;

        var builder = SyntheticFontBuilder.MinimalValid();
        builder.AddTable("name", SyntheticFontBuilder.Name([new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Synthetic OS2"), new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, "Regular")]));
        builder.AddTable("OS/2", os2);
        builder.AddTable("post", SyntheticFontBuilder.Post(0));
        builder.AddTable("cmap", SyntheticFontBuilder.CmapFormat4(3, 1, Mappings(codePoints)));
        return builder.Build();
    }

    /// <summary>
    ///     Maps code points to consecutive glyphs, starting at glyph 1.
    /// </summary>
    /// <param name="codePoints">The code points.</param>
    /// <returns>The mappings.</returns>
    private static List<(int Codepoint, int GlyphId)> Mappings(List<int> codePoints)
    {
        return codePoints.Select((codePoint, index) => (codePoint, index + 1)).ToList();
    }

    /// <summary>
    ///     Makes the damaged variants of a few stripped fonts: truncated at interesting places and with changed bytes.
    /// </summary>
    /// <param name="stripped">The stripped fonts.</param>
    /// <returns>The name and the bytes of each variant. A name that contains <c>-header-</c> damages the headers only.</returns>
    private static List<(string Name, byte[] Data)> DamagedVariants(List<(string Name, byte[] Data)> stripped)
    {
        var result = new List<(string Name, byte[] Data)>();
        var random = new Sequence(20260101);
        foreach (var (name, data) in stripped.Where(font => DamagedFonts.Contains(font.Name, StringComparer.Ordinal)))
        {
            var directoryEnd = 12 + (ReadUInt16(data, 4) * 16);
            result.Add(($"{name}-header-truncated-12", data.AsSpan(0, 12).ToArray()));
            result.Add(($"{name}-header-truncated-directory", data.AsSpan(0, directoryEnd - 5).ToArray()));
            result.Add(($"{name}-truncated-half", data.AsSpan(0, data.Length / 2).ToArray()));
            result.Add(($"{name}-truncated-last-byte", data.AsSpan(0, data.Length - 1).ToArray()));

            // Changed bytes: in the headers, in the directory, and anywhere
            result.Add(($"{name}-header-flipped-directory", Flip(data, random, 6, 0, directoryEnd)));
            result.Add(($"{name}-flipped-anywhere-1", Flip(data, random, 8, 0, data.Length)));
            result.Add(($"{name}-flipped-anywhere-2", Flip(data, random, 8, 0, data.Length)));
        }

        return result;
    }

    /// <summary>
    ///     Makes the collections: synthetic ones, one of stripped fonts, and damaged ones.
    /// </summary>
    /// <param name="stripped">The stripped fonts.</param>
    /// <param name="synthetic">The synthetic fonts.</param>
    /// <returns>The name and the bytes of each collection.</returns>
    private static List<(string Name, byte[] Data)> Collections(List<(string Name, byte[] Data)> stripped, List<(string Name, byte[] Data)> synthetic)
    {
        byte[] Synthetic(string name) => synthetic.First(font => font.Name == name).Data;
        var latin = Synthetic("synthetic-latin");
        var mono = Synthetic("synthetic-mono");
        var serif = Synthetic("synthetic-serif-bold-italic");

        var two = SyntheticFontBuilder.Ttc([latin, mono]);
        var three = SyntheticFontBuilder.Ttc([latin, mono, serif]);
        var real = SyntheticFontBuilder.Ttc(stripped.Take(3).Select(font => font.Data).ToList());

        var random = new Sequence(20260102);
        var members = new List<byte[]> { latin, mono, serif, latin };
        var damagedMember = SyntheticFontBuilder.Ttc(members);
        var secondStart = (int)ReadUInt32(damagedMember, 16);
        damagedMember[secondStart + 4] = 0xFF; // the second member declares 65,000 tables

        var hugeCount = Patch(two, 8, 0x00, 0x00, 0xFF, 0xFF); // 65,535 faces declared, two present
        var zeroCount = Patch(two, 8, 0, 0, 0, 0);
        var offsetBeyond = Patch(three, 16, 0x7F, 0xFF, 0xFF, 0xF0);
        var versionTwo = Patch(two, 4, 0x00, 0x02, 0x00, 0x00);

        return
        [
            ("ttc-synthetic-2", two),
            ("ttc-synthetic-3", three),
            ("ttc-stripped-3", real),
            ("ttc-damaged-member", damagedMember),
            ("ttc-flipped", Flip(three, random, 6, 0, 40)),
            ("ttc-truncated", two.AsSpan(0, two.Length - 100).ToArray()),
            ("ttc-header-only", two.AsSpan(0, 12).ToArray()),
            ("ttc-huge-count", hugeCount),
            ("ttc-zero-count", zeroCount),
            ("ttc-offset-beyond", offsetBeyond),
            ("ttc-version-2", versionTwo),
        ];
    }

    /// <summary>
    ///     Determines whether a damaged variant damages the headers only (and not the middle of the data).
    /// </summary>
    /// <param name="variant">The name and the bytes of the variant.</param>
    /// <returns>True for a variant whose name contains <c>-header-</c>.</returns>
    private static bool IsHeaderDamage((string Name, byte[] Data) variant)
    {
        return variant.Name.Contains("-header-", StringComparison.Ordinal);
    }

    /// <summary>
    ///     Makes a copy of the data with some bytes changed by a pseudo-random sequence.
    /// </summary>
    /// <param name="data">The data.</param>
    /// <param name="random">The pseudo-random sequence.</param>
    /// <param name="count">The number of bytes to change.</param>
    /// <param name="start">The first index that may change.</param>
    /// <param name="end">The index after the last that may change.</param>
    /// <returns>The changed copy.</returns>
    private static byte[] Flip(byte[] data, Sequence random, int count, int start, int end)
    {
        var copy = (byte[])data.Clone();
        for (var index = 0; index < count; index++)
        {
            copy[random.Next(start, Math.Min(end, copy.Length))] ^= (byte)(1 << random.Next(0, 8));
        }

        return copy;
    }

    /// <summary>
    ///     Makes a copy of the data with some bytes overwritten.
    /// </summary>
    /// <param name="data">The data.</param>
    /// <param name="index">The index of the first byte.</param>
    /// <param name="values">The new bytes.</param>
    /// <returns>The changed copy.</returns>
    private static byte[] Patch(byte[] data, int index, params byte[] values)
    {
        var copy = (byte[])data.Clone();
        values.CopyTo(copy, index);
        return copy;
    }

    /// <summary>
    ///     Cuts a table of a font short, keeping the table directory.
    /// </summary>
    /// <param name="font">The font.</param>
    /// <param name="tag">The tag of the table.</param>
    /// <param name="length">The new length of the table, written to its directory entry.</param>
    /// <returns>The changed copy.</returns>
    private static byte[] TruncateTable(byte[] font, string tag, int length)
    {
        var copy = (byte[])font.Clone();
        var tableCount = ReadUInt16(copy, 4);
        for (var index = 0; index < tableCount; index++)
        {
            var entry = 12 + (index * 16);
            if (Encoding.ASCII.GetString(copy, entry, 4) == tag)
            {
                copy[entry + 12] = (byte)(length >> 24);
                copy[entry + 13] = (byte)(length >> 16);
                copy[entry + 14] = (byte)(length >> 8);
                copy[entry + 15] = (byte)length;
            }
        }

        return copy;
    }

    /// <summary>
    ///     Puts a selector byte in front of font data.
    /// </summary>
    /// <param name="selector">The selector.</param>
    /// <param name="data">The font data.</param>
    /// <returns>The input of the <c>collection</c> target.</returns>
    private static byte[] Prefix(byte selector, byte[] data)
    {
        var result = new byte[data.Length + 1];
        result[0] = selector;
        data.CopyTo(result, 1);
        return result;
    }

    /// <summary>
    ///     Reads a big-endian 16-bit integer.
    /// </summary>
    /// <param name="data">The data.</param>
    /// <param name="index">The index of the first byte.</param>
    /// <returns>The value.</returns>
    private static int ReadUInt16(byte[] data, int index) => (data[index] << 8) | data[index + 1];

    /// <summary>
    ///     Reads a big-endian 32-bit integer.
    /// </summary>
    /// <param name="data">The data.</param>
    /// <param name="index">The index of the first byte.</param>
    /// <returns>The value.</returns>
    private static uint ReadUInt32(byte[] data, int index)
    {
        return ((uint)data[index] << 24) | ((uint)data[index + 1] << 16) | ((uint)data[index + 2] << 8) | data[index + 3];
    }

    /// <summary>
    ///     Writes one seed file.
    /// </summary>
    /// <param name="corpusRoot">The folder that holds the corpus folder of each target.</param>
    /// <param name="target">The name of the target.</param>
    /// <param name="name">
    ///     The name of the seed, without the extension. The file name is always lower case, so that regenerating
    ///     on a case-sensitive file system rewrites the committed seeds and does not add duplicates.
    /// </param>
    /// <param name="bytes">The content of the seed.</param>
    /// <returns>1.</returns>
    private static int Write(string corpusRoot, string target, string name, byte[] bytes)
    {
        var folder = Path.Join(corpusRoot, target);
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Join(folder, name.ToLowerInvariant() + ".seed"), bytes);
        return 1;
    }
}
