using DemaConsulting.Fonts.Liberation;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for the identity of <see cref="FontFace"/>: <see cref="FontFace.Equals(FontFace)"/> and
///     <see cref="FontFace.GetHashCode"/>.
/// </summary>
public class FontFaceIdentityTests
{
    /// <summary>
    ///     Validates that two faces made from separate arrays with the same content, family, and style are equal and have
    ///     the same hash code, whatever name they were given, and that other content, another family, and another style
    ///     are not equal.
    /// </summary>
    [Fact]
    public void FontFace_Equals_BytesWithSameContent_AreEqualWithSameHash()
    {
        // Arrange: two arrays with the same content, a third with other content, and faces with another family and style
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
            () => Assert.NotEqual(first, other),
            () => Assert.NotEqual(first, first.WithFamily("Other")),
            () => Assert.NotEqual(first, first.WithStyle(bold: true, italic: false)));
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
            () => Assert.NotEqual(first, otherFile),
            () => Assert.NotEqual(first, bytes),
            () => Assert.NotEqual(bytes, first));
    }

    /// <summary>
    ///     Validates that the faces of one collection file (of one family and style) are different faces by their index,
    ///     and are equal to the face that is read again with the same index.
    /// </summary>
    [Fact]
    public void FontFace_Equals_CollectionMembers_AreDistinguishedByFaceIndex()
    {
        // Arrange: a collection of three faces of one family and style, as a file and as bytes
        var collection = SyntheticFontBuilder.Ttc(
        [
            SelectionTestFonts.Font("Alpha", codePoints: [0x41]),
            SelectionTestFonts.Font("Alpha", codePoints: [0x42]),
            SelectionTestFonts.Font("Alpha", codePoints: [0x43]),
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
            () => Assert.Equal(byteFaces[2], FontFace.FromBytes(collection, "other.ttc", 2)));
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
            () => Assert.NotEqual(LiberationFonts.SansRegular, LiberationFonts.SansBold));
    }

    /// <summary>
    ///     Validates that the family is compared ignoring case, and that the hash code agrees with it.
    /// </summary>
    [Fact]
    public void FontFace_Equals_FamilyDifferingInCase_IsEqualWithSameHash()
    {
        // Arrange: the same font under two spellings of one family, and under another family
        var original = SelectionTestFonts.Face("Brand", codePoints: [0x41]);
        var upper = original.WithFamily("BRAND");
        var lower = original.WithFamily("brand");

        // Act / Assert
        Assert.Multiple(
            () => Assert.NotSame(upper, lower),
            () => Assert.Equal(upper, lower),
            () => Assert.Equal(original, upper),
            () => Assert.Equal(upper.GetHashCode(), lower.GetHashCode()),
            () => Assert.Equal(original.GetHashCode(), upper.GetHashCode()),
            () => Assert.NotEqual(original, original.WithFamily("Brand2")));
    }

    /// <summary>
    ///     Validates the rule for the style: the bold and italic flags are part of the identity, whether they come from the
    ///     font or from <see cref="FontFace.WithStyle(bool, bool)"/>, and the order of the calls does not matter.
    /// </summary>
    [Fact]
    public void FontFace_Equals_Style_IsPartOfTheIdentity()
    {
        // Arrange: a regular font, restyled, and the same restyle made in the other order
        var original = SelectionTestFonts.Face("Brand", codePoints: [0x41]);
        var boldFirst = original.WithStyle(bold: true, italic: false).WithFamily("Alias");
        var aliasFirst = original.WithFamily("Alias").WithStyle(bold: true, italic: false);

        // Act / Assert
        Assert.Multiple(
            () => Assert.Equal(boldFirst, aliasFirst),
            () => Assert.Equal(boldFirst.GetHashCode(), aliasFirst.GetHashCode()),
            () => Assert.NotEqual(original, original.WithStyle(bold: false, italic: true)),
            () => Assert.NotEqual(original.WithStyle(bold: true, italic: false), original.WithStyle(bold: true, italic: true)),
            () => Assert.Equal(original, original.WithStyle(bold: false, italic: false)));
    }

    /// <summary>
    ///     Validates that the data-only check, which the chain and the fallback use to skip the primary face, recognizes
    ///     the copies of a face under another family or style as the same data, and not another font.
    /// </summary>
    [Fact]
    public void FontFace_IsSameData_FamilyAndStyleCopies_AreTheSameData()
    {
        // Arrange: a face, its copies, a copy of the bytes, and other content
        var content = SelectionTestFonts.Font("Brand", codePoints: [0x41]);
        var original = FontFace.FromBytes(content, "a.ttf");
        var alias = original.WithFamily("Alias");
        var restyled = original.WithStyle(bold: true, italic: true);
        var copy = FontFace.FromBytes((byte[])content.Clone(), "b.ttf").WithFamily("Other");
        var other = FontFace.FromBytes(SelectionTestFonts.Font("Brand", codePoints: [0x42]), "c.ttf");

        // Act / Assert: equal faces are the same data, and so are the copies that are not equal
        Assert.Multiple(
            () => Assert.NotEqual(original, alias),
            () => Assert.True(original.IsSameData(alias)),
            () => Assert.True(alias.IsSameData(original)),
            () => Assert.True(original.IsSameData(restyled)),
            () => Assert.True(original.IsSameData(copy)),
            () => Assert.False(original.IsSameData(other)),
            () => Assert.False(original.IsSameData(LiberationFonts.SansRegular)));
    }

    /// <summary>
    ///     Validates that paths are compared by the rule of the platform: ignoring case on Windows and macOS, exactly
    ///     elsewhere.
    /// </summary>
    [Fact]
    public void FontFace_Equals_PathsDifferingInCase_FollowThePlatformRule()
    {
        // Arrange: file sources over two paths that differ only in case (the files are never opened)
        var lower = new FileFontSource(Path.Join(Path.GetTempPath(), "fonts", "brand.ttf"));
        var upper = new FileFontSource(Path.Join(Path.GetTempPath(), "FONTS", "BRAND.TTF"));

        // Act
        var same = lower.IsSameData(upper);

        // Assert: equal exactly where paths ignore case
        Assert.Equal(FontPathIdentity.IgnoreCase, same);
    }

    /// <summary>
    ///     Validates that two resource sources are the same data only for the same assembly and the same resource name.
    /// </summary>
    [Fact]
    public void FontFace_Equals_Resources_AreEqualByAssemblyAndName()
    {
        // Arrange: sources over the same and over different resources (nothing is opened)
        var assembly = typeof(FontFace).Assembly;
        var first = new ResourceFontSource(assembly, "A.ttf");
        var same = new ResourceFontSource(assembly, "A.ttf");
        var otherName = new ResourceFontSource(assembly, "B.ttf");
        var otherAssembly = new ResourceFontSource(typeof(FontFaceIdentityTests).Assembly, "A.ttf");
        var otherCase = new ResourceFontSource(assembly, "a.ttf");

        // Act / Assert
        Assert.Multiple(
            () => Assert.True(first.IsSameData(same)),
            () => Assert.False(first.IsSameData(otherName)),
            () => Assert.False(first.IsSameData(otherAssembly)),
            () => Assert.False(first.IsSameData(otherCase)));
    }

    /// <summary>
    ///     Validates that faces can be keys of a dictionary and a hash set: a second face of the same font data, family,
    ///     and style finds the entry, and a face with another family name does not.
    /// </summary>
    [Fact]
    public void FontFace_Equals_AsDictionaryAndHashSetKey_FindsTheSameFace()
    {
        // Arrange: a renderer cache keyed by face
        var content = SelectionTestFonts.Font("Brand", codePoints: [0x41]);
        var original = FontFace.FromBytes(content, "Brand-Regular.ttf");
        var cache = new Dictionary<FontFace, string> { [original] = "renderer" };
        var set = new HashSet<FontFace> { original };

        // Act: look the face up with a copy, and with aliases (one made the same way twice)
        var copy = FontFace.FromBytes((byte[])content.Clone(), "copy.ttf");
        var alias = original.WithFamily("Alias");
        cache[alias] = "alias renderer";
        var aliasAgain = FontFace.FromBytes((byte[])content.Clone(), "again.ttf").WithFamily("Alias");

        // Assert
        Assert.Multiple(
            () => Assert.Equal("renderer", cache[copy]),
            () => Assert.Equal("alias renderer", cache[aliasAgain]),
            () => Assert.Equal(2, cache.Count),
            () => Assert.Contains(copy, set),
            () => Assert.DoesNotContain(alias, set),
            () => Assert.True(set.Add(alias)),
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
    }

    /// <summary>
    ///     Validates that the hash code never computes the checksum of the bytes (it uses the face index, the family, and
    ///     the style only), that a comparison that the family or the style decides does not either, and that comparing two
    ///     faces of equal content computes it, once, for the data that a face and its copies share.
    /// </summary>
    [Fact]
    public void FontFace_GetHashCode_Bytes_NeverComputesTheChecksum()
    {
        // Arrange: faces over two copies of one content, an alias that shares the data, and a face of other content
        var content = SelectionTestFonts.Font("Brand", codePoints: [0x41]);
        var first = FontFace.FromBytes(content, "a.ttf");
        var second = FontFace.FromBytes((byte[])content.Clone(), "b.ttf");
        var alias = first.WithFamily("Alias");
        var other = FontFace.FromBytes(SelectionTestFonts.Font("Brand", codePoints: [0x42, 0x43]), "c.ttf");

        // Act: hash, and compare with a face that differs in what the hash covers
        var hashes = new[] { first.GetHashCode(), second.GetHashCode(), alias.GetHashCode(), other.GetHashCode() };
        var differentFamily = first.Equals(alias);

        // Assert: nothing was computed by hashing or by a comparison that the family and the style decide
        Assert.False(differentFamily);
        Assert.False(first.IsChecksumComputed);
        Assert.False(second.IsChecksumComputed);
        Assert.False(other.IsChecksumComputed);
        Assert.Equal(hashes[0], hashes[1]);
        Assert.Equal(hashes[0], hashes[3]);

        // Act: a comparison that needs the data computes the checksum, once, for the data of each face
        var equal = first.Equals(second);

        // Assert
        Assert.True(equal);
        Assert.True(first.IsChecksumComputed);
        Assert.True(second.IsChecksumComputed);
        Assert.True(alias.IsChecksumComputed);
        Assert.False(other.IsChecksumComputed);
    }

    /// <summary>
    ///     Validates that equality and hash codes are the same on every thread when several threads ask for them for the
    ///     first time at the same moment.
    /// </summary>
    [Fact]
    public void FontFace_Equals_ConcurrentFirstUse_GivesTheSameAnswerOnEveryThread()
    {
        // Arrange: two faces of one content that nobody has compared or hashed yet
        var content = SelectionTestFonts.Font("Brand", codePoints: [0x41]);
        var first = FontFace.FromBytes(content, "a.ttf");
        var second = FontFace.FromBytes((byte[])content.Clone(), "b.ttf");
        var results = new (bool Equal, int Hash)[64];

        // Act
        Parallel.For(0, results.Length, index => results[index] = (first.Equals(second), second.GetHashCode()));

        // Assert
        Assert.All(results, result => Assert.Equal((true, first.GetHashCode()), result));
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
            () => Assert.False(face.Equals((object)face.Family)),
            () => Assert.True(face.Equals((object)copy)),
            () => Assert.True(copy.Equals((object)face)),
            () => Assert.IsAssignableFrom<IEquatable<FontFace>>(face));
    }
}
