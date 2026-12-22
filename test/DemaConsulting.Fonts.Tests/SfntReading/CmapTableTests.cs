using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for <see cref="CmapTable"/>.
/// </summary>
public class CmapTableTests
{
    /// <summary>
    ///     Builds the bytes of a format 4 subtable from raw arrays, so that a test can state exactly which rule of the
    ///     format a subtable breaks.
    /// </summary>
    /// <param name="segCountX2">The declared <c>segCountX2</c> field.</param>
    /// <param name="endCodes">The <c>endCode</c> array.</param>
    /// <param name="startCodes">The <c>startCode</c> array.</param>
    /// <param name="idDeltas">The <c>idDelta</c> array.</param>
    /// <param name="idRangeOffsets">The <c>idRangeOffset</c> array.</param>
    /// <param name="glyphIdArray">The <c>glyphIdArray</c> values, if any.</param>
    /// <param name="declaredLength">
    ///     The declared <c>length</c> field, or <see langword="null"/> for the length that the arrays occupy.
    /// </param>
    /// <returns>The subtable.</returns>
    private static byte[] Format4Subtable(
        int segCountX2,
        int[] endCodes,
        int[] startCodes,
        int[] idDeltas,
        int[] idRangeOffsets,
        int[]? glyphIdArray = null,
        int? declaredLength = null)
    {
        var glyphIds = glyphIdArray ?? Array.Empty<int>();
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt16(buffer, 4); // format
        SyntheticFontBuilder.WriteUInt16(buffer, declaredLength ?? (16 + (endCodes.Length * 8) + (glyphIds.Length * 2)));
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // language
        SyntheticFontBuilder.WriteUInt16(buffer, segCountX2);
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // searchRange
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // entrySelector
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // rangeShift
        endCodes.ToList().ForEach(value => SyntheticFontBuilder.WriteUInt16(buffer, value));
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // reservedPad
        startCodes.ToList().ForEach(value => SyntheticFontBuilder.WriteUInt16(buffer, value));
        idDeltas.ToList().ForEach(value => SyntheticFontBuilder.WriteInt16(buffer, value));
        idRangeOffsets.ToList().ForEach(value => SyntheticFontBuilder.WriteUInt16(buffer, value));
        glyphIds.ToList().ForEach(value => SyntheticFontBuilder.WriteUInt16(buffer, value));
        return buffer.ToArray();
    }

    /// <summary>
    ///     Builds a <c>cmap</c> table from encoding records whose subtables follow the records one after the other.
    /// </summary>
    /// <param name="records">The platform, encoding, and subtable bytes of each record, in record order.</param>
    /// <returns>The table.</returns>
    private static byte[] CmapOf(params (int Platform, int Encoding, byte[] Subtable)[] records)
    {
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // version
        SyntheticFontBuilder.WriteUInt16(buffer, records.Length);
        var offset = 4 + (records.Length * 8);
        foreach (var (platform, encoding, subtable) in records)
        {
            SyntheticFontBuilder.WriteUInt16(buffer, platform);
            SyntheticFontBuilder.WriteUInt16(buffer, encoding);
            SyntheticFontBuilder.WriteUInt32(buffer, (uint)offset);
            offset += subtable.Length;
        }

        foreach (var (_, _, subtable) in records)
        {
            buffer.AddRange(subtable);
        }

        return buffer.ToArray();
    }

    /// <summary>
    ///     Builds a <c>cmap</c> table with one encoding record at the given subtable offset and the given bytes after the
    ///     record, so that a test can place the subtable offset anywhere.
    /// </summary>
    /// <param name="subtableOffset">The declared subtable offset.</param>
    /// <param name="padding">The number of zero bytes after the record.</param>
    /// <returns>The table.</returns>
    private static byte[] CmapWithRecordOffset(uint subtableOffset, int padding)
    {
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // version
        SyntheticFontBuilder.WriteUInt16(buffer, 1); // numTables
        SyntheticFontBuilder.WriteUInt16(buffer, 3); // platformId
        SyntheticFontBuilder.WriteUInt16(buffer, 1); // encodingId
        SyntheticFontBuilder.WriteUInt32(buffer, subtableOffset);
        buffer.AddRange(new byte[padding]);
        return buffer.ToArray();
    }

    /// <summary>
    ///     Proves that a format 4 subtable resolves mapped BMP code points.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_BmpLookup_ReturnsMappedGlyphIndex()
    {
        // Arrange: a format 4 subtable that maps two BMP code points
        var table = SyntheticFontBuilder.CmapFormat4(3, 1, new[] { (65, 3), (66, 4) });

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: both code points resolve to their glyph indices
        Assert.Equal(3, cmap.GetGlyphIndex(65));
        Assert.Equal(4, cmap.GetGlyphIndex(66));
    }

    /// <summary>
    ///     Proves that an unmapped code point resolves to glyph zero.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_UnmappedCodepoint_ReturnsZero()
    {
        // Arrange: a format 4 subtable that maps a single code point
        var table = SyntheticFontBuilder.CmapFormat4(3, 1, new[] { (65, 3) });

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: a code point that is absent resolves to glyph index zero
        Assert.Equal(0, cmap.GetGlyphIndex(999));
    }

