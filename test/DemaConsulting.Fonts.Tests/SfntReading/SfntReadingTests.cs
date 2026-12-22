using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Subsystem tests of the SfntReading subsystem: the units of the subsystem working together on synthetic fonts that
///     the shared test support builds, without any third-party font file. The subsystem is internal, so the tests reach
///     it through the internal visibility of the library to this test assembly.
/// </summary>
public class SfntReadingTests
{
    /// <summary>
    ///     Validates that every face of a collection is located on its own, with offsets that are absolute in the file.
    /// </summary>
    [Fact]
    public void SfntReading_Structure_CollectionFaces_AreLocatedIndependently()
    {
        // Arrange: three single-face fonts that differ in their tables, wrapped in one collection
        var first = SyntheticFontBuilder.MinimalValid().Build();
        var second = SyntheticFontBuilder.MinimalValid().AddTable(
            "name", SyntheticFontBuilder.Name(new[] { new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Second") })).Build();
        var third = SyntheticFontBuilder.MinimalValid(cff: true).Build();
        var collection = SyntheticFontBuilder.Ttc(new[] { first, second, third });

        // Act: read the collection header and parse every face through its own offset
        var isCollection = SfntContainer.TryReadTtcHeader(collection, out var faceOffsets);
        var containers = faceOffsets.Select(offset => SfntContainer.Parse(collection, offset)).ToList();

        // Assert: three faces are found, each with its own tables and a range that lies inside the file
        Assert.True(isCollection);
        Assert.Equal(3, containers.Count);
        Assert.Multiple(
            () => Assert.False(containers[0].TryGetTable("name", out _)),
            () => Assert.True(containers[1].TryGetTable("name", out _)),
            () => Assert.True(containers[2].TryGetTable("CFF ", out _)),
            () => Assert.False(containers[0].TryGetTable("CFF ", out _)));
        foreach (var container in containers)
        {
            Assert.True(container.TryGetTable("head", out var head));
            Assert.True(head.Offset + head.Length <= collection.Length);
        }
    }

    /// <summary>
    ///     Validates that every kind of malformed structure is reported as invalid data and nothing else.
    /// </summary>
    [Fact]
    public void SfntReading_Structure_MalformedStructure_IsReportedAsInvalidData()
    {
        // Arrange: a valid font and a collection, and variants of them whose structure is broken in different ways
        var font = SyntheticFontBuilder.MinimalValid().Build();
        var collection = SyntheticFontBuilder.Ttc(new[] { font, font });
        var malformed = new List<byte[]>
        {
            Array.Empty<byte>(),
            font.Take(11).ToArray(),
            font.Take(20).ToArray(),
            font.Take(font.Length - 1).ToArray(),
            collection.Take(8).ToArray(),
            collection.Take(14).ToArray(),
            WithByte(font, 0, 0x12),
            WithByte(font, 12 + 8, 0xFF),
            WithByte(collection, 8, 0xFF),
            WithByte(collection, 12, 0xFF),
        };

        // Act / Assert: whichever way the structure is read, only InvalidDataException can come out
        foreach (var data in malformed)
        {
            Assert.Throws<InvalidDataException>(() => ParseEveryFace(data));
        }
    }

    /// <summary>
    ///     Validates that the names and the style of every face of a collection are resolved from that face's own tables.
    /// </summary>
    [Fact]
    public void SfntReading_Identity_CollectionFaces_NamesAndStyleAreResolved()
    {
        // Arrange: a collection of a regular sans face, a bold serif face with a typographic family, and an italic
        // fixed-pitch face that must not be embedded
        var sans = SyntheticFontBuilder.MinimalValid()
            .AddTable("name", SyntheticFontBuilder.Name(new[]
            {
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Sample Sans"),
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, "Regular"),
            }))
            .AddTable("OS/2", SyntheticFontBuilder.Os2(400, 0, sFamilyClass: 0x0805))
            .AddTable("post", SyntheticFontBuilder.Post(0))
            .Build();
        var serif = SyntheticFontBuilder.MinimalValid(macStyle: 1)
            .AddTable("name", SyntheticFontBuilder.Name(new[]
            {
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Sample Serif Bold"),
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, "Bold"),
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 16, "Sample Serif"),
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 17, "Bold"),
            }))
            .AddTable("OS/2", SyntheticFontBuilder.Os2(700, 0x20, sFamilyClass: 0x0105))
            .AddTable("post", SyntheticFontBuilder.Post(0))
            .Build();
        var mono = SyntheticFontBuilder.MinimalValid()
            .AddTable("name", SyntheticFontBuilder.Name(new[]
            {
                new SyntheticFontBuilder.NameRecord(1, 0, 0, 1, "Sample Mono"),
                new SyntheticFontBuilder.NameRecord(1, 0, 0, 2, "Italic"),
            }))
            .AddTable("OS/2", SyntheticFontBuilder.Os2(400, 0x1, fsType: 0x0002))
            .AddTable("post", SyntheticFontBuilder.Post(1, italicAngle: -11))
            .Build();
        var collection = SyntheticFontBuilder.Ttc(new[] { sans, serif, mono });

