using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Tests of the version of the <c>ttcf</c> TrueType Collection header, on every reading path: the in-memory header
///     reader (<see cref="SfntContainer"/>), the stream reader (<see cref="SfntHeaderReader"/>), and the public
///     <see cref="FontFace"/> entry points that use them. The OpenType specification defines the header versions 1.0 and
///     2.0 (version 2.0 adds three digital-signature fields after the face offset table); any other version has an
///     unknown layout and must be reported as invalid data, on every path.
/// </summary>
public class TtcVersionTests
{
    /// <summary>
    ///     The size in bytes of the digital-signature fields of a version 2.0 header.
    /// </summary>
    private const int SignatureFieldsSize = 12;

    /// <summary>
    ///     The unsupported (major, minor) versions that every path must reject: the pre-release versions, an unknown minor
    ///     of a defined major, the next major, and the extreme values.
    /// </summary>
    public static TheoryData<int, int> UnsupportedVersions => new()
    {
        { 0, 0 },
        { 0, 1 },
        { 1, 1 },
        { 2, 1 },
        { 3, 0 },
        { 0xFFFF, 0 },
        { 1, 0xFFFF },
        { 0xFFFF, 0xFFFF },
    };

    /// <summary>
    ///     Builds a collection of two faces with a version 1.0 header.
    /// </summary>
    /// <returns>The collection file.</returns>
    private static byte[] BuildVersion1()
    {
        return SyntheticFontBuilder.Ttc(new[]
        {
            SyntheticFontBuilder.BuildFace("Alpha", codePoints: new[] { 0x41 }),
            SyntheticFontBuilder.BuildFace("Beta", codePoints: new[] { 0x42 }),
        });
    }

    /// <summary>
    ///     Builds the same collection as <see cref="BuildVersion1"/> with a complete version 2.0 header, that is with the
    ///     digital-signature fields after the face offset table and with every offset moved by their size.
    /// </summary>
    /// <returns>The collection file.</returns>
    private static byte[] BuildVersion2()
    {
        var version1 = BuildVersion1();
        var faceCount = (int)SfntContainer.ReadUInt32(version1, 8);
        var insertAt = 12 + (4 * faceCount);

        // The header up to the face offset table, the (empty) signature fields, and then the faces
        var data = new byte[version1.Length + SignatureFieldsSize];
        Array.Copy(version1, 0, data, 0, insertAt);
        Array.Copy(version1, insertAt, data, insertAt + SignatureFieldsSize, version1.Length - insertAt);
        SetVersion(data, 2, 0);
        PutUInt32(data, insertAt, 0x44534947); // signature tag
        PutUInt32(data, insertAt + 4, 0); // signature length
        PutUInt32(data, insertAt + 8, 0); // signature offset

        // Every face offset and every table offset is absolute from the start of the file, so it moves with the faces
        for (var index = 0; index < faceCount; index++)
        {
            var faceOffset = (int)SfntContainer.ReadUInt32(data, 12 + (4 * index)) + SignatureFieldsSize;
            PutUInt32(data, 12 + (4 * index), (uint)faceOffset);
            var tableCount = SfntContainer.ReadUInt16(data, faceOffset + 4);
            for (var table = 0; table < tableCount; table++)
            {
                var field = faceOffset + 12 + (table * 16) + 8;
                PutUInt32(data, field, SfntContainer.ReadUInt32(data, field) + SignatureFieldsSize);
            }
        }

        return data;
    }

    /// <summary>
    ///     Returns a copy of a collection with another header version, everything else unchanged.
    /// </summary>
    /// <param name="data">The collection file.</param>
    /// <param name="major">The <c>majorVersion</c>.</param>
    /// <param name="minor">The <c>minorVersion</c>.</param>
    /// <returns>The changed copy.</returns>
    private static byte[] WithVersion(byte[] data, int major, int minor)
    {
        var copy = (byte[])data.Clone();
        SetVersion(copy, major, minor);
        return copy;
    }

