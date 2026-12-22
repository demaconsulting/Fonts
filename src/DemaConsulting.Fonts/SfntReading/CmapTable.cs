namespace DemaConsulting.Fonts;

/// <summary>
///     Parses a font's <c>cmap</c> table and resolves Unicode code points to glyph indices and to coverage, using only
///     format 4 (Unicode BMP) and format 12 (Unicode full repertoire) subtables.
/// </summary>
/// <remarks>
///     <para>
///     Subtable selection is priority-ordered and the first usable subtable wins: <c>(3,10)</c> format 12,
///     <c>(0,4)</c> or <c>(0,6)</c> format 12, <c>(3,1)</c> format 4, <c>(0,3)</c> format 4, then any other <c>(0,x)</c>
///     format 4, and finally the Windows Symbol encoding <c>(3,0)</c> format 4 as a last resort. Records of equal priority
///     are tried in table order. When the selected encoding record is the Windows Symbol <c>(3,0)</c> record, a plain
///     8-bit code (U+0020 to U+00FF) without a direct mapping
///     falls back to <c>U+F000 | code</c>, where symbol fonts store their glyphs; the interpretation follows the selected
///     record and not the bytes of the subtable, so a subtable that a Unicode record and a <c>(3,0)</c> record both
///     reference stays a plain Unicode map when the Unicode record is selected. Formats 0, 2, and 6 and every other
///     non-Unicode platform and encoding pair are never selected. If no supported subtable is usable, or the table itself
///     is too short or malformed, <see cref="GetGlyphIndex"/> returns <c>0</c> (<c>.notdef</c>) for every code point and
///     <see cref="Covers"/> returns <see langword="false"/>.
///     </para>
///     <para>
///     The table is untrusted input, so the work is bounded whatever the table declares: a format 12 subtable may not
///     declare more than <see cref="MaxFormat12Groups"/> groups, at most <see cref="MaxSubtablesTried"/> distinct
///     subtables are tried, and a format 4 lookup is a binary search, so a table cannot make parsing or lookups take time or
///     memory that grows with a declared count.
///     </para>
///     <para>
///     A parsed table keeps a reference to the array it was parsed from (a format 4 lookup reads its glyph id array from
///     it), so the caller passes an array that holds the table and not more than it wants to keep alive. Instances are
///     immutable, so they are safe to use from several threads at once.
///     </para>
/// </remarks>
internal sealed class CmapTable
{
    /// <summary>
    ///     The maximum <c>numGroups</c> that a format 12 subtable may declare before it is rejected as malformed. A
    ///     bounds-valid but adversarial count is otherwise used directly to size parallel arrays and could exhaust memory.
    ///     Real fonts, even those that cover the whole of Unicode, need at most a few thousand groups because each group
    ///     compresses a contiguous range of codes; 65536 is far more than any font needs and small enough (a few hundred
    ///     kilobytes of arrays) to allocate without concern.
    /// </summary>
    private const int MaxFormat12Groups = 65536;

    /// <summary>
    ///     The maximum number of distinct subtables whose parsing is attempted, in priority order. A real font has fewer
    ///     than ten encoding records; a table with tens of thousands of records that all fail to parse must not make the
    ///     parser work for each of them.
    /// </summary>
    private const int MaxSubtablesTried = 32;

    /// <summary>
    ///     The size in bytes of the <c>cmap</c> header (version and number of encoding records).
    /// </summary>
    private const int HeaderSize = 4;

    /// <summary>
    ///     The size in bytes of one encoding record (platform, encoding, subtable offset).
    /// </summary>
    private const int EncodingRecordSize = 8;

    /// <summary>
    ///     The highest Unicode code point (U+10FFFF).
    /// </summary>
    private const int MaxCodePoint = 0x10FFFF;

    /// <summary>
    ///     A <see cref="CmapTable"/> with no usable subtable: <see cref="GetGlyphIndex"/> always returns <c>0</c>. Used when
    ///     the font has no <c>cmap</c> table at all.
    /// </summary>
    public static readonly CmapTable Empty = new(null);

