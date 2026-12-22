using System.Text;

namespace DemaConsulting.Fonts;

/// <summary>
///     Parses a font's <c>name</c> table and resolves the family, subfamily, full, and PostScript name strings, preferring
///     the typographic name identifiers (<c>16</c> and <c>17</c>) over the standard ones (<c>1</c> and <c>2</c>), and
///     preferring a Windows platform record over a Macintosh platform record when both exist for the same identifier.
/// </summary>
/// <remarks>
///     <para>
///     Only two platform and encoding combinations are decoded: Windows (<c>platformID</c> 3) with encoding <c>1</c>
///     (Unicode BMP) or <c>10</c> (Unicode full repertoire), both as big-endian UTF-16, and Macintosh
///     (<c>platformID</c> 1) with encoding <c>0</c> (Roman), one byte per character through a fixed Mac OS Roman table for
///     the bytes from <c>0x80</c> up. Any other platform and encoding combination is ignored: not decoded, not preferred,
///     and not a fallback.
///     </para>
///     <para>
///     <c>name</c> is an optional table, and this class does not throw for malformed table content. A table too short for
///     its 6-byte header, or whose declared record count does not fit the table, is treated as <see cref="Empty"/>.
///     Otherwise every 12-byte record is validated on its own: a record whose string would fall outside the table, or
///     whose platform and encoding are not one of the two decoded combinations, is skipped without discarding any other
///     record.
///     </para>
///     <para>
///     Within a platform, the record for the preferred language (English) wins, and otherwise the first record in table
///     order. The parser decides this while it reads the records and decodes at most two strings for each name identifier
///     and platform (the first record and the first record of the preferred language), so a table that holds tens of
///     thousands of long records for the same identifier cannot make the work grow with the record count.
///     </para>
///     <para>
///     Instances are immutable, so they are safe to use from several threads at once.
///     </para>
/// </remarks>
internal sealed class NameTable
{
    /// <summary>
    ///     The Windows platform ID (<c>platformID == 3</c>).
    /// </summary>
    private const int PlatformWindows = 3;

    /// <summary>
    ///     The Macintosh platform ID (<c>platformID == 1</c>).
    /// </summary>
    private const int PlatformMacintosh = 1;

    /// <summary>
    ///     The Macintosh Roman encoding ID (<c>encodingID == 0</c>), used with <see cref="PlatformMacintosh"/>.
    /// </summary>
    private const int EncodingMacRoman = 0;

    /// <summary>
    ///     The Windows Unicode BMP encoding ID (<c>encodingID == 1</c>), used with <see cref="PlatformWindows"/>.
    /// </summary>
    private const int EncodingWindowsUnicodeBmp = 1;

    /// <summary>
    ///     The Windows Unicode full-repertoire encoding ID (<c>encodingID == 10</c>), used with
    ///     <see cref="PlatformWindows"/>.
    /// </summary>
    private const int EncodingWindowsUnicodeFull = 10;

    /// <summary>
    ///     The Windows US-English language ID (<c>0x0409</c>), preferred among several Windows records for one name
    ///     identifier.
    /// </summary>
    private const int LanguageWindowsUsEnglish = 0x0409;

    /// <summary>
    ///     The Macintosh English language ID (<c>0</c>), preferred among several Macintosh records for one name identifier.
    /// </summary>
    private const int LanguageMacintoshEnglish = 0;

    /// <summary>
    ///     The typographic family name identifier (<c>nameID</c> 16).
    /// </summary>
    private const int NameIdTypographicFamily = 16;

    /// <summary>
    ///     The typographic subfamily name identifier (<c>nameID</c> 17).
    /// </summary>
    private const int NameIdTypographicSubfamily = 17;

    /// <summary>
    ///     The standard family name identifier (<c>nameID</c> 1).
    /// </summary>
    private const int NameIdFamily = 1;

    /// <summary>
    ///     The standard subfamily name identifier (<c>nameID</c> 2).
    /// </summary>
    private const int NameIdSubfamily = 2;

    /// <summary>
    ///     The full font name identifier (<c>nameID</c> 4).
    /// </summary>
    private const int NameIdFull = 4;

    /// <summary>
    ///     The PostScript name identifier (<c>nameID</c> 6).
    /// </summary>
    private const int NameIdPostScript = 6;

    /// <summary>
    ///     The size in bytes of the fixed header of the table (format, record count, string storage offset).
    /// </summary>
    private const int HeaderSize = 6;

