using System.Text;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for <see cref="SfntContainer"/>.
/// </summary>
public class SfntContainerTests
{
    /// <summary>
    ///     Builds a minimal font that has only a <c>head</c> and an empty <c>glyf</c> table.
    /// </summary>
    /// <returns>The font file.</returns>
    private static byte[] BuildMinimalFont() =>
        new SyntheticFontBuilder()
            .AddTable("head", SyntheticFontBuilder.Head(1000, 0))
            .AddTable("glyf", Array.Empty<byte>())
            .Build();

    /// <summary>
    ///     Builds an offset table that declares one table directory entry and the entry itself.
    /// </summary>
    /// <param name="tag">The tag of the table.</param>
    /// <param name="offset">The declared offset of the table.</param>
    /// <param name="length">The declared length of the table.</param>
    /// <returns>The bytes of the offset table and the entry (no table data follows).</returns>
    private static byte[] BuildSingleEntryDirectory(string tag, uint offset, uint length)
    {
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt32(buffer, SyntheticFontBuilder.TrueTypeVersion);
        SyntheticFontBuilder.WriteUInt16(buffer, 1); // numTables
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // searchRange
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // entrySelector
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // rangeShift
        buffer.AddRange(Encoding.ASCII.GetBytes(tag));
        SyntheticFontBuilder.WriteUInt32(buffer, 0); // checksum
        SyntheticFontBuilder.WriteUInt32(buffer, offset);
        SyntheticFontBuilder.WriteUInt32(buffer, length);
        return buffer.ToArray();
    }

    /// <summary>
    ///     Builds a <c>ttcf</c> header prefix with a face count and no face offset table.
    /// </summary>
    /// <param name="numFonts">The declared number of faces.</param>
    /// <returns>The 12-byte header prefix.</returns>
    private static byte[] BuildTtcHeaderPrefix(uint numFonts)
    {
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt32(buffer, 0x74746366); // 'ttcf'
        SyntheticFontBuilder.WriteUInt16(buffer, 1); // majorVersion
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // minorVersion
        SyntheticFontBuilder.WriteUInt32(buffer, numFonts);
        return buffer.ToArray();
    }

    /// <summary>
    ///     Proves that Parse exposes the byte range of every table of a well-formed font.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_WellFormedFont_ExposesTables()
    {
        // Arrange: a minimal well-formed font with head and glyf tables
        var data = BuildMinimalFont();

        // Act: parse the font data
        var container = SfntContainer.Parse(data);

        // Assert: the known tables are exposed with the right lengths and an unknown table is not
        Assert.True(container.TryGetTable("head", out var head));
        Assert.Equal(54, head.Length);
        Assert.True(container.TryGetTable("glyf", out _));
        Assert.False(container.TryGetTable("nope", out _));
    }

    /// <summary>
    ///     Proves that Parse accepts a font that declares no tables.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_NoTables_ReturnsContainerWithoutTables()
    {
        // Arrange: an offset table that declares zero tables
        var data = new SyntheticFontBuilder().Build();

        // Act: parse the font data
        var container = SfntContainer.Parse(data);

        // Assert: parsing succeeds and no table is present
        Assert.False(container.TryGetTable("head", out _));
    }

    /// <summary>
    ///     Proves that Parse accepts a table that ends exactly at the end of the data.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_TableEndsAtDataEnd_Succeeds()
    {
        // Arrange: a directory entry whose table starts right after the entry and ends at the end of the data
        var directory = BuildSingleEntryDirectory("head", 28, 4);
        var data = directory.Concat(new byte[] { 1, 2, 3, 4 }).ToArray();

        // Act: parse the font data
        var container = SfntContainer.Parse(data);

        // Assert: the table is accepted with its declared range
        Assert.True(container.TryGetTable("head", out var head));
        Assert.Equal(28, head.Offset);
        Assert.Equal(4, head.Length);
    }

    /// <summary>
    ///     Proves that Parse rejects a null data argument.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_NullData_ThrowsArgumentNullException()
    {
        // Arrange/Act/Assert: a null array is a programming error, reported as ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => SfntContainer.Parse(null!));
        Assert.Throws<ArgumentNullException>(() => SfntContainer.Parse(null!, 0));
    }