    /// <summary>
    ///     Proves that a format 4 subtable can resolve through the glyph id array.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_IdRangeOffsetIntoGlyphIdArray_ReturnsArrayGlyphPlusDelta()
    {
        // Arrange: a segment for the codes 10 to 12 whose glyphs come from the glyph id array (idRangeOffset 4 = two 16-bit
        // slots: the idRangeOffset entry of the terminator, then the array) and whose idDelta is 100; the terminator
        // segment follows
        var subtable = Format4Subtable(
            segCountX2: 4,
            endCodes: new[] { 12, 0xFFFF },
            startCodes: new[] { 10, 0xFFFF },
            idDeltas: new[] { 100, 1 },
            idRangeOffsets: new[] { 4, 0 },
            glyphIdArray: new[] { 7, 0, 9 });
        var table = CmapOf((3, 1, subtable));

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: array entries are offset by the delta, and an array entry of zero stays glyph zero
        Assert.Equal(107, cmap.GetGlyphIndex(10));
        Assert.Equal(0, cmap.GetGlyphIndex(11));
        Assert.Equal(109, cmap.GetGlyphIndex(12));
        Assert.Equal(0, cmap.GetGlyphIndex(13));
    }

    /// <summary>
    ///     Proves that a format 12 subtable resolves supplementary plane code points.
    /// </summary>
    [Fact]
    public void CmapTable_Format12_SupplementaryPlaneLookup_ReturnsMappedGlyphIndex()
    {
        // Arrange: a format 12 subtable that maps a single supplementary plane code point
        var table = SyntheticFontBuilder.CmapFormat12(3, 10, new[] { (0x1F600u, 0x1F600u, 5u) });

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the code point resolves to its glyph index
        Assert.Equal(5, cmap.GetGlyphIndex(0x1F600));
    }

    /// <summary>
    ///     Proves that a format 12 group maps a range of code points to consecutive glyphs.
    /// </summary>
    [Fact]
    public void CmapTable_Format12_GroupRange_ReturnsOffsetGlyphIndex()
    {
        // Arrange: a format 12 subtable with one group of code points
        var table = SyntheticFontBuilder.CmapFormat12(3, 10, new[] { (0x100u, 0x110u, 50u) });

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: a code point in the group resolves with the group's offset and one beyond it does not
        Assert.Equal(55, cmap.GetGlyphIndex(0x105));
        Assert.Equal(0, cmap.GetGlyphIndex(0x111));
    }

    /// <summary>
    ///     Proves that the (3,10) format 12 subtable is selected.
    /// </summary>
    [Fact]
    public void CmapTable_Platform3Encoding10Format12_HighestPriority_ReturnsMappedGlyphIndex()
    {
        // Arrange: a (3,10) format 12 subtable, the highest priority that is recognized
        var table = SyntheticFontBuilder.CmapFormat12(3, 10, new[] { (65u, 65u, 9u) });

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the subtable is selected and the lookup is correct
        Assert.Equal(9, cmap.GetGlyphIndex(65));
    }

    /// <summary>
    ///     Proves the priority order between subtables of different kinds.
    /// </summary>
    [Fact]
    public void CmapTable_SeveralSubtables_SelectsByPriority()
    {
        // Arrange: records in the reverse of the priority order: (0,3) format 4, (3,1) format 4, (0,4) format 12, and
        // (3,10) format 12, each mapping the code point 65 to a different glyph
        var table = CmapOf(
            (0, 3, Format4Subtable(2, new[] { 0xFFFF }, new[] { 0xFFFF }, new[] { 1 }, new[] { 0 })),
            (3, 1, Format4Subtable(2, new[] { 0xFFFF }, new[] { 0xFFFF }, new[] { 1 }, new[] { 0 })),
            (0, 4, Format12Subtable((65, 65, 40))),
            (3, 10, Format12Subtable((65, 65, 50))));

        // Act: parse the cmap table, and then the same table without the (3,10) record
        var cmap = CmapTable.Parse(table, 0, table.Length);
        var withoutBest = CmapOf(
            (0, 3, Format4Subtable(2, new[] { 0xFFFF }, new[] { 0xFFFF }, new[] { 1 }, new[] { 0 })),
            (0, 4, Format12Subtable((65, 65, 40))));
        var second = CmapTable.Parse(withoutBest, 0, withoutBest.Length);

        // Assert: (3,10) wins over (0,4), which wins over the format 4 subtables
        Assert.Equal(50, cmap.GetGlyphIndex(65));
        Assert.Equal(40, second.GetGlyphIndex(65));
    }

    /// <summary>
    ///     Proves that records of equal priority are tried in table order.
    /// </summary>
    [Fact]
    public void CmapTable_EqualPriority_FirstRecordInTableOrderWins()
    {
        // Arrange: two Unicode platform format 4 subtables of the same priority that map the code point 65 differently
        var first = SyntheticFontBuilder.CmapFormat4(0, 1, new[] { (65, 5) });
        var second = SyntheticFontBuilder.CmapFormat4(0, 2, new[] { (65, 6) });
        var table = CmapOf((0, 1, first.Skip(12).ToArray()), (0, 2, second.Skip(12).ToArray()));

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the first record wins
        Assert.Equal(5, cmap.GetGlyphIndex(65));
    }

