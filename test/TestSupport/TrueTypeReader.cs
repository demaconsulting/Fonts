using System.Text;

namespace DemaConsulting.Fonts.TestSupport;

/// <summary>
///     A minimal, read-only TrueType (sfnt) font reader for the tests: just enough of the table directory, the
///     <c>name</c>, <c>head</c>, and <c>OS/2</c> tables, and the <c>cmap</c> table (formats 4 and 12) to prove that a font
///     file is a valid TrueType font with the identity, style, and character coverage that the package promises.
/// </summary>
/// <remarks>
///     The reader is written for the tests only: it trusts nothing about the file (every read is bounds-checked and a
///     malformed file throws <see cref="InvalidDataException"/>), and it reads big-endian values by hand because
///     .NET Framework has no <c>BinaryPrimitives</c>. It never writes.
/// </remarks>
internal sealed class TrueTypeReader
{
    /// <summary>
    ///     The sfnt version of a font with TrueType outlines (0x00010000).
    /// </summary>
    private const uint TrueTypeVersion = 0x00010000;

    /// <summary>
    ///     The IBM family classes of the serif designs: oldstyle (1), transitional (2), modern (3), clarendon (4), slab (5),
    ///     and freeform (7) serifs.
    /// </summary>
    private static readonly byte[] SerifFamilyClasses = { 1, 2, 3, 4, 5, 7 };

    /// <summary>
    ///     The font file.
    /// </summary>
    private readonly byte[] _data;

    /// <summary>
    ///     The table directory: tag to (offset, length).
    /// </summary>
    private readonly Dictionary<string, (int Offset, int Length)> _tables = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="TrueTypeReader"/> class and reads the table directory.
    /// </summary>
    /// <param name="data">The font file.</param>
    /// <exception cref="InvalidDataException">Thrown when the file is not a TrueType font or its table directory is invalid.</exception>
    public TrueTypeReader(byte[] data)
    {
        _data = data;

        // The offset table: sfnt version, then the number of tables; only TrueType outlines (0x00010000) are accepted
        if (ReadUInt32(0) != TrueTypeVersion)
        {
            throw new InvalidDataException("The file does not start with the TrueType sfnt version 0x00010000.");
        }

        // The table records follow the offset table: tag, checksum, offset, and length of 16 bytes each
        var numTables = ReadUInt16(4);
        for (var index = 0; index < numTables; index++)
        {
            var record = 12 + (index * 16);
            var tag = Encoding.ASCII.GetString(_data, record, 4);
            var offset = checked((int)ReadUInt32(record + 8));
            var length = checked((int)ReadUInt32(record + 12));
            if (offset < 0 || length < 0 || offset > _data.Length - length)
            {
                throw new InvalidDataException($"The table '{tag}' lies outside the file.");
            }

            _tables[tag] = (offset, length);
        }
    }

    /// <summary>
    ///     Gets the tags of the tables of the font.
    /// </summary>
    public IReadOnlyCollection<string> TableTags => _tables.Keys;

    /// <summary>
    ///     Determines whether the font has a table.
    /// </summary>
    /// <param name="tag">The four-character table tag, such as "glyf".</param>
    /// <returns><see langword="true"/> when the table directory lists the table.</returns>
    public bool HasTable(string tag)
    {
        return _tables.ContainsKey(tag);
    }

    /// <summary>
    ///     Gets the units per em of the font (<c>head</c> table).
    /// </summary>
    public int UnitsPerEm => ReadUInt16(TableOffset("head") + 18);

    /// <summary>
    ///     Gets a value indicating whether the <c>head</c> table marks the font as bold (bit 0 of macStyle).
    /// </summary>
    public bool HeadBold => (ReadUInt16(TableOffset("head") + 44) & 0x0001) != 0;

    /// <summary>
    ///     Gets a value indicating whether the <c>head</c> table marks the font as italic (bit 1 of macStyle).
    /// </summary>
    public bool HeadItalic => (ReadUInt16(TableOffset("head") + 44) & 0x0002) != 0;

    /// <summary>
    ///     Gets the weight class of the font (<c>OS/2</c> table), 400 for regular and 700 for bold.
    /// </summary>
    public int WeightClass => ReadUInt16(TableOffset("OS/2") + 4);

    /// <summary>
    ///     Gets the embedding permission bits of the font (<c>OS/2</c> fsType); 0 allows installable embedding.
    /// </summary>
    public int EmbeddingFlags => ReadUInt16(TableOffset("OS/2") + 8);

    /// <summary>
    ///     Gets a value indicating whether the <c>post</c> table declares the font as fixed pitch (a non-zero
    ///     <c>isFixedPitch</c> field).
    /// </summary>
    public bool IsFixedPitch => ReadUInt32(TableOffset("post") + 12) != 0;

