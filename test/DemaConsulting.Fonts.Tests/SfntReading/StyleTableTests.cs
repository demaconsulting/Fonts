using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for <see cref="StyleTable"/>.
/// </summary>
public class StyleTableTests
{
    /// <summary>
    ///     Parses a style table backed only by the given <c>OS/2</c> bytes at offset 0, with no macStyle bits and no
    ///     <c>post</c> table.
    /// </summary>
    /// <param name="os2">The <c>OS/2</c> table.</param>
    /// <returns>The style.</returns>
    private static StyleTable ParseOs2Only(byte[] os2) =>
        StyleTable.Parse(os2, macStyle: 0, os2: (0, os2.Length), post: null);

    /// <summary>
    ///     Proves that the fsSelection BOLD bit makes the face bold.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_Os2FsSelectionBoldBit_IsBoldTrue()
    {
        // Arrange: an OS/2 table with only the BOLD fsSelection bit set
        var os2 = SyntheticFontBuilder.Os2(usWeightClass: 400, fsSelection: 0x20);

        // Act: parse the style table
        var style = ParseOs2Only(os2);

        // Assert: bold is true and italic is unaffected
        Assert.True(style.IsBold);
        Assert.False(style.IsItalic);
    }

    /// <summary>
    ///     Proves that a heavy weight class makes the face bold.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_Os2WeightClassHigh_IsBoldTrue()
    {
        // Arrange: an OS/2 table with a heavy usWeightClass (700) and no fsSelection bits
        var os2 = SyntheticFontBuilder.Os2(usWeightClass: 700, fsSelection: 0);

        // Act: parse the style table
        var style = ParseOs2Only(os2);

        // Assert: bold is true purely from the weight class threshold
        Assert.True(style.IsBold);
    }

    /// <summary>
    ///     Proves that a regular weight class does not make the face bold.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_Os2WeightClassBelowThreshold_IsBoldFalse()
    {
        // Arrange: an OS/2 table with a regular usWeightClass (400) and no fsSelection bits
        var os2 = SyntheticFontBuilder.Os2(usWeightClass: 400, fsSelection: 0);

        // Act: parse the style table
        var style = ParseOs2Only(os2);

        // Assert: bold is false
        Assert.False(style.IsBold);
    }

    /// <summary>
    ///     Proves that the weight class threshold for bold is 600.
    /// </summary>
    /// <param name="weightClass">The weight class.</param>
    /// <param name="expectedBold">Whether the face is expected to be bold.</param>
    [Theory]
    [InlineData(599, false)]
    [InlineData(600, true)]
    public void StyleTable_Parse_Os2WeightClassAtThreshold_IsBoldFromSixHundred(int weightClass, bool expectedBold)
    {
        // Arrange: an OS/2 table with the weight class on either side of the threshold
        var os2 = SyntheticFontBuilder.Os2(weightClass, fsSelection: 0);

        // Act: parse the style table
        var style = ParseOs2Only(os2);

        // Assert: the face is bold from 600 on
        Assert.Equal(expectedBold, style.IsBold);
    }

    /// <summary>
    ///     Proves that the fsSelection ITALIC bit makes the face italic.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_Os2FsSelectionItalicBit_IsItalicTrue()
    {
        // Arrange: an OS/2 table with only the ITALIC fsSelection bit set
        var os2 = SyntheticFontBuilder.Os2(usWeightClass: 400, fsSelection: 0x1);

        // Act: parse the style table
        var style = ParseOs2Only(os2);

        // Assert: italic is true and bold is unaffected
        Assert.True(style.IsItalic);
        Assert.False(style.IsBold);
    }

    /// <summary>
    ///     Proves that a non-zero italic angle makes the face italic.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_PostItalicAngleNonZero_IsItalicTrue()
    {
        // Arrange: a post table with a non-zero italicAngle and no OS/2 table at all
        var post = SyntheticFontBuilder.Post(isFixedPitch: 0, italicAngle: -12.0);

        // Act: parse the style table (no OS/2, only post)
        var style = StyleTable.Parse(post, macStyle: 0, os2: null, post: (0, post.Length));

        // Assert: italic is true purely from the italic angle
        Assert.True(style.IsItalic);
    }

