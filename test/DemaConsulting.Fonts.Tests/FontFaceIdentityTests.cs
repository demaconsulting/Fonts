using DemaConsulting.Fonts.Liberation;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for the identity of <see cref="FontFace"/>: <see cref="FontFace.Equals(FontFace)"/>,
///     <see cref="FontFace.GetHashCode"/>, and <see cref="FontFace.DataKey"/>.
/// </summary>
public class FontFaceIdentityTests
{
    /// <summary>
    ///     Validates that two faces made from separate arrays with the same content are equal, have the same hash code and
    ///     the same data key, whatever name they were given, and that other content is not equal.
    /// </summary>
    [Fact]
    public void FontFace_Equals_BytesWithSameContent_AreEqualWithSameHashAndDataKey()
    {
        // Arrange: two arrays with the same content, a third with other content, and a face with another name
        var content = SelectionTestFonts.Font("Brand", codePoints: [0x41]);
        var first = FontFace.FromBytes(content, "Brand-Regular.ttf");
        var second = FontFace.FromBytes((byte[])content.Clone(), "Brand-Regular.ttf");
        var renamed = FontFace.FromBytes((byte[])content.Clone(), "renamed.ttf");
        var other = FontFace.FromBytes(SelectionTestFonts.Font("Brand", codePoints: [0x42]), "Brand-Regular.ttf");

        // Act / Assert
        Assert.Multiple(
            () => Assert.NotSame(first, second),
            () => Assert.Equal(first, second),
            () => Assert.Equal(first, renamed),
            () => Assert.Equal(first.GetHashCode(), second.GetHashCode()),
            () => Assert.Equal(first.GetHashCode(), renamed.GetHashCode()),
            () => Assert.Equal(first.DataKey, second.DataKey),
            () => Assert.NotEqual(first, other),
            () => Assert.NotEqual(first.DataKey, other.DataKey));
    }

    /// <summary>
    ///     Validates that the same file read twice is equal without reading the file again, that another file with the same
    ///     content is not, and that a file face and a bytes face with the same content are never equal.
    /// </summary>
    [Fact]
    public void FontFace_Equals_Files_AreEqualByPathAndNeverEqualToBytes()
    {
        // Arrange: two files with the same content
        using var directory = new TempFontDirectory();
        var content = SelectionTestFonts.Font("Brand", codePoints: [0x41]);
        var path = directory.Write(content, "a.ttf");
        var otherPath = directory.Write(content, "b.ttf");

        // Act
        var first = FontFace.FromFile(path);
        var second = FontFace.FromFile(path);
        var otherFile = FontFace.FromFile(otherPath);
        var bytes = FontFace.FromBytes(content, "a.ttf");

        // Assert
        Assert.Multiple(
            () => Assert.Equal(first, second),
            () => Assert.Equal(first.GetHashCode(), second.GetHashCode()),
            () => Assert.Equal(first.DataKey, second.DataKey),
            () => Assert.NotEqual(first, otherFile),
            () => Assert.NotEqual(first, bytes),
            () => Assert.NotEqual(bytes, first),
            () => Assert.NotEqual(first.DataKey, bytes.DataKey));
    }

    /// <summary>
    ///     Validates that the faces of one collection file are different faces by their index, are equal to the face that
    ///     is read again with the same index, and that the data key says the index.
    /// </summary>
    [Fact]
    public void FontFace_Equals_CollectionMembers_AreDistinguishedByFaceIndex()
    {
        // Arrange: a collection of three faces, as a file and as bytes
        var collection = SyntheticFontBuilder.Ttc(
        [
            SelectionTestFonts.Font("Alpha", codePoints: [0x41]),
            SelectionTestFonts.Font("Beta", bold: true, codePoints: [0x42]),
            SelectionTestFonts.Font("Gamma", codePoints: [0x43]),
        ]);
        using var directory = new TempFontDirectory();
        var path = directory.Write(collection, "c.ttc");

        // Act
        var fileFaces = FontFace.ReadFaces(path);
        var byteFaces = FontFace.ReadFaces(collection, "c.ttc");

        // Assert: the members differ, and each equals the same member read again
        Assert.Equal(3, fileFaces.Count);
        Assert.Multiple(
            () => Assert.NotEqual(fileFaces[0], fileFaces[1]),
            () => Assert.NotEqual(byteFaces[1], byteFaces[2]),
            () => Assert.Equal(fileFaces[1], FontFace.FromFile(path, 1)),
            () => Assert.Equal(byteFaces[2], FontFace.FromBytes(collection, "other.ttc", 2)),
            () => Assert.EndsWith("#1", fileFaces[1].DataKey),
            () => Assert.EndsWith("#2", byteFaces[2].DataKey),
            () => Assert.NotEqual(byteFaces[0].DataKey, byteFaces[1].DataKey),
            () => Assert.Equal(byteFaces[0].DataKey.Replace("#0", "#1"), byteFaces[1].DataKey));
    }

