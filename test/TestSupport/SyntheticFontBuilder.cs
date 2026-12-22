using System.Text;

namespace DemaConsulting.Fonts.TestSupport;

/// <summary>
///     Hand-rolled builder for synthetic SFNT (TrueType and OpenType) font files, and for the individual tables that
///     they are made of, so that the font readers are tested without a third-party font fixture and therefore without a
///     font license to consider.
/// </summary>
/// <remarks>
///     <para>
///     The builder is shared test support: the source file is linked into every test project of the repository (see
///     <c>test/TestSupport</c>), and it uses nothing but the base class library. It writes only what the readers of the
///     library look at: the offset table and table directory, <c>head</c>, <c>maxp</c>, <c>hhea</c>, <c>hmtx</c>,
///     <c>loca</c>, <c>cmap</c> (formats 4 and 12), <c>name</c>, <c>OS/2</c>, <c>post</c>, and the TrueType Collection
///     header. Every other field of a table is filled with a plausible placeholder.
///     </para>
///     <para>
///     The static primitive writers are public so that a test can hand-build a deliberately malformed variant of a table
///     (an overflowing offset, an odd segment count, and so on) that the structured builders never produce.
///     </para>
/// </remarks>
internal sealed class SyntheticFontBuilder
{
    /// <summary>
    ///     The <c>sfntVersion</c> of a font with TrueType outlines.
    /// </summary>
    public const uint TrueTypeVersion = 0x00010000;

    /// <summary>
    ///     The <c>sfntVersion</c> of the classic Macintosh TrueType tag <c>true</c>.
    /// </summary>
    public const uint MacTrueVersion = 0x74727565;

    /// <summary>
    ///     The <c>sfntVersion</c> of an OpenType font with CFF outlines (<c>OTTO</c>).
    /// </summary>
    public const uint OttoVersion = 0x4F54544F;

    /// <summary>
    ///     The tables of the font in the order in which they are added.
    /// </summary>
    private readonly List<(string Tag, byte[] Data)> _tables = new();

    /// <summary>
    ///     The <c>sfntVersion</c> that <see cref="Build"/> writes.
    /// </summary>
    private uint _sfntVersion = TrueTypeVersion;

    /// <summary>
    ///     Describes one record of a <c>name</c> table.
    /// </summary>
    /// <remarks>
    ///     A plain struct rather than a record: this file is linked into every test project, including those that
    ///     target .NET Framework without the polyfill for record support.
    /// </remarks>
    public readonly struct NameRecord
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="NameRecord"/> struct.
        /// </summary>
        /// <param name="platformId">The platform identifier (3 Windows, 1 Macintosh).</param>
        /// <param name="encodingId">The platform-specific encoding identifier.</param>
        /// <param name="languageId">The language identifier.</param>
        /// <param name="nameId">The name identifier (1 family, 2 subfamily, 4 full name, 6 PostScript name, 16, 17).</param>
        /// <param name="value">The text of the record.</param>
        public NameRecord(int platformId, int encodingId, int languageId, int nameId, string value)
        {
            PlatformId = platformId;
            EncodingId = encodingId;
            LanguageId = languageId;
            NameId = nameId;
            Value = value;
        }

        /// <summary>
        ///     Gets the platform identifier (3 Windows, 1 Macintosh).
        /// </summary>
        public int PlatformId { get; }

        /// <summary>
        ///     Gets the platform-specific encoding identifier.
        /// </summary>
        public int EncodingId { get; }

        /// <summary>
        ///     Gets the language identifier.
        /// </summary>
        public int LanguageId { get; }

        /// <summary>
        ///     Gets the name identifier.
        /// </summary>
        public int NameId { get; }