    /// <summary>
    ///     Proves that the head macStyle bits are used when there is no OS/2 table.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_Os2Absent_FallsBackToMacStyleBits()
    {
        // Arrange: no OS/2 or post table, only head.macStyle bits
        const int macStyle = 0x1 | 0x2; // Bold | Italic

        // Act: parse the style table
        var style = StyleTable.Parse(Array.Empty<byte>(), macStyle, os2: null, post: null);

        // Assert: bold and italic are both true, derived purely from macStyle
        Assert.True(style.IsBold);
        Assert.True(style.IsItalic);
    }

    /// <summary>
    ///     Proves that macStyle contributes even when an OS/2 table exists.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_MacStyleAlwaysContributes_EvenWhenOs2Present()
    {
        // Arrange: an OS/2 table that says neither bold nor italic, and a macStyle Bold bit
        var os2 = SyntheticFontBuilder.Os2(usWeightClass: 400, fsSelection: 0);

        // Act: parse the style table with OS/2 present and the macStyle Bold bit set
        var style = StyleTable.Parse(os2, macStyle: 0x1, os2: (0, os2.Length), post: null);

        // Assert: bold is true, because macStyle contributes although OS/2 is present
        Assert.True(style.IsBold);
    }

    /// <summary>
    ///     Proves that a non-zero isFixedPitch makes the face fixed pitch.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_PostIsFixedPitchNonZero_IsFixedPitchTrue()
    {
        // Arrange: a post table with isFixedPitch set
        var post = SyntheticFontBuilder.Post(isFixedPitch: 1);

        // Act: parse the style table
        var style = StyleTable.Parse(post, macStyle: 0, os2: null, post: (0, post.Length));

        // Assert: fixed pitch is true
        Assert.True(style.IsFixedPitch);
    }

    /// <summary>
    ///     Proves that a font without a post table is not fixed pitch.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_PostAbsent_IsFixedPitchFalse()
    {
        // Arrange/Act: parse the style table with no post table at all
        var style = StyleTable.Parse(Array.Empty<byte>(), macStyle: 0, os2: null, post: null);

        // Assert: fixed pitch is false
        Assert.False(style.IsFixedPitch);
    }

    /// <summary>
    ///     Proves that an OS/2 table too short for fsSelection does not contribute fsSelection bits.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_Os2TooShortForFsSelection_IgnoresFsSelectionFields()
    {
        // Arrange: an OS/2 table cut to 6 bytes: long enough for usWeightClass, too short for fsSelection
        var os2 = SyntheticFontBuilder.Os2(usWeightClass: 400, fsSelection: 0x21).Take(6).ToArray();

        // Act: parse the style table
        var style = StyleTable.Parse(os2, macStyle: 0, os2: (0, os2.Length), post: null);

        // Assert: the bits are never read, although a full table with this fsSelection would set both
        Assert.False(style.IsBold);
        Assert.False(style.IsItalic);
    }

    /// <summary>
    ///     Proves that an OS/2 table too short for usWeightClass does not contribute a weight.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_Os2TooShortForWeightClass_IgnoresWeightClassField()
    {
        // Arrange: an OS/2 table cut to 4 bytes: too short even for usWeightClass
        var os2 = SyntheticFontBuilder.Os2(usWeightClass: 900, fsSelection: 0).Take(4).ToArray();

        // Act: parse the style table
        var style = StyleTable.Parse(os2, macStyle: 0, os2: (0, os2.Length), post: null);

        // Assert: the weight class is never read, so the face is regular
        Assert.False(style.IsBold);
        Assert.Equal(400, style.WeightClass);
    }

    /// <summary>
    ///     Proves that a post table too short for isFixedPitch does not make the face fixed pitch.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_PostTooShortForIsFixedPitch_IsFixedPitchFalse()
    {
        // Arrange: a post table cut before isFixedPitch (offset 12, needs 16 bytes)
        var post = SyntheticFontBuilder.Post(isFixedPitch: 1).Take(10).ToArray();

        // Act: parse the style table
        var style = StyleTable.Parse(post, macStyle: 0, os2: null, post: (0, post.Length));

        // Assert: the field is never read
        Assert.False(style.IsFixedPitch);
    }