    /// <summary>
    ///     Validates that the embedded faces of a font package are equal to themselves and to the same face found in the
    ///     collection, and are not equal to another face.
    /// </summary>
    [Fact]
    public void FontFace_Equals_EmbeddedFaces_AreEqualByResource()
    {
        // Arrange / Act
        var fromCollection = LiberationFonts.Collection.Find("Liberation Sans", bold: false, italic: false);

        // Assert
        Assert.Multiple(
            () => Assert.Same(LiberationFonts.SansRegular, fromCollection),
            () => Assert.Equal(LiberationFonts.SansRegular, fromCollection),
            () => Assert.Equal(LiberationFonts.SansRegular.GetHashCode(), fromCollection!.GetHashCode()),
            () => Assert.NotEqual(LiberationFonts.SansRegular, LiberationFonts.SansBold),
            () => Assert.StartsWith("resource:", LiberationFonts.SansRegular.DataKey),
            () => Assert.EndsWith("#0", LiberationFonts.SansRegular.DataKey),
            () => Assert.Contains("LiberationSans-Regular.ttf", LiberationFonts.SansRegular.DataKey));
    }

    /// <summary>
    ///     Validates the documented format of the data key of each kind of face, and that the key of a face from bytes is
    ///     made of the checksum and the length of the content.
    /// </summary>
    [Fact]
    public void FontFace_DataKey_EachKindOfFace_HasTheDocumentedFormat()
    {
        // Arrange
        using var directory = new TempFontDirectory();
        var content = SelectionTestFonts.Font("Brand", codePoints: [0x41]);
        var path = directory.Write(content, "a.ttf");
        var fromFile = FontFace.FromFile(path);
        var fromBytes = FontFace.FromBytes(content, "a.ttf");
        var expectedPath = FontPathIdentity.Fold(fromFile.FilePath!);

        // Assert: the formats of the three kinds
        Assert.Equal("file:" + expectedPath + "#0", fromFile.DataKey);
        Assert.Equal($"bytes:{fromBytes.Sha256}:{content.Length}#0", fromBytes.DataKey);
        Assert.StartsWith("resource:", LiberationFonts.SansRegular.DataKey);
    }