        /// <summary>
        ///     Gets the text of the record.
        /// </summary>
        public string Value { get; }
    }

    /// <summary>
    ///     Overrides the <c>sfntVersion</c> that is written to the offset table (default <c>0x00010000</c>).
    /// </summary>
    /// <param name="version">The version value.</param>
    /// <returns>This builder, for chaining.</returns>
    public SyntheticFontBuilder WithSfntVersion(uint version)
    {
        _sfntVersion = version;
        return this;
    }

    /// <summary>
    ///     Adds a table, or replaces the table that has the same tag.
    /// </summary>
    /// <param name="tag">The four-character table tag.</param>
    /// <param name="data">The bytes of the table.</param>
    /// <returns>This builder, for chaining.</returns>
    public SyntheticFontBuilder AddTable(string tag, byte[] data)
    {
        _tables.RemoveAll(table => table.Tag == tag);
        _tables.Add((tag, data));
        return this;
    }

    /// <summary>
    ///     Removes a table, if present.
    /// </summary>
    /// <param name="tag">The four-character table tag.</param>
    /// <returns>This builder, for chaining.</returns>
    public SyntheticFontBuilder RemoveTable(string tag)
    {
        _tables.RemoveAll(table => table.Tag == tag);
        return this;
    }

    /// <summary>
    ///     Creates a builder that holds exactly the tables that a reader needs to accept the font: <c>head</c>,
    ///     <c>maxp</c>, <c>hhea</c>, <c>hmtx</c>, and, for TrueType outlines, <c>loca</c> and an empty <c>glyf</c>, or,
    ///     for CFF outlines, a stub <c>CFF </c> table.
    /// </summary>
    /// <param name="macStyle">The <c>head.macStyle</c> bits (1 bold, 2 italic).</param>
    /// <param name="cff">Whether the font has CFF outlines (<c>OTTO</c>) instead of TrueType outlines.</param>
    /// <returns>The builder; add <c>name</c>, <c>OS/2</c>, <c>post</c>, and <c>cmap</c> to describe the face.</returns>
    public static SyntheticFontBuilder MinimalValid(int macStyle = 0, bool cff = false)
    {
        var builder = new SyntheticFontBuilder();
        builder.AddTable("head", Head(1000, 0, macStyle));
        builder.AddTable("hhea", Hhea(800, -200, 0, 1));
        builder.AddTable("hmtx", Hmtx(new[] { 500 }));
        if (cff)
        {
            builder.WithSfntVersion(OttoVersion);
            builder.AddTable("maxp", Maxp(1, 0x00005000));
            builder.AddTable("CFF ", new byte[] { 1, 0, 4, 4 });
        }
        else
        {
            builder.AddTable("maxp", Maxp(1));
            builder.AddTable("loca", Loca(new[] { 0 }, false));
            builder.AddTable("glyf", Array.Empty<byte>());
        }

        return builder;
    }

    /// <summary>
    ///     Builds a minimal valid TrueType font with the common descriptive tables of a face.
    /// </summary>
    /// <param name="family">The family name (<c>name</c> ID 1), or <see langword="null"/> for no <c>name</c> table.</param>
    /// <param name="subfamily">The subfamily name (<c>name</c> ID 2).</param>
    /// <param name="weightClass">The <c>OS/2</c> <c>usWeightClass</c>, or <see langword="null"/> for no <c>OS/2</c> table.</param>
    /// <param name="fsSelection">The <c>OS/2</c> <c>fsSelection</c> bits.</param>
    /// <param name="fixedPitch">Whether the <c>post</c> table declares a fixed-pitch face.</param>
    /// <param name="codePoints">The code points that a format 4 <c>cmap</c> maps to consecutive glyphs, or <see langword="null"/> for no <c>cmap</c>.</param>
    /// <returns>The font file.</returns>
    public static byte[] BuildFace(
        string? family = "Synthetic Sans",
        string subfamily = "Regular",
        int? weightClass = 400,
        int fsSelection = 0,
        bool fixedPitch = false,
        IReadOnlyList<int>? codePoints = null)
    {
        var builder = MinimalValid();
        if (family is not null)
        {
            builder.AddTable("name", Name(new[]
            {
                new NameRecord(3, 1, 0x0409, 1, family),
                new NameRecord(3, 1, 0x0409, 2, subfamily),
            }));
        }

        if (weightClass is { } weight)
        {
            builder.AddTable("OS/2", Os2(weight, fsSelection));
        }

        builder.AddTable("post", Post(fixedPitch ? 1 : 0));
        if (codePoints is not null)
        {
            var mappings = new List<(int Codepoint, int GlyphId)>();
            for (var index = 0; index < codePoints.Count; index++)
            {
                mappings.Add((codePoints[index], index + 1));
            }

            builder.AddTable("cmap", CmapFormat4(3, 1, mappings));
        }

        return builder.Build();
    }

    /// <summary>
    ///     Assembles the offset table, the table directory, and the tables into a complete SFNT file.
    /// </summary>
    /// <returns>The font file.</returns>
    public byte[] Build()
    {
        var buffer = new List<byte>();
        WriteUInt32(buffer, _sfntVersion);
        WriteUInt16(buffer, _tables.Count);
        WriteUInt16(buffer, 0); // searchRange
        WriteUInt16(buffer, 0); // entrySelector
        WriteUInt16(buffer, 0); // rangeShift

        // Reserve the directory; it is filled in below, when the offset of every table is known
        var directoryStart = buffer.Count;
        var directorySize = _tables.Count * 16;
        for (var index = 0; index < directorySize; index++)
        {
            buffer.Add(0);
        }

        var offsets = new int[_tables.Count];
        for (var index = 0; index < _tables.Count; index++)
        {
            offsets[index] = buffer.Count;
            buffer.AddRange(_tables[index].Data);
        }

        for (var index = 0; index < _tables.Count; index++)
        {
            var entry = directoryStart + (index * 16);
            var tag = _tables[index].Tag;
            for (var character = 0; character < 4; character++)
            {
                buffer[entry + character] = (byte)(character < tag.Length ? tag[character] : ' ');
            }

            WriteUInt32At(buffer, entry + 4, 0); // checksum (never validated)
            WriteUInt32At(buffer, entry + 8, (uint)offsets[index]);
            WriteUInt32At(buffer, entry + 12, (uint)_tables[index].Data.Length);
        }

        return buffer.ToArray();
    }

    /// <summary>
    ///     Appends a big-endian unsigned 16-bit integer.
    /// </summary>
    /// <param name="buffer">The buffer to append to.</param>
    /// <param name="value">The value; only the low 16 bits are written.</param>
    public static void WriteUInt16(List<byte> buffer, int value)
    {
        buffer.Add((byte)((value >> 8) & 0xFF));
        buffer.Add((byte)(value & 0xFF));
    }

    /// <summary>
    ///     Appends a big-endian signed 16-bit integer.
    /// </summary>
    /// <param name="buffer">The buffer to append to.</param>
    /// <param name="value">The value; only the low 16 bits are written.</param>
    public static void WriteInt16(List<byte> buffer, int value)
    {
        WriteUInt16(buffer, value & 0xFFFF);
    }

    /// <summary>
    ///     Appends a big-endian unsigned 32-bit integer.
    /// </summary>
    /// <param name="buffer">The buffer to append to.</param>
    /// <param name="value">The value.</param>
    public static void WriteUInt32(List<byte> buffer, uint value)
    {
        buffer.Add((byte)((value >> 24) & 0xFF));
        buffer.Add((byte)((value >> 16) & 0xFF));
        buffer.Add((byte)((value >> 8) & 0xFF));
        buffer.Add((byte)(value & 0xFF));
    }

    /// <summary>
    ///     Builds a 54-byte <c>head</c> table.
    /// </summary>
    /// <param name="unitsPerEm">The design units per em.</param>
    /// <param name="indexToLocFormat">The <c>loca</c> format selector (0 short, 1 long).</param>
    /// <param name="macStyle">The Macintosh style bits (1 bold, 2 italic).</param>
    /// <returns>The table.</returns>
    public static byte[] Head(int unitsPerEm, int indexToLocFormat, int macStyle = 0)
    {
        var buffer = new List<byte>();
        WriteUInt32(buffer, 0x00010000); // version
        WriteUInt32(buffer, 0x00010000); // fontRevision
        WriteUInt32(buffer, 0); // checkSumAdjustment
        WriteUInt32(buffer, 0x5F0F3CF5); // magicNumber
        WriteUInt16(buffer, 0); // flags
        WriteUInt16(buffer, unitsPerEm);
        for (var index = 0; index < 16; index++)
        {
            buffer.Add(0); // created and modified (two 64-bit values)
        }

        WriteInt16(buffer, 0); // xMin
        WriteInt16(buffer, 0); // yMin
        WriteInt16(buffer, 0); // xMax
        WriteInt16(buffer, 0); // yMax
        WriteUInt16(buffer, macStyle);
        WriteUInt16(buffer, 0); // smallest readable size in pixels per em
        WriteInt16(buffer, 0); // fontDirectionHint
        WriteInt16(buffer, indexToLocFormat);
        WriteInt16(buffer, 0); // glyphDataFormat
        return buffer.ToArray();
    }

    /// <summary>
    ///     Builds a 32-byte <c>maxp</c> table (the required length of version 1.0); only the version and the glyph count
    ///     are meaningful.
    /// </summary>
    /// <param name="numGlyphs">The number of glyphs.</param>
    /// <param name="version">The version (<c>0x00010000</c> for TrueType, <c>0x00005000</c> for CFF).</param>
    /// <returns>The table.</returns>
    public static byte[] Maxp(int numGlyphs, uint version = 0x00010000)
    {
        var buffer = new List<byte>();
        WriteUInt32(buffer, version);
        WriteUInt16(buffer, numGlyphs);
        for (var index = 0; index < 13; index++)
        {
            WriteUInt16(buffer, index == 4 ? 1 : 0); // the remaining limits; maxZones (the fifth) is 1
        }

        return buffer.ToArray();
    }

    /// <summary>
    ///     Builds a 36-byte <c>hhea</c> table.
    /// </summary>
    /// <param name="ascender">The typographic ascender.</param>
    /// <param name="descender">The typographic descender.</param>
    /// <param name="lineGap">The typographic line gap.</param>
    /// <param name="numOfLongHorMetrics">The number of long horizontal metrics.</param>
    /// <returns>The table.</returns>
    public static byte[] Hhea(int ascender, int descender, int lineGap, int numOfLongHorMetrics)
    {
        var buffer = new List<byte>();
        WriteUInt32(buffer, 0x00010000); // version
        WriteInt16(buffer, ascender);
        WriteInt16(buffer, descender);
        WriteInt16(buffer, lineGap);
        for (var index = 0; index < 11; index++)
        {
            WriteInt16(buffer, 0); // advanceWidthMax, bearings, extent, caret fields, four reserved values
        }

        WriteInt16(buffer, 0); // metricDataFormat
        WriteUInt16(buffer, numOfLongHorMetrics);
        return buffer.ToArray();
    }

    /// <summary>
    ///     Builds an <c>hmtx</c> table with one long metric per glyph.
    /// </summary>
    /// <param name="advanceWidths">The advance width of each glyph.</param>
    /// <returns>The table.</returns>
    public static byte[] Hmtx(IReadOnlyList<int> advanceWidths)
    {
        var buffer = new List<byte>();
        foreach (var advance in advanceWidths)
        {
            WriteUInt16(buffer, advance);
            WriteInt16(buffer, 0); // left side bearing
        }

        return buffer.ToArray();
    }

    /// <summary>
    ///     Builds a <c>loca</c> table from the byte length of each glyph.
    /// </summary>
    /// <param name="glyphLengths">The length of each glyph in <c>glyf</c>.</param>
    /// <param name="longFormat">Whether to write the long (32-bit) format instead of the short (halved 16-bit) one.</param>
    /// <returns>The table.</returns>
    public static byte[] Loca(IReadOnlyList<int> glyphLengths, bool longFormat)
    {
        var buffer = new List<byte>();
        var offset = 0;
        for (var index = 0; index <= glyphLengths.Count; index++)
        {
            if (longFormat)
            {
                WriteUInt32(buffer, (uint)offset);
            }
            else
            {
                WriteUInt16(buffer, offset / 2);
            }

            if (index < glyphLengths.Count)
            {
                offset += glyphLengths[index];
            }
        }

        return buffer.ToArray();
    }

    /// <summary>
    ///     Builds a <c>cmap</c> table with one format 4 subtable that maps each given code point to a glyph.
    /// </summary>
    /// <param name="platformId">The platform identifier of the encoding record.</param>
    /// <param name="encodingId">The encoding identifier of the encoding record.</param>
    /// <param name="mappings">The code point and glyph index pairs (BMP code points, any order).</param>
    /// <returns>The table.</returns>
    public static byte[] CmapFormat4(int platformId, int encodingId, IReadOnlyList<(int Codepoint, int GlyphId)> mappings)
    {
        var ordered = mappings.OrderBy(mapping => mapping.Codepoint).ToList();

        // One segment per mapped code point (the simplest correct encoding) plus the mandatory 0xFFFF terminator
        var segCount = ordered.Count + 1;
        var subtable = new List<byte>();
        WriteUInt16(subtable, 4); // format
        WriteUInt16(subtable, 16 + (segCount * 8)); // length
        WriteUInt16(subtable, 0); // language
        WriteUInt16(subtable, segCount * 2);
        WriteUInt16(subtable, 0); // searchRange
        WriteUInt16(subtable, 0); // entrySelector
        WriteUInt16(subtable, 0); // rangeShift
        foreach (var mapping in ordered)
        {
            WriteUInt16(subtable, mapping.Codepoint); // endCode
        }

        WriteUInt16(subtable, 0xFFFF);
        WriteUInt16(subtable, 0); // reservedPad
        foreach (var mapping in ordered)
        {
            WriteUInt16(subtable, mapping.Codepoint); // startCode
        }

        WriteUInt16(subtable, 0xFFFF);
        foreach (var mapping in ordered)
        {
            WriteInt16(subtable, mapping.GlyphId - mapping.Codepoint); // idDelta
        }

        WriteInt16(subtable, 1); // idDelta of the terminator
        for (var index = 0; index < segCount; index++)
        {
            WriteUInt16(subtable, 0); // idRangeOffset: the glyph comes from idDelta
        }

        return WrapSingleSubtableCmap(platformId, encodingId, subtable.ToArray());
    }

    /// <summary>
    ///     Builds a <c>cmap</c> table with one format 12 subtable that maps each given range of code points.
    /// </summary>
    /// <param name="platformId">The platform identifier of the encoding record.</param>
    /// <param name="encodingId">The encoding identifier of the encoding record.</param>
    /// <param name="groups">The sequential map groups: first code, last code, glyph index of the first code.</param>
    /// <returns>The table.</returns>
    public static byte[] CmapFormat12(int platformId, int encodingId, IReadOnlyList<(uint Start, uint End, uint StartGlyphId)> groups)
    {
        var subtable = new List<byte>();
        WriteUInt16(subtable, 12); // format
        WriteUInt16(subtable, 0); // reserved
        WriteUInt32(subtable, (uint)(16 + (groups.Count * 12))); // length
        WriteUInt32(subtable, 0); // language
        WriteUInt32(subtable, (uint)groups.Count);
        foreach (var (start, end, startGlyphId) in groups)
        {
            WriteUInt32(subtable, start);
            WriteUInt32(subtable, end);
            WriteUInt32(subtable, startGlyphId);
        }

        return WrapSingleSubtableCmap(platformId, encodingId, subtable.ToArray());
    }

    /// <summary>
    ///     Builds a <c>name</c> table (format 0) from records; a Macintosh record is written as ASCII, any other as
    ///     big-endian UTF-16.
    /// </summary>
    /// <param name="records">The name records, in table order.</param>
    /// <returns>The table.</returns>
    public static byte[] Name(IReadOnlyList<NameRecord> records)
    {
        var strings = new List<byte>();
        var entries = new List<(int Offset, int Length)>();
        foreach (var record in records)
        {
            var encoded = record.PlatformId == 1
                ? Encoding.ASCII.GetBytes(record.Value)
                : Encoding.BigEndianUnicode.GetBytes(record.Value);
            entries.Add((strings.Count, encoded.Length));
            strings.AddRange(encoded);
        }

        var buffer = new List<byte>();
        WriteUInt16(buffer, 0); // format
        WriteUInt16(buffer, records.Count);
        WriteUInt16(buffer, 6 + (records.Count * 12)); // stringOffset
        for (var index = 0; index < records.Count; index++)
        {
            var record = records[index];
            WriteUInt16(buffer, record.PlatformId);
            WriteUInt16(buffer, record.EncodingId);
            WriteUInt16(buffer, record.LanguageId);
            WriteUInt16(buffer, record.NameId);
            WriteUInt16(buffer, entries[index].Length);
            WriteUInt16(buffer, entries[index].Offset);
        }

        buffer.AddRange(strings);
        return buffer.ToArray();
    }

    /// <summary>
    ///     Builds an 86-byte version 1 <c>OS/2</c> table, long enough for every field that the readers use.
    /// </summary>
    /// <param name="usWeightClass">The weight class (400 regular, 700 bold).</param>
    /// <param name="fsSelection">The selection bits (1 italic, 0x20 bold).</param>
    /// <param name="fsType">The embedding permission bits.</param>
    /// <param name="sFamilyClass">The IBM family class (the class in the high byte, the subclass in the low byte).</param>
    /// <param name="panose">The ten PANOSE bytes, or <see langword="null"/> for all zero.</param>
    /// <returns>The table.</returns>
    public static byte[] Os2(int usWeightClass, int fsSelection, int fsType = 0, int sFamilyClass = 0, byte[]? panose = null)
    {
        var buffer = new List<byte>();
        WriteUInt16(buffer, 1); // version
        WriteInt16(buffer, 0); // xAvgCharWidth
        WriteUInt16(buffer, usWeightClass); // offset 4
        WriteUInt16(buffer, 5); // usWidthClass
        WriteUInt16(buffer, fsType); // offset 8
        for (var index = 0; index < 10; index++)
        {
            WriteInt16(buffer, 0); // subscript, superscript, and strikeout metrics
        }

        WriteInt16(buffer, sFamilyClass); // offset 30
        for (var index = 0; index < 10; index++)
        {
            buffer.Add(panose is not null && index < panose.Length ? panose[index] : (byte)0); // offset 32
        }

        for (var index = 0; index < 4; index++)
        {
            WriteUInt32(buffer, 0); // ulUnicodeRange1 to 4
        }

        buffer.AddRange(Encoding.ASCII.GetBytes("NONE")); // achVendID
        WriteUInt16(buffer, fsSelection); // offset 62
        WriteUInt16(buffer, 0); // usFirstCharIndex
        WriteUInt16(buffer, 0xFFFF); // usLastCharIndex
        WriteInt16(buffer, 0); // sTypoAscender
        WriteInt16(buffer, 0); // sTypoDescender
        WriteInt16(buffer, 0); // sTypoLineGap
        WriteUInt16(buffer, 0); // usWinAscent
        WriteUInt16(buffer, 0); // usWinDescent
        WriteUInt32(buffer, 0); // ulCodePageRange1
        WriteUInt32(buffer, 0); // ulCodePageRange2
        return buffer.ToArray();
    }

    /// <summary>
    ///     Builds a 32-byte version 3.0 <c>post</c> table.
    /// </summary>
    /// <param name="isFixedPitch">The <c>isFixedPitch</c> field (non-zero for a monospaced face).</param>
    /// <param name="italicAngle">The italic angle in degrees (counter-clockwise from the vertical).</param>
    /// <returns>The table.</returns>
    public static byte[] Post(int isFixedPitch, double italicAngle = 0)
    {
        var buffer = new List<byte>();
        WriteUInt32(buffer, 0x00030000); // version 3.0: no glyph names
        WriteUInt32(buffer, unchecked((uint)(int)Math.Round(italicAngle * 65536.0))); // italicAngle (16.16)
        WriteInt16(buffer, 0); // underlinePosition
        WriteInt16(buffer, 0); // underlineThickness
        WriteUInt32(buffer, unchecked((uint)isFixedPitch)); // offset 12
        for (var index = 0; index < 4; index++)
        {
            WriteUInt32(buffer, 0); // minMemType42 to maxMemType1
        }

        return buffer.ToArray();
    }

    /// <summary>
    ///     Wraps font files into one TrueType Collection (<c>ttcf</c>), rewriting the table offsets of each face so that
    ///     they are absolute from the start of the collection, as they are in a real collection.
    /// </summary>
    /// <param name="faces">The complete, standalone font file of each face, in face order.</param>
    /// <returns>The collection file.</returns>
    public static byte[] Ttc(IReadOnlyList<byte[]> faces)
    {
        var faceCount = faces.Count;
        var faceStarts = new int[faceCount];
        var cursor = 12 + (4 * faceCount);
        for (var index = 0; index < faceCount; index++)
        {
            faceStarts[index] = cursor;
            cursor += faces[index].Length;
        }

        var buffer = new List<byte>();
        WriteUInt32(buffer, 0x74746366); // ttcTag 'ttcf'
        WriteUInt16(buffer, 1); // majorVersion
        WriteUInt16(buffer, 0); // minorVersion
        WriteUInt32(buffer, (uint)faceCount);
        foreach (var faceStart in faceStarts)
        {
            WriteUInt32(buffer, (uint)faceStart);
        }

        for (var index = 0; index < faceCount; index++)
        {
            var face = (byte[])faces[index].Clone();
            var tableCount = (face[4] << 8) | face[5];
            for (var table = 0; table < tableCount; table++)
            {
                var offsetField = 12 + (table * 16) + 8;
                var original = ((uint)face[offsetField] << 24) | ((uint)face[offsetField + 1] << 16) |
                               ((uint)face[offsetField + 2] << 8) | face[offsetField + 3];
                var rewritten = original + (uint)faceStarts[index];
                face[offsetField] = (byte)((rewritten >> 24) & 0xFF);
                face[offsetField + 1] = (byte)((rewritten >> 16) & 0xFF);
                face[offsetField + 2] = (byte)((rewritten >> 8) & 0xFF);
                face[offsetField + 3] = (byte)(rewritten & 0xFF);
            }

            buffer.AddRange(face);
        }

        return buffer.ToArray();
    }

    /// <summary>
    ///     Overwrites four bytes at an index of an in-progress buffer with a big-endian unsigned 32-bit integer.
    /// </summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="index">The index of the first byte.</param>
    /// <param name="value">The value.</param>
    private static void WriteUInt32At(List<byte> buffer, int index, uint value)
    {
        buffer[index] = (byte)((value >> 24) & 0xFF);
        buffer[index + 1] = (byte)((value >> 16) & 0xFF);
        buffer[index + 2] = (byte)((value >> 8) & 0xFF);
        buffer[index + 3] = (byte)(value & 0xFF);
    }

    /// <summary>
    ///     Wraps one encoded subtable in a <c>cmap</c> header with a single encoding record.
    /// </summary>
    /// <param name="platformId">The platform identifier.</param>
    /// <param name="encodingId">The encoding identifier.</param>
    /// <param name="subtable">The bytes of the subtable.</param>
    /// <returns>The table.</returns>
    private static byte[] WrapSingleSubtableCmap(int platformId, int encodingId, byte[] subtable)
    {
        var buffer = new List<byte>();
        WriteUInt16(buffer, 0); // version
        WriteUInt16(buffer, 1); // numTables
        WriteUInt16(buffer, platformId);
        WriteUInt16(buffer, encodingId);
        WriteUInt32(buffer, 12); // the subtable follows the 12-byte header
        buffer.AddRange(subtable);
        return buffer.ToArray();
    }
}