    /// <summary>
    ///     Proves that a subtable of a platform and encoding that is not supported is never selected.
    /// </summary>
    [Fact]
    public void CmapTable_NoSupportedSubtable_GetGlyphIndexReturnsZero()
    {
        // Arrange: a format 4 subtable under the platform and encoding (1,0), classic Macintosh Roman, which is never
        // selected whatever the format
        var table = SyntheticFontBuilder.CmapFormat4(1, 0, new[] { (65, 3) });

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: with no supported subtable, lookups resolve to glyph index zero
        Assert.Equal(0, cmap.GetGlyphIndex(65));
    }

    /// <summary>
    ///     Builds the bytes of a format 12 subtable.
    /// </summary>
    /// <param name="groups">The first code, last code, and first glyph of each group.</param>
    /// <returns>The subtable.</returns>
    private static byte[] Format12Subtable(params (uint Start, uint End, uint StartGlyphId)[] groups) =>
        SyntheticFontBuilder.CmapFormat12(3, 10, groups).Skip(12).ToArray();

    /// <summary>
    ///     Proves that a (3,0) symbol subtable also resolves plain 8-bit codes through U+F000.
    /// </summary>
    [Fact]
    public void CmapTable_SymbolSubtable_PlainEightBitCodeResolvesViaPrivateUseArea()
    {
        // Arrange: a symbol subtable that stores its glyph at U+F0E0
        var table = SyntheticFontBuilder.CmapFormat4(3, 0, new[] { (0xF0E0, 7) });

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: both the plain code and the private-use code resolve, and a neighbor does not
        Assert.Equal(7, cmap.GetGlyphIndex(0xE0));
        Assert.Equal(7, cmap.GetGlyphIndex(0xF0E0));
        Assert.Equal(0, cmap.GetGlyphIndex(0xE1));
    }

    /// <summary>
    ///     Proves that the symbol fallback applies only to U+0020 to U+00FF and that a direct hit wins.
    /// </summary>
    [Fact]
    public void CmapTable_SymbolSubtable_OutOfRangeCodesNotRemappedAndDirectHitWins()
    {
        // Arrange: a symbol subtable with glyphs at U+F01F, U+F100, U+0041, and U+F041
        var table = SyntheticFontBuilder.CmapFormat4(3, 0, new[] { (0xF01F, 3), (0xF100, 4), (0x41, 2), (0xF041, 9) });

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: codes below U+0020 and above U+00FF are not remapped, and a direct mapping beats the remapped code
        Assert.Equal(0, cmap.GetGlyphIndex(0x1F));
        Assert.Equal(0, cmap.GetGlyphIndex(0x100));
        Assert.Equal(3, cmap.GetGlyphIndex(0xF01F));
        Assert.Equal(2, cmap.GetGlyphIndex(0x41));
        Assert.Equal(9, cmap.GetGlyphIndex(0xF041));
    }

    /// <summary>
    ///     Proves that a (3,1) Unicode subtable is preferred to a (3,0) symbol subtable.
    /// </summary>
    [Fact]
    public void CmapTable_SymbolAndUnicodeSubtables_PrefersUnicodeSubtable()
    {
        // Arrange: a symbol subtable listed first and a Unicode subtable second
        var symbol = SyntheticFontBuilder.CmapFormat4(3, 0, new[] { (0xF041, 9), (0xF042, 8) }).Skip(12).ToArray();
        var unicode = SyntheticFontBuilder.CmapFormat4(3, 1, new[] { (0x41, 5) }).Skip(12).ToArray();
        var table = CmapOf((3, 0, symbol), (3, 1, unicode));

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the Unicode subtable is used and the symbol remapping is not applied to it
        Assert.Equal(5, cmap.GetGlyphIndex(0x41));
        Assert.Equal(0, cmap.GetGlyphIndex(0x42));
    }

    /// <summary>
    ///     Proves that the empty table maps nothing.
    /// </summary>
    [Fact]
    public void CmapTable_Empty_GetGlyphIndexReturnsZero()
    {
        // Arrange/Act: use the empty cmap table
        // Assert: any lookup resolves to glyph index zero
        Assert.Equal(0, CmapTable.Empty.GetGlyphIndex(65));
    }

    /// <summary>
    ///     Proves that a table that is too short for its header maps nothing.
    /// </summary>
    [Fact]
    public void CmapTable_TruncatedTable_GetGlyphIndexReturnsZero()
    {
        // Arrange/Act: parse a table too short to contain a header
        var cmap = CmapTable.Parse(new byte[] { 0, 0 }, 0, 2);

        // Assert: parsing tolerates it and lookups resolve to glyph index zero
        Assert.Equal(0, cmap.GetGlyphIndex(65));
    }