    /// <summary>
    ///     Gets the selection flags of the font (<c>OS/2</c> fsSelection): bit 0 italic, bit 5 bold, bit 6 regular.
    /// </summary>
    public int SelectionFlags => ReadUInt16(TableOffset("OS/2") + 62);

    /// <summary>
    ///     Gets the serif design of the font as the <c>OS/2</c> table states it, decoded here from the OpenType
    ///     specification's value tables and not from the library: <see langword="true"/> for a serif design,
    ///     <see langword="false"/> for a sans serif design, and <see langword="null"/> when the table does not say.
    /// </summary>
    /// <remarks>
    ///     The IBM family class (the high byte of <c>sFamilyClass</c>, at offset 30) decides first: the classes
    ///     oldstyle, transitional, modern, clarendon, slab, and freeform serifs (1 to 5 and 7) are serif designs and the
    ///     class sans serif (8) is a sans serif design. For every other class (no classification, ornamentals, scripts,
    ///     symbolic) the PANOSE bytes (offset 32) decide, but only for the family type Latin text (2), whose serif style
    ///     byte is 2 to 10 for the serif styles (cove, obtuse cove, square cove, obtuse square cove, square, thin, oval,
    ///     exaggerated, triangle) and 11 to 15 for the sans serif styles (normal sans, obtuse sans, perpendicular sans,
    ///     flared, rounded). A font without an <c>OS/2</c> table, or with one too short for the field that is needed,
    ///     says nothing.
    /// </remarks>
    public bool? IsSerif
    {
        get
        {
            if (!_tables.TryGetValue("OS/2", out var os2))
            {
                return null;
            }

            // The IBM family class occupies bytes 30 and 31 of the table; the class is the high byte
            if (os2.Length >= 32)
            {
                var familyClass = _data[os2.Offset + 30];
                if (Array.IndexOf(SerifFamilyClasses, familyClass) >= 0)
                {
                    return true;
                }

                if (familyClass == 8)
                {
                    return false;
                }
            }

            // The PANOSE bytes start at offset 32: the family type, then (for Latin text) the serif style
            if (os2.Length >= 34 && _data[os2.Offset + 32] == 2)
            {
                var serifStyle = _data[os2.Offset + 33];
                if (serifStyle >= 2 && serifStyle <= 10)
                {
                    return true;
                }

                if (serifStyle >= 11 && serifStyle <= 15)
                {
                    return false;
                }
            }

            return null;
        }
    }

    /// <summary>
    ///     Gets the family name (name ID 1) of the font.
    /// </summary>
    public string? FamilyName => GetName(1);

    /// <summary>
    ///     Gets the style name (name ID 2, the subfamily) of the font, such as "Bold Italic".
    /// </summary>
    public string? StyleName => GetName(2);

    /// <summary>
    ///     Gets a name from the <c>name</c> table.
    /// </summary>
    /// <param name="nameId">The name ID: 1 family, 2 subfamily, 4 full name, 6 PostScript name.</param>
    /// <returns>
    ///     The Windows (platform 3) English name when present, otherwise the first Windows or Macintosh name of that ID,
    ///     or <see langword="null"/> when the font has none.
    /// </returns>
    public string? GetName(int nameId)
    {
        // The name table: format, record count, string storage offset, then 12-byte records
        var table = TableOffset("name");
        var count = ReadUInt16(table + 2);
        var storage = table + ReadUInt16(table + 4);
        string? fallback = null;
        for (var index = 0; index < count; index++)
        {
            var record = table + 6 + (index * 12);
            if (ReadUInt16(record + 6) != nameId)
            {
                continue;
            }

            var platform = ReadUInt16(record);
            var length = ReadUInt16(record + 8);
            var offset = storage + ReadUInt16(record + 10);
            EnsureInside(offset, length);

            // Windows names are UTF-16 big-endian; Macintosh names are single-byte (ASCII for these fonts)
            if (platform == 3)
            {
                var name = Encoding.BigEndianUnicode.GetString(_data, offset, length);
                if (ReadUInt16(record + 4) == 0x0409)
                {
                    return name;
                }

                fallback ??= name;
            }
            else if (platform == 1)
            {
                fallback ??= Encoding.ASCII.GetString(_data, offset, length);
            }
        }

        return fallback;
    }