    /// <summary>
    ///     The size in bytes of one name record.
    /// </summary>
    private const int RecordSize = 12;

    /// <summary>
    ///     The number of name identifiers that the table resolves (the size of the slot arrays during parsing).
    /// </summary>
    private const int SlotCount = 6;

    /// <summary>
    ///     Maps Mac OS Roman bytes <c>0x80</c> to <c>0xFF</c> (index <c>byte - 0x80</c>) to their Unicode code point, per the
    ///     Unicode Consortium's published Mac OS Roman mapping. Bytes below <c>0x80</c> never use this table: Mac
    ///     Roman is identical to ASCII in that range.
    /// </summary>
    private static readonly char[] MacRomanHighBytes =
    [
        '\u00C4', '\u00C5', '\u00C7', '\u00C9', '\u00D1', '\u00D6', '\u00DC', '\u00E1', // 0x80-0x87
        '\u00E0', '\u00E2', '\u00E4', '\u00E3', '\u00E5', '\u00E7', '\u00E9', '\u00E8', // 0x88-0x8F
        '\u00EA', '\u00EB', '\u00ED', '\u00EC', '\u00EE', '\u00EF', '\u00F1', '\u00F3', // 0x90-0x97
        '\u00F2', '\u00F4', '\u00F6', '\u00F5', '\u00FA', '\u00F9', '\u00FB', '\u00FC', // 0x98-0x9F
        '\u2020', '\u00B0', '\u00A2', '\u00A3', '\u00A7', '\u2022', '\u00B6', '\u00DF', // 0xA0-0xA7
        '\u00AE', '\u00A9', '\u2122', '\u00B4', '\u00A8', '\u2260', '\u00C6', '\u00D8', // 0xA8-0xAF
        '\u221E', '\u00B1', '\u2264', '\u2265', '\u00A5', '\u00B5', '\u2202', '\u2211', // 0xB0-0xB7
        '\u220F', '\u03C0', '\u222B', '\u00AA', '\u00BA', '\u03A9', '\u00E6', '\u00F8', // 0xB8-0xBF
        '\u00BF', '\u00A1', '\u00AC', '\u221A', '\u0192', '\u2248', '\u2206', '\u00AB', // 0xC0-0xC7
        '\u00BB', '\u2026', '\u00A0', '\u00C0', '\u00C3', '\u00D5', '\u0152', '\u0153', // 0xC8-0xCF
        '\u2013', '\u2014', '\u201C', '\u201D', '\u2018', '\u2019', '\u00F7', '\u25CA', // 0xD0-0xD7
        '\u00FF', '\u0178', '\u2044', '\u20AC', '\u2039', '\u203A', '\uFB01', '\uFB02', // 0xD8-0xDF
        '\u2021', '\u00B7', '\u201A', '\u201E', '\u2030', '\u00C2', '\u00CA', '\u00C1', // 0xE0-0xE7
        '\u00CB', '\u00C8', '\u00CD', '\u00CE', '\u00CF', '\u00CC', '\u00D3', '\u00D4', // 0xE8-0xEF
        '\uF8FF', '\u00D2', '\u00DA', '\u00DB', '\u00D9', '\u0131', '\u02C6', '\u02DC', // 0xF0-0xF7
        '\u00AF', '\u02D8', '\u02D9', '\u02DA', '\u00B8', '\u02DD', '\u02DB', '\u02C7', // 0xF8-0xFF
    ];

    /// <summary>
    ///     A <see cref="NameTable"/> with every field <see langword="null"/>: the font has no usable <c>name</c> table.
    /// </summary>
    public static readonly NameTable Empty = new(null, null, null, null);

    /// <summary>
    ///     Initializes a new instance of the <see cref="NameTable"/> class.
    /// </summary>
    /// <param name="familyName">The resolved family name.</param>
    /// <param name="subfamilyName">The resolved subfamily name.</param>
    /// <param name="fullName">The resolved full name.</param>
    /// <param name="postScriptName">The resolved PostScript name.</param>
    private NameTable(string? familyName, string? subfamilyName, string? fullName, string? postScriptName)
    {
        FamilyName = familyName;
        SubfamilyName = subfamilyName;
        FullName = fullName;
        PostScriptName = postScriptName;
    }

    /// <summary>
    ///     Gets the typographic family name (<c>nameID</c> 16) if present; otherwise the standard family name
    ///     (<c>nameID</c> 1); otherwise <see langword="null"/>.
    /// </summary>
    public string? FamilyName { get; }