    /// <summary>
    ///     Proves that a subtable offset far beyond the table is tolerated.
    /// </summary>
    [Fact]
    public void CmapTable_MalformedSubtableOffset_GetGlyphIndexReturnsZero()
    {
        // Arrange: a header whose only subtable offset points far past the table end (padded so that the record check is
        // reached)
        var data = CmapWithRecordOffset(100000, 4);

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(data, 0, data.Length);

        // Assert: the offset is tolerated and lookups resolve to glyph index zero
        Assert.Equal(0, cmap.GetGlyphIndex(65));
    }

    /// <summary>
    ///     Proves that a subtable offset near int.MaxValue does not wrap around the bounds check.
    /// </summary>
    [Fact]
    public void CmapTable_SubtableOffsetNearIntMaxValue_GetGlyphIndexReturnsZero()
    {
        // Arrange: a subtable offset near int.MaxValue, so that a naive "offset + 2 > length" check would wrap to a
        // negative value and pass; the table is padded to the length at which the records fit, so that the per-record
        // offset check is reached
        var data = CmapWithRecordOffset(0x7FFFFFFF, 4);

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(data, 0, data.Length);

        // Assert: the offset is rejected, not wrapped, and lookups resolve to glyph index zero without an exception
        Assert.Equal(0, cmap.GetGlyphIndex(65));
    }

    /// <summary>
    ///     Proves that a subtable cannot read past its own declared length.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_DeclaredLengthShorterThanEnclosingTable_IsRejected()
    {
        // Arrange: a subtable whose declared length (20) covers only the header, the endCodes, and the reserved pad, and
        // whose following bytes (present in the table, as the next subtable's would be) hold a "foreign" mapping of the
        // code point 65 to glyph 999
        var subtable = Format4Subtable(
            segCountX2: 4,
            endCodes: new[] { 65, 0xFFFF },
            startCodes: new[] { 65, 0xFFFF },
            idDeltas: new[] { 934, 1 },
            idRangeOffsets: new[] { 0, 0 },
            declaredLength: 20);
        var table = CmapOf((3, 1, subtable));

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the declared length is enforced, so the subtable is rejected and the foreign glyph is not returned
        Assert.Equal(0, cmap.GetGlyphIndex(65));
    }

    /// <summary>
    ///     Proves that an odd segCountX2 is rejected instead of being truncated.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_OddSegCountX2_IsRejected()
    {
        // Arrange: a subtable that declares an odd segCountX2 (5). A decoder that truncates segCount to 2 but keeps the odd
        // value for the array base offsets shifts the parallel arrays by one byte and can still produce a bogus lookup.
        // The bytes are laid out for exactly that misalignment.
        var buffer = new List<byte> { 0, 0, 0, 1, 0, 3, 0, 1 };
        SyntheticFontBuilder.WriteUInt32(buffer, 12); // subtable offset
        SyntheticFontBuilder.WriteUInt16(buffer, 4); // format
        SyntheticFontBuilder.WriteUInt16(buffer, 36); // declared length
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // language
        SyntheticFontBuilder.WriteUInt16(buffer, 5); // segCountX2: odd, malformed
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // searchRange
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // entrySelector
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // rangeShift
        SyntheticFontBuilder.WriteUInt16(buffer, 65); // endCodes[0]
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // endCodes[1]
        buffer.AddRange(new byte[3]); // unread gap before the misaligned startCode array
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // startCodes[0]
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // startCodes[1]
        buffer.Add(0); // unread gap before the misaligned idDelta array
        SyntheticFontBuilder.WriteUInt16(buffer, 500); // idDeltas[0]: (65 + 500) would give glyph 565
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // idDeltas[1]
        buffer.Add(0); // unread gap before the misaligned idRangeOffset array
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // idRangeOffsets[0]
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // idRangeOffsets[1]
        buffer.Add(0); // pad to the declared length
        var data = buffer.ToArray();

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(data, 0, data.Length);

        // Assert: the odd count is rejected, so the misaligned glyph index 565 is never returned
        Assert.Equal(0, cmap.GetGlyphIndex(65));
    }

    /// <summary>
    ///     Proves that a subtable with no segments is rejected.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_ZeroSegments_IsRejected()
    {
        // Arrange: a format 4 subtable that declares no segment at all
        var subtable = Format4Subtable(0, Array.Empty<int>(), Array.Empty<int>(), Array.Empty<int>(), Array.Empty<int>());
        var table = CmapOf((3, 1, subtable));

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: there is no usable subtable
        Assert.Same(CmapTable.Empty, cmap);
    }

    /// <summary>
    ///     Proves that a segment whose start exceeds its end is rejected and the next candidate is used.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_SegmentStartCodeExceedsEndCode_IsRejected()
    {
        // Arrange: a higher-priority (3,1) subtable whose only real segment has start 50 above end 10, and a
        // lower-priority (0,3) subtable that validly maps the code point 200 to glyph 7
        var malformed = Format4Subtable(4, new[] { 10, 0xFFFF }, new[] { 50, 0xFFFF }, new[] { 1, 1 }, new[] { 0, 0 });
        var valid = Format4Subtable(4, new[] { 200, 0xFFFF }, new[] { 200, 0xFFFF }, new[] { 7 - 200, 1 }, new[] { 0, 0 });
        var table = CmapOf((3, 1, malformed), (0, 3, valid));

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the malformed subtable is rejected, so the valid fallback is used
        Assert.Equal(7, cmap.GetGlyphIndex(200));
    }

