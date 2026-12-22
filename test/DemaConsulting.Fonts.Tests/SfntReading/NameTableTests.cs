using System.Text;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Unit tests for <see cref="NameTable"/>.
/// </summary>
public class NameTableTests
{
    /// <summary>
    ///     Builds a name table that has a single record whose string is the given raw bytes.
    /// </summary>
    /// <param name="platformId">The platform identifier of the record.</param>
    /// <param name="encodingId">The encoding identifier of the record.</param>
    /// <param name="languageId">The language identifier of the record.</param>
    /// <param name="nameId">The name identifier of the record.</param>
    /// <param name="raw">The raw string bytes.</param>
    /// <returns>The table.</returns>
    private static byte[] BuildSingleRawRecord(int platformId, int encodingId, int languageId, int nameId, byte[] raw)
    {
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // format
        SyntheticFontBuilder.WriteUInt16(buffer, 1); // count
        SyntheticFontBuilder.WriteUInt16(buffer, 6 + 12); // stringOffset
        SyntheticFontBuilder.WriteUInt16(buffer, platformId);
        SyntheticFontBuilder.WriteUInt16(buffer, encodingId);
        SyntheticFontBuilder.WriteUInt16(buffer, languageId);
        SyntheticFontBuilder.WriteUInt16(buffer, nameId);
        SyntheticFontBuilder.WriteUInt16(buffer, raw.Length);
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // offset
        buffer.AddRange(raw);
        return buffer.ToArray();
    }