    /// <summary>
    ///     Proves that the OS/2 weight class is reported when it is valid.
    /// </summary>
    /// <param name="weightClass">The weight class in the table.</param>
    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    [InlineData(400)]
    [InlineData(700)]
    [InlineData(900)]
    [InlineData(1000)]
    public void StyleTable_Parse_Os2WeightClassValid_IsReported(int weightClass)
    {
        // Arrange: an OS/2 table with a valid usWeightClass
        var os2 = SyntheticFontBuilder.Os2(weightClass, fsSelection: 0);

        // Act: parse the style table
        var style = ParseOs2Only(os2);

        // Assert: the weight class is the declared one
        Assert.Equal(weightClass, style.WeightClass);
    }

    /// <summary>
    ///     Proves that an invalid weight class is replaced by the conventional weight of the style.
    /// </summary>
    /// <param name="weightClass">The invalid weight class in the table.</param>
    /// <param name="fsSelection">The selection bits of the table.</param>
    /// <param name="expected">The expected weight class.</param>
    [Theory]
    [InlineData(0, 0, 400)]
    [InlineData(1001, 0, 700)]
    [InlineData(65535, 0, 700)]
    [InlineData(0, 0x20, 700)]
    public void StyleTable_Parse_Os2WeightClassInvalid_FallsBackToConventionalWeight(int weightClass, int fsSelection, int expected)
    {
        // Arrange: an OS/2 table whose weight class is outside 1 to 1000 (a value of 600 or more still marks a bold face)
        var os2 = SyntheticFontBuilder.Os2(weightClass, fsSelection);

        // Act: parse the style table
        var style = ParseOs2Only(os2);

        // Assert: 400 for a regular face and 700 for a bold one (the bold bit, or a value of 600 or more)
        Assert.Equal(expected, style.WeightClass);
    }

    /// <summary>
    ///     Proves that a font without OS/2 gets the conventional weight of its macStyle.
    /// </summary>
    /// <param name="macStyle">The macStyle bits.</param>
    /// <param name="expected">The expected weight class.</param>
    [Theory]
    [InlineData(0, 400)]
    [InlineData(2, 400)]
    [InlineData(1, 700)]
    [InlineData(3, 700)]
    public void StyleTable_Parse_Os2Absent_WeightClassFollowsMacStyle(int macStyle, int expected)
    {
        // Arrange/Act: parse the style table with no OS/2 table
        var style = StyleTable.Parse(Array.Empty<byte>(), macStyle, os2: null, post: null);

        // Assert: bold faces are 700 and the others 400
        Assert.Equal(expected, style.WeightClass);
    }

    /// <summary>
    ///     Proves that fsType is read from the OS/2 table.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_Os2FsType_IsReported()
    {
        // Arrange: an OS/2 table with fsType 0x0104 (preview and print, no subsetting)
        var os2 = SyntheticFontBuilder.Os2(400, 0, fsType: 0x0104);

        // Act: parse the style table
        var style = ParseOs2Only(os2);

        // Assert: the raw bits are reported and the font is embeddable
        Assert.Equal(0x0104, style.FsType);
        Assert.True(style.IsEmbeddable);
    }

    /// <summary>
    ///     Proves that a font without usable OS/2 declares no restriction.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_Os2Absent_FsTypeZeroAndEmbeddable()
    {
        // Arrange/Act: parse the style table with no OS/2 table, and with one too short for fsType
        var absent = StyleTable.Parse(Array.Empty<byte>(), macStyle: 0, os2: null, post: null);
        var shortOs2 = SyntheticFontBuilder.Os2(400, 0, fsType: 0x0002).Take(9).ToArray();
        var tooShort = StyleTable.Parse(shortOs2, macStyle: 0, os2: (0, shortOs2.Length), post: null);

        // Assert: no restriction is declared in either case
        Assert.Equal(0, absent.FsType);
        Assert.True(absent.IsEmbeddable);
        Assert.Equal(0, tooShort.FsType);
        Assert.True(tooShort.IsEmbeddable);
    }