    /// <summary>
    ///     The lookup of the selected subtable, or <see langword="null"/> when no supported subtable was found.
    /// </summary>
    private readonly Func<int, int>? _lookup;

    /// <summary>
    ///     Initializes a new instance of the <see cref="CmapTable"/> class.
    /// </summary>
    /// <param name="lookup">The lookup of the selected subtable, or null for none.</param>
    private CmapTable(Func<int, int>? lookup)
    {
        _lookup = lookup;
    }

    /// <summary>
    ///     Parses a <c>cmap</c> table and selects the subtable of the highest priority that can be parsed.
    /// </summary>
    /// <param name="data">
    ///     The data that holds the table (the font file, or a buffer that holds only the table); the returned table keeps a
    ///     reference to it. Must not be null.
    /// </param>
    /// <param name="tableOffset">The offset of the <c>cmap</c> table within <paramref name="data"/>.</param>
    /// <param name="tableLength">The length of the <c>cmap</c> table.</param>
    /// <returns>
    ///     A <see cref="CmapTable"/> that wraps the selected subtable, or <see cref="Empty"/> when the table is too short
    ///     for its header or no candidate subtable can be parsed.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="data"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when the range given by <paramref name="tableOffset"/> and <paramref name="tableLength"/> is negative or
    ///     not inside <paramref name="data"/>; the caller validates the range (the table directory does).
    /// </exception>
    public static CmapTable Parse(byte[] data, int tableOffset, int tableLength)
    {
        SfntContainer.RequireRange(data, tableOffset, tableLength);
        if (tableLength < HeaderSize)
        {
            return Empty;
        }

        // The encoding records and at least the 4-byte header of one subtable must fit the table
        var numTables = SfntContainer.ReadUInt16(data, tableOffset + 2);
        var recordsEnd = (long)(2 * HeaderSize) + ((long)numTables * EncodingRecordSize);
        if (recordsEnd > tableLength)
        {
            return Empty;
        }

        // Collect the supported subtables, and try them in priority order (equal priorities in table order)
        var candidates = new List<(int Priority, int Record, int SubtableOffset, int Format, bool IsWindowsSymbol)>();
        CollectCandidates(data, tableOffset, tableLength, numTables, candidates);
        candidates.Sort((a, b) => a.Priority != b.Priority ? a.Priority.CompareTo(b.Priority) : a.Record.CompareTo(b.Record));

        var enclosingTableEnd = tableOffset + tableLength;
        var tried = new HashSet<int>();
        foreach (var candidate in candidates)
        {
            // The same subtable listed again under another record gives the same result, so it is tried once; and the
            // number of subtables that are tried is bounded
            if (!tried.Add(candidate.SubtableOffset))
            {
                continue;
            }

            if (tried.Count > MaxSubtablesTried)
            {
                break;
            }

            var subtableEnd = ComputeSubtableEnd(data, candidate.SubtableOffset, candidate.Format, enclosingTableEnd);
            if (subtableEnd == null)
            {
                continue;
            }

            var lookup = candidate.Format == 12
                ? TryParseFormat12(data, candidate.SubtableOffset, subtableEnd.Value)
                : TryParseFormat4(data, candidate.SubtableOffset, subtableEnd.Value);
            if (lookup != null)
            {
                // The symbol interpretation belongs to the encoding record that won, not to the bytes of the subtable:
                // one subtable that a Unicode record and a (3,0) record both reference is a Unicode map when the
                // Unicode record wins, and only the (3,0) record makes it a symbol map
                return new CmapTable(candidate.IsWindowsSymbol ? WrapSymbolLookup(lookup) : lookup);
            }
        }

        return Empty;
    }

    /// <summary>
    ///     Looks up the glyph index that is mapped to a Unicode code point.
    /// </summary>
    /// <param name="codepoint">The Unicode code point to look up.</param>
    /// <returns>
    ///     The mapped glyph index, or <c>0</c> (<c>.notdef</c>) when the code point is not mapped, is outside what the
    ///     selected subtable can hold, or no supported subtable is available.
    /// </returns>
    public int GetGlyphIndex(int codepoint) => _lookup?.Invoke(codepoint) ?? 0;