    /// <summary>
    ///     Gets the typographic subfamily name (<c>nameID</c> 17) if present; otherwise the standard subfamily name
    ///     (<c>nameID</c> 2); otherwise <see langword="null"/>.
    /// </summary>
    public string? SubfamilyName { get; }

    /// <summary>
    ///     Gets the full font name (<c>nameID</c> 4), or <see langword="null"/>.
    /// </summary>
    public string? FullName { get; }

    /// <summary>
    ///     Gets the PostScript name (<c>nameID</c> 6), or <see langword="null"/>.
    /// </summary>
    public string? PostScriptName { get; }

    /// <summary>
    ///     Parses a <c>name</c> table and resolves the family, subfamily, full, and PostScript name strings.
    /// </summary>
    /// <param name="data">The data that holds the table (the font file, or a buffer that holds only the table). Must not be null.</param>
    /// <param name="tableOffset">The offset of the <c>name</c> table within <paramref name="data"/>.</param>
    /// <param name="tableLength">The length of the <c>name</c> table.</param>
    /// <returns>
    ///     A <see cref="NameTable"/> with every resolvable field populated, or <see cref="Empty"/> when the 6-byte header
    ///     of the table is too short or the declared record count does not fit the table.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="data"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when the range given by <paramref name="tableOffset"/> and <paramref name="tableLength"/> is negative or
    ///     not inside <paramref name="data"/>; the caller validates the range (the table directory does).
    /// </exception>
    public static NameTable Parse(byte[] data, int tableOffset, int tableLength)
    {
        SfntContainer.RequireRange(data, tableOffset, tableLength);
        if (tableLength < HeaderSize)
        {
            return Empty;
        }

        var count = SfntContainer.ReadUInt16(data, tableOffset + 2);
        var stringOffsetField = SfntContainer.ReadUInt16(data, tableOffset + 4);

        // The declared records must fit the table; otherwise the header itself is malformed
        var tableEnd = (long)tableOffset + tableLength;
        var recordsEnd = (long)tableOffset + HeaderSize + ((long)count * RecordSize);
        if (recordsEnd > tableEnd)
        {
            return Empty;
        }

        // One slot per (platform, name identifier): the first record, and the first record of the preferred language.
        // Deciding this while reading keeps the decoding work independent of the number of records.
        var windows = new Slot[SlotCount];
        var macintosh = new Slot[SlotCount];
        var stringAreaStart = (long)tableOffset + stringOffsetField;
        for (var index = 0; index < count; index++)
        {
            ReadRecord(data, tableOffset + HeaderSize + (index * RecordSize), stringAreaStart, tableOffset, tableEnd, windows, macintosh);
        }

        var familyName = Resolve(windows, macintosh, NameIdTypographicFamily) ?? Resolve(windows, macintosh, NameIdFamily);
        var subfamilyName = Resolve(windows, macintosh, NameIdTypographicSubfamily) ?? Resolve(windows, macintosh, NameIdSubfamily);
        var fullName = Resolve(windows, macintosh, NameIdFull);
        var postScriptName = Resolve(windows, macintosh, NameIdPostScript);
        return new NameTable(familyName, subfamilyName, fullName, postScriptName);
    }