    /// <summary>
    ///     Proves that Parse rejects data that is too short for an offset table.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_TruncatedOffsetTable_ThrowsInvalidDataException()
    {
        // Arrange: data too short to contain a valid SFNT offset table
        var data = new byte[8];

        // Act/Assert: parsing the truncated data throws
        Assert.Throws<InvalidDataException>(() => SfntContainer.Parse(data));
    }

    /// <summary>
    ///     Proves that Parse rejects a negative offset table start.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_NegativeOffsetTableStart_ThrowsInvalidDataException()
    {
        // Arrange: a well-formed font and an impossible offset table start
        var data = BuildMinimalFont();

        // Act/Assert: a negative start is reported as malformed data, not as an index error
        Assert.Throws<InvalidDataException>(() => SfntContainer.Parse(data, -1));
    }

    /// <summary>
    ///     Proves that Parse rejects an offset table start beyond the data.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_OffsetTableStartBeyondData_ThrowsInvalidDataException()
    {
        // Arrange: a well-formed font and an offset table start that leaves no room for the 12-byte offset table
        var data = BuildMinimalFont();

        // Act/Assert: the start is rejected, also when it is near int.MaxValue
        Assert.Throws<InvalidDataException>(() => SfntContainer.Parse(data, data.Length - 11));
        Assert.Throws<InvalidDataException>(() => SfntContainer.Parse(data, int.MaxValue));
    }

    /// <summary>
    ///     Proves that Parse rejects data that is too short for the declared table directory.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_TruncatedTableDirectory_ThrowsInvalidDataException()
    {
        // Arrange: an offset table that claims 5 table directory entries but supplies none
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt32(buffer, SyntheticFontBuilder.TrueTypeVersion);
        SyntheticFontBuilder.WriteUInt16(buffer, 5);
        SyntheticFontBuilder.WriteUInt16(buffer, 0);
        SyntheticFontBuilder.WriteUInt16(buffer, 0);
        SyntheticFontBuilder.WriteUInt16(buffer, 0);

        // Act/Assert: parsing the truncated table directory throws
        Assert.Throws<InvalidDataException>(() => SfntContainer.Parse(buffer.ToArray()));
    }