        // Act: read every face through its own offset
        Assert.True(SfntContainer.TryReadTtcHeader(collection, out var faceOffsets));
        var faces = faceOffsets.Select(offset => ReadFace(collection, offset)).ToList();

        // Assert: each face has its own names and style
        Assert.Equal(3, faces.Count);
        Assert.Multiple(
            () => Assert.Equal("Sample Sans", faces[0].Name.FamilyName),
            () => Assert.Equal("Regular", faces[0].Name.SubfamilyName),
            () => Assert.False(faces[0].Style.IsBold),
            () => Assert.Equal(false, faces[0].Style.IsSerif),
            () => Assert.Equal("Sample Serif", faces[1].Name.FamilyName),
            () => Assert.Equal("Bold", faces[1].Name.SubfamilyName),
            () => Assert.True(faces[1].Style.IsBold),
            () => Assert.Equal(700, faces[1].Style.WeightClass),
            () => Assert.Equal(true, faces[1].Style.IsSerif),
            () => Assert.Equal("Sample Mono", faces[2].Name.FamilyName),
            () => Assert.True(faces[2].Style.IsItalic),
            () => Assert.True(faces[2].Style.IsFixedPitch),
            () => Assert.False(faces[2].Style.IsEmbeddable),
            () => Assert.Null(faces[2].Style.IsSerif));
    }

    /// <summary>
    ///     Validates that missing or damaged optional tables are absent information and not an error.
    /// </summary>
    [Fact]
    public void SfntReading_Identity_MissingOptionalTables_AreAbsentInformation()
    {
        // Arrange: a face with no optional table at all, and a face whose name, OS/2, and post tables are too short
        var bare = SyntheticFontBuilder.MinimalValid(macStyle: 3).Build();
        var damaged = SyntheticFontBuilder.MinimalValid()
            .AddTable("name", new byte[] { 0, 0, 0, 1 })
            .AddTable("OS/2", SyntheticFontBuilder.Os2(900, 0x21).Take(5).ToArray())
            .AddTable("post", SyntheticFontBuilder.Post(1).Take(9).ToArray())
            .Build();

        // Act: read both faces
        var bareFace = ReadFace(bare, 0);
        var damagedFace = ReadFace(damaged, 0);

        // Assert: the bare face takes its style from head.macStyle and has no names, and the damaged face is
        // accepted with only the information that its short tables can hold
        Assert.Multiple(
            () => Assert.Null(bareFace.Name.FamilyName),
            () => Assert.True(bareFace.Style.IsBold),
            () => Assert.True(bareFace.Style.IsItalic),
            () => Assert.Equal(700, bareFace.Style.WeightClass),
            () => Assert.Equal(0, bareFace.Style.FsType),
            () => Assert.Null(bareFace.Style.IsSerif),
            () => Assert.Null(damagedFace.Name.FamilyName),
            () => Assert.False(damagedFace.Style.IsBold),
            () => Assert.False(damagedFace.Style.IsFixedPitch),
            () => Assert.Equal(400, damagedFace.Style.WeightClass));
    }

    /// <summary>
    ///     Validates that the coverage of every face of a collection is read from that face's own cmap table.
    /// </summary>
    [Fact]
    public void SfntReading_Coverage_CollectionFaces_CoverageIsReadFromEachFace()
    {
        // Arrange: a collection of a face with a BMP (format 4) cmap, a face with a full repertoire (format 12) cmap, and
        // a face with a Windows Symbol cmap
        var bmp = SyntheticFontBuilder.MinimalValid()
            .AddTable("cmap", SyntheticFontBuilder.CmapFormat4(3, 1, new[] { (0x41, 1), (0x2713, 2) }))
            .Build();
        var full = SyntheticFontBuilder.MinimalValid()
            .AddTable("cmap", SyntheticFontBuilder.CmapFormat12(3, 10, new[] { (0x1F600u, 0x1F64Fu, 5u) }))
            .Build();
        var symbol = SyntheticFontBuilder.MinimalValid()
            .AddTable("cmap", SyntheticFontBuilder.CmapFormat4(3, 0, new[] { (0xF0A1, 3) }))
            .Build();
        var collection = SyntheticFontBuilder.Ttc(new[] { bmp, full, symbol });

        // Act: read the coverage of every face through its own offset
        Assert.True(SfntContainer.TryReadTtcHeader(collection, out var faceOffsets));
        var coverage = faceOffsets.Select(offset => ReadCoverage(collection, offset)).ToList();

        // Assert: each face covers its own characters and not those of the other faces
        Assert.Equal(3, coverage.Count);
        Assert.Multiple(
            () => Assert.True(coverage[0].Covers(0x41)),
            () => Assert.True(coverage[0].Covers(0x2713)),
            () => Assert.False(coverage[0].Covers(0x1F600)),
            () => Assert.True(coverage[1].Covers(0x1F600)),
            () => Assert.False(coverage[1].Covers(0x41)),
            () => Assert.True(coverage[2].Covers(0xA1)),
            () => Assert.True(coverage[2].Covers(0xF0A1)),
            () => Assert.False(coverage[2].Covers(0x41)));
    }

    /// <summary>
    ///     Validates that a face without a usable cmap table covers nothing and is not an error.
    /// </summary>
    [Fact]
    public void SfntReading_Coverage_FaceWithoutUsableCmap_CoversNothing()
    {
        // Arrange: a face with no cmap table, a face whose cmap table is too short, and a face whose only subtable is
        // truncated (it declares more bytes than the table holds)
        var none = SyntheticFontBuilder.MinimalValid().Build();
        var tooShort = SyntheticFontBuilder.MinimalValid().AddTable("cmap", new byte[] { 0, 0 }).Build();
        var malformed = SyntheticFontBuilder.MinimalValid()
            .AddTable("cmap", SyntheticFontBuilder.CmapFormat4(3, 1, new[] { (0x41, 1) }).Take(40).ToArray())
            .Build();

        // Act: read the coverage of the three faces
        var coverage = new[] { none, tooShort, malformed }.Select(font => ReadCoverage(font, 0)).ToList();

        // Assert: none of them covers any character, and none of them is an error
        Assert.All(coverage, table => Assert.False(table.Covers(0x41)));
    }

    /// <summary>
    ///     Validates that the face count, the identity and style, and the coverage of every face of a collection are read
    ///     from a stream, each face from its own tables.
    /// </summary>
    [Fact]
    public void SfntReading_HeaderRead_CollectionFaces_ReportCountNamesStyleAndCoverage()
    {
        // Arrange: a collection of a regular sans face that covers A and a bold serif face that covers B
        var sans = SyntheticFontBuilder.BuildFace("Stream Sans", "Regular", 400, 0, false, new[] { 0x41 });
        var serif = SyntheticFontBuilder.MinimalValid(macStyle: 1)
            .AddTable("name", SyntheticFontBuilder.Name(new[]
            {
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Stream Serif"),
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, "Bold"),
            }))
            .AddTable("OS/2", SyntheticFontBuilder.Os2(700, 0x20, sFamilyClass: 0x0105))
            .AddTable("cmap", SyntheticFontBuilder.CmapFormat4(3, 1, new[] { (0x42, 1) }))
            .Build();
        using var stream = new MemoryStream(SyntheticFontBuilder.Ttc(new[] { sans, serif }));

        // Act: count the faces, then read the identity, the style, and the coverage of each
        var count = SfntHeaderReader.GetFaceCount(stream);
        var infos = Enumerable.Range(0, count).Select(index => SfntHeaderReader.ReadFace(stream, index)).ToList();
        var coverageTables = Enumerable.Range(0, count).Select(index => SfntHeaderReader.ReadCmapTable(stream, index)).ToList();

        // Assert: two faces, each with its own names, style, and coverage
        Assert.Equal(2, count);
        Assert.Multiple(
            () => Assert.Equal("Stream Sans", infos[0].FamilyName),
            () => Assert.False(infos[0].Bold),
            () => Assert.Equal("Stream Serif", infos[1].FamilyName),
            () => Assert.True(infos[1].Bold),
            () => Assert.Equal(true, infos[1].Serif),
            () => Assert.True(coverageTables[0].Covers(0x41)),
            () => Assert.False(coverageTables[0].Covers(0x42)),
            () => Assert.True(coverageTables[1].Covers(0x42)),
            () => Assert.False(coverageTables[1].Covers(0x41)));
    }

    /// <summary>
    ///     Validates that reading the identity and the style of a face reads only header data, never the glyph data.
    /// </summary>
    [Fact]
    public void SfntReading_HeaderRead_LargeGlyphData_IsNotRead()
    {
        // Arrange: a face with 300 000 bytes of glyph data, a large hmtx table, and a recording stream over it
        var data = SyntheticFontBuilder.MinimalValid()
            .AddTable("glyf", new byte[300_000])
            .AddTable("hmtx", new byte[100_000])
            .AddTable("name", SyntheticFontBuilder.Name(new[] { new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Big Glyphs") }))
            .AddTable("OS/2", SyntheticFontBuilder.Os2(400, 0))
            .AddTable("post", SyntheticFontBuilder.Post(0))
            .Build();
        var container = SfntContainer.Parse(data);
        Assert.True(container.TryGetTable("glyf", out var glyf));
        Assert.True(container.TryGetTable("hmtx", out var hmtx));
        using var stream = new RecordingStream(data);

        // Act: read the identity and the style
        var info = SfntHeaderReader.ReadFace(stream, 0);

        // Assert: the names are right, a few kilobytes at most were read, and none of them were glyph or metrics data
        Assert.Equal("Big Glyphs", info.FamilyName);
        Assert.True(stream.TotalBytesRead < 4096, "bytes read: " + stream.TotalBytesRead);
        Assert.DoesNotContain(stream.Reads, read => Overlaps(read, glyf) || Overlaps(read, hmtx));
    }

    /// <summary>
    ///     Determines whether a read overlaps a table.
    /// </summary>
    /// <param name="read">The position and count of the read.</param>
    /// <param name="table">The offset and length of the table.</param>
    /// <returns><see langword="true"/> when the read touches the table.</returns>
    private static bool Overlaps((long Position, int Count) read, (int Offset, int Length) table) =>
        read.Position < table.Offset + (long)table.Length && read.Position + read.Count > table.Offset;

    /// <summary>
    ///     Reads the coverage of one face from its cmap table.
    /// </summary>
    /// <param name="data">The font data (the whole collection for a face of a collection).</param>
    /// <param name="offsetTableStart">The offset of the offset table of the face.</param>
    /// <returns>The cmap table of the face, or the empty table when the face has none.</returns>
    private static CmapTable ReadCoverage(byte[] data, int offsetTableStart)
    {
        var container = SfntContainer.Parse(data, offsetTableStart);
        return container.TryGetTable("cmap", out var range) ? CmapTable.Parse(data, range.Offset, range.Length) : CmapTable.Empty;
    }

    /// <summary>
    ///     Reads the names and the style of one face from its tables, the way the header reader of the subsystem does.
    /// </summary>
    /// <param name="data">The font data (the whole collection for a face of a collection).</param>
    /// <param name="offsetTableStart">The offset of the offset table of the face.</param>
    /// <returns>The name table and the style table of the face.</returns>
    private static (NameTable Name, StyleTable Style) ReadFace(byte[] data, int offsetTableStart)
    {
        var container = SfntContainer.Parse(data, offsetTableStart);
        var name = container.TryGetTable("name", out var nameRange)
            ? NameTable.Parse(data, nameRange.Offset, nameRange.Length)
            : NameTable.Empty;
        Assert.True(container.TryGetTable("head", out var head));
        var macStyle = SfntContainer.ReadUInt16(data, head.Offset + 44);
        (int Offset, int Length)? os2 = container.TryGetTable("OS/2", out var os2Range) ? os2Range : null;
        (int Offset, int Length)? post = container.TryGetTable("post", out var postRange) ? postRange : null;
        return (name, StyleTable.Parse(data, macStyle, os2, post));
    }

    /// <summary>
    ///     Parses the container, or every face of the collection, of font data.
    /// </summary>
    /// <param name="data">The font data.</param>
    private static void ParseEveryFace(byte[] data)
    {
        if (SfntContainer.TryReadTtcHeader(data, out var faceOffsets))
        {
            foreach (var offset in faceOffsets)
            {
                SfntContainer.Parse(data, offset);
            }
        }
        else
        {
            SfntContainer.Parse(data);
        }
    }

    /// <summary>
    ///     Copies data and replaces one byte.
    /// </summary>
    /// <param name="data">The data to copy.</param>
    /// <param name="index">The index of the byte to replace.</param>
    /// <param name="value">The new value.</param>
    /// <returns>The modified copy.</returns>
    private static byte[] WithByte(byte[] data, int index, byte value)
    {
        var copy = (byte[])data.Clone();
        copy[index] = value;
        return copy;
    }

    /// <summary>
    ///     A read-only seekable stream over a byte array that records every read, so that a test can see which bytes of
    ///     a font file a reader touched.
    /// </summary>
    private sealed class RecordingStream : Stream
    {
        /// <summary>
        ///     The stream that holds the data.
        /// </summary>
        private readonly MemoryStream _inner;

        /// <summary>
        ///     The position and count of every read.
        /// </summary>
        private readonly List<(long Position, int Count)> _reads = new();

        /// <summary>
        ///     Initializes a new instance of the <see cref="RecordingStream"/> class.
        /// </summary>
        /// <param name="data">The data to serve.</param>
        public RecordingStream(byte[] data)
        {
            _inner = new MemoryStream(data, writable: false);
        }

        /// <summary>
        ///     Gets the position and count of every read, in order.
        /// </summary>
        public IReadOnlyList<(long Position, int Count)> Reads => _reads;

        /// <summary>
        ///     Gets the total number of bytes that were read.
        /// </summary>
        public long TotalBytesRead => _reads.Sum(read => (long)read.Count);

        /// <inheritdoc/>
        public override bool CanRead => true;

        /// <inheritdoc/>
        public override bool CanSeek => true;

        /// <inheritdoc/>
        public override bool CanWrite => false;

        /// <inheritdoc/>
        public override long Length => _inner.Length;

        /// <inheritdoc/>
        public override long Position
        {
            get => _inner.Position;
            set => _inner.Position = value;
        }

        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count)
        {
            var position = _inner.Position;
            var read = _inner.Read(buffer, offset, count);
            _reads.Add((position, read));
            return read;
        }

        /// <inheritdoc/>
        public override long Seek(long offset, SeekOrigin origin) => _inner.Seek(offset, origin);

        /// <inheritdoc/>
        public override void Flush()
        {
            // Nothing to flush: the stream is read-only
        }

        /// <inheritdoc/>
        public override void SetLength(long value) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