    /// <summary>
    ///     Reads one name record and, when it is one of the six resolved identifiers on a decoded platform and its string
    ///     lies inside the table, offers its string to the slot of the platform.
    /// </summary>
    /// <param name="data">The data that holds the table.</param>
    /// <param name="recordOffset">The offset of the record.</param>
    /// <param name="stringAreaStart">The offset of the string storage area.</param>
    /// <param name="tableOffset">The offset of the table (the lowest valid string position).</param>
    /// <param name="tableEnd">The end of the table (the highest valid string end).</param>
    /// <param name="windows">The slots of the Windows records.</param>
    /// <param name="macintosh">The slots of the Macintosh records.</param>
    private static void ReadRecord(
        byte[] data,
        int recordOffset,
        long stringAreaStart,
        int tableOffset,
        long tableEnd,
        Slot[] windows,
        Slot[] macintosh)
    {
        var platformId = SfntContainer.ReadUInt16(data, recordOffset);
        var encodingId = SfntContainer.ReadUInt16(data, recordOffset + 2);
        var languageId = SfntContainer.ReadUInt16(data, recordOffset + 4);
        var nameId = SfntContainer.ReadUInt16(data, recordOffset + 6);
        var length = SfntContainer.ReadUInt16(data, recordOffset + 8);
        var offset = SfntContainer.ReadUInt16(data, recordOffset + 10);

        // Only six name identifiers are resolved; the others are skipped without decoding
        var slotIndex = SlotIndex(nameId);
        if (slotIndex < 0)
        {
            return;
        }

        // Only the two decoded platform and encoding combinations are used
        var isWindows = platformId == PlatformWindows && encodingId is EncodingWindowsUnicodeBmp or EncodingWindowsUnicodeFull;
        var isMacintosh = platformId == PlatformMacintosh && encodingId == EncodingMacRoman;
        if (!isWindows && !isMacintosh)
        {
            return;
        }

        // The string of this one record must lie inside the table; a bad record is skipped, not the whole table
        var stringStart = stringAreaStart + offset;
        var stringEnd = stringStart + length;
        if (stringStart < tableOffset || stringEnd > tableEnd)
        {
            return;
        }

        // Decode only when the record can become the first or the preferred candidate of its slot
        var slots = isWindows ? windows : macintosh;
        var preferredLanguage = isWindows ? LanguageWindowsUsEnglish : LanguageMacintoshEnglish;
        ref var slot = ref slots[slotIndex];
        var becomesFirst = slot.First is null;
        var becomesPreferred = languageId == preferredLanguage && slot.Preferred is null;
        if (!becomesFirst && !becomesPreferred)
        {
            return;
        }

        var value = isWindows
            ? Encoding.BigEndianUnicode.GetString(data, (int)stringStart, length)
            : DecodeMacRoman(data, (int)stringStart, length);
        if (becomesFirst)
        {
            slot.First = value;
        }

        if (becomesPreferred)
        {
            slot.Preferred = value;
        }
    }

    /// <summary>
    ///     Maps a name identifier to its slot index.
    /// </summary>
    /// <param name="nameId">The name identifier.</param>
    /// <returns>The slot index, or <c>-1</c> when the identifier is not one of the six that are resolved.</returns>
    private static int SlotIndex(int nameId) => nameId switch
    {
        NameIdFamily => 0,
        NameIdSubfamily => 1,
        NameIdFull => 2,
        NameIdPostScript => 3,
        NameIdTypographicFamily => 4,
        NameIdTypographicSubfamily => 5,
        _ => -1,
    };

    /// <summary>
    ///     Resolves one name identifier: the Windows record if there is one, otherwise the Macintosh record.
    /// </summary>
    /// <param name="windows">The slots of the Windows records.</param>
    /// <param name="macintosh">The slots of the Macintosh records.</param>
    /// <param name="nameId">The name identifier.</param>
    /// <returns>The string, or <see langword="null"/> when no decoded record exists.</returns>
    private static string? Resolve(Slot[] windows, Slot[] macintosh, int nameId)
    {
        var index = SlotIndex(nameId);
        return windows[index].Best ?? macintosh[index].Best;
    }

    /// <summary>
    ///     Decodes a Macintosh Roman string, one byte per character: bytes below <c>0x80</c> map to the same ASCII
    ///     character, and bytes from <c>0x80</c> up map through <see cref="MacRomanHighBytes"/>.
    /// </summary>
    /// <param name="data">The data that holds the string.</param>
    /// <param name="offset">The offset of the string.</param>
    /// <param name="length">The length of the string in bytes.</param>
    /// <returns>The decoded string.</returns>
    private static string DecodeMacRoman(byte[] data, int offset, int length)
    {
        var characters = new char[length];
        for (var index = 0; index < length; index++)
        {
            var value = data[offset + index];
            characters[index] = value < 0x80 ? (char)value : MacRomanHighBytes[value - 0x80];
        }

        return new string(characters);
    }

    /// <summary>
    ///     The state of one name identifier on one platform while the records are read.
    /// </summary>
    private struct Slot
    {
        /// <summary>
        ///     The string of the first usable record in table order, or <see langword="null"/>.
        /// </summary>
        public string? First;

        /// <summary>
        ///     The string of the first usable record in the preferred language, or <see langword="null"/>.
        /// </summary>
        public string? Preferred;

        /// <summary>
        ///     Gets the string that wins: the preferred-language record, otherwise the first record.
        /// </summary>
        public readonly string? Best => Preferred ?? First;
    }
}
