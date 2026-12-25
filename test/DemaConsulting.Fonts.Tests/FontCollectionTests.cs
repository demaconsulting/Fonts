namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for <see cref="FontCollection"/>.
/// </summary>
public class FontCollectionTests
{
    /// <summary>
    ///     Validates that the constructor stores the name and the faces in the supplied order.
    /// </summary>
    [Fact]
    public void FontCollection_Constructor_ValidArguments_SetsNameAndFaces()
    {
        // Arrange / Act
        var regular = SampleFonts.CreateRegular();
        var bold = SampleFonts.CreateBold();
        var collection = new FontCollection(
            "Sample Fonts",
            new[] { regular, bold },
            SampleFonts.Assembly,
            SampleFonts.LicenseResource,
            SampleFonts.ProvenanceResource);

        // Assert
        Assert.Multiple(
            () => Assert.Equal("Sample Fonts", collection.Name),
            () => Assert.Equal(2, collection.Faces.Count),
            () => Assert.Same(regular, collection.Faces[0]),
            () => Assert.Same(bold, collection.Faces[1]));
    }

    /// <summary>
    ///     Validates that later changes to the caller's sequence do not change the collection.
    /// </summary>
    [Fact]
    public void FontCollection_Constructor_FacesList_IsCopied()
    {
        // Arrange: a list that the caller changes after construction
        var list = new List<FontFace> { SampleFonts.CreateRegular() };
        var collection = new FontCollection("Sample", list, SampleFonts.Assembly, "l", "p");

        // Act
        list.Add(SampleFonts.CreateBold());

        // Assert
        Assert.Single(collection.Faces);
    }