    /// <summary>
    ///     Reports whether the font has a glyph for a Unicode code point.
    /// </summary>
    /// <remarks>
    ///     A code point is covered when it maps to a glyph other than <c>.notdef</c>. Values that are not Unicode scalar
    ///     values (negative, above U+10FFFF, or a surrogate) are never covered, so a caller can pass any <see cref="int"/>.
    /// </remarks>
    /// <param name="codepoint">The Unicode code point.</param>
    /// <returns><see langword="true"/> when the font maps the code point to a glyph; otherwise <see langword="false"/>.</returns>
    public bool Covers(int codepoint)
    {
        if (codepoint is < 0 or > MaxCodePoint or (>= 0xD800 and <= 0xDFFF))
        {
            return false;
        }

        return GetGlyphIndex(codepoint) != 0;
    }

    /// <summary>
    ///     Wraps a symbol-subtable lookup so that a plain 8-bit code also resolves through U+F000 to U+F0FF.
    /// </summary>
    /// <param name="inner">The underlying lookup.</param>
    /// <returns>The wrapped lookup.</returns>
    private static Func<int, int> WrapSymbolLookup(Func<int, int> inner)
    {
        // Symbol-encoded fonts map their 8-bit codes into U+F000..U+F0FF; text in a symbol font contains the plain
        // 8-bit code, so both forms are accepted, and a direct hit wins
        return codepoint =>
        {
            var direct = inner(codepoint);
            return direct != 0 || codepoint is < 0x20 or > 0xFF ? direct : inner(0xF000 | codepoint);
        };
    }

    /// <summary>
    ///     Reads the encoding records and collects the supported candidate subtables.
    /// </summary>
    /// <param name="data">The data that holds the table.</param>
    /// <param name="tableOffset">The offset of the <c>cmap</c> table.</param>
    /// <param name="tableLength">The length of the <c>cmap</c> table.</param>
    /// <param name="numTables">The number of encoding records.</param>
    /// <param name="candidates">
    ///     Receives the supported candidates (priority, record index, offset, format, and whether the record is the
    ///     Windows Symbol <c>(3,0)</c> record).
    /// </param>
    private static void CollectCandidates(
        byte[] data,
        int tableOffset,
        int tableLength,
        int numTables,
        List<(int Priority, int Record, int SubtableOffset, int Format, bool IsWindowsSymbol)> candidates)
    {
        for (var index = 0; index < numTables; index++)
        {
            var recordOffset = tableOffset + HeaderSize + (index * EncodingRecordSize);
            var platformId = SfntContainer.ReadUInt16(data, recordOffset);
            var encodingId = SfntContainer.ReadUInt16(data, recordOffset + 2);
            var subtableOffset = SfntContainer.ReadInt32(data, recordOffset + 4);

            // The subtable offset is relative to the table; its first two bytes (the format) must lie inside the table
            if (subtableOffset < 0 || (long)subtableOffset + 2 > tableLength)
            {
                continue;
            }

            var absoluteSubtableOffset = tableOffset + subtableOffset;
            var format = SfntContainer.ReadUInt16(data, absoluteSubtableOffset);
            var priority = ClassifyPriority(platformId, encodingId, format);
            if (priority >= 0)
            {
                candidates.Add((priority, index, absoluteSubtableOffset, format, platformId == 3 && encodingId == 0));
            }
        }
    }