    /// <summary>
    ///     Proves that segments that are not in increasing order are rejected.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_SegmentsNotStrictlyIncreasing_IsRejected()
    {
        // Arrange: three segments whose end codes are 100, then 50 (out of order), then the terminator
        var subtable = Format4Subtable(6, new[] { 100, 50, 0xFFFF }, new[] { 0, 0, 0xFFFF }, new[] { 0, 0, 1 }, new[] { 0, 0, 0 });
        var table = CmapOf((3, 1, subtable));

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the out-of-order segments are rejected
        Assert.Equal(0, cmap.GetGlyphIndex(60));
    }

    /// <summary>
    ///     Proves that a subtable without the 0xFFFF terminator is rejected.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_MissingTerminatorSegment_IsRejected()
    {
        // Arrange: one otherwise well-formed segment whose end code is 100, not the mandatory 0xFFFF
        var subtable = Format4Subtable(2, new[] { 100 }, new[] { 0 }, new[] { 5 }, new[] { 0 });
        var table = CmapOf((3, 1, subtable));

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the missing terminator is rejected
        Assert.Equal(0, cmap.GetGlyphIndex(10));
    }

    /// <summary>
    ///     Proves that a terminator whose start is not 0xFFFF is rejected.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_TerminatorStartCodeNotFFFF_IsRejected()
    {
        // Arrange: one segment whose end is 0xFFFF but whose start is 0, a "catch-all" segment instead of the sentinel
        var subtable = Format4Subtable(2, new[] { 0xFFFF }, new[] { 0 }, new[] { 5 }, new[] { 0 });
        var table = CmapOf((3, 1, subtable));

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the catch-all segment is rejected
        Assert.Equal(0, cmap.GetGlyphIndex(10));
    }

    /// <summary>
    ///     Proves that overlapping segments with increasing end codes are rejected.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_OverlappingSegmentsWithIncreasingEndCode_IsRejected()
    {
        // Arrange: segments 0 to 10 and 5 to 20 (increasing end codes that nevertheless overlap), then the terminator
        var subtable = Format4Subtable(6, new[] { 10, 20, 0xFFFF }, new[] { 0, 5, 0xFFFF }, new[] { 0, 0, 1 }, new[] { 0, 0, 0 });
        var table = CmapOf((3, 1, subtable));

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the overlapping segments are rejected
        Assert.Equal(0, cmap.GetGlyphIndex(7));
    }

    /// <summary>
    ///     Proves that an idRangeOffset that points backward is not followed.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_IdRangeOffsetPointsBackward_ReturnsZero()
    {
        // Arrange: a real segment whose idRangeOffset of 2 computes to an address inside the idRangeOffset array itself,
        // before the glyph id array, where the next slot holds the bogus value 0xBEEF
        var subtable = Format4Subtable(4, new[] { 10, 0xFFFF }, new[] { 10, 0xFFFF }, new[] { 0, 1 }, new[] { 2, 0xBEEF });
        var table = CmapOf((3, 1, subtable));

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the address is rejected and the bogus value is not returned
        Assert.Equal(0, cmap.GetGlyphIndex(10));
    }

    /// <summary>
    ///     Proves that the glyph index address arithmetic is done in 64-bit.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_GlyphIndexAddressArithmeticOverflow_ReturnsZero()
    {
        // Arrange: an idRangeOffsetOffset and an idRangeOffset whose sum wraps past int.MaxValue to a large negative value
        // with 32-bit arithmetic; with a glyph id array position of int.MinValue and a table end of int.MaxValue the wrapped
        // address would pass both bounds checks, whereas the true sum exceeds the table end
        const int idRangeOffsetOffset = int.MaxValue - 10;

        // Act: compute the address directly (the helper takes plain positions, so no huge backing array is needed)
        var result = CmapTable.ComputeFormat4GlyphIndexAddress(
            idRangeOffsetOffset, 0, 20, 0, 0, int.MinValue, int.MaxValue);

        // Assert: the address is rejected rather than wrapped to a negative index
        Assert.Null(result);
    }

    /// <summary>
    ///     Proves that a glyph index address inside the glyph id array is accepted and one at its end is not.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_GlyphIndexAddressBoundaries_AreInclusiveStartAndExclusiveEnd()
    {
        // Arrange/Act: the address of the first array slot, of the last slot, and of one slot past the end (the end of
        // the subtable is 110, so a slot at 108 is the last that fits two bytes)
        var first = CmapTable.ComputeFormat4GlyphIndexAddress(90, 0, 10, 0, 0, 100, 110);
        var last = CmapTable.ComputeFormat4GlyphIndexAddress(90, 0, 18, 0, 0, 100, 110);
        var past = CmapTable.ComputeFormat4GlyphIndexAddress(90, 0, 20, 0, 0, 100, 110);
        var before = CmapTable.ComputeFormat4GlyphIndexAddress(90, 0, 8, 0, 0, 100, 110);

        // Assert: the array start is inclusive, the address needs two bytes before the end, and earlier ones are rejected
        Assert.Equal(100L, first);
        Assert.Equal(108L, last);
        Assert.Null(past);
        Assert.Null(before);
    }