    /// <summary>
    ///     Validates that the constructor rejects null arguments with ArgumentNullException.
    /// </summary>
    [Fact]
    public void FontCollection_Constructor_NullArguments_ThrowsArgumentNullException()
    {
        // Act / Assert: each reference argument, when null, is rejected
        var faces = new[] { SampleFonts.CreateRegular() };
        var assembly = SampleFonts.Assembly;
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => new FontCollection(null!, faces, assembly, "l", "p")),
            () => Assert.Throws<ArgumentNullException>(() => new FontCollection("n", null!, assembly, "l", "p")),
            () => Assert.Throws<ArgumentNullException>(() => new FontCollection("n", faces, null!, "l", "p")),
            () => Assert.Throws<ArgumentNullException>(() => new FontCollection("n", faces, assembly, null!, "p")),
            () => Assert.Throws<ArgumentNullException>(() => new FontCollection("n", faces, assembly, "l", null!)));
    }

    /// <summary>
    ///     Validates that the constructor rejects empty strings, an empty face list, and a null face with ArgumentException.
    /// </summary>
    [Fact]
    public void FontCollection_Constructor_InvalidFaces_ThrowsArgumentException()
    {
        // Act / Assert
        var faces = new[] { SampleFonts.CreateRegular() };
        var assembly = SampleFonts.Assembly;
        Assert.Multiple(
            () => Assert.Throws<ArgumentException>(() => new FontCollection(string.Empty, faces, assembly, "l", "p")),
            () => Assert.Throws<ArgumentException>(() => new FontCollection("n", faces, assembly, string.Empty, "p")),
            () => Assert.Throws<ArgumentException>(() => new FontCollection("n", faces, assembly, "l", string.Empty)),
            () => Assert.Throws<ArgumentException>(() => new FontCollection("n", Array.Empty<FontFace>(), assembly, "l", "p")),
            () => Assert.Throws<ArgumentException>(() => new FontCollection("n", new FontFace[] { null! }, assembly, "l", "p")));
    }

    /// <summary>
    ///     Validates that the constructor rejects two faces of the same family and style, ignoring the case of the family.
    /// </summary>
    [Fact]
    public void FontCollection_Constructor_DuplicateStyle_ThrowsArgumentException()
    {
        // Arrange: two regular faces whose family names differ only in case
        var first = SampleFonts.CreateRegular();
        var second = new FontFace(SampleFonts.Assembly, SampleFonts.RegularResource, "SAMPLE SANS", false, false, "x.bin", "OFL-1.1");

        // Act / Assert
        Assert.Throws<ArgumentException>(
            () => new FontCollection("n", new[] { first, second }, SampleFonts.Assembly, "l", "p"));
    }

    /// <summary>
    ///     Validates that Find returns the face with the exact family and style.
    /// </summary>
    [Fact]
    public void FontCollection_Find_ExactMatch_ReturnsFace()
    {
        // Arrange
        var collection = SampleFonts.CreateCollection();

        // Act
        var regular = collection.Find(SampleFonts.Family, false, false);
        var bold = collection.Find(SampleFonts.Family, true, false);
        var boldItalic = collection.Find(SampleFonts.Family, true, true);

        // Assert: each style maps to its own face
        Assert.Multiple(
            () => Assert.Same(collection.Faces[0], regular),
            () => Assert.Same(collection.Faces[1], bold),
            () => Assert.Same(collection.Faces[2], boldItalic));
    }

    /// <summary>
    ///     Validates that Find compares the family ignoring case.
    /// </summary>
    [Fact]
    public void FontCollection_Find_FamilyDifferentCase_ReturnsFace()
    {
        // Arrange
        var collection = SampleFonts.CreateCollection();

        // Act
        var face = collection.Find("sAMPLE sANS", false, false);

        // Assert
        Assert.Same(collection.Faces[0], face);
    }

    /// <summary>
    ///     Validates that Find returns null for a style that the collection does not have, and does not synthesize one.
    /// </summary>
    [Fact]
    public void FontCollection_Find_StyleNotAvailable_ReturnsNull()
    {
        // Arrange: the sample collection has no italic (non-bold) face
        var collection = SampleFonts.CreateCollection();

        // Act / Assert
        Assert.Null(collection.Find(SampleFonts.Family, false, true));
    }

    /// <summary>
    ///     Validates that Find returns null for a family that the collection does not have.
    /// </summary>
    [Fact]
    public void FontCollection_Find_UnknownFamily_ReturnsNull()
    {
        // Arrange
        var collection = SampleFonts.CreateCollection();

        // Act / Assert
        Assert.Null(collection.Find("Other Family", false, false));
    }

    /// <summary>
    ///     Validates that Find rejects a null or empty family.
    /// </summary>
    [Fact]
    public void FontCollection_Find_NullOrEmptyFamily_Throws()
    {
        // Arrange
        var collection = SampleFonts.CreateCollection();

        // Act / Assert: null is ArgumentNullException, empty is ArgumentException, for both overloads
        Assert.Multiple(
            () => Assert.Throws<ArgumentNullException>(() => collection.Find(null!, false, false)),
            () => Assert.Throws<ArgumentException>(() => collection.Find(string.Empty, false, false)),
            () => Assert.Throws<ArgumentNullException>(() => collection.Find(null!, 400, false)),
            () => Assert.Throws<ArgumentException>(() => collection.Find(string.Empty, 400, false)));
    }

    /// <summary>
    ///     Creates an embedded face of a weight; the data of the face is never read by these tests.
    /// </summary>
    /// <param name="family">The family name.</param>
    /// <param name="weight">The weight of the face.</param>
    /// <param name="italic">Whether the face is italic.</param>
    /// <returns>The face.</returns>
    private static FontFace Weighted(string family, int weight, bool italic = false) =>
        new(SampleFonts.Assembly, SampleFonts.RegularResource, family, weight, italic, $"{family}-{weight}.bin", "OFL-1.1");

    /// <summary>
    ///     Creates a collection of the given faces with the sample license and provenance.
    /// </summary>
    /// <param name="faces">The faces.</param>
    /// <returns>The collection.</returns>
    private static FontCollection CollectionOf(params FontFace[] faces) =>
        new("Weights", faces, SampleFonts.Assembly, SampleFonts.LicenseResource, SampleFonts.ProvenanceResource);

    /// <summary>
    ///     Validates that Find with a weight returns the face that has exactly that weight and italic flag.
    /// </summary>
    [Fact]
    public void FontCollection_Find_ExactWeight_ReturnsFace()
    {
        // Arrange: a family with a light, a regular, a bold, an extra bold, and an italic face
        var light = Weighted("Mont", 300);
        var regular = Weighted("Mont", 400);
        var bold = Weighted("Mont", 700);
        var extraBold = Weighted("Mont", 800);
        var italic = Weighted("Mont", 400, italic: true);
        var collection = CollectionOf(light, regular, bold, extraBold, italic);

        // Act / Assert: every face is found by its own weight and italic flag
        Assert.Multiple(
            () => Assert.Same(light, collection.Find("Mont", 300, false)),
            () => Assert.Same(regular, collection.Find("Mont", 400, false)),
            () => Assert.Same(bold, collection.Find("Mont", 700, false)),
            () => Assert.Same(extraBold, collection.Find("Mont", 800, false)),
            () => Assert.Same(italic, collection.Find("Mont", 400, true)));
    }

    /// <summary>
    ///     Validates that Find with a weight returns null for a weight or an italic flag that the family lacks, and does
    ///     not substitute a nearer weight.
    /// </summary>
    [Fact]
    public void FontCollection_Find_WeightNotAvailable_ReturnsNull()
    {
        // Arrange
        var collection = CollectionOf(Weighted("Mont", 300), Weighted("Mont", 700));

        // Act / Assert: 400 and 600 are near, but absent; italic is absent; the family is absent
        Assert.Multiple(
            () => Assert.Null(collection.Find("Mont", 400, false)),
            () => Assert.Null(collection.Find("Mont", 600, false)),
            () => Assert.Null(collection.Find("Mont", 300, true)),
            () => Assert.Null(collection.Find("Other", 300, false)));
    }

    /// <summary>
    ///     Validates that Find with a weight compares the family ignoring case.
    /// </summary>
    [Fact]
    public void FontCollection_Find_WeightFamilyDifferentCase_ReturnsFace()
    {
        // Arrange
        var light = Weighted("Mont", 300);
        var collection = CollectionOf(light);

        // Act / Assert
        Assert.Same(light, collection.Find("mONT", 300, false));
    }

    /// <summary>
    ///     Validates that Find with a weight rejects a weight outside 1 to 1000, at both ends.
    /// </summary>
    [Fact]
    public void FontCollection_Find_WeightOutOfRange_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var collection = CollectionOf(Weighted("Mont", 400));

        // Act / Assert: the bounds 1 and 1000 are accepted, 0, 1001, and a negative weight are refused
        Assert.Multiple(
            () => Assert.Null(collection.Find("Mont", 1, false)),
            () => Assert.Null(collection.Find("Mont", 1000, false)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => collection.Find("Mont", 0, false)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => collection.Find("Mont", 1001, false)),
            () => Assert.Throws<ArgumentOutOfRangeException>(() => collection.Find("Mont", -400, false)));
    }

    /// <summary>
    ///     Validates that Find with flags returns, among several faces that have the flags, the face nearest to 700 for
    ///     bold and to 400 for not bold.
    /// </summary>
    [Fact]
    public void FontCollection_Find_SeveralFacesOfTheFlags_ReturnsTheNearestToTheDefaultWeight()
    {
        // Arrange: not bold: 300, 400, 500; bold: 600, 700, 800 (the weight of a bold face is 600 or more)
        var regular = Weighted("Mont", 400);
        var collection = CollectionOf(
            Weighted("Mont", 300), regular, Weighted("Mont", 500), Weighted("Mont", 800), Weighted("Mont", 600), Weighted("Mont", 700));
        var lightOnly = CollectionOf(Weighted("Mont", 300), Weighted("Mont", 200));
        var heavyOnly = CollectionOf(Weighted("Mont", 600), Weighted("Mont", 900));

        // Act / Assert: 400 and 700 are chosen when present, and otherwise the face that the matching order gives
        Assert.Multiple(
            () => Assert.Same(regular, collection.Find("Mont", false, false)),
            () => Assert.Equal(700, collection.Find("Mont", true, false)!.Weight),
            () => Assert.Equal(300, lightOnly.Find("Mont", false, false)!.Weight),
            () => Assert.Equal(900, heavyOnly.Find("Mont", true, false)!.Weight));
    }

    /// <summary>
    ///     Validates that the constructor rejects two faces with the same family, weight, and italic flag.
    /// </summary>
    [Fact]
    public void FontCollection_Constructor_DuplicateWeightAndItalic_ThrowsArgumentException()
    {
        // Arrange: two faces of one family, weight, and italic flag (the family differs in case only)
        var first = Weighted("Mont", 300);
        var second = Weighted("MONT", 300);

        // Act / Assert
        Assert.Throws<ArgumentException>(() => CollectionOf(first, second));
    }

    /// <summary>
    ///     Validates that the constructor accepts faces of one family that have the same bold flag but different
    ///     weights, and the same weight with another italic flag.
    /// </summary>
    [Fact]
    public void FontCollection_Constructor_DifferentWeightsOfOneStyle_AreAccepted()
    {
        // Arrange / Act: Light and Regular (both not bold), Bold and ExtraBold (both bold), and an italic Regular
        var collection = CollectionOf(
            Weighted("Mont", 300), Weighted("Mont", 400), Weighted("Mont", 700), Weighted("Mont", 800), Weighted("Mont", 400, italic: true));

        // Assert: all five faces are kept in the order given
        Assert.Equal(new[] { 300, 400, 700, 800, 400 }, collection.Faces.Select(face => face.Weight));
    }

    /// <summary>
    ///     Validates that LicenseText returns the text of the embedded license resource.
    /// </summary>
    [Fact]
    public void FontCollection_LicenseText_ValidResource_ReturnsEmbeddedText()
    {
        // Arrange
        var collection = SampleFonts.CreateCollection();

        // Act / Assert: the same text on every read
        var text = collection.LicenseText;
        Assert.Multiple(
            () => Assert.StartsWith(SampleFonts.LicenseStart, text, StringComparison.Ordinal),
            () => Assert.Equal(text, collection.LicenseText));
    }

    /// <summary>
    ///     Validates that Provenance returns the text of the embedded provenance resource.
    /// </summary>
    [Fact]
    public void FontCollection_Provenance_ValidResource_ReturnsEmbeddedText()
    {
        // Arrange
        var collection = SampleFonts.CreateCollection();

        // Act / Assert
        Assert.StartsWith(SampleFonts.ProvenanceStart, collection.Provenance, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a missing license or provenance resource is reported with InvalidOperationException.
    /// </summary>
    [Fact]
    public void FontCollection_LicenseText_MissingResource_ThrowsInvalidOperationException()
    {
        // Arrange: a collection whose text resources do not exist
        var collection = new FontCollection(
            "Sample", new[] { SampleFonts.CreateRegular() }, SampleFonts.Assembly, "No.License", "No.Provenance");

        // Act / Assert: each accessor fails with InvalidOperationException, and the message names the missing resource
        var licenseException = Assert.Throws<InvalidOperationException>(() => collection.LicenseText);
        var provenanceException = Assert.Throws<InvalidOperationException>(() => collection.Provenance);
        Assert.Multiple(
            () => Assert.Contains("No.License", licenseException.Message, StringComparison.Ordinal),
            () => Assert.Contains("No.Provenance", provenanceException.Message, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that concurrent first access to the license text and the provenance returns the same complete text
    ///     on every thread.
    /// </summary>
    [Fact]
    public async Task FontCollection_LicenseText_ConcurrentAccess_ReturnsSameTextOnEveryThread()
    {
        // Arrange: a fresh collection whose text has not been read yet
        var collection = SampleFonts.CreateCollection();

        // Act
        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(() => (collection.LicenseText, collection.Provenance), TestContext.Current.CancellationToken)));

        // Assert: all threads see the same complete texts (the text, not the identity of the string, is the contract)
        Assert.All(results, result =>
        {
            Assert.StartsWith(SampleFonts.LicenseStart, result.LicenseText, StringComparison.Ordinal);
            Assert.StartsWith(SampleFonts.ProvenanceStart, result.Provenance, StringComparison.Ordinal);
            Assert.Equal(results[0].LicenseText, result.LicenseText);
            Assert.Equal(results[0].Provenance, result.Provenance);
        });
    }
}