    /// <summary>
    ///     Validates that paths are compared by the rule of the platform: ignoring case on Windows and macOS, exactly
    ///     elsewhere, and that the data key follows the same rule.
    /// </summary>
    [Fact]
    public void FontFace_Equals_PathsDifferingInCase_FollowThePlatformRule()
    {
        // Arrange: file sources over two paths that differ only in case (the files are never opened)
        var lower = new FileFontSource(Path.Join(Path.GetTempPath(), "fonts", "brand.ttf"));
        var upper = new FileFontSource(Path.Join(Path.GetTempPath(), "FONTS", "BRAND.TTF"));

        // Act
        var same = lower.IsSameData(upper);

        // Assert: equal exactly where paths ignore case, and the identity agrees with the comparison
        Assert.Equal(FontPathIdentity.IgnoreCase, same);
        Assert.Equal(FontPathIdentity.IgnoreCase, string.Equals(lower.Identity, upper.Identity, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that faces can be keys of a dictionary and a hash set: a second face of the same font data finds the
    ///     entry, and a face with another family name does too.
    /// </summary>
    [Fact]
    public void FontFace_Equals_AsDictionaryAndHashSetKey_FindsTheSameFontData()
    {
        // Arrange: a renderer cache keyed by face
        var content = SelectionTestFonts.Font("Brand", codePoints: [0x41]);
        var original = FontFace.FromBytes(content, "Brand-Regular.ttf");
        var cache = new Dictionary<FontFace, string> { [original] = "renderer" };
        var set = new HashSet<FontFace> { original };

        // Act: look the font up with a copy and with an alias
        var copy = FontFace.FromBytes((byte[])content.Clone(), "copy.ttf");
        var alias = original.WithFamily("Alias");

        // Assert
        Assert.Multiple(
            () => Assert.Equal("renderer", cache[copy]),
            () => Assert.Equal("renderer", cache[alias]),
            () => Assert.Contains(copy, set),
            () => Assert.False(set.Add(alias)),
            () => Assert.True(set.Add(FontFace.FromBytes(SelectionTestFonts.Font("Brand", bold: true), "bold.ttf"))));
    }

    /// <summary>
    ///     Validates that the checksum of a byte face is not computed by a comparison that does not need it (the same
    ///     source, another kind of source, another length), is computed once when it is needed, and is then reused.
    /// </summary>
    [Fact]
    public void FontFace_Equals_Bytes_ComputeTheChecksumLazilyAndOnce()
    {
        // Arrange: three copies, two of the same length, and a file source
        var content = SelectionTestFonts.Font("Brand", codePoints: [0x41]);
        var longer = SelectionTestFonts.Font("Brand", codePoints: [0x41, 0x42, 0x43]);
        var first = new BytesFontSource((byte[])content.Clone());
        var same = new BytesFontSource((byte[])content.Clone());
        var other = new BytesFontSource((byte[])longer.Clone());
        var file = new FileFontSource(Path.Join(Path.GetTempPath(), "a.ttf"));

        // Act: compare in the ways that need no checksum
        var itself = first.IsSameData(first);
        var differentLength = first.IsSameData(other);
        var differentKind = first.IsSameData(file);

        // Assert: nothing was computed
        Assert.True(itself);
        Assert.False(differentLength);
        Assert.False(differentKind);
        Assert.False(first.IsSha256Computed);
        Assert.False(other.IsSha256Computed);

        // Act: compare two copies of the same length repeatedly
        var results = Enumerable.Range(0, 5).Select(_ => first.IsSameData(same)).ToList();
        var checksum = first.Sha256;

        // Assert: the checksum was computed, kept, and is the same string on every use
        Assert.All(results, Assert.True);
        Assert.True(first.IsSha256Computed);
        Assert.True(same.IsSha256Computed);
        Assert.False(other.IsSha256Computed);
        Assert.Same(checksum, first.Sha256);
        Assert.Same(first.Identity, first.Identity);
    }

    /// <summary>
    ///     Validates that the faces of one source (the faces of one collection file) are compared and keyed without
    ///     computing a checksum, and that the key and the checksum of a face are the same strings on every use.
    /// </summary>
    [Fact]
    public void FontFace_DataKey_RepeatedUse_ReturnsTheSameCachedString()
    {
        // Arrange: a collection read from bytes, and a face read from bytes
        var collection = SyntheticFontBuilder.Ttc(
        [
            SelectionTestFonts.Font("Alpha", codePoints: [0x41]),
            SelectionTestFonts.Font("Beta", bold: true, codePoints: [0x42]),
        ]);
        var faces = FontFace.ReadFaces(collection, "c.ttc");
        var single = FontFace.FromBytes(SelectionTestFonts.Font("Brand"), "brand.ttf");

        // Act / Assert: the key and the checksum are built once
        Assert.Same(faces[0].DataKey, faces[0].DataKey);
        Assert.Same(single.DataKey, single.DataKey);
        Assert.Same(single.Sha256, single.Sha256);
        Assert.Contains(single.Sha256, single.DataKey);
        Assert.NotEqual(faces[0], faces[1]);
        Assert.Equal(faces[1], faces[1]);
    }

    /// <summary>
    ///     Validates that equality, hash codes, and data keys are the same on every thread when several threads ask for
    ///     them for the first time at the same moment.
    /// </summary>
    [Fact]
    public void FontFace_Equals_ConcurrentFirstUse_GivesTheSameAnswerOnEveryThread()
    {
        // Arrange: two faces of one content that nobody has compared or hashed yet
        var content = SelectionTestFonts.Font("Brand", codePoints: [0x41]);
        var first = FontFace.FromBytes(content, "a.ttf");
        var second = FontFace.FromBytes((byte[])content.Clone(), "b.ttf");
        var results = new (bool Equal, int Hash, string Key)[64];

        // Act
        Parallel.For(0, results.Length, index => results[index] = (first.Equals(second), second.GetHashCode(), first.DataKey));

        // Assert
        Assert.All(results, result => Assert.Equal((true, first.GetHashCode(), first.DataKey), result));
        Assert.Equal(first.DataKey, second.DataKey);
    }

    /// <summary>
    ///     Validates that the equality of faces is symmetric and that a face is not equal to null or to an object of
    ///     another type.
    /// </summary>
    [Fact]
    public void FontFace_Equals_NullAndOtherTypes_AreNotEqual()
    {
        // Arrange
        var face = FontFace.FromBytes(SelectionTestFonts.Font("Brand"), "brand.ttf");
        var copy = FontFace.FromBytes(SelectionTestFonts.Font("Brand"), "copy.ttf");

        // Act / Assert
        Assert.Multiple(
            () => Assert.False(face.Equals((FontFace?)null)),
            () => Assert.False(face.Equals((object?)null)),
            () => Assert.False(face.Equals((object)face.DataKey)),
            () => Assert.True(face.Equals((object)copy)),
            () => Assert.True(copy.Equals((object)face)),
            () => Assert.IsAssignableFrom<IEquatable<FontFace>>(face));
    }
}