    /// <summary>
    ///     Proves that format 12 groups that overlap are rejected.
    /// </summary>
    [Fact]
    public void CmapTable_Format12_GroupsOverlap_IsRejected()
    {
        // Arrange: two groups whose ranges overlap (0 to 0x10 and 8 to 0x20), which the format forbids
        var table = SyntheticFontBuilder.CmapFormat12(3, 10, new[] { (0x00u, 0x10u, 1u), (0x08u, 0x20u, 100u) });

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the overlapping groups are rejected
        Assert.Equal(0, cmap.GetGlyphIndex(0x09));
    }

    /// <summary>
    ///     Proves that a format 12 group whose start exceeds its end is rejected.
    /// </summary>
    [Fact]
    public void CmapTable_Format12_GroupStartExceedsEnd_IsRejected()
    {
        // Arrange: one group whose first code is above its last code
        var table = SyntheticFontBuilder.CmapFormat12(3, 10, new[] { (0x20u, 0x10u, 1u) });

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the group is rejected
        Assert.Equal(0, cmap.GetGlyphIndex(0x18));
    }

    /// <summary>
    ///     Proves that a format 12 group count above the bound is rejected.
    /// </summary>
    [Fact]
    public void CmapTable_Format12_NumGroupsExceedsCap_IsRejected()
    {
        // Arrange: a format 12 subtable that declares one group more than the bound of 65536, with real, non-overlapping
        // data for every group so that it is bounds-valid and adversarial only in its count (under 1 MB of data)
        const int overCapGroupCount = 65536 + 1;
        var groups = new (uint Start, uint End, uint StartGlyphId)[overCapGroupCount];
        for (var index = 0; index < overCapGroupCount; index++)
        {
            var start = (uint)(index * 2);
            groups[index] = (start, start, (uint)(index + 1)); // non-zero glyphs, so an accepted subtable would map code 0
        }

        var table = SyntheticFontBuilder.CmapFormat12(3, 10, groups);

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the subtable is rejected outright rather than resolving code point 0 to glyph 1
        Assert.Equal(0, cmap.GetGlyphIndex(0));
    }

    /// <summary>
    ///     Proves that a format 12 group count at the bound is accepted.
    /// </summary>
    [Fact]
    public void CmapTable_Format12_NumGroupsAtCap_IsAccepted()
    {
        // Arrange: a format 12 subtable with exactly 65536 groups of one code each
        const int groupCount = 65536;
        var groups = new (uint Start, uint End, uint StartGlyphId)[groupCount];
        for (var index = 0; index < groupCount; index++)
        {
            var start = (uint)(index * 2);
            groups[index] = (start, start, (uint)(index + 1));
        }

        var table = SyntheticFontBuilder.CmapFormat12(3, 10, groups);

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the subtable is accepted: its first, a middle, and its last code resolve, and a gap code does not
        Assert.Equal(1, cmap.GetGlyphIndex(0));
        Assert.Equal(1001, cmap.GetGlyphIndex(2000));
        Assert.Equal(groupCount, cmap.GetGlyphIndex((groupCount - 1) * 2));
        Assert.Equal(0, cmap.GetGlyphIndex(1));
    }

    /// <summary>
    ///     Proves that a format 12 group that ends beyond U+10FFFF is rejected.
    /// </summary>
    [Fact]
    public void CmapTable_Format12_GroupEndCodeExceedsMaxUnicodeCodepoint_IsRejected()
    {
        // Arrange: one group whose end (0x110000) is one past U+10FFFF, which no font may cover
        var table = SyntheticFontBuilder.CmapFormat12(3, 10, new[] { (0x110000u, 0x110000u, 5u) });

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the group is rejected, and the lookup gives glyph zero rather than glyph 5
        Assert.Equal(0, cmap.GetGlyphIndex(0x110000));
    }

    /// <summary>
    ///     Proves that a subtable of an unsupported format is ignored.
    /// </summary>
    [Fact]
    public void CmapTable_UnrecognizedSubtableFormat_GetGlyphIndexReturnsZero()
    {
        // Arrange: a (3,1) record whose subtable is format 6 (trimmed table mapping), which is not supported
        var data = CmapWithRecordOffset(12, 0).Concat(new byte[] { 0, 6, 0, 0 }).ToArray();

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(data, 0, data.Length);

        // Assert: the format is ignored and lookups resolve to glyph index zero
        Assert.Equal(0, cmap.GetGlyphIndex(65));
    }

    /// <summary>
    ///     Proves that the format 4 offset chain arithmetic is done in 64-bit.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_OffsetChainArithmeticOverflow_ReturnsZero()
    {
        // Arrange: a subtable position so large that, with the maximal even segCountX2 (65534), the position of the glyph id
        // array (offset + 16 + 4 * segCountX2) overflows int.MaxValue and would wrap to a negative value that passes a bound
        const int segCountX2 = 65534;
        const int chainConstant = 16 + (4 * segCountX2);
        var offset = int.MaxValue - chainConstant + 1000;

        // Act: compute the chain directly (plain positions, so no 2 GB backing array is needed)
        var result = CmapTable.ComputeFormat4OffsetChain(offset, segCountX2, 1000);

        // Assert: the chain is rejected rather than wrapped
        Assert.Null(result);
    }