    /// <summary>
    ///     Overwrites the <c>majorVersion</c> and <c>minorVersion</c> fields of a collection header.
    /// </summary>
    /// <param name="data">The collection file.</param>
    /// <param name="major">The <c>majorVersion</c>.</param>
    /// <param name="minor">The <c>minorVersion</c>.</param>
    private static void SetVersion(byte[] data, int major, int minor)
    {
        data[4] = (byte)(major >> 8);
        data[5] = (byte)major;
        data[6] = (byte)(minor >> 8);
        data[7] = (byte)minor;
    }

    /// <summary>
    ///     Overwrites four bytes with a big-endian unsigned 32-bit integer.
    /// </summary>
    /// <param name="data">The data.</param>
    /// <param name="index">The index of the first byte.</param>
    /// <param name="value">The value.</param>
    private static void PutUInt32(byte[] data, int index, uint value)
    {
        data[index] = (byte)(value >> 24);
        data[index + 1] = (byte)(value >> 16);
        data[index + 2] = (byte)(value >> 8);
        data[index + 3] = (byte)value;
    }

    /// <summary>
    ///     Runs an action over a collection that is written to a temporary file.
    /// </summary>
    /// <param name="data">The content of the file.</param>
    /// <param name="action">The action; it receives the path of the file.</param>
    private static void WithTemporaryFile(byte[] data, Action<string> action)
    {
        var directory = Path.Join(Path.GetTempPath(), "TtcVersionTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Join(directory, "collection.ttc");
            File.WriteAllBytes(path, data);
            action(path);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>
    ///     Proves that the in-memory header reader accepts versions 1.0 and 2.0 and reports the faces of both.
    /// </summary>
    [Fact]
    public void SfntContainer_TryReadTtcHeader_Version1And2_ReturnsFaceOffsets()
    {
        // Arrange: the same two faces under a version 1.0 and a version 2.0 header
        var version1 = BuildVersion1();
        var version2 = BuildVersion2();

        // Act: read both headers
        var isCollection1 = SfntContainer.TryReadTtcHeader(version1, out var offsets1);
        var isCollection2 = SfntContainer.TryReadTtcHeader(version2, out var offsets2);

        // Assert: both are collections of two faces; version 2.0 starts every face after the signature fields, and
        // every face is parsable
        Assert.Multiple(
            () => Assert.True(isCollection1),
            () => Assert.True(isCollection2),
            () => Assert.Equal(2, offsets1.Count),
            () => Assert.Equal(offsets1.Select(offset => offset + SignatureFieldsSize), offsets2),
            () => Assert.True(SfntContainer.Parse(version1, offsets1[1]).TryGetTable("head", out _)),
            () => Assert.True(SfntContainer.Parse(version2, offsets2[1]).TryGetTable("head", out _)));
    }

    /// <summary>
    ///     Proves that the in-memory header reader rejects every other header version.
    /// </summary>
    /// <param name="major">The <c>majorVersion</c>.</param>
    /// <param name="minor">The <c>minorVersion</c>.</param>
    [Theory]
    [MemberData(nameof(UnsupportedVersions))]
    public void SfntContainer_TryReadTtcHeader_UnsupportedVersion_ThrowsInvalidDataException(int major, int minor)
    {
        // Arrange: a well-formed collection whose header declares an unsupported version
        var data = WithVersion(BuildVersion1(), major, minor);

        // Act / Assert: the header is rejected as invalid data
        Assert.Throws<InvalidDataException>(() => SfntContainer.TryReadTtcHeader(data, out _));
    }

    /// <summary>
    ///     Proves that a version 2.0 header that is cut inside the signature fields is rejected, and that the same bytes
    ///     are a complete header in version 1.0.
    /// </summary>
    [Fact]
    public void SfntContainer_TryReadTtcHeader_Version2WithoutSignatureFields_ThrowsInvalidDataException()
    {
        // Arrange: a header of one face that ends right after the face offset table
        var header = new byte[16];
        PutUInt32(header, 0, SfntContainer.TtcTag);
        PutUInt32(header, 8, 1);
        var version1 = WithVersion(header, 1, 0);
        var version2 = WithVersion(header, 2, 0);

        // Act: read both headers
        var isCollection = SfntContainer.TryReadTtcHeader(version1, out var offsets);

        // Assert: version 1.0 is complete, and version 2.0 lacks the signature fields
        Assert.True(isCollection);
        Assert.Single(offsets);
        Assert.Throws<InvalidDataException>(() => SfntContainer.TryReadTtcHeader(version2, out _));
    }

    /// <summary>
    ///     Proves that the stream reader accepts versions 1.0 and 2.0: it counts and reads the faces of both.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_Version1And2_CountsAndReadsFaces()
    {
        // Arrange: the same two faces under a version 1.0 and a version 2.0 header; act and assert for each
        AssertStreamReaderCountsAndReadsFaces(BuildVersion1());
        AssertStreamReaderCountsAndReadsFaces(BuildVersion2());
    }

    /// <summary>
    ///     Counts the faces of a collection through the stream reader and reads the second one.
    /// </summary>
    /// <param name="data">The collection.</param>
    private static void AssertStreamReaderCountsAndReadsFaces(byte[] data)
    {
        using var stream = new MemoryStream(data);

        // Act: count the faces and read the second one
        var count = SfntHeaderReader.GetFaceCount(stream);
        var second = SfntHeaderReader.ReadFace(stream, 1);

        // Assert: two faces, and the second face is read from its own tables
        Assert.Equal(2, count);
        Assert.Equal("Beta", second.FamilyName);
    }

    /// <summary>
    ///     Proves that the stream reader rejects every other header version, whichever member it is asked for.
    /// </summary>
    /// <param name="major">The <c>majorVersion</c>.</param>
    /// <param name="minor">The <c>minorVersion</c>.</param>
    [Theory]
    [MemberData(nameof(UnsupportedVersions))]
    public void SfntHeaderReader_UnsupportedVersion_ThrowsInvalidDataException(int major, int minor)
    {
        // Arrange: a well-formed collection whose header declares an unsupported version
        using var stream = new MemoryStream(WithVersion(BuildVersion1(), major, minor));

        // Act / Assert: neither the face count nor any face is available
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.GetFaceCount(stream));
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadFace(stream, 0));
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadFace(stream, 1));
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadCmapTable(stream, 0));
    }

    /// <summary>
    ///     Proves that the stream reader requires the signature fields of a version 2.0 header.
    /// </summary>
    [Fact]
    public void SfntHeaderReader_Version2WithoutSignatureFields_ThrowsInvalidDataException()
    {
        // Arrange: a version 2.0 header of one face that ends right after the face offset table
        var header = new byte[16];
        PutUInt32(header, 0, SfntContainer.TtcTag);
        PutUInt32(header, 8, 1);
        using var stream = new MemoryStream(WithVersion(header, 2, 0));

        // Act / Assert: the header is incomplete
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.GetFaceCount(stream));
    }

    /// <summary>
    ///     Proves that FromBytes and ReadFaces accept versions 1.0 and 2.0.
    /// </summary>
    [Fact]
    public void FontFace_FromBytesAndReadFaces_Version1And2_ReturnTheFaces()
    {
        // Arrange: the same two faces under a version 1.0 and a version 2.0 header
        foreach (var data in new[] { BuildVersion1(), BuildVersion2() })
        {
            // Act: read one face, and all faces
            var second = FontFace.FromBytes(data, "collection.ttc", 1);
            var all = FontFace.ReadFaces(data, "collection.ttc");

            // Assert: the second face is Beta, and both faces are returned in order
            Assert.Equal("Beta", second.Family);
            Assert.Equal(new[] { "Alpha", "Beta" }, all.Select(face => face.Family));
            Assert.True(all[1].Covers(0x42));
        }
    }

    /// <summary>
    ///     Proves that FromBytes and ReadFaces report every other header version as invalid data.
    /// </summary>
    /// <param name="major">The <c>majorVersion</c>.</param>
    /// <param name="minor">The <c>minorVersion</c>.</param>
    [Theory]
    [MemberData(nameof(UnsupportedVersions))]
    public void FontFace_FromBytesAndReadFaces_UnsupportedVersion_ThrowsInvalidDataException(int major, int minor)
    {
        // Arrange: a well-formed collection whose header declares an unsupported version
        var data = WithVersion(BuildVersion1(), major, minor);

        // Act / Assert: no entry point returns a face
        Assert.Throws<InvalidDataException>(() => FontFace.FromBytes(data, "collection.ttc"));
        Assert.Throws<InvalidDataException>(() => FontFace.FromBytes(data, "collection.ttc", 1));
        Assert.Throws<InvalidDataException>(() => FontFace.ReadFaces(data, "collection.ttc"));
    }

    /// <summary>
    ///     Proves that FromFile and ReadFaces accept versions 1.0 and 2.0 of a collection file.
    /// </summary>
    [Fact]
    public void FontFace_FromFileAndReadFaces_Version1And2_ReturnTheFaces()
    {
        // Arrange: the same two faces under a version 1.0 and a version 2.0 header, in files
        foreach (var data in new[] { BuildVersion1(), BuildVersion2() })
        {
            WithTemporaryFile(data, path =>
            {
                // Act: read one face, and all faces
                var second = FontFace.FromFile(path, 1);
                var all = FontFace.ReadFaces(path);

                // Assert: the second face is Beta, and both faces are returned in order
                Assert.Equal("Beta", second.Family);
                Assert.Equal(new[] { "Alpha", "Beta" }, all.Select(face => face.Family));
            });
        }
    }

    /// <summary>
    ///     Proves that FromFile and ReadFaces report every other header version of a collection file as invalid data.
    /// </summary>
    /// <param name="major">The <c>majorVersion</c>.</param>
    /// <param name="minor">The <c>minorVersion</c>.</param>
    [Theory]
    [MemberData(nameof(UnsupportedVersions))]
    public void FontFace_FromFileAndReadFaces_UnsupportedVersion_ThrowsInvalidDataException(int major, int minor)
    {
        // Arrange: a well-formed collection file whose header declares an unsupported version
        WithTemporaryFile(WithVersion(BuildVersion1(), major, minor), path =>
        {
            // Act / Assert: no entry point returns a face
            Assert.Throws<InvalidDataException>(() => FontFace.FromFile(path));
            Assert.Throws<InvalidDataException>(() => FontFace.FromFile(path, 1));
            Assert.Throws<InvalidDataException>(() => FontFace.ReadFaces(path));
        });
    }

    /// <summary>
    ///     Proves that the subsystem rejects an unsupported collection header version on both reading paths and keeps
    ///     reading the supported ones.
    /// </summary>
    [Fact]
    public void SfntReading_Structure_UnsupportedCollectionVersion_IsReportedAsInvalidData()
    {
        // Arrange: a well-formed collection, a version 2.0 copy of it, and an unsupported version 1.1 copy
        var supported = BuildVersion2();
        var unsupported = WithVersion(BuildVersion1(), 1, 1);
        using var supportedStream = new MemoryStream(supported);
        using var unsupportedStream = new MemoryStream(unsupported);

        // Act / Assert: both paths read the supported header, and both reject the unsupported one
        Assert.True(SfntContainer.TryReadTtcHeader(supported, out _));
        Assert.Equal(2, SfntHeaderReader.GetFaceCount(supportedStream));
        Assert.Throws<InvalidDataException>(() => SfntContainer.TryReadTtcHeader(unsupported, out _));
        Assert.Throws<InvalidDataException>(() => SfntHeaderReader.GetFaceCount(unsupportedStream));
    }
}
