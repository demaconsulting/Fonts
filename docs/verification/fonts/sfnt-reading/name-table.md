### NameTable Unit Verification Design

This document describes the unit-level verification strategy for the `NameTable` class.

#### Verification Approach

`NameTable` is verified by unit tests that call `Parse` directly. It has no dependencies beyond `SfntContainer` and the
.NET base class library, so nothing is mocked. The name tables are built in memory by the shared test support
(`SyntheticFontBuilder.Name`), and the cases that the builder cannot express (a record whose string is outside the
table, an impossible record count, Mac Roman bytes above `0x7F`) are written byte by byte in the tests. The class is
`internal`; the tests reach it through the internal visibility of the library to the test assembly.

Unit tests reside in `NameTableTests.cs` within the `DemaConsulting.Fonts.Tests` project, in the folder `SfntReading/`.

#### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on .NET Framework 4.8.1 (Windows) and
  .NET 10 and 11
- **Mocking**: None required
- **Isolation**: Each test builds its own table; no shared state between tests

#### Acceptance Criteria

A unit test run passes when all scenarios below pass without an unexpected exception. A damaged table must never throw;
only the documented argument errors do.

#### Test Scenarios

##### Fonts-NameTable-Resolve: Names Are Resolved

**Tests**: `NameTable_Parse_TypographicNamesPresent_PreferredOverStandardNames`,
`NameTable_Parse_TypographicNamesAbsent_FallsBackToStandardNames`, `NameTable_Parse_FullAndPostScriptNames_AreResolved`,
`NameTable_Parse_MissingRecord_ReturnsNullForThatField`, `NameTable_Empty_AllFieldsNull`

Tables with standard names only, typographic names only, both, the full and PostScript names, and a missing record; the
shared empty table has four null names.

##### Fonts-NameTable-Preference: Record Choice

**Tests**: `NameTable_Parse_WindowsAndMacintoshRecords_PrefersWindowsRecord`,
`NameTable_Parse_OnlyMacintoshRecord_ResolvesMacintoshRecord`, `NameTable_Parse_MultipleWindowsLanguages_PrefersEnUs`,
`NameTable_Parse_NoPreferredLanguage_FirstRecordWins`,
`NameTable_Parse_SeveralPreferredLanguageRecords_FirstOfThemWins`,
`NameTable_Parse_MultipleMacintoshLanguages_PrefersEnglish`,
`NameTable_Parse_ManyRecordsForOneIdentifier_ResolvesFirstAndPreferred`

A Windows record beats a Macintosh record; a Macintosh record is the fallback; among Windows records English wins also
when it comes second or last (after 2000 other records), among Macintosh records English (language 0) wins, with no
English record the first record wins, and among several English records the first wins.

##### Fonts-NameTable-Decoding: Encodings And Offsets

**Tests**: `NameTable_Parse_WindowsUnicodeFullEncoding_IsDecoded`,
`NameTable_Parse_MacRomanHighBytes_AreDecodedThroughMacRomanTable`,
`NameTable_Parse_UnsupportedPlatformEncoding_IgnoresRecord`, `NameTable_Parse_TableAtNonZeroOffset_ResolvesNames`

Encoding 10 decodes like the BMP encoding; the Mac Roman bytes `0x8E`, `0xA9`, and `0xDB` decode to an e with acute
accent, the copyright sign, and the euro sign; a record on the Unicode platform is ignored; a table 17 bytes into a
buffer is read relative to its own start.

##### Fonts-NameTable-Tolerance: Damaged Tables

**Tests**: `NameTable_Parse_TruncatedTable_ReturnsEmpty`, `NameTable_Parse_DeclaredCountTooLargeForBounds_ReturnsEmpty`,
`NameTable_Parse_RecordStringOutOfBounds_SkipsRecord`, `NameTable_Parse_NullData_ThrowsArgumentNullException`,
`NameTable_Parse_RangeOutsideData_ThrowsArgumentOutOfRangeException`

A table of 4 bytes and a table that declares 1000 records in 6 bytes give the empty table; of two records, the one whose
string is outside the table is skipped and the other resolves; a null array, a negative offset, a too-long length, and a
length of `int.MaxValue` are rejected.

##### Intentional Differences From The Source

The tests of the source are ported with the same scenarios. New tests cover the full and PostScript names, the
no-preferred-language and several-preferred-language rules, the Macintosh language, the full-repertoire encoding, the
Mac Roman high bytes, a table at a non-zero offset, many records for one identifier (the streaming resolution), and the
two argument errors. The synthetic tables come from the shared `SyntheticFontBuilder`.
