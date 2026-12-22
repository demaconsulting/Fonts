using System.Text;
using DemaConsulting.Fonts.Liberation;
using DemaConsulting.Fonts.TestSupport;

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

    /// <summary>
    ///     Validates that an embedded face has no file identity and is the first face of its font file.
    /// </summary>
    [Fact]
    public void FontFace_Constructor_EmbeddedFace_HasIndexZeroAndNoFilePath()
    {
        // Arrange / Act
        var face = SampleFonts.CreateRegular();

        // Assert: the face index is 0 and there is no path
        Assert.Multiple(
            () => Assert.Equal(0, face.FaceIndex),
            () => Assert.Null(face.FilePath));
    }

    /// <summary>
    ///     Validates that FromBytes reads the identity, the style, and the header metadata of a font.
    /// </summary>
    [Fact]
    public void FontFace_FromBytes_ValidFont_ReadsIdentityStyleAndMetadata()
    {
        // Arrange: a bold italic serif font with a name, OS/2, and post table
        var data = BuildFont("Test Serif", "Bold Italic", macStyle: 3, weight: 700, fsSelection: 0x21, familyClass: 0x0105);

        // Act
        var face = FontFace.FromBytes(data, "Test-BoldItalic.ttf");

        // Assert: every property reports what the font declares
        Assert.Multiple(
            () => Assert.Equal("Test Serif", face.Family),
            () => Assert.Equal("Bold Italic", face.SubfamilyName),
            () => Assert.True(face.IsBold),
            () => Assert.True(face.IsItalic),
            () => Assert.Equal(700, face.WeightClass),
            () => Assert.False(face.IsFixedPitch),
            () => Assert.Equal(true, face.IsSerif),
            () => Assert.Equal((ushort)0, face.FsType),
            () => Assert.True(face.IsEmbeddable),
            () => Assert.Equal(0, face.FaceIndex),
            () => Assert.Null(face.FilePath),
            () => Assert.Equal("Test-BoldItalic.ttf", face.FileName),
            () => Assert.Equal("NOASSERTION", face.License),
            () => Assert.Equal(data.LongLength, face.Length),
            () => Assert.Equal(FontTestSupport.Sha256Hex(data), face.Sha256));
    }

    /// <summary>
    ///     Validates that a font without a family name takes its family from the name that the caller gave, without the
    ///     directory and the extension.
    /// </summary>
    [Theory]
    [InlineData("Brand-Regular.ttf", "Brand-Regular")]
    [InlineData("fonts/Brand.otf", "Brand")]
    [InlineData("C:\\fonts\\Brand.ttf", "Brand")]
    [InlineData("Brand", "Brand")]
    [InlineData("a.b.ttf", "a.b")]
    [InlineData(".ttf", ".ttf")]
    [InlineData("dir/", "dir/")]
    public void FontFace_FromBytes_FontWithoutFamilyName_UsesNameWithoutExtension(string name, string expectedFamily)
    {
        // Arrange: a valid font with no name table
        var data = SyntheticFontBuilder.BuildFace(family: null);

        // Act
        var face = FontFace.FromBytes(data, name);

        // Assert: the family comes from the name, and the subfamily is empty
        Assert.Multiple(
            () => Assert.Equal(expectedFamily, face.Family),
            () => Assert.Equal(name, face.FileName),
            () => Assert.Equal(string.Empty, face.SubfamilyName));
    }

    /// <summary>
    ///     Validates that FromBytes copies the data, so that the caller can change its array afterwards.
    /// </summary>
    [Fact]
    public void FontFace_FromBytes_CallerChangesArray_FaceKeepsOriginalData()
    {
        // Arrange: a font, a copy of its bytes, and a face over it
        var data = SyntheticFontBuilder.BuildFace(codePoints: new[] { 0x41 });
        var expected = (byte[])data.Clone();
        var face = FontFace.FromBytes(data, "x.ttf");

        // Act: the caller destroys its array
        Array.Clear(data, 0, data.Length);
        using var stream = face.Open();

        // Assert: the face still has the original bytes, hands out read-only streams, and still knows its coverage
        Assert.Multiple(
            () => Assert.Equal(expected, face.ReadAllBytes()),
            () => Assert.False(stream.CanWrite),
            () => Assert.True(stream.CanSeek),
            () => Assert.Equal(expected.LongLength, stream.Length),
            () => Assert.True(face.Covers(0x41)));
    }

    /// <summary>
    ///     Validates that FromBytes selects one member of a collection and describes the whole collection file.
    /// </summary>
    [Fact]
    public void FontFace_FromBytes_CollectionFaceIndex_SelectsMember()
    {
        // Arrange: a collection of three faces with different families and coverage
        var collection = BuildCollection();

        // Act: take the second face
        var face = FontFace.FromBytes(collection, "Fonts.ttc", 1);

        // Assert: the member is addressed by the face index; Open, Length, and Sha256 describe the whole collection
        Assert.Multiple(
            () => Assert.Equal("Beta", face.Family),
            () => Assert.Equal(1, face.FaceIndex),
            () => Assert.True(face.IsBold),
            () => Assert.Equal(collection.LongLength, face.Length),
            () => Assert.Equal(FontTestSupport.Sha256Hex(collection), face.Sha256),
            () => Assert.Equal(collection, face.ReadAllBytes()),
            () => Assert.True(face.Covers(0x42)),
            () => Assert.False(face.Covers(0x41)));
    }

    /// <summary>
    ///     Validates that a face index that is not a face of the data is invalid data, not an argument error.
    /// </summary>
    [Fact]
    public void FontFace_FromBytes_FaceIndexOutsideData_ThrowsInvalidDataException()
    {
        // Arrange: one plain font and a collection of three faces
        var plain = SyntheticFontBuilder.BuildFace();
        var collection = BuildCollection();

        // Act / Assert: the index must be 0 for a plain font and below the face count for a collection
        Assert.Multiple(
            () => Assert.Throws<InvalidDataException>(() => FontFace.FromBytes(plain, "x.ttf", 1)),
            () => Assert.Throws<InvalidDataException>(() => FontFace.FromBytes(collection, "x.ttc", 3)),
            () => Assert.Throws<InvalidDataException>(() => FontFace.FromBytes(collection, "x.ttc", int.MaxValue)));
    }

    /// <summary>
    ///     Validates that FromBytes rejects bad arguments with the usual argument exceptions.
    /// </summary>
    [Fact]
    public void FontFace_FromBytes_InvalidArguments_ThrowArgumentExceptions()
    {
        // Arrange
        var data = SyntheticFontBuilder.BuildFace();

        // Act / Assert: null data and name, an empty name, and a negative face index
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => FontFace.FromBytes(null!, "x.ttf")),
            () => Assert.Throws<ArgumentNullException>(() => FontFace.FromBytes(data, null!)),
            () => Assert.Throws<ArgumentException>(() => FontFace.FromBytes(data, string.Empty)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => FontFace.FromBytes(data, "x.ttf", -1)));
    }

    /// <summary>
    ///     Validates that data that is not a usable font is reported as invalid data and nothing else.
    /// </summary>
    [Fact]
    public void FontFace_FromBytes_MalformedData_ThrowsInvalidDataException()
    {
        // Arrange: empty data, a too short header, text, a collection header with an impossible face count, a font without
        // a required table, an OpenType font without CFF data, and a font with an unusable head table
        var tooManyFaces = new byte[] { 0x74, 0x74, 0x63, 0x66, 0, 1, 0, 0, 0xFF, 0xFF, 0xFF, 0xFF };
        var noFaces = new byte[] { 0x74, 0x74, 0x63, 0x66, 0, 1, 0, 0, 0, 0, 0, 0 };
        var inputs = new[]
        {
            Array.Empty<byte>(),
            new byte[] { 0, 1, 0 },
            Encoding.ASCII.GetBytes("This is not a font file, it is a sentence."),
            tooManyFaces,
            noFaces,
            SyntheticFontBuilder.MinimalValid().RemoveTable("hmtx").Build(),
            SyntheticFontBuilder.MinimalValid().WithSfntVersion(SyntheticFontBuilder.OttoVersion).Build(),
            SyntheticFontBuilder.MinimalValid().AddTable("head", SyntheticFontBuilder.Head(0, 0)).Build(),
        };

        // Act / Assert: each input fails with InvalidDataException exactly
        Assert.Multiple(inputs.Select<byte[], Action>(input => () =>
            Assert.Throws<InvalidDataException>(() => FontFace.FromBytes(input, "bad.ttf"))).ToArray());
    }

    /// <summary>
    ///     Validates that ReadFaces of data that holds one face returns that face.
    /// </summary>
    [Fact]
    public void FontFace_ReadFaces_BytesOfPlainFont_ReturnsOneFace()
    {
        // Arrange
        var data = SyntheticFontBuilder.BuildFace(family: "Plain");

        // Act
        var faces = FontFace.ReadFaces(data, "Plain.ttf");

        // Assert
        Assert.Multiple(
            () => Assert.Single(faces),
            () => Assert.Equal("Plain", faces[0].Family),
            () => Assert.Equal(0, faces[0].FaceIndex),
            () => Assert.Null(faces[0].FilePath));
    }

    /// <summary>
    ///     Validates that ReadFaces of a collection returns every member, addressed by its face index.
    /// </summary>
    [Fact]
    public void FontFace_ReadFaces_BytesOfCollection_ReturnsEveryMemberWithFaceIndex()
    {
        // Arrange
        var collection = BuildCollection();

        // Act
        var faces = FontFace.ReadFaces(collection, "Fonts.ttc");

        // Assert: three faces in collection order, each over the whole collection
        Assert.Multiple(
            () => Assert.Equal(new[] { "Alpha", "Beta", "Gamma" }, faces.Select(face => face.Family).ToArray()),
            () => Assert.Equal(new[] { 0, 1, 2 }, faces.Select(face => face.FaceIndex).ToArray()),
            () => Assert.All(faces, face => Assert.Equal(collection.LongLength, face.Length)),
            () => Assert.All(faces, face => Assert.Equal("Fonts.ttc", face.FileName)));
    }

    /// <summary>
    ///     Validates that one damaged member of a collection does not hide the others.
    /// </summary>
    [Fact]
    public void FontFace_ReadFaces_CollectionWithDamagedMember_SkipsTheDamagedMember()
    {
        // Arrange: a collection whose middle member lacks a required table
        var damaged = SyntheticFontBuilder.MinimalValid().RemoveTable("hmtx").Build();
        var collection = SyntheticFontBuilder.Ttc(new[]
        {
            SyntheticFontBuilder.BuildFace(family: "First"),
            damaged,
            SyntheticFontBuilder.BuildFace(family: "Third"),
        });

        // Act
        var faces = FontFace.ReadFaces(collection, "Fonts.ttc");

        // Assert: the two good members remain, with their positions in the collection
        Assert.Multiple(
            () => Assert.Equal(new[] { "First", "Third" }, faces.Select(face => face.Family).ToArray()),
            () => Assert.Equal(new[] { 0, 2 }, faces.Select(face => face.FaceIndex).ToArray()));
    }

    /// <summary>
    ///     Validates that data from which no face can be read is invalid data.
    /// </summary>
    [Fact]
    public void FontFace_ReadFaces_NoReadableFace_ThrowsInvalidDataException()
    {
        // Arrange: a collection of damaged members, a damaged plain font, a collection header that cannot be true, and
        // data that is not a font
        var damaged = SyntheticFontBuilder.MinimalValid().RemoveTable("hmtx").Build();
        var allDamaged = SyntheticFontBuilder.Ttc(new[] { damaged, damaged });
        var oneDamaged = SyntheticFontBuilder.Ttc(new[] { damaged });
        var tooManyFaces = new byte[] { 0x74, 0x74, 0x63, 0x66, 0, 1, 0, 0, 0xFF, 0xFF, 0xFF, 0xFF };

        // Act / Assert
        Assert.Multiple(
            () => Assert.Throws<InvalidDataException>(() => FontFace.ReadFaces(allDamaged, "x.ttc")),
            () => Assert.Throws<InvalidDataException>(() => FontFace.ReadFaces(oneDamaged, "x.ttc")),
            () => Assert.Throws<InvalidDataException>(() => FontFace.ReadFaces(damaged, "x.ttf")),
            () => Assert.Throws<InvalidDataException>(() => FontFace.ReadFaces(tooManyFaces, "x.ttc")),
            () => Assert.Throws<InvalidDataException>(() => FontFace.ReadFaces(Array.Empty<byte>(), "x.ttf")),
            () => Assert.Throws<InvalidDataException>(() => FontFace.ReadFaces(Encoding.ASCII.GetBytes("not a font"), "x.ttf")));
    }

    /// <summary>
    ///     Validates that ReadFaces returns at most 1024 faces however many the collection declares.
    /// </summary>
    [Fact]
    public void FontFace_ReadFaces_CollectionBeyondLimit_ReturnsFirst1024Faces()
    {
        // Arrange: a collection of 1030 small faces
        var face = SyntheticFontBuilder.MinimalValid().Build();
        var collection = SyntheticFontBuilder.Ttc(Enumerable.Repeat(face, 1030).ToArray());

        // Act
        var faces = FontFace.ReadFaces(collection, "Many.ttc");

        // Assert: the first 1024 members, in order
        Assert.Multiple(
            () => Assert.Equal(1024, faces.Count),
            () => Assert.Equal(1023, faces[^1].FaceIndex));
    }

    /// <summary>
    ///     Validates that ReadFaces of bytes rejects bad arguments with the usual argument exceptions.
    /// </summary>
    [Fact]
    public void FontFace_ReadFaces_BytesInvalidArguments_ThrowArgumentExceptions()
    {
        // Arrange
        var data = SyntheticFontBuilder.BuildFace();

        // Act / Assert
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => FontFace.ReadFaces(null!, "x.ttf")),
            () => Assert.Throws<ArgumentNullException>(() => FontFace.ReadFaces(data, null!)),
            () => Assert.Throws<ArgumentException>(() => FontFace.ReadFaces(data, string.Empty)));
    }

    /// <summary>
    ///     Validates that FromFile reads a font file and keeps it on disk.
    /// </summary>
    [Fact]
    public void FontFace_FromFile_ValidFile_ReadsFaceAndKeepsFileOnDisk()
    {
        // Arrange: a font file in a directory, named with a parent segment so that the path needs normalizing
        using var directory = new TempDirectory();
        var data = BuildFont("File Sans", "Regular", weight: 400, codePoints: new[] { 0x41, 0x2713 });
        var path = directory.Write("Sub/File-Regular.ttf", data);
        var unnormalized = Path.Join(directory.Root, "Sub", "..", "Sub", "File-Regular.ttf");

        // Act
        var face = FontFace.FromFile(unnormalized);

        // Assert: the absolute path, the file name, the metadata, and the data of the file
        Assert.Multiple(
            () => Assert.Equal(Path.GetFullPath(path), face.FilePath),
            () => Assert.True(Path.IsPathRooted(face.FilePath!)),
            () => Assert.Equal("File-Regular.ttf", face.FileName),
            () => Assert.Equal("File Sans", face.Family),
            () => Assert.Equal(0, face.FaceIndex),
            () => Assert.Equal("NOASSERTION", face.License),
            () => Assert.Equal(data.LongLength, face.Length),
            () => Assert.Equal(FontTestSupport.Sha256Hex(data), face.Sha256),
            () => Assert.Equal(data, face.ReadAllBytes()),
            () => Assert.True(face.Covers(0x2713)),
            () => Assert.False(face.Covers(0x42)));
    }

    /// <summary>
    ///     Validates that a face from a file does not hold the file open, so that the file can be deleted.
    /// </summary>
    [Fact]
    public void FontFace_FromFile_AfterCreation_DoesNotHoldFileOpen()
    {
        // Arrange
        using var directory = new TempDirectory();
        var path = directory.Write("Held.ttf", SyntheticFontBuilder.BuildFace());
        var face = FontFace.FromFile(path);

        // Act: delete the file right away
        File.Delete(path);

        // Assert: the metadata that was read at creation is still there, and the data is gone
        Assert.Multiple(
            () => Assert.Equal("Synthetic Sans", face.Family),
            () => Assert.ThrowsAny<IOException>(() => face.Open()),
            () => Assert.ThrowsAny<IOException>(() => face.ReadAllBytes()),
            () => Assert.ThrowsAny<IOException>(() => face.Length));
    }

    /// <summary>
    ///     Validates that Length and Sha256 of a face from a file are computed on the first successful use and then kept,
    ///     and that a first use that fails (the file is gone) is not kept.
    /// </summary>
    [Fact]
    public void FontFace_FromFile_LengthAndSha256_RetryAFailedFirstUseAndCacheSuccess()
    {
        // Arrange: a face from a file that is gone before Length and Sha256 are first used
        using var directory = new TempDirectory();
        var data = SyntheticFontBuilder.BuildFace();
        var path = directory.Write("Retry.ttf", data);
        var face = FontFace.FromFile(path);
        File.Delete(path);

        // Act: use them while the file is gone, restore the file, use them again, remove the file again, use them once more
        var failedLength = Record.Exception(() => face.Length);
        var failedSha256 = Record.Exception(() => face.Sha256);
        directory.Write("Retry.ttf", data);
        var length = face.Length;
        var sha256 = face.Sha256;
        File.Delete(path);
        var cachedLength = face.Length;
        var cachedSha256 = face.Sha256;

        // Assert: the failures did not stick, and the values that were computed are kept
        Assert.Multiple(
            () => Assert.IsAssignableFrom<IOException>(failedLength),
            () => Assert.IsAssignableFrom<IOException>(failedSha256),
            () => Assert.Equal(data.LongLength, length),
            () => Assert.Equal(64, sha256.Length),
            () => Assert.Equal(length, cachedLength),
            () => Assert.Equal(sha256, cachedSha256));
    }

    /// <summary>
    ///     Validates that FromFile selects one member of a collection file.
    /// </summary>
    [Fact]
    public void FontFace_FromFile_CollectionFaceIndex_SelectsMember()
    {
        // Arrange
        using var directory = new TempDirectory();
        var path = directory.Write("Fonts.ttc", BuildCollection());

        // Act
        var face = FontFace.FromFile(path, 2);

        // Assert
        Assert.Multiple(
            () => Assert.Equal("Gamma", face.Family),
            () => Assert.Equal(2, face.FaceIndex),
            () => Assert.Equal("Fonts.ttc", face.FileName),
            () => Assert.Throws<InvalidDataException>(() => FontFace.FromFile(path, 3)));
    }

    /// <summary>
    ///     Validates that FromFile reports a missing file or directory with the file stream exceptions.
    /// </summary>
    [Fact]
    public void FontFace_FromFile_MissingFileOrDirectory_ThrowsIoException()
    {
        // Arrange
        using var directory = new TempDirectory();

        // Act / Assert
        Assert.Multiple(
            () => Assert.Throws<FileNotFoundException>(() => FontFace.FromFile(Path.Join(directory.Root, "none.ttf"))),
            () => Assert.Throws<DirectoryNotFoundException>(() => FontFace.FromFile(Path.Join(directory.Root, "no", "none.ttf"))),
            () => Assert.Throws<FileNotFoundException>(() => FontFace.ReadFaces(Path.Join(directory.Root, "none.ttf"))),
            () => Assert.Throws<DirectoryNotFoundException>(() => FontFace.ReadFaces(Path.Join(directory.Root, "no", "none.ttf"))));
    }

    /// <summary>
    ///     Validates that a file that is not a usable font is reported as invalid data.
    /// </summary>
    [Fact]
    public void FontFace_FromFile_MalformedFile_ThrowsInvalidDataException()
    {
        // Arrange: a text file, an empty file, and a truncated font
        using var directory = new TempDirectory();
        var text = directory.Write("text.ttf", Encoding.ASCII.GetBytes("This is not a font file, it is a sentence."));
        var empty = directory.Write("empty.ttf", Array.Empty<byte>());
        var font = SyntheticFontBuilder.BuildFace();
        var truncated = directory.Write("truncated.ttf", font.Take(font.Length - 100).ToArray());

        // Act / Assert: both entry points report invalid data for each file
        Assert.Multiple(
            () => Assert.Throws<InvalidDataException>(() => FontFace.FromFile(text)),
            () => Assert.Throws<InvalidDataException>(() => FontFace.FromFile(empty)),
            () => Assert.Throws<InvalidDataException>(() => FontFace.FromFile(truncated)),
            () => Assert.Throws<InvalidDataException>(() => FontFace.ReadFaces(text)),
            () => Assert.Throws<InvalidDataException>(() => FontFace.ReadFaces(empty)),
            () => Assert.Throws<InvalidDataException>(() => FontFace.ReadFaces(truncated)));
    }

    /// <summary>
    ///     Validates that the file entry points reject bad arguments with the usual argument exceptions.
    /// </summary>
    [Fact]
    public void FontFace_FromFile_InvalidArguments_ThrowArgumentExceptions()
    {
        // Act / Assert: a null and an empty path, and a negative face index (checked before the file is touched)
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => FontFace.FromFile(null!)),
            () => Assert.Throws<ArgumentException>(() => FontFace.FromFile(string.Empty)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => FontFace.FromFile("none.ttf", -1)),
            () => Assert.Throws<ArgumentNullException>(() => FontFace.ReadFaces(null!)),
            () => Assert.Throws<ArgumentException>(() => FontFace.ReadFaces(string.Empty)));
    }

    /// <summary>
    ///     Validates that ReadFaces of a file returns every member of a collection and the one face of a plain font.
    /// </summary>
    [Fact]
    public void FontFace_ReadFaces_File_ReturnsEveryFaceWithPath()
    {
        // Arrange
        using var directory = new TempDirectory();
        var collectionPath = directory.Write("Fonts.ttc", BuildCollection());
        var plainPath = directory.Write("Plain.ttf", SyntheticFontBuilder.BuildFace(family: "Plain"));

        // Act
        var members = FontFace.ReadFaces(collectionPath);
        var plain = FontFace.ReadFaces(plainPath);

        // Assert: the collection yields three faces over one file, the plain font one face
        Assert.Multiple(
            () => Assert.Equal(new[] { "Alpha", "Beta", "Gamma" }, members.Select(face => face.Family).ToArray()),
            () => Assert.Equal(new[] { 0, 1, 2 }, members.Select(face => face.FaceIndex).ToArray()),
            () => Assert.All(members, face => Assert.Equal(Path.GetFullPath(collectionPath), face.FilePath)),
            () => Assert.All(members, face => Assert.Equal(new FileInfo(collectionPath).Length, face.Length)),
            () => Assert.Single(plain),
            () => Assert.Equal("Plain", plain[0].Family));
    }

    /// <summary>
    ///     Validates how the weight class is read: the OS/2 value, or 400 (700 for a bold face) when there is none.
    /// </summary>
    [Fact]
    public void FontFace_WeightClass_FontData_ReportsOs2WeightOrDefault()
    {
        // Arrange: a light face, a face without an OS/2 table, a bold face without one, and a face with a weight of zero
        var light = FontFace.FromBytes(BuildFont("W", "Light", weight: 300), "w.ttf");
        var none = FontFace.FromBytes(SyntheticFontBuilder.BuildFace(weightClass: null), "w.ttf");
        var boldNone = FontFace.FromBytes(SyntheticFontBuilder.MinimalValid(macStyle: 1).Build(), "w.ttf");
        var zero = FontFace.FromBytes(BuildFont("W", "Zero", weight: 0), "w.ttf");

        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal(300, light.WeightClass),
            () => Assert.Equal(400, none.WeightClass),
            () => Assert.Equal(700, boldNone.WeightClass),
            () => Assert.Equal(400, zero.WeightClass));
    }

    /// <summary>
    ///     Validates that the fixed pitch flag follows the post table.
    /// </summary>
    [Fact]
    public void FontFace_IsFixedPitch_FontData_FollowsPostTable()
    {
        // Arrange
        var mono = FontFace.FromBytes(SyntheticFontBuilder.BuildFace(fixedPitch: true), "m.ttf");
        var proportional = FontFace.FromBytes(SyntheticFontBuilder.BuildFace(fixedPitch: false), "p.ttf");
        var noPost = FontFace.FromBytes(SyntheticFontBuilder.MinimalValid().Build(), "n.ttf");

        // Act / Assert
        Assert.Multiple(
            () => Assert.True(mono.IsFixedPitch),
            () => Assert.False(proportional.IsFixedPitch),
            () => Assert.False(noPost.IsFixedPitch));
    }

    /// <summary>
    ///     Validates how serif-ness is decided: the IBM family class first, then PANOSE, otherwise unknown.
    /// </summary>
    [Fact]
    public void FontFace_IsSerif_FontData_FollowsFamilyClassThenPanose()
    {
        // Arrange: serif and sans classes, PANOSE serif and sans styles, a class that overrides PANOSE, and no information
        var serifClass = FontFace.FromBytes(BuildFont("S", "R", familyClass: 0x0105), "s.ttf");
        var sansClass = FontFace.FromBytes(BuildFont("S", "R", familyClass: 0x0805), "s.ttf");
        var serifPanose = FontFace.FromBytes(BuildFont("S", "R", panose: new byte[] { 2, 2 }), "s.ttf");
        var sansPanose = FontFace.FromBytes(BuildFont("S", "R", panose: new byte[] { 2, 11 }), "s.ttf");
        var classWins = FontFace.FromBytes(BuildFont("S", "R", familyClass: 0x0805, panose: new byte[] { 2, 2 }), "s.ttf");
        var unknown = FontFace.FromBytes(BuildFont("S", "R"), "s.ttf");
        var noOs2 = FontFace.FromBytes(SyntheticFontBuilder.MinimalValid().Build(), "s.ttf");

        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal(true, serifClass.IsSerif),
            () => Assert.Equal(false, sansClass.IsSerif),
            () => Assert.Equal(true, serifPanose.IsSerif),
            () => Assert.Equal(false, sansPanose.IsSerif),
            () => Assert.Equal(false, classWins.IsSerif),
            () => Assert.Null(unknown.IsSerif),
            () => Assert.Null(noOs2.IsSerif));
    }

    /// <summary>
    ///     Validates that the embedding permission bits are reported raw and that embedding is forbidden by the restricted
    ///     license alone (not when preview and print or editable embedding is also set: the least restrictive usage
    ///     permission applies) and by the bitmap-only bit.
    /// </summary>
    [Theory]
    [InlineData(0x0000, true)]
    [InlineData(0x0002, false)]
    [InlineData(0x0004, true)]
    [InlineData(0x0006, true)]
    [InlineData(0x0008, true)]
    [InlineData(0x000A, true)]
    [InlineData(0x000E, true)]
    [InlineData(0x0100, true)]
    [InlineData(0x0102, false)]
    [InlineData(0x0200, false)]
    [InlineData(0x0202, false)]
    [InlineData(0x020E, false)]
    public void FontFace_IsEmbeddable_FsTypeBits_LeastRestrictiveUsagePermissionApplies(int fsType, bool expected)
    {
        // Arrange / Act
        var face = FontFace.FromBytes(BuildFont("E", "R", fsType: fsType), "e.ttf");

        // Assert: the raw value and the decision
        Assert.Multiple(
            () => Assert.Equal((ushort)fsType, face.FsType),
            () => Assert.Equal(expected, face.IsEmbeddable));
    }

    /// <summary>
    ///     Validates that the style flags of a face that is read from data come from the font, not from the caller.
    /// </summary>
    [Fact]
    public void FontFace_FromBytes_StyleBits_DeriveBoldAndItalic()
    {
        // Arrange: a regular face, an italic face (OS/2 selection bit), a bold face (head macStyle), and a face whose
        // post table has an italic angle
        var regular = FontFace.FromBytes(BuildFont("S", "Regular"), "s.ttf");
        var italic = FontFace.FromBytes(BuildFont("S", "Italic", fsSelection: 0x01), "s.ttf");
        var bold = FontFace.FromBytes(BuildFont("S", "Bold", macStyle: 1), "s.ttf");
        var slanted = FontFace.FromBytes(
            SyntheticFontBuilder.MinimalValid().AddTable("post", SyntheticFontBuilder.Post(0, -12)).Build(), "s.ttf");

        // Act / Assert
        Assert.Multiple(
            () => Assert.False(regular.IsBold),
            () => Assert.False(regular.IsItalic),
            () => Assert.True(italic.IsItalic),
            () => Assert.False(italic.IsBold),
            () => Assert.True(bold.IsBold),
            () => Assert.True(slanted.IsItalic));
    }

    /// <summary>
    ///     Validates that Covers follows the character map, including supplementary characters.
    /// </summary>
    [Fact]
    public void FontFace_Covers_CharacterMap_ReportsMappedCodePoints()
    {
        // Arrange: a face with a BMP map and a face with a supplementary-plane map
        var bmp = FontFace.FromBytes(SyntheticFontBuilder.BuildFace(codePoints: new[] { 0x41, 0x2713 }), "b.ttf");
        var full = FontFace.FromBytes(
            SyntheticFontBuilder.MinimalValid()
                .AddTable("cmap", SyntheticFontBuilder.CmapFormat12(3, 10, new[] { (0x1F600u, 0x1F64Fu, 5u) }))
                .Build(),
            "f.ttf");

        // Act / Assert
        Assert.Multiple(
            () => Assert.True(bmp.Covers(0x41)),
            () => Assert.True(bmp.Covers(0x2713)),
            () => Assert.False(bmp.Covers(0x42)),
            () => Assert.False(bmp.Covers(0)),
            () => Assert.True(full.Covers(0x1F600)),
            () => Assert.True(full.Covers(0x1F64F)),
            () => Assert.False(full.Covers(0x1F650)),
            () => Assert.False(full.Covers(0x41)));
    }

    /// <summary>
    ///     Validates that Covers returns false for values that are not Unicode scalar values and for a face without a
    ///     character map, and never throws.
    /// </summary>
    [Fact]
    public void FontFace_Covers_InvalidCodePointsAndNoCharacterMap_ReturnsFalse()
    {
        // Arrange: a face that maps every code point it could be asked about, and a face with no cmap table
        var face = FontFace.FromBytes(SyntheticFontBuilder.BuildFace(codePoints: new[] { 0x41 }), "c.ttf");
        var none = FontFace.FromBytes(SyntheticFontBuilder.MinimalValid().Build(), "n.ttf");

        // Act / Assert
        Assert.Multiple(
            () => Assert.False(face.Covers(-1)),
            () => Assert.False(face.Covers(int.MinValue)),
            () => Assert.False(face.Covers(0xD800)),
            () => Assert.False(face.Covers(0xDFFF)),
            () => Assert.False(face.Covers(0x110000)),
            () => Assert.False(face.Covers(int.MaxValue)),
            () => Assert.False(none.Covers(0x41)));
    }

    /// <summary>
    ///     Validates that a coverage answer that was read is cached, and that a failure that may go away is not.
    /// </summary>
    [Fact]
    public void FontFace_Covers_FileGoneAndBack_CachesSuccessAndRetriesFailure()
    {
        // Arrange: a face from a file whose character map has not been read yet
        using var directory = new TempDirectory();
        var data = SyntheticFontBuilder.BuildFace(codePoints: new[] { 0x41 });
        var path = directory.Write("Gone.ttf", data);
        var face = FontFace.FromFile(path);
        File.Delete(path);

        // Act: ask while the file is gone, restore it, ask again, remove it again, ask once more
        var whileGone = face.Covers(0x41);
        directory.Write("Gone.ttf", data);
        var afterRestore = face.Covers(0x41);
        File.Delete(path);
        var cached = face.Covers(0x41);

        // Assert: the failure did not stick, and the answer that was read is kept
        Assert.Multiple(
            () => Assert.False(whileGone),
            () => Assert.True(afterRestore),
            () => Assert.True(cached));
    }

    /// <summary>
    ///     Validates that many threads can ask for coverage of a new face at the same time and get the same answers.
    /// </summary>
    [Fact]
    public async Task FontFace_Covers_ConcurrentFirstCalls_ReturnSameAnswers()
    {
        // Arrange: a fresh face whose character map has not been read
        var face = FontFace.FromBytes(SyntheticFontBuilder.BuildFace(codePoints: new[] { 0x41, 0x42 }), "t.ttf");

        // Act: many tasks ask at once
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(() => (face.Covers(0x41), face.Covers(0x42), face.Covers(0x43)), TestContext.Current.CancellationToken)));

        // Assert
        Assert.All(results, result => Assert.Equal((true, true, false), result));
    }

    /// <summary>
    ///     Validates that the header members of an embedded face are read from its font data on first use.
    /// </summary>
    [Fact]
    public void FontFace_HeaderMembers_EmbeddedLiberationFaces_ReadFontHeader()
    {
        // Arrange: a bold sans, a regular serif, and a regular mono face of the Liberation package
        var sansBold = LiberationFonts.SansBold;
        var serif = LiberationFonts.SerifRegular;
        var mono = LiberationFonts.MonoRegular;

        // Act / Assert: names, weight, pitch, serif-ness, embedding, and coverage come from the embedded font files
        Assert.Multiple(
            () => Assert.Equal("Bold", sansBold.SubfamilyName),
            () => Assert.Equal(700, sansBold.WeightClass),
            () => Assert.False(sansBold.IsFixedPitch),
            () => Assert.Equal(false, sansBold.IsSerif),
            () => Assert.Equal((ushort)0, sansBold.FsType),
            () => Assert.True(sansBold.IsEmbeddable),
            () => Assert.True(sansBold.Covers(0x41)),
            () => Assert.False(sansBold.Covers(0x4E2D)),
            () => Assert.Equal(true, serif.IsSerif),
            () => Assert.True(mono.IsFixedPitch));
    }

    /// <summary>
    ///     Validates that an embedded resource that is not a font reports invalid data from the header members and no
    ///     coverage, while the face itself is still usable.
    /// </summary>
    [Fact]
    public void FontFace_HeaderMembers_EmbeddedResourceIsNotFont_ThrowsInvalidDataAndCoversNothing()
    {
        // Arrange: the sample resource is a text file; constructing the face never read it
        var face = SampleFonts.CreateRegular();

        // Act / Assert: every header member fails with InvalidDataException, Covers does not throw, and the data is intact
        Assert.Multiple(
            () => Assert.Throws<InvalidDataException>(() => face.SubfamilyName),
            () => Assert.Throws<InvalidDataException>(() => face.WeightClass),
            () => Assert.Throws<InvalidDataException>(() => face.IsFixedPitch),
            () => Assert.Throws<InvalidDataException>(() => face.IsSerif),
            () => Assert.Throws<InvalidDataException>(() => face.FsType),
            () => Assert.Throws<InvalidDataException>(() => face.IsEmbeddable),
            () => Assert.False(face.Covers(0x41)),
            () => Assert.Equal(15L, face.Length),
            () => Assert.False(face.IsBold));
    }

    /// <summary>
    ///     Validates that an embedded face whose resource is missing reports that for the header members, and no coverage.
    /// </summary>
    [Fact]
    public void FontFace_HeaderMembers_MissingResource_ThrowsInvalidOperationAndCoversNothing()
    {
        // Arrange: a face that names a resource that does not exist
        var face = new FontFace(SampleFonts.Assembly, "No.Such.Font", "Sample Sans", false, false, "x.ttf", "OFL-1.1");

        // Act / Assert: the header members fail like the data accessors, and Covers does not throw
        Assert.Multiple(
            () => Assert.Throws<InvalidOperationException>(() => face.SubfamilyName),
            () => Assert.Throws<InvalidOperationException>(() => face.WeightClass),
            () => Assert.False(face.Covers(0x41)));
    }

    /// <summary>
    ///     Validates the identity of faces: the same object, the same embedded resource, the same file (read twice), the
    ///     same member of the same collection, and the same content of two byte arrays are equal; another resource, another
    ///     file, another member, other content, a file and bytes of the same content, and null are not.
    /// </summary>
    [Fact]
    public void FontFace_Equals_ByObjectResourceFileMemberAndContent_IdentifiesTheSameFontFace()
    {
        // Arrange
        using var directory = new TempDirectory();
        var path = directory.Write("a.ttf", BuildFont("Alpha", "Regular", codePoints: new[] { 0x41 }));
        var otherPath = directory.Write("b.ttf", BuildFont("Alpha", "Regular", codePoints: new[] { 0x41 }));
        var collectionPath = directory.Write("c.ttc", BuildCollection());
        var bytes = BuildFont("Alpha", "Regular", codePoints: new[] { 0x41 });
        var resource = new FontFace(SampleFonts.Assembly, SampleFonts.RegularResource, "Sample Sans", false, false, "x.ttf", "OFL-1.1");
        var sameResource = new FontFace(SampleFonts.Assembly, SampleFonts.RegularResource, "Sample Sans", false, false, "x.ttf", "OFL-1.1");
        var otherResource = new FontFace(SampleFonts.Assembly, SampleFonts.BoldResource, "Sample Sans", true, false, "y.ttf", "OFL-1.1");
        var sameObject = resource;

        // Act / Assert
        Assert.Multiple(
            () => Assert.True(resource.Equals(sameObject)),
            () => Assert.True(resource.Equals(sameResource)),
            () => Assert.True(resource.Equals((object)sameResource)),
            () => Assert.False(resource.Equals(otherResource)),
            () => Assert.False(resource.Equals(null)),
            () => Assert.False(resource.Equals((object?)"not a face")),
            () => Assert.True(FontFace.FromFile(path).Equals(FontFace.FromFile(path))),
            () => Assert.False(FontFace.FromFile(path).Equals(FontFace.FromFile(otherPath))),
            () => Assert.True(FontFace.FromFile(collectionPath, 1).Equals(FontFace.FromFile(collectionPath, 1))),
            () => Assert.False(FontFace.FromFile(collectionPath, 1).Equals(FontFace.FromFile(collectionPath, 2))),
            () => Assert.True(FontFace.FromBytes(bytes, "a.ttf").Equals(FontFace.FromBytes(bytes, "other-name.ttf"))),
            () => Assert.True(FontFace.FromBytes(bytes, "a.ttf").Equals(FontFace.FromBytes((byte[])bytes.Clone(), "a.ttf"))),
            () => Assert.False(FontFace.FromFile(path).Equals(FontFace.FromBytes(bytes, "a.ttf"))));
    }

    /// <summary>
    ///     Builds a font with a name table, an OS/2 table, and a post table.
    /// </summary>
    /// <param name="family">The family name.</param>
    /// <param name="subfamily">The subfamily name.</param>
    /// <param name="macStyle">The head macStyle bits.</param>
    /// <param name="weight">The OS/2 weight class.</param>
    /// <param name="fsSelection">The OS/2 selection bits.</param>
    /// <param name="fsType">The OS/2 embedding bits.</param>
    /// <param name="familyClass">The OS/2 IBM family class.</param>
    /// <param name="panose">The PANOSE bytes, or <see langword="null"/>.</param>
    /// <param name="codePoints">The code points of a BMP character map, or <see langword="null"/> for no cmap table.</param>
    /// <returns>The font file.</returns>
    private static byte[] BuildFont(
        string family,
        string subfamily,
        int macStyle = 0,
        int weight = 400,
        int fsSelection = 0,
        int fsType = 0,
        int familyClass = 0,
        byte[]? panose = null,
        IReadOnlyList<int>? codePoints = null)
    {
        var builder = SyntheticFontBuilder.MinimalValid(macStyle)
            .AddTable("name", SyntheticFontBuilder.Name(new[]
            {
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, family),
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, subfamily),
            }))
            .AddTable("OS/2", SyntheticFontBuilder.Os2(weight, fsSelection, fsType, familyClass, panose))
            .AddTable("post", SyntheticFontBuilder.Post(0));
        if (codePoints is not null)
        {
            builder.AddTable(
                "cmap",
                SyntheticFontBuilder.CmapFormat4(3, 1, codePoints.Select((codePoint, index) => (codePoint, index + 1)).ToList()));
        }

        return builder.Build();
    }

    /// <summary>
    ///     Builds a collection of three faces: Alpha (covers A), Beta (bold, covers B), and Gamma (covers C).
    /// </summary>
    /// <returns>The collection file.</returns>
    private static byte[] BuildCollection()
    {
        return SyntheticFontBuilder.Ttc(new[]
        {
            BuildFont("Alpha", "Regular", codePoints: new[] { 0x41 }),
            BuildFont("Beta", "Bold", macStyle: 1, weight: 700, codePoints: new[] { 0x42 }),
            BuildFont("Gamma", "Regular", codePoints: new[] { 0x43 }),
        });
    }

    /// <summary>
    ///     A temporary directory for the file tests, deleted when it is disposed.
    /// </summary>
    private sealed class TempDirectory : IDisposable
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="TempDirectory"/> class and creates the directory.
        /// </summary>
        public TempDirectory()
        {
            Root = Path.Join(Path.GetTempPath(), "FontFaceTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
        }

        /// <summary>
        ///     Gets the path of the directory.
        /// </summary>
        public string Root { get; }

        /// <summary>
        ///     Writes a file below the directory, creating the directories on the way.
        /// </summary>
        /// <param name="relativePath">The path of the file below the directory, with forward slashes.</param>
        /// <param name="data">The content of the file.</param>
        /// <returns>The absolute path of the file.</returns>
        public string Write(string relativePath, byte[] data)
        {
            var path = Path.Join(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, data);
            return path;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            // A test directory that cannot be removed must not fail the test
            try
            {
                Directory.Delete(Root, true);
            }
            catch (IOException)
            {
                // Left behind in the temporary directory of the machine
            }
            catch (UnauthorizedAccessException)
            {
                // Left behind in the temporary directory of the machine
            }
        }
    }
}
