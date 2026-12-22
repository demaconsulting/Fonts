using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Tests that <see cref="CmapTable"/> applies the Windows Symbol interpretation (a plain 8-bit code resolves through
///     U+F000) by the encoding record that is selected, and not by the bytes of the subtable: one subtable can be
///     referenced by several encoding records.
/// </summary>
public class CmapTableSymbolRecordTests
{
    /// <summary>
    ///     Builds a <c>cmap</c> table whose encoding records all point at the same, single subtable.
    /// </summary>
    /// <param name="subtable">The bytes of the subtable.</param>
    /// <param name="records">The platform and encoding identifier of each record, in record order.</param>
    /// <returns>The table.</returns>
    private static byte[] CmapWithSharedSubtable(byte[] subtable, params (int Platform, int Encoding)[] records)
    {
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // version
        SyntheticFontBuilder.WriteUInt16(buffer, records.Length);
        var offset = 4 + (records.Length * 8);
        foreach (var (platform, encoding) in records)
        {
            SyntheticFontBuilder.WriteUInt16(buffer, platform);
            SyntheticFontBuilder.WriteUInt16(buffer, encoding);
            SyntheticFontBuilder.WriteUInt32(buffer, (uint)offset);
        }

        buffer.AddRange(subtable);
        return buffer.ToArray();
    }

    /// <summary>
    ///     Builds the bytes of a format 4 subtable that maps the Private Use Area code U+F041 to glyph 9 and U+0041 to
    ///     nothing, so that a plain <c>A</c> resolves only through the symbol interpretation.
    /// </summary>
    /// <param name="platform">The platform identifier that the helper puts in its own header (not used here).</param>
    /// <param name="encoding">The encoding identifier that the helper puts in its own header (not used here).</param>
    /// <returns>The subtable, without a <c>cmap</c> header.</returns>
    private static byte[] PrivateUseSubtable(int platform, int encoding) =>
        SyntheticFontBuilder.CmapFormat4(platform, encoding, new[] { (0xF041, 9) }).Skip(12).ToArray();

    /// <summary>
    ///     Proves that a subtable that a Unicode record and a Windows Symbol record both reference is a Unicode map when
    ///     the Unicode record is selected: the plain code does not resolve through U+F000.
    /// </summary>
    /// <param name="unicodeFirst">Whether the Unicode record comes before the symbol record in the table.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CmapTable_SharedSubtable_UnicodeRecordSelected_IsNotInterpretedAsSymbol(bool unicodeFirst)
    {
        // Arrange: one subtable with a glyph at U+F041 only, referenced by a (3,1) record and a (3,0) record
        var subtable = PrivateUseSubtable(3, 1);
        var table = unicodeFirst
            ? CmapWithSharedSubtable(subtable, (3, 1), (3, 0))
            : CmapWithSharedSubtable(subtable, (3, 0), (3, 1));

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the Unicode record wins, so only the private use code resolves and a plain A does not
        Assert.Equal(9, cmap.GetGlyphIndex(0xF041));
        Assert.Equal(0, cmap.GetGlyphIndex(0x41));
        Assert.False(cmap.Covers(0x41));
    }

    /// <summary>
    ///     Proves that the same subtable is read as a symbol map when only the Windows Symbol record references it.
    /// </summary>
    [Fact]
    public void CmapTable_SharedSubtable_OnlySymbolRecord_IsInterpretedAsSymbol()
    {
        // Arrange: the same subtable, referenced by a (3,0) record only
        var table = CmapWithSharedSubtable(PrivateUseSubtable(3, 0), (3, 0));

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the plain code resolves through U+F000
        Assert.Equal(9, cmap.GetGlyphIndex(0x41));
        Assert.Equal(9, cmap.GetGlyphIndex(0xF041));
    }

    /// <summary>
    ///     Proves that the Windows Symbol interpretation applies when the symbol record is the one that is selected,
    ///     because the Unicode record's own subtable cannot be used.
    /// </summary>
    [Fact]
    public void CmapTable_UnusableUnicodeRecord_SymbolRecordSelected_IsInterpretedAsSymbol()
    {
        // Arrange: a (3,1) record whose subtable has an unusable declared length, and a (3,0) record with a good one
        var broken = PrivateUseSubtable(3, 1);
        broken[2] = 0xFF; // the declared length now reaches far beyond the table
        broken[3] = 0xFF;
        var good = PrivateUseSubtable(3, 0);
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // version
        SyntheticFontBuilder.WriteUInt16(buffer, 2); // numTables
        SyntheticFontBuilder.WriteUInt16(buffer, 3);
        SyntheticFontBuilder.WriteUInt16(buffer, 1);
        SyntheticFontBuilder.WriteUInt32(buffer, 20); // the broken subtable follows the two records
        SyntheticFontBuilder.WriteUInt16(buffer, 3);
        SyntheticFontBuilder.WriteUInt16(buffer, 0);
        SyntheticFontBuilder.WriteUInt32(buffer, (uint)(20 + broken.Length));
        buffer.AddRange(broken);
        buffer.AddRange(good);
        var table = buffer.ToArray();

        // Act: parse the cmap table
        var cmap = CmapTable.Parse(table, 0, table.Length);

        // Assert: the symbol record is the one that is selected, so the plain code resolves through U+F000
        Assert.Equal(9, cmap.GetGlyphIndex(0x41));
    }
}
