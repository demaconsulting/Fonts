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
}