    /// <summary>
    ///     Proves that a Windows record is preferred over a Macintosh record.
    /// </summary>
    [Fact]
    public void NameTable_Parse_WindowsAndMacintoshRecords_PrefersWindowsRecord()
    {
        // Arrange: a name table with both a Windows and a Macintosh record for nameID 1
        var table = SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Windows Family"),
            new SyntheticFontBuilder.NameRecord(1, 0, 0, 1, "Macintosh Family"),
        });

        // Act: parse the name table
        var name = NameTable.Parse(table, 0, table.Length);

        // Assert: the Windows Unicode record is preferred over the Macintosh record
        Assert.Equal("Windows Family", name.FamilyName);
    }

    /// <summary>
    ///     Proves that a Macintosh record is used when there is no Windows record.
    /// </summary>
    [Fact]
    public void NameTable_Parse_OnlyMacintoshRecord_ResolvesMacintoshRecord()
    {
        // Arrange: a name table with only a Macintosh record for nameID 1
        var table = SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(1, 0, 0, 1, "Macintosh Only Family"),
        });

        // Act: parse the name table
        var name = NameTable.Parse(table, 0, table.Length);

        // Assert: the Macintosh record is the fallback when no Windows record exists
        Assert.Equal("Macintosh Only Family", name.FamilyName);
    }

    /// <summary>
    ///     Proves that the typographic names are preferred over the standard names.
    /// </summary>
    [Fact]
    public void NameTable_Parse_TypographicNamesPresent_PreferredOverStandardNames()
    {
        // Arrange: a name table with both standard (1 and 2) and typographic (16 and 17) names
        var table = SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Standard Family"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, "Standard Subfamily"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 16, "Typographic Family"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 17, "Typographic Subfamily"),
        });

        // Act: parse the name table
        var name = NameTable.Parse(table, 0, table.Length);

        // Assert: the typographic names win
        Assert.Equal("Typographic Family", name.FamilyName);
        Assert.Equal("Typographic Subfamily", name.SubfamilyName);
    }

    /// <summary>
    ///     Proves that the standard names are used when there are no typographic names.
    /// </summary>
    [Fact]
    public void NameTable_Parse_TypographicNamesAbsent_FallsBackToStandardNames()
    {
        // Arrange: a name table with only the standard names
        var table = SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Standard Family"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, "Standard Subfamily"),
        });

        // Act: parse the name table
        var name = NameTable.Parse(table, 0, table.Length);

        // Assert: the standard names are resolved
        Assert.Equal("Standard Family", name.FamilyName);
        Assert.Equal("Standard Subfamily", name.SubfamilyName);
    }

    /// <summary>
    ///     Proves that the full name and the PostScript name are resolved.
    /// </summary>
    [Fact]
    public void NameTable_Parse_FullAndPostScriptNames_AreResolved()
    {
        // Arrange: a name table with the full name (4) and the PostScript name (6)
        var table = SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 4, "Some Family Bold"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 6, "SomeFamily-Bold"),
        });

        // Act: parse the name table
        var name = NameTable.Parse(table, 0, table.Length);

        // Assert: both are resolved, and the family and subfamily, which are absent, are not
        Assert.Equal("Some Family Bold", name.FullName);
        Assert.Equal("SomeFamily-Bold", name.PostScriptName);
        Assert.Null(name.FamilyName);
        Assert.Null(name.SubfamilyName);
    }

    /// <summary>
    ///     Proves that a field without a record is null.
    /// </summary>
    [Fact]
    public void NameTable_Parse_MissingRecord_ReturnsNullForThatField()
    {
        // Arrange: a name table with a family name but no PostScript name (nameID 6)
        var table = SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Some Family"),
        });

        // Act: parse the name table
        var name = NameTable.Parse(table, 0, table.Length);

        // Assert: the present field resolves, and the missing field is null
        Assert.Equal("Some Family", name.FamilyName);
        Assert.Null(name.PostScriptName);
    }

    /// <summary>
    ///     Proves that a table that is shorter than its header is treated as empty.
    /// </summary>
    [Fact]
    public void NameTable_Parse_TruncatedTable_ReturnsEmpty()
    {
        // Arrange: a table too short to contain the 6-byte header
        byte[] data = { 0, 0, 0, 1 };

        // Act: parse the truncated name table
        var name = NameTable.Parse(data, 0, data.Length);

        // Assert: the table is treated as empty, without an exception
        Assert.Same(NameTable.Empty, name);
    }

    /// <summary>
    ///     Proves that a record count that does not fit the table makes the table empty.
    /// </summary>
    [Fact]
    public void NameTable_Parse_DeclaredCountTooLargeForBounds_ReturnsEmpty()
    {
        // Arrange: a well-formed 6-byte header that declares far more records than the table can hold
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // format
        SyntheticFontBuilder.WriteUInt16(buffer, 1000); // count: absurdly large, does not fit
        SyntheticFontBuilder.WriteUInt16(buffer, 6); // stringOffset
        var data = buffer.ToArray();

        // Act: parse the malformed name table
        var name = NameTable.Parse(data, 0, data.Length);

        // Assert: the whole table is treated as absent, because the header itself is malformed
        Assert.Same(NameTable.Empty, name);
    }

    /// <summary>
    ///     Proves that a record whose string is outside the table is skipped without discarding the other records.
    /// </summary>
    [Fact]
    public void NameTable_Parse_RecordStringOutOfBounds_SkipsRecord()
    {
        // Arrange: a table with one well-formed record and one whose string would lie far outside the table
        var buffer = new List<byte>();
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // format
        SyntheticFontBuilder.WriteUInt16(buffer, 2); // count
        SyntheticFontBuilder.WriteUInt16(buffer, 6 + (2 * 12)); // stringOffset

        // Record 0: well-formed, resolves "OK"
        SyntheticFontBuilder.WriteUInt16(buffer, 3); // platformID
        SyntheticFontBuilder.WriteUInt16(buffer, 1); // encodingID
        SyntheticFontBuilder.WriteUInt16(buffer, 0x0409); // languageID
        SyntheticFontBuilder.WriteUInt16(buffer, 1); // nameID
        SyntheticFontBuilder.WriteUInt16(buffer, 4); // length ("OK" as UTF-16BE is 4 bytes)
        SyntheticFontBuilder.WriteUInt16(buffer, 0); // offset

        // Record 1: malformed, offset and length reach far beyond the table
        SyntheticFontBuilder.WriteUInt16(buffer, 3); // platformID
        SyntheticFontBuilder.WriteUInt16(buffer, 1); // encodingID
        SyntheticFontBuilder.WriteUInt16(buffer, 0x0409); // languageID
        SyntheticFontBuilder.WriteUInt16(buffer, 4); // nameID (full name)
        SyntheticFontBuilder.WriteUInt16(buffer, 0xFFFF); // length
        SyntheticFontBuilder.WriteUInt16(buffer, 0xFFFF); // offset

        buffer.AddRange(Encoding.BigEndianUnicode.GetBytes("OK"));
        var data = buffer.ToArray();

        // Act: parse the table
        var name = NameTable.Parse(data, 0, data.Length);

        // Assert: the well-formed record resolves, and the malformed one is skipped (not the whole table)
        Assert.Equal("OK", name.FamilyName);
        Assert.Null(name.FullName);
    }

    /// <summary>
    ///     Proves that the English record wins among several Windows languages.
    /// </summary>
    [Fact]
    public void NameTable_Parse_MultipleWindowsLanguages_PrefersEnUs()
    {
        // Arrange: two Windows records for the same nameID in different languages, English listed second
        var table = SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0407, 1, "German Family"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "US English Family"),
        });

        // Act: parse the name table
        var name = NameTable.Parse(table, 0, table.Length);

        // Assert: the English record is preferred over the other language
        Assert.Equal("US English Family", name.FamilyName);
    }

    /// <summary>
    ///     Proves that the first record wins when no record is in the preferred language.
    /// </summary>
    [Fact]
    public void NameTable_Parse_NoPreferredLanguage_FirstRecordWins()
    {
        // Arrange: three Windows records for the same nameID, none in English
        var table = SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0407, 1, "German Family"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x040C, 1, "French Family"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0410, 1, "Italian Family"),
        });

        // Act: parse the name table
        var name = NameTable.Parse(table, 0, table.Length);

        // Assert: the first record in table order wins
        Assert.Equal("German Family", name.FamilyName);
    }

    /// <summary>
    ///     Proves that the first English record wins when there are several.
    /// </summary>
    [Fact]
    public void NameTable_Parse_SeveralPreferredLanguageRecords_FirstOfThemWins()
    {
        // Arrange: a German record, then two English records
        var table = SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0407, 1, "German Family"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "First English"),
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Second English"),
        });

        // Act: parse the name table
        var name = NameTable.Parse(table, 0, table.Length);

        // Assert: the first record of the preferred language wins
        Assert.Equal("First English", name.FamilyName);
    }

    /// <summary>
    ///     Proves that the Macintosh English record wins among several Macintosh records.
    /// </summary>
    [Fact]
    public void NameTable_Parse_MultipleMacintoshLanguages_PrefersEnglish()
    {
        // Arrange: a French and an English Macintosh record (language 0 is English), English second
        var table = SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(1, 0, 1, 1, "French Family"),
            new SyntheticFontBuilder.NameRecord(1, 0, 0, 1, "English Family"),
        });

        // Act: parse the name table
        var name = NameTable.Parse(table, 0, table.Length);

        // Assert: the English record is preferred
        Assert.Equal("English Family", name.FamilyName);
    }

    /// <summary>
    ///     Proves that a record on an unsupported platform and encoding is ignored.
    /// </summary>
    [Fact]
    public void NameTable_Parse_UnsupportedPlatformEncoding_IgnoresRecord()
    {
        // Arrange: a record on the Unicode platform (0), which is outside the documented contract
        var table = SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(0, 3, 0, 1, "Unicode Direct Family"),
        });

        // Act: parse the name table
        var name = NameTable.Parse(table, 0, table.Length);

        // Assert: the record is ignored entirely
        Assert.Null(name.FamilyName);
    }

    /// <summary>
    ///     Proves that a Windows record with the full-repertoire encoding is decoded.
    /// </summary>
    [Fact]
    public void NameTable_Parse_WindowsUnicodeFullEncoding_IsDecoded()
    {
        // Arrange: a Windows record with encoding 10 (Unicode full repertoire)
        var table = SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(3, 10, 0x0409, 1, "Full Repertoire"),
        });

        // Act: parse the name table
        var name = NameTable.Parse(table, 0, table.Length);

        // Assert: the record is decoded like a BMP record
        Assert.Equal("Full Repertoire", name.FamilyName);
    }

    /// <summary>
    ///     Proves that the bytes above 0x7F of a Mac Roman record are decoded through the Mac Roman table.
    /// </summary>
    [Fact]
    public void NameTable_Parse_MacRomanHighBytes_AreDecodedThroughMacRomanTable()
    {
        // Arrange: a Macintosh Roman record "Caf" + 0x8E (e acute) + " " + 0xA9 (copyright) + 0xDB (euro)
        var raw = new byte[] { 0x43, 0x61, 0x66, 0x8E, 0x20, 0xA9, 0xDB };
        var table = BuildSingleRawRecord(1, 0, 0, 1, raw);

        // Act: parse the name table
        var name = NameTable.Parse(table, 0, table.Length);

        // Assert: ASCII bytes map directly and the high bytes through the Mac Roman table
        Assert.Equal("Caf\u00E9 \u00A9\u20AC", name.FamilyName);
    }

    /// <summary>
    ///     Proves that a table is read at its offset inside a larger buffer.
    /// </summary>
    [Fact]
    public void NameTable_Parse_TableAtNonZeroOffset_ResolvesNames()
    {
        // Arrange: a name table preceded and followed by unrelated bytes, as it is inside a font file
        var table = SyntheticFontBuilder.Name(new[]
        {
            new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Embedded Family"),
        });
        var data = new byte[17].Concat(table).Concat(new byte[9]).ToArray();

        // Act: parse the table at its offset
        var name = NameTable.Parse(data, 17, table.Length);

        // Assert: the names are read relative to the table, not to the start of the data
        Assert.Equal("Embedded Family", name.FamilyName);
    }

    /// <summary>
    ///     Proves that many records for one identifier are resolved by the same rules as a few.
    /// </summary>
    [Fact]
    public void NameTable_Parse_ManyRecordsForOneIdentifier_ResolvesFirstAndPreferred()
    {
        // Arrange: 2000 German records for nameID 1, then one English record at the end
        var records = new List<SyntheticFontBuilder.NameRecord>();
        for (var index = 0; index < 2000; index++)
        {
            records.Add(new SyntheticFontBuilder.NameRecord(3, 1, 0x0407, 1, "Family " + index));
        }

        records.Add(new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, "Late English"));
        var table = SyntheticFontBuilder.Name(records);

        // Act: parse the name table
        var name = NameTable.Parse(table, 0, table.Length);

        // Assert: the preferred language wins even though it is the last record
        Assert.Equal("Late English", name.FamilyName);
    }

    /// <summary>
    ///     Proves that a null data argument is rejected.
    /// </summary>
    [Fact]
    public void NameTable_Parse_NullData_ThrowsArgumentNullException()
    {
        // Arrange/Act/Assert: a null array is a programming error
        Assert.Throws<ArgumentNullException>(() => NameTable.Parse(null!, 0, 0));
    }

    /// <summary>
    ///     Proves that a table range outside the data is rejected as a programming error.
    /// </summary>
    [Fact]
    public void NameTable_Parse_RangeOutsideData_ThrowsArgumentOutOfRangeException()
    {
        // Arrange: ten bytes of data
        var data = new byte[10];

        // Act/Assert: negative and too-long ranges are reported, never read
        Assert.Throws<ArgumentOutOfRangeException>(() => NameTable.Parse(data, -1, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => NameTable.Parse(data, 0, 11));
        Assert.Throws<ArgumentOutOfRangeException>(() => NameTable.Parse(data, 8, int.MaxValue));
    }

    /// <summary>
    ///     Proves that the empty table has no names.
    /// </summary>
    [Fact]
    public void NameTable_Empty_AllFieldsNull()
    {
        // Arrange/Act: use the empty name table
        // Assert: every field is null
        Assert.Null(NameTable.Empty.FamilyName);
        Assert.Null(NameTable.Empty.SubfamilyName);
        Assert.Null(NameTable.Empty.FullName);
        Assert.Null(NameTable.Empty.PostScriptName);
    }
}