    /// <summary>
    ///     Computes the effective end of a candidate subtable, bounded by both the end of the enclosing <c>cmap</c> table
    ///     and the declared <c>length</c> of the subtable (offset +2, uint16, for format 4; offset +4, uint32, for format
    ///     12), so that a subtable cannot read past its own declared length into the bytes of the next one.
    /// </summary>
    /// <param name="data">The data that holds the table.</param>
    /// <param name="subtableOffset">The absolute offset of the subtable.</param>
    /// <param name="format">The format of the subtable (4 or 12).</param>
    /// <param name="enclosingTableEnd">The absolute end of the <c>cmap</c> table.</param>
    /// <returns>
    ///     The effective end, or <see langword="null"/> when the declared length field cannot be read inside the table or
    ///     the declared length does not fit the table.
    /// </returns>
    private static int? ComputeSubtableEnd(byte[] data, int subtableOffset, int format, int enclosingTableEnd)
    {
        long declaredLength;
        if (format == 12)
        {
            if ((long)subtableOffset + 8 > enclosingTableEnd)
            {
                return null;
            }

            declaredLength = SfntContainer.ReadUInt32(data, subtableOffset + 4);
        }
        else
        {
            if ((long)subtableOffset + 4 > enclosingTableEnd)
            {
                return null;
            }

            declaredLength = SfntContainer.ReadUInt16(data, subtableOffset + 2);
        }

        var subtableEnd = (long)subtableOffset + declaredLength;
        return subtableEnd > enclosingTableEnd ? null : (int)subtableEnd;
    }

    /// <summary>
    ///     Classifies the selection priority of a subtable (lower is preferred).
    /// </summary>
    /// <param name="platformId">The platform identifier.</param>
    /// <param name="encodingId">The encoding identifier.</param>
    /// <param name="format">The subtable format.</param>
    /// <returns>The priority, or <c>-1</c> when the combination is not a supported subtable.</returns>
    private static int ClassifyPriority(int platformId, int encodingId, int format)
    {
        if (platformId == 3 && encodingId == 10 && format == 12)
        {
            return 0;
        }

        if (platformId == 0 && (encodingId == 4 || encodingId == 6) && format == 12)
        {
            return 1;
        }

        if (platformId == 3 && encodingId == 1 && format == 4)
        {
            return 2;
        }

        if (platformId == 0 && encodingId == 3 && format == 4)
        {
            return 3;
        }

        if (platformId == 0 && format == 4)
        {
            return 4;
        }

        // Windows Symbol encoding (Wingdings, Webdings, Symbol): the lookup of these subtables, tracked by the caller as
        // symbol subtables, gets the U+F000 | code fallback
        if (platformId == 3 && encodingId == 0 && format == 4)
        {
            return 5;
        }

        return -1;
    }

    /// <summary>
    ///     Attempts to parse a format 4 (segment mapping to delta values) subtable.
    /// </summary>
    /// <param name="data">The data that holds the table.</param>
    /// <param name="offset">The absolute offset of the subtable.</param>
    /// <param name="tableEnd">The effective end of the subtable.</param>
    /// <returns>A lookup bound to the subtable, or <see langword="null"/> when the subtable is malformed or truncated.</returns>
    private static Func<int, int>? TryParseFormat4(byte[] data, int offset, int tableEnd)
    {
        if ((long)offset + 14 > tableEnd)
        {
            return null;
        }

        // segCountX2 is the byte count of an array of segCount 16-bit values, so it must be even; an odd value would
        // shift the parallel arrays out of alignment through truncating integer division
        var segCountX2 = SfntContainer.ReadUInt16(data, offset + 6);
        if (segCountX2 % 2 != 0)
        {
            return null;
        }

        var segCount = segCountX2 / 2;
        if (segCount == 0)
        {
            return null;
        }

        // The offset chain is computed in long arithmetic: an offset near int.MaxValue with a maximal segCountX2 would
        // otherwise wrap to a negative value that passes the bounds check
        var offsetChain = ComputeFormat4OffsetChain(offset, segCountX2, tableEnd);
        if (offsetChain == null)
        {
            return null;
        }

        var (endCodeOffset, startCodeOffset, idDeltaOffset, idRangeOffsetOffset, glyphIdArrayOffset) = offsetChain.Value;
        var endCodes = new int[segCount];
        var startCodes = new int[segCount];
        var idDeltas = new short[segCount];
        var idRangeOffsets = new ushort[segCount];
        for (var index = 0; index < segCount; index++)
        {
            endCodes[index] = SfntContainer.ReadUInt16(data, endCodeOffset + (index * 2));
            startCodes[index] = SfntContainer.ReadUInt16(data, startCodeOffset + (index * 2));
            idDeltas[index] = SfntContainer.ReadInt16(data, idDeltaOffset + (index * 2));
            idRangeOffsets[index] = SfntContainer.ReadUInt16(data, idRangeOffsetOffset + (index * 2));
        }

        // Validate the segment ordering that the lookup relies on: each segment's startCode does not exceed its endCode,
        // the segments are strictly increasing by endCode and do not overlap, and the last segment is the mandatory
        // 0xFFFF/0xFFFF terminator. A malformed subtable is rejected so that the search cannot return a glyph index that
        // comes from garbage data.
        for (var index = 0; index < segCount; index++)
        {
            if (startCodes[index] > endCodes[index])
            {
                return null;
            }

            if (index > 0 && (endCodes[index - 1] >= endCodes[index] || startCodes[index] <= endCodes[index - 1]))
            {
                return null;
            }
        }

        if (endCodes[segCount - 1] != 0xFFFF || startCodes[segCount - 1] != 0xFFFF)
        {
            return null;
        }

        var segments = new Format4Segments(
            endCodes, startCodes, idDeltas, idRangeOffsets, idRangeOffsetOffset, glyphIdArrayOffset, tableEnd);
        return codepoint => LookupFormat4(codepoint, segments, data);
    }