    /// <summary>
    ///     Proves which fsType values permit embedding: of the usage permissions (bits 1 to 3) the least restrictive one
    ///     that is set applies, so restricted license (bit 1) forbids embedding only without preview and print (bit 2) and
    ///     editable (bit 3); bitmap-only (bit 9) always forbids it; the reserved bits and no subsetting (bit 8) do not
    ///     change the result.
    /// </summary>
    /// <param name="fsType">The fsType bits.</param>
    /// <param name="expected">Whether embedding is permitted.</param>
    [Theory]
    [InlineData(0x0000, true)]
    [InlineData(0x0001, true)]
    [InlineData(0x0002, false)]
    [InlineData(0x0003, false)]
    [InlineData(0x0004, true)]
    [InlineData(0x0006, true)]
    [InlineData(0x0008, true)]
    [InlineData(0x000A, true)]
    [InlineData(0x000C, true)]
    [InlineData(0x000E, true)]
    [InlineData(0x0010, true)]
    [InlineData(0x0100, true)]
    [InlineData(0x0102, false)]
    [InlineData(0x0106, true)]
    [InlineData(0x010E, true)]
    [InlineData(0xFC00, true)]
    [InlineData(0x0200, false)]
    [InlineData(0x0202, false)]
    [InlineData(0x0204, false)]
    [InlineData(0x0208, false)]
    [InlineData(0x020E, false)]
    [InlineData(0x030C, false)]
    [InlineData(0xFFFF, false)]
    public void StyleTable_AllowsEmbedding_FsTypeBits_LeastRestrictiveUsagePermissionApplies(int fsType, bool expected)
    {
        // Arrange/Act: apply the embedding rule
        var result = StyleTable.AllowsEmbedding(fsType);

        // Assert: restricted license alone and bitmap-only forbid embedding, everything else permits it
        Assert.Equal(expected, result);
    }

    /// <summary>
    ///     Proves how the IBM family class decides the serif class.
    /// </summary>
    /// <param name="familyClass">The sFamilyClass value (class in the high byte).</param>
    /// <param name="expected">The expected serif class; null means unknown.</param>
    [Theory]
    [InlineData(0x0100, true)]
    [InlineData(0x0205, true)]
    [InlineData(0x0300, true)]
    [InlineData(0x0400, true)]
    [InlineData(0x0501, true)]
    [InlineData(0x0700, true)]
    [InlineData(0x0805, false)]
    [InlineData(0x0800, false)]
    [InlineData(0x0000, null)]
    [InlineData(0x0600, null)]
    [InlineData(0x0900, null)]
    [InlineData(0x0A00, null)]
    [InlineData(0x0C00, null)]
    public void StyleTable_Parse_Os2FamilyClass_DecidesSerifClass(int familyClass, bool? expected)
    {
        // Arrange: an OS/2 table with the family class and no PANOSE data
        var os2 = SyntheticFontBuilder.Os2(400, 0, sFamilyClass: familyClass);

        // Act: parse the style table
        var style = ParseOs2Only(os2);

        // Assert: classes 1 to 5 and 7 are serif, 8 is sans serif, and the others say nothing
        Assert.Equal(expected, style.IsSerif);
    }

    /// <summary>
    ///     Proves that PANOSE decides the serif class when the family class does not.
    /// </summary>
    /// <param name="familyType">The PANOSE family type.</param>
    /// <param name="serifStyle">The PANOSE serif style.</param>
    /// <param name="expected">The expected serif class; null means unknown.</param>
    [Theory]
    [InlineData(2, 2, true)]
    [InlineData(2, 10, true)]
    [InlineData(2, 11, false)]
    [InlineData(2, 15, false)]
    [InlineData(2, 0, null)]
    [InlineData(2, 1, null)]
    [InlineData(2, 16, null)]
    [InlineData(3, 2, null)]
    [InlineData(0, 11, null)]
    public void StyleTable_Parse_PanoseWithoutFamilyClass_DecidesSerifClass(int familyType, int serifStyle, bool? expected)
    {
        // Arrange: an OS/2 table without a family class and with a PANOSE classification
        var os2 = SyntheticFontBuilder.Os2(400, 0, sFamilyClass: 0, panose: new byte[] { (byte)familyType, (byte)serifStyle });

        // Act: parse the style table
        var style = ParseOs2Only(os2);

        // Assert: only Latin text (family type 2) is interpreted: styles 2 to 10 serif, 11 to 15 sans serif
        Assert.Equal(expected, style.IsSerif);
    }