    /// <summary>
    ///     Proves that the format 4 offset chain is computed for a normal subtable.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_OffsetChainForNormalSubtable_ReturnsPositions()
    {
        // Arrange/Act: a subtable at offset 100 with two segments (segCountX2 4) that ends at 140
        var result = CmapTable.ComputeFormat4OffsetChain(100, 4, 140);

        // Assert: endCode at +14, startCode after the reserved pad, then idDelta, idRangeOffset, and the glyph id array
        Assert.Equal((114, 120, 124, 128, 132), result);
    }

    /// <summary>
    ///     Proves that a large glyph id plus a code offset does not wrap in 32-bit arithmetic.
    /// </summary>
    [Fact]
    public void CmapTable_Format12_StartGlyphIdPlusOffsetOverflowsUInt32_ReturnsZero()
    {
        // Arrange: a group whose first glyph is uint.MaxValue; a code two above its start would wrap modulo 2^32 to the
        // plausible but bogus glyph 1 unless the sum is wider
        var table = SyntheticFontBuilder.CmapFormat12(3, 10, new[] { (0u, 5u, uint.MaxValue) });

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the wrapped result is rejected instead of truncated
        Assert.Equal(0, cmap.GetGlyphIndex(2));
    }

    /// <summary>
    ///     Proves that many encoding records that all point at one malformed subtable are handled as one.
    /// </summary>
    [Fact]
    public void CmapTable_Parse_ManyRecordsPointingAtOneMalformedSubtable_ReturnsEmpty()
    {
        // Arrange: 2000 (3,1) records that all point at the same format 4 subtable, which is malformed (start above end)
        var malformed = Format4Subtable(4, new[] { 10, 0xFFFF }, new[] { 50, 0xFFFF }, new[] { 1, 1 }, new[] { 0, 0 });
        var records = Enumerable.Range(0, 2000).Select(_ => (3, 1, malformed)).ToArray();
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt16(buffer, 0);
        SyntheticFontBuilder.WriteUInt16(buffer, records.Length);
        var subtableOffset = 4 + (records.Length * 8);
        foreach (var (platform, encoding, _) in records)
        {
            SyntheticFontBuilder.WriteUInt16(buffer, platform);
            SyntheticFontBuilder.WriteUInt16(buffer, encoding);
            SyntheticFontBuilder.WriteUInt32(buffer, (uint)subtableOffset);
        }

        buffer.AddRange(malformed);
        var data = buffer.ToArray();

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(data, 0, data.Length);

        // Assert: there is no usable subtable
        Assert.Same(CmapTable.Empty, cmap);
    }

    /// <summary>
    ///     Proves that only a bounded number of failing subtables is tried.
    /// </summary>
    [Fact]
    public void CmapTable_Parse_MoreFailingSubtablesThanTheBound_StopsTrying()
    {
        // Arrange: 40 distinct malformed (3,1) subtables followed by one valid (0,3) subtable; the bound of 32 distinct
        // subtables is reached before the valid one, which has the lower priority
        var malformed = Format4Subtable(4, new[] { 10, 0xFFFF }, new[] { 50, 0xFFFF }, new[] { 1, 1 }, new[] { 0, 0 });
        var valid = Format4Subtable(4, new[] { 65, 0xFFFF }, new[] { 65, 0xFFFF }, new[] { 3 - 65, 1 }, new[] { 0, 0 });
        var records = Enumerable.Range(0, 40).Select(_ => (3, 1, malformed)).Append((0, 3, valid)).ToArray();
        var table = CmapOf(records);

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the valid subtable is not reached
        Assert.Equal(0, cmap.GetGlyphIndex(65));
    }

    /// <summary>
    ///     Proves that lookups through many segments agree with a reference map.
    /// </summary>
    [Fact]
    public void CmapTable_Format4_ManySegments_LookupAgreesWithReferenceMap()
    {
        // Arrange: 700 single-code segments at irregular positions with glyph indices that are not the code point
        var mappings = new List<(int Codepoint, int GlyphId)>();
        var reference = new Dictionary<int, int>();
        for (var index = 0; index < 700; index++)
        {
            var codepoint = 32 + (index * 91 % 60000);
            if (reference.ContainsKey(codepoint))
            {
                continue;
            }

            mappings.Add((codepoint, index + 1));
            reference[codepoint] = index + 1;
        }

        var table = SyntheticFontBuilder.CmapFormat4(3, 1, mappings);
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Act / Assert: every code point of the BMP resolves like the reference map, and unmapped ones are zero
        var mismatches = Enumerable.Range(0, 0x10000)
            .Where(codepoint => cmap.GetGlyphIndex(codepoint) != (reference.TryGetValue(codepoint, out var glyph) ? glyph : 0))
            .ToList();
        Assert.Empty(mismatches);
    }

