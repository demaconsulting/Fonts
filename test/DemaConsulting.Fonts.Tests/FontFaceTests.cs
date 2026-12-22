using System.Text;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for <see cref="FontFace"/>.
/// </summary>
public class FontFaceTests
{
    /// <summary>
    ///     Validates that the constructor stores the family, style flags, file name, and license.
    /// </summary>
    [Fact]
    public void FontFace_Constructor_ValidArguments_SetsProperties()
    {
        // Arrange / Act: create a bold italic face
        var face = SampleFonts.CreateBoldItalic();

        // Assert: every property reports the constructor argument
        Assert.Multiple(
            () => Assert.Equal(SampleFonts.Family, face.Family),
            () => Assert.True(face.IsBold),
            () => Assert.True(face.IsItalic),
            () => Assert.Equal("Sample-BoldItalic.bin", face.FileName),
            () => Assert.Equal("OFL-1.1", face.License));
    }

    /// <summary>
    ///     Validates that the constructor rejects null arguments with ArgumentNullException.
    /// </summary>
    [Fact]
    public void FontFace_Constructor_NullArguments_ThrowsArgumentNullException()
    {
        // Act / Assert: each reference argument, when null, is rejected
        var assembly = SampleFonts.Assembly;
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => new FontFace(null!, "r", "f", false, false, "n", "l")),
            () => Assert.Throws<ArgumentNullException>(() => new FontFace(assembly, null!, "f", false, false, "n", "l")),
            () => Assert.Throws<ArgumentNullException>(() => new FontFace(assembly, "r", null!, false, false, "n", "l")),
            () => Assert.Throws<ArgumentNullException>(() => new FontFace(assembly, "r", "f", false, false, null!, "l")),
            () => Assert.Throws<ArgumentNullException>(() => new FontFace(assembly, "r", "f", false, false, "n", null!)));
    }

    /// <summary>
    ///     Validates that the constructor rejects empty strings with ArgumentException.
    /// </summary>
    [Fact]
    public void FontFace_Constructor_EmptyStrings_ThrowsArgumentException()
    {
        // Act / Assert: each string argument, when empty, is rejected
        var assembly = SampleFonts.Assembly;
        Assert.Multiple(
            () => Assert.Throws<ArgumentException>(() => new FontFace(assembly, string.Empty, "f", false, false, "n", "l")),
            () => Assert.Throws<ArgumentException>(() => new FontFace(assembly, "r", string.Empty, false, false, "n", "l")),
            () => Assert.Throws<ArgumentException>(() => new FontFace(assembly, "r", "f", false, false, string.Empty, "l")),
            () => Assert.Throws<ArgumentException>(() => new FontFace(assembly, "r", "f", false, false, "n", string.Empty)));
    }

    /// <summary>
    ///     Validates that Open returns a seekable stream that cannot be written and holds the embedded bytes.
    /// </summary>
    [Fact]
    public void FontFace_Open_ValidResource_ReturnsReadOnlySeekableStream()
    {
        // Arrange
        var face = SampleFonts.CreateRegular();

        // Act
        using var stream = face.Open();
        using var reader = new StreamReader(stream, Encoding.ASCII);
        var text = reader.ReadToEnd();

        // Assert: read-only, seekable, and the exact embedded content
        Assert.Multiple(
            () => Assert.True(stream.CanRead),
            () => Assert.True(stream.CanSeek),
            () => Assert.False(stream.CanWrite),
            () => Assert.Equal(SampleFonts.RegularContent, text));
    }

    /// <summary>
    ///     Validates that two calls to Open return independent streams.
    /// </summary>
    [Fact]
    public void FontFace_Open_CalledTwice_ReturnsIndependentStreams()
    {
        // Arrange
        var face = SampleFonts.CreateRegular();

        // Act: open two streams and read one byte from the first only
        using var first = face.Open();
        using var second = face.Open();
        var firstByte = first.ReadByte();

        // Assert: the second stream is still at the start and the streams are different objects
        Assert.Multiple(
            () => Assert.NotSame(first, second),
            () => Assert.Equal((byte)'S', firstByte),
            () => Assert.Equal(1, first.Position),
            () => Assert.Equal(0, second.Position));
    }

    /// <summary>
    ///     Validates that Open reports a missing resource with InvalidOperationException.
    /// </summary>
    [Fact]
    public void FontFace_Open_MissingResource_ThrowsInvalidOperationException()
    {
        // Arrange: a face that names a resource that does not exist
        var face = new FontFace(SampleFonts.Assembly, "No.Such.Resource", "Sample Sans", false, false, "x.ttf", "OFL-1.1");

        // Act / Assert: the data accessors all fail with the same exception type, and every message names the resource
        var exceptions = new[]
        {
            Assert.Throws<InvalidOperationException>(() => face.Open()),
            Assert.Throws<InvalidOperationException>(() => face.Length),
            Assert.Throws<InvalidOperationException>(() => face.Sha256),
            Assert.Throws<InvalidOperationException>(() => face.ReadAllBytes()),
        };
        Assert.All(exceptions, exception => Assert.Contains("No.Such.Resource", exception.Message, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that Length reports the size of the embedded file.
    /// </summary>
    [Fact]
    public void FontFace_Length_ValidResource_ReturnsResourceLength()
    {
        // Arrange
        var face = SampleFonts.CreateRegular();

        // Act / Assert: the sample file has 15 bytes, also on a second read of the cached value
        Assert.Multiple(
            () => Assert.Equal(15L, face.Length),
            () => Assert.Equal(15L, face.Length));
    }

    /// <summary>
    ///     Validates that Sha256 is the lowercase hexadecimal SHA-256 checksum of the embedded file.
    /// </summary>
    [Fact]
    public void FontFace_Sha256_ValidResource_ReturnsLowercaseHexDigest()
    {
        // Arrange
        var face = SampleFonts.CreateRegular();

        // Act
        var digest = face.Sha256;

        // Assert: the known checksum, 64 lowercase hexadecimal characters
        Assert.Multiple(
            () => Assert.Equal(SampleFonts.RegularSha256, digest),
            () => Assert.Equal(64, digest.Length),
            () => Assert.Equal(digest.ToLowerInvariant(), digest));
    }

    /// <summary>
    ///     Validates that ReadAllBytes returns the embedded bytes in an array the caller can change.
    /// </summary>
    [Fact]
    public void FontFace_ReadAllBytes_ValidResource_ReturnsFreshCopyOfResourceBytes()
    {
        // Arrange
        var face = SampleFonts.CreateRegular();

        // Act: read twice and corrupt the first copy
        var first = face.ReadAllBytes();
        var expected = Encoding.ASCII.GetBytes(SampleFonts.RegularContent);
        first[0] = 0;
        var second = face.ReadAllBytes();

        // Assert: the second read is unaffected
        Assert.Equal(expected, second);
    }

    /// <summary>
    ///     Validates that ReadAllBytes returns exactly the bytes of Open, with the length of Length and the digest of Sha256.
    /// </summary>
    [Fact]
    public void FontFace_ReadAllBytes_ValidResource_MatchesOpenLengthAndSha256()
    {
        // Arrange
        var face = SampleFonts.CreateRegular();

        // Act: read the bytes, the stream content, and hash the bytes
        var bytes = face.ReadAllBytes();
        using var stream = face.Open();
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var digest = string.Concat(sha256.ComputeHash(bytes)
            .Select(value => value.ToString("x2", System.Globalization.CultureInfo.InvariantCulture)));

        // Assert: same content as Open, the reported length, and the reported checksum; two reads are distinct arrays
        Assert.Multiple(
            () => Assert.Equal(buffer.ToArray(), bytes),
            () => Assert.Equal(face.Length, bytes.LongLength),
            () => Assert.Equal(face.Sha256, digest),
            () => Assert.NotSame(bytes, face.ReadAllBytes()));
    }

    /// <summary>
    ///     Validates that concurrent first access to the cached values yields the same results on every thread.
    /// </summary>
    [Fact]
    public async Task FontFace_Sha256_ConcurrentAccess_ReturnsSameValueOnEveryThread()
    {
        // Arrange: a fresh face whose cached values have not been computed yet
        var face = SampleFonts.CreateRegular();

        // Act: request the checksum and the length from many tasks at once
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(() => (face.Sha256, face.Length), TestContext.Current.CancellationToken)));

        // Assert: every task saw the same checksum and length
        Assert.All(results, result =>
        {
            Assert.Equal(SampleFonts.RegularSha256, result.Sha256);
            Assert.Equal(15L, result.Length);
        });
    }
}
