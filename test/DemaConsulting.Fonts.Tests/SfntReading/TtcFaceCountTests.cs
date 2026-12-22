using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for the face count that a <c>ttcf</c> header declares: whatever the header says, nothing is allocated
///     in proportion to it beyond <see cref="FontFace.MaxFacesPerFile"/>, on the in-memory reader, on the stream reader,
///     and through the <see cref="FontFace"/> entry points.
/// </summary>
public class TtcFaceCountTests
{
    /// <summary>
    ///     The most bytes that the calls of one test may allocate in total; far below what an allocation from the declared
    ///     count (a gigabyte or more for the counts that these tests use) would take.
    /// </summary>
    private const long AllocationBound = 256 * 1024;

    /// <summary>
    ///     Builds a <c>ttcf</c> header of version 1.0 that declares a face count, followed by zero bytes up to a length.
    /// </summary>
    /// <param name="numFonts">The declared face count.</param>
    /// <param name="length">The total length of the data in bytes; at least 12.</param>
    /// <returns>The data.</returns>
    private static byte[] BuildTtc(uint numFonts, int length)
    {
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt32(buffer, SfntContainer.TtcTag);
        SyntheticFontBuilder.WriteUInt16(buffer, 1);
        SyntheticFontBuilder.WriteUInt16(buffer, 0);
        SyntheticFontBuilder.WriteUInt32(buffer, numFonts);
        var data = new byte[length];
        buffer.CopyTo(data);
        return data;
    }

    /// <summary>
    ///     Reports how many bytes the current thread allocated while an action ran.
    /// </summary>
    /// <param name="action">The action.</param>
    /// <returns>The number of bytes, or 0 on a runtime that cannot measure it (.NET Framework).</returns>
    private static long Allocated(Action action)
    {
#if NET
        var before = GC.GetAllocatedBytesForCurrentThread();
        action();
        return GC.GetAllocatedBytesForCurrentThread() - before;
#else
        action();
        return 0;
#endif
    }

    /// <summary>
    ///     Proves that a header that declares more faces than the data can hold is malformed on every path, and that
    ///     nothing is allocated for the declared count.
    /// </summary>
    /// <param name="numFonts">The declared face count.</param>
    [Theory]
    [InlineData(0xFFFFFFFFu)]
    [InlineData(0x7FFFFFFFu)]
    public void TtcFaceCount_HugeDeclaredCountInTinyFile_IsRejectedWithoutLargeAllocation(uint numFonts)
    {
        // Arrange: a 64-byte file that declares a huge number of faces
        var data = BuildTtc(numFonts, 64);

        // Act: every in-memory, stream, and FontFace entry point, with the allocation measured
        var allocated = Allocated(() =>
        {
            using var stream = new MemoryStream(data);
            Assert.Throws<InvalidDataException>(() => SfntContainer.TryReadTtcHeader(data, out _));
            Assert.Throws<InvalidDataException>(() => SfntHeaderReader.GetFaceCount(stream));
            Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadFace(stream, 0));
            Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadCmapTable(stream, 0));
            Assert.Throws<InvalidDataException>(() => FontFace.FromBytes(data, "Huge.ttc"));
            Assert.Throws<InvalidDataException>(() => FontFace.ReadFaces(data, "Huge.ttc"));
        });

        // Assert: the malformed count was rejected before anything was sized from it
        Assert.True(allocated < AllocationBound, $"Allocated {allocated} bytes.");

        // Act / Assert: the same through a file
        var path = Path.Join(Path.GetTempPath(), "TtcFaceCount-" + Guid.NewGuid().ToString("N") + ".ttc");
        File.WriteAllBytes(path, data);
        try
        {
            Assert.Throws<InvalidDataException>(() => FontFace.FromFile(path));
            Assert.Throws<InvalidDataException>(() => FontFace.ReadFaces(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>
    ///     Proves that a face count above the cap that does fit in the data is not allocated for: the in-memory reader
    ///     reports the first <see cref="FontFace.MaxFacesPerFile"/> offsets, and the stream reader allocates nothing from
    ///     the count.
    /// </summary>
    [Fact]
    public void TtcFaceCount_DeclaredCountAboveCapThatFitsInData_IsCappedWithoutLargeAllocation()
    {
        // Arrange: a million faces whose offset table (four megabytes) is in the data, every offset 0
        const int declared = 1_000_000;
        var data = BuildTtc(declared, SfntContainer.TtcHeaderPrefixSize + (declared * 4));
        IReadOnlyList<int> offsets = Array.Empty<int>();
        var count = 0;

        // Act: read the header from memory, and count the faces through a stream
        var allocated = Allocated(() =>
        {
            Assert.True(SfntContainer.TryReadTtcHeader(data, out offsets));
            using var stream = new MemoryStream(data);
            count = SfntHeaderReader.GetFaceCount(stream);
            Assert.Throws<InvalidDataException>(() => SfntHeaderReader.ReadFace(stream, declared - 1));
        });

        // Assert: only the cap is allocated and reported by the in-memory reader, the stream reader reports the count
        // that was declared, and the FontFace entry points (whose faces here are all unreadable) reject the file
        Assert.Equal(FontFace.MaxFacesPerFile, offsets.Count);
        Assert.Equal(declared, count);
        Assert.True(allocated < AllocationBound, $"Allocated {allocated} bytes.");
        Assert.Throws<InvalidDataException>(() => FontFace.FromBytes(data, "Many.ttc"));
        Assert.Throws<InvalidDataException>(() => FontFace.ReadFaces(data, "Many.ttc"));
    }

    /// <summary>
    ///     Proves that a collection of more than the cap, whose faces are all readable, yields the first
    ///     <see cref="FontFace.MaxFacesPerFile"/> offsets in order, equal to the offsets of its leading faces.
    /// </summary>
    [Fact]
    public void TtcFaceCount_CollectionAboveCap_ReportsFirstCapOffsetsInOrder()
    {
        // Arrange: a collection of 2000 small faces
        var face = SyntheticFontBuilder.MinimalValid().Build();
        var data = SyntheticFontBuilder.Ttc(Enumerable.Repeat(face, 2000).ToArray());
        var expectedLast = SfntContainer.ReadUInt32(data, SfntContainer.TtcHeaderPrefixSize + ((FontFace.MaxFacesPerFile - 1) * 4));

        // Act
        var isCollection = SfntContainer.TryReadTtcHeader(data, out var offsets);

        // Assert: the cap, the order, and that each reported face parses
        Assert.True(isCollection);
        Assert.Equal(FontFace.MaxFacesPerFile, offsets.Count);
        Assert.Equal((int)expectedLast, offsets[^1]);
        Assert.True(SfntContainer.Parse(data, offsets[^1]).TryGetTable("head", out _));
        Assert.Equal(FontFace.MaxFacesPerFile, FontFace.ReadFaces(data, "Many.ttc").Count);
    }
}