    /// <summary>
    ///     Determines whether the font maps a Unicode code point to a glyph other than .notdef.
    /// </summary>
    /// <param name="codePoint">The Unicode code point.</param>
    /// <returns><see langword="true"/> when a Unicode <c>cmap</c> subtable maps the code point to a real glyph.</returns>
    public bool HasGlyph(int codePoint)
    {
        // Look through every Unicode subtable (platform 0, or Windows Unicode BMP and full repertoire) in the directory
        var cmap = TableOffset("cmap");
        var subtables = ReadUInt16(cmap + 2);
        for (var index = 0; index < subtables; index++)
        {
            var record = cmap + 4 + (index * 8);
            var platform = ReadUInt16(record);
            var encoding = ReadUInt16(record + 2);
            var isUnicode = platform == 0 || (platform == 3 && (encoding == 1 || encoding == 10));
            if (!isUnicode)
            {
                continue;
            }

            var subtable = cmap + checked((int)ReadUInt32(record + 4));
            var format = ReadUInt16(subtable);
            var glyph = format switch
            {
                4 => LookUpFormat4(subtable, codePoint),
                12 => LookUpFormat12(subtable, codePoint),
                _ => 0,
            };
            if (glyph != 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     Looks up a code point in a format 4 (segment mapping to delta values, BMP) subtable.
    /// </summary>
    /// <param name="subtable">The offset of the subtable.</param>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The glyph ID, or 0 when the code point is not mapped.</returns>
    private int LookUpFormat4(int subtable, int codePoint)
    {
        // Format 4 maps only the Basic Multilingual Plane
        if (codePoint > 0xFFFF)
        {
            return 0;
        }

        // The four parallel segment arrays follow the 14-byte header; there is a reserved pad word after endCode
        var segCount = ReadUInt16(subtable + 6) / 2;
        var endCodes = subtable + 14;
        var startCodes = endCodes + (segCount * 2) + 2;
        var idDeltas = startCodes + (segCount * 2);
        var idRangeOffsets = idDeltas + (segCount * 2);
        for (var segment = 0; segment < segCount; segment++)
        {
            if (ReadUInt16(endCodes + (segment * 2)) < codePoint)
            {
                continue;
            }

            // Segments are sorted by end code, so the first segment that ends at or after the code point is the only candidate
            if (ReadUInt16(startCodes + (segment * 2)) > codePoint)
            {
                return 0;
            }

            var delta = ReadUInt16(idDeltas + (segment * 2));
            var rangeOffsetPosition = idRangeOffsets + (segment * 2);
            var rangeOffset = ReadUInt16(rangeOffsetPosition);
            if (rangeOffset == 0)
            {
                return (codePoint + delta) & 0xFFFF;
            }

            var glyphPosition = rangeOffsetPosition + rangeOffset + ((codePoint - ReadUInt16(startCodes + (segment * 2))) * 2);
            var glyph = ReadUInt16(glyphPosition);
            return glyph == 0 ? 0 : (glyph + delta) & 0xFFFF;
        }

        return 0;
    }

    /// <summary>
    ///     Looks up a code point in a format 12 (segmented coverage, full Unicode) subtable.
    /// </summary>
    /// <param name="subtable">The offset of the subtable.</param>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The glyph ID, or 0 when the code point is not mapped.</returns>
    private int LookUpFormat12(int subtable, int codePoint)
    {
        // The groups (start code, end code, first glyph; 12 bytes each) follow the 16-byte header
        var groups = checked((int)ReadUInt32(subtable + 12));
        for (var group = 0; group < groups; group++)
        {
            var position = subtable + 16 + (group * 12);
            var start = ReadUInt32(position);
            var end = ReadUInt32(position + 4);
            if (codePoint >= start && codePoint <= end)
            {
                return checked((int)(ReadUInt32(position + 8) + (uint)codePoint - start));
            }
        }

        return 0;
    }

    /// <summary>
    ///     Gets the offset of a required table.
    /// </summary>
    /// <param name="tag">The table tag.</param>
    /// <returns>The offset of the table in the file.</returns>
    private int TableOffset(string tag)
    {
        return _tables.TryGetValue(tag, out var table)
            ? table.Offset
            : throw new InvalidDataException($"The font has no '{tag}' table.");
    }

    /// <summary>
    ///     Checks that a range lies inside the file.
    /// </summary>
    /// <param name="offset">The first byte.</param>
    /// <param name="length">The number of bytes.</param>
    private void EnsureInside(int offset, int length)
    {
        if (offset < 0 || length < 0 || offset > _data.Length - length)
        {
            throw new InvalidDataException("A read lies outside the file.");
        }
    }

    /// <summary>
    ///     Reads a big-endian unsigned 16-bit value.
    /// </summary>
    /// <param name="offset">The position of the value.</param>
    /// <returns>The value.</returns>
    private int ReadUInt16(int offset)
    {
        EnsureInside(offset, 2);
        return (_data[offset] << 8) | _data[offset + 1];
    }

    /// <summary>
    ///     Reads a big-endian unsigned 32-bit value.
    /// </summary>
    /// <param name="offset">The position of the value.</param>
    /// <returns>The value.</returns>
    private uint ReadUInt32(int offset)
    {
        EnsureInside(offset, 4);
        return ((uint)_data[offset] << 24) | ((uint)_data[offset + 1] << 16) | ((uint)_data[offset + 2] << 8) | _data[offset + 3];
    }
}