    /// <summary>
    ///     Proves that a table is read at its offset inside a larger buffer.
    /// </summary>
    [Fact]
    public void CmapTable_Parse_TableAtNonZeroOffset_ResolvesGlyphs()
    {
        // Arrange: a cmap table with unrelated bytes before and after it, as it is inside a font file
        var table = SyntheticFontBuilder.CmapFormat4(3, 1, new[] { (65, 3), (0x20AC, 8) });
        var data = new byte[23].Concat(table).Concat(new byte[11]).ToArray();

        // Act: parse the table at its offset
        var cmap = CmapTable.Parse(data, 23, table.Length);

        // Assert: subtable offsets are relative to the table, not to the data
        Assert.Equal(3, cmap.GetGlyphIndex(65));
        Assert.Equal(8, cmap.GetGlyphIndex(0x20AC));
    }

    /// <summary>
    ///     Proves that Covers reports mapped code points.
    /// </summary>
    [Fact]
    public void CmapTable_Covers_MappedAndUnmappedCodepoints_ReportsCoverage()
    {
        // Arrange: a format 4 and a format 12 table, each mapping a few code points
        var bmp = SyntheticFontBuilder.CmapFormat4(3, 1, new[] { (65, 3), (0x2713, 9) });
        var full = SyntheticFontBuilder.CmapFormat12(3, 10, new[] { (0x1F600u, 0x1F64Fu, 20u) });
        var bmpCmap = CmapTable.Parse(bmp, 0, bmp.Length);
        var fullCmap = CmapTable.Parse(full, 0, full.Length);

        // Act / Assert: mapped code points are covered and the others are not
        Assert.True(bmpCmap.Covers(65));
        Assert.True(bmpCmap.Covers(0x2713));
        Assert.False(bmpCmap.Covers(66));
        Assert.False(bmpCmap.Covers(0x1F600));
        Assert.True(fullCmap.Covers(0x1F600));
        Assert.True(fullCmap.Covers(0x1F64F));
        Assert.False(fullCmap.Covers(0x1F650));
    }

    /// <summary>
    ///     Proves that Covers is false for values that are not Unicode scalar values.
    /// </summary>
    /// <param name="codepoint">The value to test.</param>
    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [InlineData(0xD800)]
    [InlineData(0xDFFF)]
    [InlineData(0x110000)]
    [InlineData(int.MaxValue)]
    public void CmapTable_Covers_NotAUnicodeScalarValue_ReturnsFalse(int codepoint)
    {
        // Arrange: a format 12 table that maps every code point up to U+10FFFF, surrogates included
        var table = SyntheticFontBuilder.CmapFormat12(3, 10, new[] { (0u, 0x10FFFFu, 1u) });
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Act / Assert: values that are not scalar values are never covered, whatever the table says
        Assert.False(cmap.Covers(codepoint));
    }

    /// <summary>
    ///     Proves that Covers follows the symbol fallback and is false without a table.
    /// </summary>
    [Fact]
    public void CmapTable_Covers_SymbolSubtableAndEmptyTable_FollowGlyphLookup()
    {
        // Arrange: a symbol subtable with a glyph at U+F0E0
        var table = SyntheticFontBuilder.CmapFormat4(3, 0, new[] { (0xF0E0, 7) });
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Act / Assert: the plain code is covered through the fallback, and the empty table covers nothing
        Assert.True(cmap.Covers(0xE0));
        Assert.True(cmap.Covers(0xF0E0));
        Assert.False(cmap.Covers(0xE1));
        Assert.False(CmapTable.Empty.Covers(65));
    }

    /// <summary>
    ///     Proves that a glyph index of zero is not coverage.
    /// </summary>
    [Fact]
    public void CmapTable_Covers_CodepointMappedToNotdef_ReturnsFalse()
    {
        // Arrange: a format 4 table that explicitly maps the code point 65 to glyph 0 (.notdef)
        var table = SyntheticFontBuilder.CmapFormat4(3, 1, new[] { (65, 0), (66, 4) });
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Act / Assert: .notdef is not coverage
        Assert.False(cmap.Covers(65));
        Assert.True(cmap.Covers(66));
    }

    /// <summary>
    ///     Proves that a null data argument is rejected.
    /// </summary>
    [Fact]
    public void CmapTable_Parse_NullData_ThrowsArgumentNullException()
    {
        // Arrange/Act/Assert: a null array is a programming error
        Assert.Throws<ArgumentNullException>(() => CmapTable.Parse(null!, 0, 0));
    }

    /// <summary>
    ///     Proves that a table range outside the data is rejected as a programming error.
    /// </summary>
    [Fact]
    public void CmapTable_Parse_RangeOutsideData_ThrowsArgumentOutOfRangeException()
    {
        // Arrange: ten bytes of data
        var data = new byte[10];

        // Act/Assert: negative and too-long ranges are reported, never read
        Assert.Throws<ArgumentOutOfRangeException>(() => CmapTable.Parse(data, -1, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => CmapTable.Parse(data, 0, 11));
        Assert.Throws<ArgumentOutOfRangeException>(() => CmapTable.Parse(data, 8, int.MaxValue));
    }
}