    /// <summary>
    ///     The parsed and validated segment arrays and positions of a format 4 subtable.
    /// </summary>
    /// <param name="EndCodes">The segment end codes (strictly increasing, the last one is 0xFFFF).</param>
    /// <param name="StartCodes">The segment start codes.</param>
    /// <param name="IdDeltas">The segment id deltas.</param>
    /// <param name="IdRangeOffsets">The segment id range offsets.</param>
    /// <param name="IdRangeOffsetOffset">The position of the idRangeOffset array.</param>
    /// <param name="GlyphIdArrayOffset">The position of the glyph id array.</param>
    /// <param name="TableEnd">The effective end of the subtable.</param>
    private readonly record struct Format4Segments(
        int[] EndCodes,
        int[] StartCodes,
        short[] IdDeltas,
        ushort[] IdRangeOffsets,
        int IdRangeOffsetOffset,
        int GlyphIdArrayOffset,
        int TableEnd);

    /// <summary>
    ///     Resolves one code point through a validated format 4 subtable: a binary search for the segment, then the
    ///     indirect glyph id array lookup that the format defines.
    /// </summary>
    /// <remarks>
    ///     The segments are validated to be strictly increasing by <c>endCode</c> and to end with <c>0xFFFF</c>, so the
    ///     first segment whose <c>endCode</c> is not below the code point is found by bisection (the format specifies a
    ///     linear scan for the same segment; the result is identical). The search makes a lookup O(log n) instead of O(n),
    ///     so probing every code point of a font with thousands of segments stays cheap.
    /// </remarks>
    /// <param name="codepoint">The code point.</param>
    /// <param name="segments">The validated segments of the subtable.</param>
    /// <param name="data">The data that holds the subtable.</param>
    /// <returns>The glyph index, or <c>0</c> (<c>.notdef</c>) when the code point is unmapped or malformed.</returns>
    private static int LookupFormat4(int codepoint, Format4Segments segments, byte[] data)
    {
        if (codepoint is < 0 or > 0xFFFF)
        {
            return 0;
        }

        // The first segment whose endCode is at least the code point (the last segment ends at 0xFFFF, so one exists)
        var endCodes = segments.EndCodes;
        var low = 0;
        var high = endCodes.Length - 1;
        while (low < high)
        {
            var middle = low + ((high - low) / 2);
            if (endCodes[middle] < codepoint)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        var segment = low;
        if (codepoint < segments.StartCodes[segment])
        {
            return 0;
        }

        if (segments.IdRangeOffsets[segment] == 0)
        {
            return (codepoint + segments.IdDeltas[segment]) & 0xFFFF;
        }

        var glyphIndexAddress = ComputeFormat4GlyphIndexAddress(
            segments.IdRangeOffsetOffset,
            segment,
            segments.IdRangeOffsets[segment],
            codepoint,
            segments.StartCodes[segment],
            segments.GlyphIdArrayOffset,
            segments.TableEnd);
        if (glyphIndexAddress == null)
        {
            return 0;
        }

        var glyphId = SfntContainer.ReadUInt16(data, (int)glyphIndexAddress.Value);
        return glyphId == 0 ? 0 : (glyphId + segments.IdDeltas[segment]) & 0xFFFF;
    }

    /// <summary>
    ///     Computes the format 4 offset chain (the positions of the endCode, startCode, idDelta, idRangeOffset, and
    ///     glyphIdArray arrays) and validates that every position fits within <paramref name="tableEnd"/>.
    /// </summary>
    /// <remarks>
    ///     A separate, pure-arithmetic helper so that the computation can be tested against adversarial offsets without a
    ///     backing array of the size that those positions describe. The sums are computed in <see langword="long"/>
    ///     arithmetic because an offset near <see cref="int.MaxValue"/> with a maximal <paramref name="segCountX2"/>
    ///     (65534) would overflow 32-bit addition, wrap to a negative value, and pass a bounds check that was not widened.
    /// </remarks>
    /// <param name="offset">The position of the subtable in the data.</param>
    /// <param name="segCountX2">The declared <c>segCountX2</c> field.</param>
    /// <param name="tableEnd">The effective end of the subtable.</param>
    /// <returns>
    ///     The five positions, or <see langword="null"/> when the position of the glyph id array lies beyond
    ///     <paramref name="tableEnd"/>.
    /// </returns>
    internal static (int EndCodeOffset, int StartCodeOffset, int IdDeltaOffset, int IdRangeOffsetOffset, int GlyphIdArrayOffset)?
        ComputeFormat4OffsetChain(int offset, int segCountX2, int tableEnd)
    {
        var endCodeOffset = (long)offset + 14;
        var startCodeOffset = endCodeOffset + segCountX2 + 2; // +2 skips reservedPad
        var idDeltaOffset = startCodeOffset + segCountX2;
        var idRangeOffsetOffset = idDeltaOffset + segCountX2;
        var glyphIdArrayOffset = idRangeOffsetOffset + segCountX2;
        if (glyphIdArrayOffset > tableEnd)
        {
            return null;
        }

        // Every position is within [offset, tableEnd] now, and tableEnd is an int, so each fits back into an int
        return ((int)endCodeOffset, (int)startCodeOffset, (int)idDeltaOffset, (int)idRangeOffsetOffset, (int)glyphIdArrayOffset);
    }

    /// <summary>
    ///     Computes the indirect glyph index address of a format 4 segment
    ///     (<c>idRangeOffsetOffset + segmentIndex * 2 + idRangeOffset + 2 * (codepoint - startCode)</c>) and validates that
    ///     it lies within <c>[glyphIdArrayOffset, tableEnd)</c>.
    /// </summary>
    /// <remarks>
    ///     A separate, pure-arithmetic helper (like <see cref="ComputeFormat4OffsetChain"/>) so that it can be tested
    ///     against adversarial positions without a backing array. It is computed in <see langword="long"/> arithmetic
    ///     because the sum of a position near <see cref="int.MaxValue"/>, a maximal <paramref name="idRangeOffset"/>
    ///     (0xFFFF), and the code point delta would overflow 32-bit addition and wrap to a negative index.
    /// </remarks>
    /// <param name="idRangeOffsetOffset">The position of the <c>idRangeOffset</c> array.</param>
    /// <param name="segmentIndex">The index of the segment.</param>
    /// <param name="idRangeOffset">The <c>idRangeOffset</c> value of the segment.</param>
    /// <param name="codepoint">The code point being looked up.</param>
    /// <param name="startCode">The <c>startCode</c> value of the segment.</param>
    /// <param name="glyphIdArrayOffset">The position of the glyph id array.</param>
    /// <param name="tableEnd">The effective end of the subtable.</param>
    /// <returns>
    ///     The address, or <see langword="null"/> when it lies outside <c>[glyphIdArrayOffset, tableEnd)</c> (allowing for
    ///     the two bytes of the glyph id).
    /// </returns>
    internal static long? ComputeFormat4GlyphIndexAddress(
        int idRangeOffsetOffset, int segmentIndex, int idRangeOffset, int codepoint, int startCode, int glyphIdArrayOffset, int tableEnd)
    {
        var glyphIndexAddress = (long)idRangeOffsetOffset + (segmentIndex * 2) + idRangeOffset + (2L * (codepoint - startCode));
        return glyphIndexAddress < glyphIdArrayOffset || glyphIndexAddress + 2 > tableEnd ? null : glyphIndexAddress;
    }

    /// <summary>
    ///     Attempts to parse a format 12 (segmented coverage) subtable.
    /// </summary>
    /// <param name="data">The data that holds the table.</param>
    /// <param name="offset">The absolute offset of the subtable.</param>
    /// <param name="tableEnd">The effective end of the subtable.</param>
    /// <returns>A lookup bound to the subtable, or <see langword="null"/> when the subtable is malformed or truncated.</returns>
    private static Func<int, int>? TryParseFormat12(byte[] data, int offset, int tableEnd)
    {
        if ((long)offset + 16 > tableEnd)
        {
            return null;
        }

        // Reject an excessive group count before any bounds arithmetic or allocation: a count can pass the bounds check
        // below by being paired with a large but self-consistent declared size, and would then size the arrays
        var numGroups = SfntContainer.ReadUInt32(data, offset + 12);
        if (numGroups > MaxFormat12Groups)
        {
            return null;
        }

        var groupsEnd = (long)offset + 16 + ((long)numGroups * 12);
        if (groupsEnd > tableEnd)
        {
            return null;
        }

        // Three parallel arrays: with the group count bounded, the footprint is a few hundred kilobytes either way
        var starts = new uint[numGroups];
        var ends = new uint[numGroups];
        var startGlyphIds = new uint[numGroups];
        for (var index = 0; index < starts.Length; index++)
        {
            var groupOffset = offset + 16 + (index * 12);
            starts[index] = SfntContainer.ReadUInt32(data, groupOffset);
            ends[index] = SfntContainer.ReadUInt32(data, groupOffset + 4);
            startGlyphIds[index] = SfntContainer.ReadUInt32(data, groupOffset + 8);
        }

        // Validate the group ordering that the binary search relies on: start does not exceed end, the groups are strictly
        // increasing and do not overlap, and no group ends beyond U+10FFFF (the highest code point of Unicode)
        for (var index = 0; index < starts.Length; index++)
        {
            if (starts[index] > ends[index])
            {
                return null;
            }

            if (index > 0 && ends[index - 1] >= starts[index])
            {
                return null;
            }

            if (ends[index] > MaxCodePoint)
            {
                return null;
            }
        }

        return codepoint => LookupFormat12(codepoint, starts, ends, startGlyphIds);
    }

    /// <summary>
    ///     Resolves one code point through a validated format 12 subtable with a binary search over the groups.
    /// </summary>
    /// <param name="codepoint">The code point.</param>
    /// <param name="starts">The group start codes.</param>
    /// <param name="ends">The group end codes.</param>
    /// <param name="startGlyphIds">The glyph index of the first code of each group.</param>
    /// <returns>The glyph index, or <c>0</c> (<c>.notdef</c>) when the code point is unmapped or malformed.</returns>
    private static int LookupFormat12(int codepoint, uint[] starts, uint[] ends, uint[] startGlyphIds)
    {
        if (codepoint < 0)
        {
            return 0;
        }

        var code = (uint)codepoint;
        var low = 0;
        var high = starts.Length - 1;
        while (low <= high)
        {
            var middle = low + ((high - low) / 2);
            if (code < starts[middle])
            {
                high = middle - 1;
            }
            else if (code > ends[middle])
            {
                low = middle + 1;
            }
            else
            {
                // The sum is computed in long arithmetic: a large startGlyphId plus the offset in the group could wrap
                // modulo 2^32 into a small, plausible, and wrong glyph index. Any result that is not a non-negative int
                // is rejected instead of truncated.
                var glyphId = (long)startGlyphIds[middle] + (code - starts[middle]);
                return glyphId > int.MaxValue ? 0 : (int)glyphId;
            }
        }

        return 0;
    }
}