    /// <summary>
    ///     Proves that a decisive family class wins over a contradicting PANOSE value.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_FamilyClassAndPanoseDisagree_FamilyClassWins()
    {
        // Arrange: family class 8 (sans serif) and PANOSE that says serif
        var os2 = SyntheticFontBuilder.Os2(400, 0, sFamilyClass: 0x0800, panose: new byte[] { 2, 4 });

        // Act: parse the style table
        var style = ParseOs2Only(os2);

        // Assert: the family class decides
        Assert.False(style.IsSerif);
    }

    /// <summary>
    ///     Proves that a class that says nothing about serifs falls through to PANOSE.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_ScriptFamilyClassWithPanose_FallsThroughToPanose()
    {
        // Arrange: family class 10 (scripts) and PANOSE that says sans serif
        var os2 = SyntheticFontBuilder.Os2(400, 0, sFamilyClass: 0x0A00, panose: new byte[] { 2, 11 });

        // Act: parse the style table
        var style = ParseOs2Only(os2);

        // Assert: PANOSE decides
        Assert.False(style.IsSerif);
    }

    /// <summary>
    ///     Proves that the serif class is unknown without OS/2 or with a table too short for it.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_Os2AbsentOrTooShortForSerifClass_IsSerifNull()
    {
        // Arrange: no OS/2 table, and a table cut before sFamilyClass (30 bytes) and before PANOSE (33 bytes)
        var full = SyntheticFontBuilder.Os2(400, 0, sFamilyClass: 0x0100, panose: new byte[] { 2, 4 });
        var cutBeforeFamilyClass = full.Take(31).ToArray();
        var cutInsidePanose = SyntheticFontBuilder.Os2(400, 0, sFamilyClass: 0, panose: new byte[] { 2, 4 }).Take(33).ToArray();

        // Act: parse the style tables
        var absent = StyleTable.Parse(Array.Empty<byte>(), macStyle: 0, os2: null, post: null);
        var noFamilyClass = StyleTable.Parse(cutBeforeFamilyClass, 0, (0, cutBeforeFamilyClass.Length), null);
        var noSerifStyle = StyleTable.Parse(cutInsidePanose, 0, (0, cutInsidePanose.Length), null);

        // Assert: nothing is said about serifs
        Assert.Null(absent.IsSerif);
        Assert.Null(noFamilyClass.IsSerif);
        Assert.Null(noSerifStyle.IsSerif);
    }

    /// <summary>
    ///     Proves that tables are read at their offsets inside a larger buffer.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_TablesAtNonZeroOffsets_AreReadRelativeToTheirOffset()
    {
        // Arrange: OS/2 and post tables packed after unrelated bytes, as they are inside a font file
        var os2 = SyntheticFontBuilder.Os2(700, 0x1, fsType: 0x0004, sFamilyClass: 0x0800);
        var post = SyntheticFontBuilder.Post(isFixedPitch: 1);
        var data = new byte[5].Concat(os2).Concat(new byte[3]).Concat(post).ToArray();

        // Act: parse the style table with the two ranges
        var style = StyleTable.Parse(data, 0, (5, os2.Length), (5 + os2.Length + 3, post.Length));

        // Assert: every field comes from the right table
        Assert.True(style.IsBold);
        Assert.True(style.IsItalic);
        Assert.True(style.IsFixedPitch);
        Assert.Equal(700, style.WeightClass);
        Assert.Equal(0x0004, style.FsType);
        Assert.False(style.IsSerif);
    }

    /// <summary>
    ///     Proves that a null data argument is rejected.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_NullData_ThrowsArgumentNullException()
    {
        // Arrange/Act/Assert: a null array is a programming error
        Assert.Throws<ArgumentNullException>(() => StyleTable.Parse(null!, 0, null, null));
    }

    /// <summary>
    ///     Proves that a range outside the data is rejected as a programming error.
    /// </summary>
    [Fact]
    public void StyleTable_Parse_RangeOutsideData_ThrowsArgumentOutOfRangeException()
    {
        // Arrange: ten bytes of data
        var data = new byte[10];

        // Act/Assert: an OS/2 or a post range that is not inside the data is reported, never read
        Assert.Throws<ArgumentOutOfRangeException>(() => StyleTable.Parse(data, 0, (4, 7), null));
        Assert.Throws<ArgumentOutOfRangeException>(() => StyleTable.Parse(data, 0, null, (-1, 2)));
    }
}
