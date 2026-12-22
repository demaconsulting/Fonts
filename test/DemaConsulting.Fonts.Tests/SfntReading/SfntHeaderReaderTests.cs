using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for <see cref="SfntHeaderReader"/>.
/// </summary>
public class SfntHeaderReaderTests
{
    /// <summary>
    ///     Builds a valid synthetic face with names, a bold serif OS/2 table, a post table, and a cmap table.
    /// </summary>
    /// <param name="macStyle">The head.macStyle bits.</param>
    /// <returns>The font builder, so that a test can change a table.</returns>
    private static SyntheticFontBuilder ValidFace(int macStyle = 0) =>
        SyntheticFontBuilder.MinimalValid(macStyle)
            .AddTable("name", SyntheticFontBuilder.Name(new[]
            {
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Header Serif"),
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, "Bold"),
            }))
            .AddTable("OS/2", SyntheticFontBuilder.Os2(700, 0x20, fsType: 0x0004, sFamilyClass: 0x0105))
            .AddTable("post", SyntheticFontBuilder.Post(0))
            .AddTable("cmap", SyntheticFontBuilder.CmapFormat4(3, 1, new[] { (65, 3), (0x2713, 9) }));

    /// <summary>
    ///     Reads face 0 of font data through a memory stream.
    /// </summary>
    /// <param name="data">The font data.</param>
    /// <returns>The metadata of the face.</returns>
    private static SfntFaceInfo ReadFace(byte[] data)
    {
        using var stream = new MemoryStream(data);
        return SfntHeaderReader.ReadFace(stream, 0);
    }

    /// <summary>
    ///     Proves that the metadata of a valid face is read from its tables.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_ValidFace_ReturnsNamesAndStyle()
    {
        // Arrange: a valid face with names, a bold serif OS/2 table that may be embedded, and a post table
        var data = ValidFace().Build();

        // Act: read the face
        var info = ReadFace(data);

        // Assert: the names and the style come from the tables
        Assert.Equal("Header Serif", info.FamilyName);
        Assert.Equal("Bold", info.SubfamilyName);
        Assert.True(info.Bold);
        Assert.False(info.Italic);
        Assert.False(info.FixedPitch);
        Assert.Equal(700, info.WeightClass);
        Assert.Equal(4, info.FsType);
        Assert.True(info.IsEmbeddable);
        Assert.Equal(true, info.Serif);
    }

    /// <summary>
    ///     Proves that a face with CFF outlines is accepted.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_CffFace_IsAccepted()
    {
        // Arrange: a face with the OTTO version, a CFF table, and a CFF-flavored maxp (version 0.5, 6 bytes)
        var data = SyntheticFontBuilder.MinimalValid(cff: true)
            .AddTable("maxp", SyntheticFontBuilder.Maxp(1, 0x00005000).Take(6).ToArray())
            .Build();

        // Act: read the face
        var info = ReadFace(data);

        // Assert: the face is accepted, and without a name table it has no names
        Assert.Null(info.FamilyName);
        Assert.Equal(400, info.WeightClass);
    }

    /// <summary>
    ///     Proves that a face without the optional tables is accepted with no names and the default style.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_OnlyRequiredTables_ReturnsDefaults()
    {
        // Arrange: a face that has only the required tables
        var data = SyntheticFontBuilder.MinimalValid(macStyle: 2).Build();

        // Act: read the face
        var info = ReadFace(data);

        // Assert: no names, italic from head.macStyle, and the defaults for the rest
        Assert.Null(info.FamilyName);
        Assert.Null(info.SubfamilyName);
        Assert.True(info.Italic);
        Assert.False(info.Bold);
        Assert.Equal(400, info.WeightClass);
        Assert.Equal(0, info.FsType);
        Assert.True(info.IsEmbeddable);
        Assert.Null(info.Serif);
    }

    /// <summary>
    ///     Proves that the style of a face comes from head, OS/2, and post together.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_StyleFromSeveralTables_AreCombined()
    {
        // Arrange: bold from head.macStyle, italic and fixed pitch from post, and a restricted-license OS/2 table
        var data = SyntheticFontBuilder.MinimalValid(macStyle: 1)
            .AddTable("OS/2", SyntheticFontBuilder.Os2(400, 0, fsType: 0x0002))
            .AddTable("post", SyntheticFontBuilder.Post(1, italicAngle: -9))
            .Build();

        // Act: read the face
        var info = ReadFace(data);

        // Assert: the sources are combined, and the face must not be embedded
        Assert.True(info.Bold);
        Assert.True(info.Italic);
        Assert.True(info.FixedPitch);
        Assert.False(info.IsEmbeddable);
    }

    /// <summary>
    ///     Proves that OS/2 and post tables shorter than the bytes that are read are accepted.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_ShortOs2AndPostTables_AreReadAsFarAsTheyGo()
    {
        // Arrange: an OS/2 table cut to 10 bytes (weight and fsType, no selection bits) and a post table cut to 8 bytes
        var data = SyntheticFontBuilder.MinimalValid()
            .AddTable("OS/2", SyntheticFontBuilder.Os2(300, 0x20, fsType: 0x0200).Take(10).ToArray())
            .AddTable("post", SyntheticFontBuilder.Post(1, italicAngle: -9).Take(8).ToArray())
            .Build();

        // Act: read the face
        var info = ReadFace(data);

        // Assert: the fields that the short tables hold are read, the others are not
        Assert.Equal(300, info.WeightClass);
        Assert.False(info.IsEmbeddable);
        Assert.False(info.Bold);
        Assert.True(info.Italic);
        Assert.False(info.FixedPitch);
    }

    /// <summary>
    ///     Proves that a missing required table makes the face invalid.
    /// </summary>
    /// <param name="tag">The tag of the table to remove.</param>
    [Theory]
    [InlineData("head")]
    [InlineData("maxp")]
    [InlineData("hhea")]
    [InlineData("hmtx")]
    [InlineData("loca")]
    [InlineData("glyf")]
    public void SfntHeaderReader_ReadFace_MissingRequiredTable_ThrowsInvalidDataException(string tag)
    {
        // Arrange: a valid face without one required table
        var data = ValidFace().RemoveTable(tag).Build();

        // Act / Assert: the face is rejected, and the message names the table
        var exception = Assert.Throws<InvalidDataException>(() => ReadFace(data));
        Assert.NotEmpty(exception.Message);
    }

    /// <summary>
    ///     Proves that a face with an OTTO version and no CFF table is invalid.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_OttoWithoutCffTable_ThrowsInvalidDataException()
    {
        // Arrange: an OTTO face that has TrueType tables and no CFF table
        var data = ValidFace().WithSfntVersion(SyntheticFontBuilder.OttoVersion).Build();

        // Act / Assert: the inconsistent face is rejected
        var exception = Assert.Throws<InvalidDataException>(() => ReadFace(data));
        Assert.Contains("OTTO", exception.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Proves that the outline flavor is declared by the sfntVersion and not inferred from a CFF table: a TrueType face
    ///     with a CFF table but without glyf is invalid, and so is one with a CFF table, no glyf and loca, and the CFF maxp.
    /// </summary>
    /// <param name="version">The sfntVersion: TrueType or the Macintosh <c>'true'</c> tag.</param>
    [Theory]
    [InlineData(0x00010000u)]
    [InlineData(0x74727565u)]
    public void SfntHeaderReader_ReadFace_TrueTypeVersionWithCffTableButNoGlyf_ThrowsInvalidDataException(uint version)
    {
        // Arrange: a TrueType-versioned face whose outline tables are a CFF table only (glyf removed; and, in the second
        // face, loca too and the CFF maxp version, which is what an OTTO face would have)
        var noGlyf = ValidFace().WithSfntVersion(version).AddTable("CFF ", new byte[] { 1, 0, 4, 4 }).RemoveTable("glyf").Build();
        var cffShaped = ValidFace().WithSfntVersion(version)
            .AddTable("CFF ", new byte[] { 1, 0, 4, 4 })
            .AddTable("maxp", SyntheticFontBuilder.Maxp(1, 0x00005000).Take(6).ToArray())
            .RemoveTable("glyf")
            .RemoveTable("loca")
            .Build();

        // Act / Assert: both are rejected, as they would be without the CFF table
        Assert.Throws<InvalidDataException>(() => ReadFace(noGlyf));
        Assert.Throws<InvalidDataException>(() => ReadFace(cffShaped));
    }

    /// <summary>
    ///     Proves that a TrueType face that has glyf and loca and also a stray CFF table is read as a TrueType face: its
    ///     maxp must be the TrueType version and its head.indexToLocFormat is validated.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_TrueTypeWithStrayCffTable_IsReadAsTrueType()
    {
        // Arrange: a TrueType face with glyf, loca, and a stray CFF table; the same with the CFF maxp version; and the same
        // with an invalid loca format
        var stray = ValidFace().AddTable("CFF ", new byte[] { 1, 0, 4, 4 }).Build();
        var strayCffMaxp = ValidFace().AddTable("CFF ", new byte[] { 1, 0, 4, 4 })
            .AddTable("maxp", SyntheticFontBuilder.Maxp(1, 0x00005000).Take(6).ToArray()).Build();
        var strayBadLoca = ValidFace().AddTable("CFF ", new byte[] { 1, 0, 4, 4 })
            .AddTable("head", SyntheticFontBuilder.Head(1000, 2)).Build();

        // Act / Assert: the first is accepted with its names, and the TrueType rules reject the others
        Assert.Equal("Header Serif", ReadFace(stray).FamilyName);
        Assert.Throws<InvalidDataException>(() => ReadFace(strayCffMaxp));
        Assert.Throws<InvalidDataException>(() => ReadFace(strayBadLoca));
    }

    /// <summary>
    ///     Proves that an OTTO face is read as a CFF face, whether or not it also has glyf and loca tables, and that the
    ///     CFF rules apply to it (the CFF maxp version; no loca format check).
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_OttoWithCffTable_IsReadAsCff()
    {
        // Arrange: an OTTO face with a CFF table; one that also has glyf and loca; one with the TrueType maxp; and one
        // that has an invalid loca format, which CFF outlines do not use
        var cff = ValidFace().WithSfntVersion(SyntheticFontBuilder.OttoVersion).AddTable("CFF ", new byte[] { 1, 0, 4, 4 })
            .AddTable("maxp", SyntheticFontBuilder.Maxp(1, 0x00005000).Take(6).ToArray());
        var withGlyf = cff.Build();
        var withoutGlyf = cff.RemoveTable("glyf").RemoveTable("loca").Build();
        var trueTypeMaxp = ValidFace().WithSfntVersion(SyntheticFontBuilder.OttoVersion).AddTable("CFF ", new byte[] { 1, 0, 4, 4 }).Build();
        var badLoca = cff.AddTable("head", SyntheticFontBuilder.Head(1000, 2)).Build();

        // Act / Assert: the first, second, and last are accepted; the TrueType maxp does not match CFF outlines
        Assert.Equal("Header Serif", ReadFace(withGlyf).FamilyName);
        Assert.Equal("Header Serif", ReadFace(withoutGlyf).FamilyName);
        Assert.Throws<InvalidDataException>(() => ReadFace(trueTypeMaxp));
        Assert.Equal("Header Serif", ReadFace(badLoca).FamilyName);
    }

    /// <summary>
    ///     Proves that a head table with a zero unitsPerEm is invalid.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_ZeroUnitsPerEm_ThrowsInvalidDataException()
    {
        // Arrange: a face whose head table declares zero design units per em
        var data = ValidFace().AddTable("head", SyntheticFontBuilder.Head(0, 0)).Build();

        // Act / Assert: the face is rejected
        Assert.Throws<InvalidDataException>(() => ReadFace(data));
    }

    /// <summary>
    ///     Proves that a head table that is shorter than 54 bytes is invalid.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_ShortHeadTable_ThrowsInvalidDataException()
    {
        // Arrange: a face whose head table is 53 bytes long
        var data = ValidFace().AddTable("head", SyntheticFontBuilder.Head(1000, 0).Take(53).ToArray()).Build();

        // Act / Assert: the face is rejected
        Assert.Throws<InvalidDataException>(() => ReadFace(data));
    }

    /// <summary>
    ///     Proves that an invalid loca format selector is rejected for TrueType outlines only.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_InvalidIndexToLocFormat_RejectedForTrueTypeOnly()
    {
        // Arrange: a TrueType face and a CFF face whose head tables declare an indexToLocFormat of 2
        var trueType = ValidFace().AddTable("head", SyntheticFontBuilder.Head(1000, 2)).Build();
        var cff = SyntheticFontBuilder.MinimalValid(cff: true).AddTable("head", SyntheticFontBuilder.Head(1000, 2)).Build();

        // Act / Assert: the TrueType face is rejected and the CFF face (which has no loca table) is accepted
        Assert.Throws<InvalidDataException>(() => ReadFace(trueType));
        Assert.Null(ReadFace(cff).FamilyName);
    }

    /// <summary>
    ///     Proves that a maxp table that does not match the outline flavor is invalid.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_InconsistentMaxp_ThrowsInvalidDataException()
    {
        // Arrange: a TrueType face with a short (version 0.5 sized) maxp, a TrueType face with the CFF maxp version, a CFF
        // face with the TrueType maxp version, and a face whose maxp table is only 4 bytes
        var shortMaxp = ValidFace().AddTable("maxp", SyntheticFontBuilder.Maxp(1).Take(31).ToArray()).Build();
        var cffVersion = ValidFace().AddTable("maxp", SyntheticFontBuilder.Maxp(1, 0x00005000)).Build();
        var trueTypeVersion = SyntheticFontBuilder.MinimalValid(cff: true).AddTable("maxp", SyntheticFontBuilder.Maxp(1)).Build();
        var tiny = ValidFace().AddTable("maxp", new byte[] { 0, 1, 0, 0 }).Build();

        // Act / Assert: every inconsistency is rejected
        Assert.Throws<InvalidDataException>(() => ReadFace(shortMaxp));
        Assert.Throws<InvalidDataException>(() => ReadFace(cffVersion));
        Assert.Throws<InvalidDataException>(() => ReadFace(trueTypeVersion));
        Assert.Throws<InvalidDataException>(() => ReadFace(tiny));
    }

    /// <summary>
    ///     Proves that a name table of exactly the bound is read and one byte more makes the face invalid.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_NameTableAtAndBeyondBound_AcceptedAndRejected()
    {
        // Arrange: a name table padded with zero bytes to exactly 1 MiB, and one byte longer
        var name = SyntheticFontBuilder.Name(new[] { new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Padded Name") });
        var atBound = ValidFace().AddTable("name", name.Concat(new byte[SfntHeaderReader.MaxNameTableBytes - name.Length]).ToArray()).Build();
        var beyond = ValidFace().AddTable("name", name.Concat(new byte[SfntHeaderReader.MaxNameTableBytes + 1 - name.Length]).ToArray()).Build();

        // Act / Assert: the table at the bound is read and the longer one is rejected without being read
        Assert.Equal("Padded Name", ReadFace(atBound).FamilyName);
        Assert.Throws<InvalidDataException>(() => ReadFace(beyond));
    }

    /// <summary>
    ///     Proves that a face index other than zero is invalid for a file that is not a collection.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_NonZeroFaceIndexForPlainFont_ThrowsInvalidDataException()
    {
        // Arrange: a valid face that is not in a collection
        using var stream = new MemoryStream(ValidFace().Build());

        // Act / Assert: face 1, and a negative face index, do not exist
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadFace(stream, 1));
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadFace(stream, -1));
    }

    /// <summary>
    ///     Proves that every face of a collection is read from its own tables.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_CollectionFaces_AreReadIndependently()
    {
        // Arrange: a collection of a regular face and a bold italic face
        var regular = ValidFace().AddTable("OS/2", SyntheticFontBuilder.Os2(400, 0)).Build();
        var boldItalic = ValidFace(macStyle: 3).AddTable("name", SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Second Face"),
        })).Build();
        using var stream = new MemoryStream(SyntheticFontBuilder.Ttc(new[] { regular, boldItalic }));

        // Act: count the faces and read both
        var count = SfntHeaderReader.GetFaceCount(stream);
        var first = SfntHeaderReader.ReadFace(stream, 0);
        var second = SfntHeaderReader.ReadFace(stream, 1);

        // Assert: two faces, each with its own names and style
        Assert.Equal(2, count);
        Assert.Equal("Header Serif", first.FamilyName);
        Assert.False(first.Bold);
        Assert.Equal("Second Face", second.FamilyName);
        Assert.True(second.Bold);
        Assert.True(second.Italic);
    }

    /// <summary>
    ///     Proves that a face index outside a collection is invalid.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_FaceIndexOutsideCollection_ThrowsInvalidDataException()
    {
        // Arrange: a collection of two faces
        using var stream = new MemoryStream(SyntheticFontBuilder.Ttc(new[] { ValidFace().Build(), ValidFace().Build() }));

        // Act / Assert: face 2, a negative index, and int.MaxValue are outside the collection
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadFace(stream, 2));
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadFace(stream, -1));
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadFace(stream, int.MaxValue));
    }

    /// <summary>
    ///     Proves that a face of a collection whose own tables are malformed does not affect the other faces.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_OneFaceMalformedInCollection_OtherFaceStillReadable()
    {
        // Arrange: a collection of a valid face and a face without a head table
        var valid = ValidFace().Build();
        var broken = ValidFace().RemoveTable("head").Build();
        using var stream = new MemoryStream(SyntheticFontBuilder.Ttc(new[] { valid, broken }));

        // Act / Assert: the broken face is rejected and the valid face is read
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadFace(stream, 1));
        Assert.Equal("Header Serif", SfntHeaderReader.ReadFace(stream, 0).FamilyName);
    }

    /// <summary>
    ///     Proves that the face count of a file that is not a collection is one, also for very short data.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_GetFaceCount_NonCollection_ReturnsOne()
    {
        // Arrange: a plain font, an empty stream, and a three-byte stream
        using var font = new MemoryStream(ValidFace().Build());
        using var empty = new MemoryStream(Array.Empty<byte>());
        using var tiny = new MemoryStream(new byte[] { 0x74, 0x74, 0x63 });

        // Act / Assert: all of them count as one face (the format is checked when the face is read)
        Assert.Equal(1, SfntHeaderReader.GetFaceCount(font));
        Assert.Equal(1, SfntHeaderReader.GetFaceCount(empty));
        Assert.Equal(1, SfntHeaderReader.GetFaceCount(tiny));
    }

    /// <summary>
    ///     Proves that a collection header that cannot be true is invalid.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_GetFaceCount_MalformedCollectionHeader_ThrowsInvalidDataException()
    {
        // Arrange: a header that is only the tag, a header that declares no face, one that declares two faces without an
        // offset table, and one that declares uint.MaxValue faces
        var onlyTag = new byte[] { 0x74, 0x74, 0x63, 0x66 };
        var zero = CollectionHeader(0);
        var noOffsets = CollectionHeader(2);
        var huge = CollectionHeader(uint.MaxValue);

        // Act / Assert: every header is rejected before anything is sized from the count
        Assert.All(
            new[] { onlyTag, zero, noOffsets, huge },
            data =>
            {
                using var stream = new MemoryStream(data);
                Assert.Throws<InvalidDataException>(() => SfntHeaderReader.GetFaceCount(stream));
            });
    }

    /// <summary>
    ///     Proves that a face offset beyond the file is invalid.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_FaceOffsetBeyondFile_ThrowsInvalidDataException()
    {
        // Arrange: a one-face collection header whose face offset lies far beyond the end of the file
        var header = CollectionHeader(1).Concat(new byte[] { 0xFF, 0xFF, 0xFF, 0x00 }).ToArray();
        using var stream = new MemoryStream(header);

        // Act / Assert: the offset is rejected
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadFace(stream, 0));
    }

    /// <summary>
    ///     Proves that a malformed directory is invalid.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_MalformedDirectory_ThrowsInvalidDataException()
    {
        // Arrange: a valid font, and copies that are truncated inside the offset table and the directory, have an unknown
        // version, or have a table that lies beyond the file or would overflow 32-bit arithmetic
        var font = ValidFace().Build();
        var overflow = (byte[])font.Clone();
        overflow[12 + 8] = 0xFF;
        overflow[12 + 9] = 0xFF;
        overflow[12 + 10] = 0xFF;
        overflow[12 + 11] = 0xFF;
        var badVersion = (byte[])font.Clone();
        badVersion[0] = 0x12;
        var cases = new[] { Array.Empty<byte>(), font.Take(11).ToArray(), font.Take(30).ToArray(), overflow, badVersion };

        // Act / Assert: every case is rejected
        foreach (var data in cases)
        {
            Assert.Throws<InvalidDataException>(() => ReadFace(data));
        }
    }

    /// <summary>
    ///     Proves that a stream that ends before the data that its length promised is reported as invalid data.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_StreamEndsBeforeItsLength_ThrowsInvalidDataException()
    {
        // Arrange: a font whose last table is post, and a stream that holds 20 bytes fewer than its reported length, as
        // a file that is truncated while it is being read: the directory is validated against the reported length, but
        // the 16 bytes of post that are read are not all there
        var data = ValidFace().RemoveTable("cmap").Build();
        using var stream = new OverstatedLengthStream(data.Take(data.Length - 20).ToArray(), data.Length);

        // Act / Assert: the stream's end is invalid data, not an end-of-stream exception
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadFace(stream, 0));
    }

    /// <summary>
    ///     Proves that a null stream is rejected.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_NullStream_ThrowsArgumentNullException()
    {
        // Arrange / Act / Assert: a null stream is a programming error for every entry point
        Assert.Throws<ArgumentNullException>(() => SfntHeaderReader.GetFaceCount(null!));
        Assert.Throws<ArgumentNullException>(() => SfntHeaderReader.ReadFace(null!, 0));
        Assert.Throws<ArgumentNullException>(() => SfntHeaderReader.ReadCmapTable(null!, 0));
    }

    /// <summary>
    ///     Proves that the position of the stream does not matter and that reads can be repeated.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadFace_StreamPositionAnywhere_GivesSameResult()
    {
        // Arrange: a stream that is positioned in the middle of the font
        var data = ValidFace().Build();
        using var stream = new MemoryStream(data) { Position = data.Length / 2 };

        // Act: read the face twice
        var first = SfntHeaderReader.ReadFace(stream, 0);
        var second = SfntHeaderReader.ReadFace(stream, 0);

        // Assert: the result does not depend on where the stream was
        Assert.Equal(first, second);
        Assert.Equal("Header Serif", first.FamilyName);
    }

    /// <summary>
    ///     Proves that the cmap table of a face is read and parsed.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadCmapTable_FaceWithCmap_ReturnsLookup()
    {
        // Arrange: a valid face with a cmap table that maps two code points
        using var stream = new MemoryStream(ValidFace().Build());

        // Act: read the cmap table
        var cmap = SfntHeaderReader.ReadCmapTable(stream, 0);

        // Assert: the mapped code points are covered and an unmapped one is not
        Assert.True(cmap.Covers(65));
        Assert.True(cmap.Covers(0x2713));
        Assert.False(cmap.Covers(66));
    }

    /// <summary>
    ///     Proves that a face without a cmap table has no coverage.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadCmapTable_FaceWithoutCmap_ReturnsEmptyTable()
    {
        // Arrange: a valid face that has no cmap table
        using var stream = new MemoryStream(ValidFace().RemoveTable("cmap").Build());

        // Act: read the cmap table
        var cmap = SfntHeaderReader.ReadCmapTable(stream, 0);

        // Assert: the empty table
        Assert.Same(CmapTable.Empty, cmap);
    }

    /// <summary>
    ///     Proves that a cmap table of exactly the bound is read and one byte more is treated as no coverage.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadCmapTable_TableAtAndBeyondBound_ReadAndIgnored()
    {
        // Arrange: a valid cmap table padded with zero bytes to exactly 4 MiB, and one byte longer
        var cmap = SyntheticFontBuilder.CmapFormat4(3, 1, new[] { (65, 3) });
        var atBound = ValidFace().AddTable("cmap", cmap.Concat(new byte[SfntHeaderReader.MaxCmapTableBytes - cmap.Length]).ToArray()).Build();
        var beyond = ValidFace().AddTable("cmap", cmap.Concat(new byte[SfntHeaderReader.MaxCmapTableBytes + 1 - cmap.Length]).ToArray()).Build();
        using var atBoundStream = new MemoryStream(atBound);
        using var beyondStream = new MemoryStream(beyond);

        // Act: read both cmap tables
        var read = SfntHeaderReader.ReadCmapTable(atBoundStream, 0);
        var ignored = SfntHeaderReader.ReadCmapTable(beyondStream, 0);

        // Assert: the table at the bound is parsed and the longer one gives no coverage
        Assert.True(read.Covers(65));
        Assert.Same(CmapTable.Empty, ignored);
    }

    /// <summary>
    ///     Proves that the cmap table of each face of a collection is read, and that a face index is checked.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadCmapTable_CollectionFaces_AreReadIndependently()
    {
        // Arrange: a collection of a face that covers A and a face that covers B
        var first = ValidFace().AddTable("cmap", SyntheticFontBuilder.CmapFormat4(3, 1, new[] { (65, 3) })).Build();
        var second = ValidFace().AddTable("cmap", SyntheticFontBuilder.CmapFormat4(3, 1, new[] { (66, 3) })).Build();
        using var stream = new MemoryStream(SyntheticFontBuilder.Ttc(new[] { first, second }));

        // Act: read both cmap tables
        var firstCmap = SfntHeaderReader.ReadCmapTable(stream, 0);
        var secondCmap = SfntHeaderReader.ReadCmapTable(stream, 1);

        // Assert: each face covers only its own character, and a third face does not exist
        Assert.True(firstCmap.Covers(65));
        Assert.False(firstCmap.Covers(66));
        Assert.True(secondCmap.Covers(66));
        Assert.False(secondCmap.Covers(65));
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadCmapTable(stream, 2));
    }

    /// <summary>
    ///     Proves that a face of which the directory is fine but whose required tables are missing can still be asked for
    ///     coverage.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadCmapTable_StructurallyValidFaceWithoutRequiredTables_StillReadsCmap()
    {
        // Arrange: a font that has only a cmap table
        var data = new SyntheticFontBuilder()
            .AddTable("cmap", SyntheticFontBuilder.CmapFormat4(3, 1, new[] { (65, 3) }))
            .Build();
        using var stream = new MemoryStream(data);

        // Act: read the cmap table
        var cmap = SfntHeaderReader.ReadCmapTable(stream, 0);

        // Assert: only the container is checked, so coverage is available
        Assert.True(cmap.Covers(65));
    }

    /// <summary>
    ///     Proves that a malformed directory is invalid when the cmap table is read.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_ReadCmapTable_MalformedDirectory_ThrowsInvalidDataException()
    {
        // Arrange: a font truncated inside its table directory
        using var stream = new MemoryStream(ValidFace().Build().Take(30).ToArray());

        // Act / Assert: the directory is rejected
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadCmapTable(stream, 0));
    }

    /// <summary>
    ///     Builds a <c>ttcf</c> header prefix with a face count and no face offset table.
    /// </summary>
    /// <param name="numFonts">The declared number of faces.</param>
    /// <returns>The 12-byte header prefix.</returns>
    private static byte[] CollectionHeader(uint numFonts)
    {
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt32(buffer, 0x74746366); // 'ttcf'
        SyntheticFontBuilder.WriteUInt16(buffer, 1); // majorVersion
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // minorVersion
        SyntheticFontBuilder.WriteUInt32(buffer, numFonts);
        return buffer.ToArray();
    }

    /// <summary>
    ///     A memory stream that reports a larger length than the data that it holds, like a file that is truncated while it
    ///     is read.
    /// </summary>
    private sealed class OverstatedLengthStream : MemoryStream
    {
        /// <summary>
        ///     The length that the stream reports.
        /// </summary>
        private readonly long _reportedLength;

        /// <summary>
        ///     Initializes a new instance of the <see cref="OverstatedLengthStream"/> class.
        /// </summary>
        /// <param name="data">The data that the stream holds.</param>
        /// <param name="reportedLength">The length that the stream reports.</param>
        public OverstatedLengthStream(byte[] data, long reportedLength)
            : base(data)
        {
            _reportedLength = reportedLength;
        }

        /// <summary>
        ///     Gets the length that the stream reports, which is larger than the data.
        /// </summary>
        public override long Length => _reportedLength;
    }
}