    /// <summary>
    ///     Proves that Parse rejects an OTTO font that has no CFF table.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_OttoVersion_ThrowsInvalidDataException()
    {
        // Arrange: a font with the 'OTTO' (CFF-flavored) version tag but no 'CFF ' table, which is inconsistent
        var data = new SyntheticFontBuilder()
            .WithSfntVersion(SyntheticFontBuilder.OttoVersion)
            .AddTable("head", SyntheticFontBuilder.Head(1000, 0))
            .Build();

        // Act/Assert: parsing throws, and the message names the OTTO tag
        var exception = Assert.Throws<InvalidDataException>(() => SfntContainer.Parse(data));
        Assert.Contains("OTTO", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Proves that Parse accepts an OTTO font that has a CFF table.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_OttoVersionWithCffTable_Succeeds()
    {
        // Arrange: a font with the 'OTTO' version tag and a 'CFF ' table
        var data = new SyntheticFontBuilder()
            .WithSfntVersion(SyntheticFontBuilder.OttoVersion)
            .AddTable("head", SyntheticFontBuilder.Head(1000, 0))
            .AddTable("CFF ", new byte[] { 1, 0, 4, 4 })
            .Build();

        // Act: parse the font data
        var container = SfntContainer.Parse(data);

        // Assert: parsing succeeds and both tables are exposed
        Assert.True(container.TryGetTable("head", out _));
        Assert.True(container.TryGetTable("CFF ", out _));
    }

    /// <summary>
    ///     Proves that Parse accepts the classic Macintosh version tag.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_MacTrueVersion_Succeeds()
    {
        // Arrange: a font that uses the legacy Macintosh 'true' version tag
        var data = new SyntheticFontBuilder()
            .WithSfntVersion(SyntheticFontBuilder.MacTrueVersion)
            .AddTable("head", SyntheticFontBuilder.Head(1000, 0))
            .Build();

        // Act: parse the font data
        var container = SfntContainer.Parse(data);

        // Assert: parsing succeeds and the head table is exposed
        Assert.True(container.TryGetTable("head", out _));
    }

    /// <summary>
    ///     Proves that Parse rejects an unrecognized version tag.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_UnrecognizedVersion_ThrowsInvalidDataException()
    {
        // Arrange: a font with a version tag that is not recognized
        var data = new SyntheticFontBuilder()
            .WithSfntVersion(0x12345678)
            .AddTable("head", SyntheticFontBuilder.Head(1000, 0))
            .Build();

        // Act/Assert: parsing the unrecognized version throws
        Assert.Throws<InvalidDataException>(() => SfntContainer.Parse(data));
    }

    /// <summary>
    ///     Proves that Parse rejects a directory entry whose offset plus length would overflow 32-bit arithmetic.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_TableDirectoryEntryOverflowsUint_ThrowsInvalidDataException()
    {
        // Arrange: one entry whose offset is uint.MaxValue; a raw uint "offset + length" check would wrap around
        // (4294967295 + 54 mod 2^32 is 53) and could pass a small length check; long arithmetic must reject it
        var data = BuildSingleEntryDirectory("head", 0xFFFFFFFF, 54);

        // Act/Assert: parsing the overflowing entry throws
        Assert.Throws<InvalidDataException>(() => SfntContainer.Parse(data));
    }

    /// <summary>
    ///     Proves that Parse rejects a directory entry whose table lies beyond the data.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_TableDirectoryEntryOutOfBounds_ThrowsInvalidDataException()
    {
        // Arrange: one entry whose offset lies well past the actual data
        var data = BuildSingleEntryDirectory("head", 1000, 54);

        // Act/Assert: parsing the out-of-bounds entry throws
        Assert.Throws<InvalidDataException>(() => SfntContainer.Parse(data));
    }

    /// <summary>
    ///     Proves that Parse rejects a table that extends one byte beyond the data.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_TableOneByteBeyondData_ThrowsInvalidDataException()
    {
        // Arrange: a table that starts at the end of the directory and is one byte longer than the data that follows
        var directory = BuildSingleEntryDirectory("head", 28, 5);
        var data = directory.Concat(new byte[] { 1, 2, 3, 4 }).ToArray();

        // Act/Assert: the boundary is exclusive of the data length
        Assert.Throws<InvalidDataException>(() => SfntContainer.Parse(data));
    }

    /// <summary>
    ///     Proves that Parse keeps the last entry when a tag occurs twice.
    /// </summary>
    [Fact]
    public void SfntContainer_Parse_DuplicateTag_LastEntryWins()
    {
        // Arrange: a font with two directory entries for the same tag and different lengths
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt32(buffer, SyntheticFontBuilder.TrueTypeVersion);
        SyntheticFontBuilder.WriteUInt16(buffer, 2);
        SyntheticFontBuilder.WriteUInt16(buffer, 0);
        SyntheticFontBuilder.WriteUInt16(buffer, 0);
        SyntheticFontBuilder.WriteUInt16(buffer, 0);
        for (uint length = 1; length <= 2; length++)
        {
            buffer.AddRange(Encoding.ASCII.GetBytes("name"));
            SyntheticFontBuilder.WriteUInt32(buffer, 0);
            SyntheticFontBuilder.WriteUInt32(buffer, 44);
            SyntheticFontBuilder.WriteUInt32(buffer, length);
        }

        buffer.AddRange(new byte[] { 0, 0 });

        // Act: parse the font data
        var container = SfntContainer.Parse(buffer.ToArray());

        // Assert: the later entry replaced the earlier one
        Assert.True(container.TryGetTable("name", out var range));
        Assert.Equal(2, range.Length);
    }

    /// <summary>
    ///     Proves that IsRecognizedVersion accepts exactly the three known version values.
    /// </summary>
    /// <param name="version">The version value.</param>
    /// <param name="expected">Whether the version is recognized.</param>
    [Theory]
    [InlineData(0x00010000u, true)]
    [InlineData(0x74727565u, true)]
    [InlineData(0x4F54544Fu, true)]
    [InlineData(0x74746366u, false)]
    [InlineData(0u, false)]
    [InlineData(0xFFFFFFFFu, false)]
    public void SfntContainer_IsRecognizedVersion_Value_MatchesKnownVersions(uint version, bool expected)
    {
        // Arrange/Act: classify the value
        var result = SfntContainer.IsRecognizedVersion(version);

        // Assert: only TrueType, 'true', and 'OTTO' are recognized (a ttcf tag is a collection, not a face)
        Assert.Equal(expected, result);
    }

    /// <summary>
    ///     Proves that RequireRange accepts a range that is inside the data, including the whole data and an empty range at
    ///     its end.
    /// </summary>
    [Fact]
    public void SfntContainer_RequireRange_RangeInsideData_DoesNotThrow()
    {
        // Arrange: ten bytes of data
        var data = new byte[10];

        // Act / Assert: the whole data, a middle range, and an empty range at the end are all inside
        Assert.Null(Record.Exception(() => SfntContainer.RequireRange(data, 0, 10)));
        Assert.Null(Record.Exception(() => SfntContainer.RequireRange(data, 3, 4)));
        Assert.Null(Record.Exception(() => SfntContainer.RequireRange(data, 10, 0)));
    }

    /// <summary>
    ///     Proves that RequireRange rejects a range that is not inside the data.
    /// </summary>
    [Fact]
    public void SfntContainer_RequireRange_RangeOutsideData_ThrowsArgumentOutOfRangeException()
    {
        // Arrange: ten bytes of data
        var data = new byte[10];

        // Act / Assert: a negative offset, a negative length, a range one byte too long, and an offset plus length that
        // would overflow 32-bit arithmetic are all rejected
        Assert.Throws<ArgumentOutOfRangeException>(() => SfntContainer.RequireRange(data, -1, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => SfntContainer.RequireRange(data, 0, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => SfntContainer.RequireRange(data, 5, 6));
        Assert.Throws<ArgumentOutOfRangeException>(() => SfntContainer.RequireRange(data, int.MaxValue, int.MaxValue));
    }

    /// <summary>
    ///     Proves that RequireRange rejects a null data argument.
    /// </summary>
    [Fact]
    public void SfntContainer_RequireRange_NullData_ThrowsArgumentNullException()
    {
        // Arrange/Act/Assert: a null array is a programming error
        Assert.Throws<ArgumentNullException>(() => SfntContainer.RequireRange(null!, 0, 0));
    }

    /// <summary>
    ///     Proves that ReadUInt16 reads big-endian values.
    /// </summary>
    /// <param name="value">The value to round-trip.</param>
    [Theory]
    [InlineData((ushort)0)]
    [InlineData((ushort)0x1234)]
    [InlineData((ushort)0xFFFF)]
    public void SfntContainer_ReadUInt16_BigEndianRegardlessOfHostEndianness_ReturnsExpectedValue(ushort value)
    {
        // Arrange: write the value as big-endian bytes
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt16(buffer, value);

        // Act: read the value back as a big-endian UInt16
        var result = SfntContainer.ReadUInt16(buffer.ToArray(), 0);

        // Assert: the value matches the original
        Assert.Equal(value, result);
    }

    /// <summary>
    ///     Proves that ReadInt16 reads big-endian signed values.
    /// </summary>
    /// <param name="value">The value to round-trip.</param>
    [Theory]
    [InlineData(short.MinValue)]
    [InlineData((short)-1)]
    [InlineData(short.MaxValue)]
    public void SfntContainer_ReadInt16_BigEndianRegardlessOfHostEndianness_ReturnsExpectedValue(short value)
    {
        // Arrange: write the value as big-endian bytes
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteInt16(buffer, value);

        // Act: read the value back as a big-endian Int16
        var result = SfntContainer.ReadInt16(buffer.ToArray(), 0);

        // Assert: the value matches the original
        Assert.Equal(value, result);
    }

    /// <summary>
    ///     Proves that ReadUInt32 reads big-endian values.
    /// </summary>
    [Fact]
    public void SfntContainer_ReadUInt32_BigEndianRegardlessOfHostEndianness_ReturnsExpectedValue()
    {
        // Arrange: write a value as big-endian bytes
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt32(buffer, 0x80FF7F01);

        // Act: read the value back as a big-endian UInt32
        var result = SfntContainer.ReadUInt32(buffer.ToArray(), 0);

        // Assert: the value matches the original
        Assert.Equal(0x80FF7F01u, result);
    }

    /// <summary>
    ///     Proves that ReadInt32 reads big-endian signed values.
    /// </summary>
    /// <param name="value">The value to round-trip.</param>
    [Theory]
    [InlineData(int.MinValue)]
    [InlineData(-1)]
    [InlineData(65536)]
    [InlineData(int.MaxValue)]
    public void SfntContainer_ReadInt32_BigEndianRegardlessOfHostEndianness_ReturnsExpectedValue(int value)
    {
        // Arrange: write the value as big-endian bytes
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt32(buffer, unchecked((uint)value));

        // Act: read the value back as a big-endian Int32
        var result = SfntContainer.ReadInt32(buffer.ToArray(), 0);

        // Assert: the value matches the original
        Assert.Equal(value, result);
    }

    /// <summary>
    ///     Proves that TryReadTtcHeader reports the face offsets of a well-formed collection.
    /// </summary>
    [Fact]
    public void SfntContainer_TryReadTtcHeader_WellFormedContainer_ReturnsFaceOffsets()
    {
        // Arrange: two single-face fonts wrapped in a ttcf collection
        var ttc = SyntheticFontBuilder.Ttc(new[] { BuildMinimalFont(), BuildMinimalFont() });

        // Act: read the ttcf header
        var isTtc = SfntContainer.TryReadTtcHeader(ttc, out var faceOffsets);

        // Assert: the collection is recognized and both face offsets are reported in order
        Assert.True(isTtc);
        Assert.Equal(2, faceOffsets.Count);
        Assert.True(faceOffsets[1] > faceOffsets[0]);
    }

    /// <summary>
    ///     Proves that TryReadTtcHeader reports false for a font that is not a collection.
    /// </summary>
    [Fact]
    public void SfntContainer_TryReadTtcHeader_NonTtcFont_ReturnsFalse()
    {
        // Arrange: an ordinary, non-collection font
        var data = BuildMinimalFont();

        // Act: attempt to read a ttcf header
        var isTtc = SfntContainer.TryReadTtcHeader(data, out var faceOffsets);

        // Assert: not a collection, and no face offsets are reported
        Assert.False(isTtc);
        Assert.Empty(faceOffsets);
    }

    /// <summary>
    ///     Proves that TryReadTtcHeader reports false for data shorter than the tag.
    /// </summary>
    [Fact]
    public void SfntContainer_TryReadTtcHeader_FewerThanFourBytes_ReturnsFalse()
    {
        // Arrange/Act: three bytes cannot hold a tag
        var isTtc = SfntContainer.TryReadTtcHeader(new byte[] { 0x74, 0x74, 0x63 }, out var faceOffsets);

        // Assert: not a collection
        Assert.False(isTtc);
        Assert.Empty(faceOffsets);
    }

    /// <summary>
    ///     Proves that TryReadTtcHeader rejects a null data argument.
    /// </summary>
    [Fact]
    public void SfntContainer_TryReadTtcHeader_NullData_ThrowsArgumentNullException()
    {
        // Arrange/Act/Assert: a null array is a programming error, reported as ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => SfntContainer.TryReadTtcHeader(null!, out _));
    }

    /// <summary>
    ///     Proves that every face of a collection can be parsed on its own through its offset.
    /// </summary>
    [Fact]
    public void SfntContainer_TryReadTtcHeader_EachFaceIndependentlyParsable()
    {
        // Arrange: two single-face fonts, one of them with an extra table, wrapped in a ttcf collection
        var face0 = BuildMinimalFont();
        var face1 = new SyntheticFontBuilder()
            .AddTable("head", SyntheticFontBuilder.Head(1000, 0))
            .AddTable("name", SyntheticFontBuilder.Name(new[] { new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Second") }))
            .Build();
        var ttc = SyntheticFontBuilder.Ttc(new[] { face0, face1 });
        Assert.True(SfntContainer.TryReadTtcHeader(ttc, out var faceOffsets));

        // Act: parse each face through its own offset table start
        var container0 = SfntContainer.Parse(ttc, faceOffsets[0]);
        var container1 = SfntContainer.Parse(ttc, faceOffsets[1]);

        // Assert: each face resolves its own tables, with offsets absolute from the start of the collection
        Assert.True(container0.TryGetTable("head", out var head0));
        Assert.True(container1.TryGetTable("head", out var head1));
        Assert.True(head1.Offset > head0.Offset);
        Assert.False(container0.TryGetTable("name", out _));
        Assert.True(container1.TryGetTable("name", out _));
    }

    /// <summary>
    ///     Proves that TryReadTtcHeader rejects a header that is only the tag.
    /// </summary>
    [Fact]
    public void SfntContainer_TryReadTtcHeader_TruncatedHeader_ThrowsInvalidDataException()
    {
        // Arrange: only the 4-byte 'ttcf' tag, missing the rest of the fixed 12-byte prefix
        byte[] data = { 0x74, 0x74, 0x63, 0x66 };

        // Act/Assert: reading the truncated header throws
        Assert.Throws<InvalidDataException>(() => SfntContainer.TryReadTtcHeader(data, out _));
    }

    /// <summary>
    ///     Proves that TryReadTtcHeader rejects a header that declares no faces.
    /// </summary>
    [Fact]
    public void SfntContainer_TryReadTtcHeader_ZeroFonts_ThrowsInvalidDataException()
    {
        // Arrange: a ttcf header that declares zero faces
        var data = BuildTtcHeaderPrefix(0);

        // Act/Assert: reading the header throws
        Assert.Throws<InvalidDataException>(() => SfntContainer.TryReadTtcHeader(data, out _));
    }

    /// <summary>
    ///     Proves that TryReadTtcHeader rejects a header whose face offset table is missing.
    /// </summary>
    [Fact]
    public void SfntContainer_TryReadTtcHeader_TruncatedFaceOffsetTable_ThrowsInvalidDataException()
    {
        // Arrange: a ttcf header that declares 2 faces but supplies no face offset table
        var data = BuildTtcHeaderPrefix(2);

        // Act/Assert: reading the header throws
        Assert.Throws<InvalidDataException>(() => SfntContainer.TryReadTtcHeader(data, out _));
    }

    /// <summary>
    ///     Proves that TryReadTtcHeader rejects an absurd face count without allocating for it.
    /// </summary>
    [Fact]
    public void SfntContainer_TryReadTtcHeader_FaceCountFarBeyondData_ThrowsInvalidDataException()
    {
        // Arrange: a header that declares uint.MaxValue faces; the offset table could never fit in the data
        var data = BuildTtcHeaderPrefix(uint.MaxValue);

        // Act/Assert: the count is checked against the data length before anything is sized from it
        Assert.Throws<InvalidDataException>(() => SfntContainer.TryReadTtcHeader(data, out _));
    }

    /// <summary>
    ///     Proves that a face offset beyond the data is reported as it is and rejected when that face is parsed, without
    ///     affecting the other faces.
    /// </summary>
    [Fact]
    public void SfntContainer_TryReadTtcHeader_FaceOffsetBeyondData_RejectedWhenThatFaceIsParsed()
    {
        // Arrange: a two-face collection whose second face offset is overwritten with an offset far beyond the data, and a
        // copy where it does not fit an int
        var ttc = SyntheticFontBuilder.Ttc(new[] { BuildMinimalFont(), BuildMinimalFont() });
        var beyond = (byte[])ttc.Clone();
        beyond[16] = 0x00;
        beyond[17] = 0x10;
        beyond[18] = 0x00;
        beyond[19] = 0x00;
        var hugeOffset = (byte[])ttc.Clone();
        hugeOffset[16] = 0xFF;
        hugeOffset[17] = 0xFF;
        hugeOffset[18] = 0xFF;
        hugeOffset[19] = 0x00;

        // Act: read the headers and parse every face
        Assert.True(SfntContainer.TryReadTtcHeader(beyond, out var beyondOffsets));
        Assert.True(SfntContainer.TryReadTtcHeader(hugeOffset, out var hugeOffsets));

        // Assert: the header is accepted and reports the offsets, the first face parses, and the damaged face is rejected
        Assert.Equal(0x00100000, beyondOffsets[1]);
        Assert.Equal(int.MaxValue, hugeOffsets[1]);
        Assert.True(SfntContainer.Parse(beyond, beyondOffsets[0]).TryGetTable("head", out _));
        Assert.Throws<InvalidDataException>(() => SfntContainer.Parse(beyond, beyondOffsets[1]));
        Assert.Throws<InvalidDataException>(() => SfntContainer.Parse(hugeOffset, hugeOffsets[1]));
    }
}
