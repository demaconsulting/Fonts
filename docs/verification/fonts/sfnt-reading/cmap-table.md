### CmapTable Unit Verification Design

This document describes the unit-level verification strategy for the `CmapTable` class.

#### Verification Approach

`CmapTable` is verified by unit tests that call `Parse`, `GetGlyphIndex`, `Covers`, and the two internal arithmetic
helpers directly. It has no dependencies beyond `SfntContainer` and the .NET base class library, so nothing is mocked.
The `cmap` tables are built in memory by the shared test support (`SyntheticFontBuilder.CmapFormat4` and `CmapFormat12`)
when the table is well formed, and by test-local helpers that write the raw arrays of a subtable when a test has to
break exactly one rule of the format (a declared length that is too short, an odd segment count, segments out of order,
a missing terminator, an `idRangeOffset` that points backward). The overflow guards are tested on the pure-arithmetic
helpers with plain positions, so that no multi-gigabyte array is needed. The class is `internal`; the tests reach it
through the internal visibility of the library to the test assembly.

Unit tests reside in `CmapTableTests.cs` within the `DemaConsulting.Fonts.Tests` project, in the folder `SfntReading/`.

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

##### Fonts-CmapTable-Lookup: Mapping

**Tests**: `CmapTable_Format4_BmpLookup_ReturnsMappedGlyphIndex`, `CmapTable_Format4_UnmappedCodepoint_ReturnsZero`,
`CmapTable_Format4_IdRangeOffsetIntoGlyphIdArray_ReturnsArrayGlyphPlusDelta`,
`CmapTable_Format12_SupplementaryPlaneLookup_ReturnsMappedGlyphIndex`,
`CmapTable_Format12_GroupRange_ReturnsOffsetGlyphIndex`, `CmapTable_Format4_ManySegments_LookupAgreesWithReferenceMap`,
`CmapTable_Parse_TableAtNonZeroOffset_ResolvesGlyphs`, `CmapTable_Empty_GetGlyphIndexReturnsZero`

BMP and supplementary lookups, the group offset and its end, the indirect glyph id array with an `idDelta` (and a zero
entry that stays 0), 700 single-code segments compared with a reference map for every BMP code point (so that the binary
search equals the linear scan), a table at a non-zero offset, and the empty table.

##### Fonts-CmapTable-Selection: Subtable Choice

**Tests**: `CmapTable_Platform3Encoding10Format12_HighestPriority_ReturnsMappedGlyphIndex`,
`CmapTable_SeveralSubtables_SelectsByPriority`, `CmapTable_EqualPriority_FirstRecordInTableOrderWins`,
`CmapTable_NoSupportedSubtable_GetGlyphIndexReturnsZero`,
`CmapTable_UnrecognizedSubtableFormat_GetGlyphIndexReturnsZero`,
`CmapTable_SymbolSubtable_PlainEightBitCodeResolvesViaPrivateUseArea`,
`CmapTable_SymbolSubtable_OutOfRangeCodesNotRemappedAndDirectHitWins`,
`CmapTable_SymbolAndUnicodeSubtables_PrefersUnicodeSubtable`,
`CmapTable_SharedSubtable_UnicodeRecordSelected_IsNotInterpretedAsSymbol`,
`CmapTable_SharedSubtable_OnlySymbolRecord_IsInterpretedAsSymbol`,
`CmapTable_UnusableUnicodeRecord_SymbolRecordSelected_IsInterpretedAsSymbol`

Four records in reverse priority order give (3,10), then (0,4) when it is removed; two subtables of equal priority give
the first; a (1,0) record and a format 6 subtable are ignored; a symbol subtable resolves the plain code through U+F000
but not codes below U+0020 or above U+00FF, a direct hit wins, and a Unicode subtable beats a symbol subtable. One
subtable with a glyph at U+F041 only, referenced by a (3,1) record and a (3,0) record in either order, is a Unicode map
(a plain `A` stays unmapped); the same subtable under a (3,0) record alone, and under a (3,0) record that wins because
the (3,1) record's subtable is unusable, resolves a plain `A` through U+F000.

##### Fonts-CmapTable-Coverage: Coverage

**Tests**: `CmapTable_Covers_MappedAndUnmappedCodepoints_ReportsCoverage`,
`CmapTable_Covers_NotAUnicodeScalarValue_ReturnsFalse`,
`CmapTable_Covers_SymbolSubtableAndEmptyTable_FollowGlyphLookup`,
`CmapTable_Covers_CodepointMappedToNotdef_ReturnsFalse`

Mapped and unmapped code points in both formats; `-1`, `int.MinValue`, `0xD800`, `0xDFFF`, `0x110000`, and
`int.MaxValue` are not covered even when a group spans all of Unicode; the symbol fallback counts as coverage; an
explicit mapping to glyph 0 is not coverage.

##### Fonts-CmapTable-Validation: Malformed Subtables

**Tests**: `CmapTable_Format4_DeclaredLengthShorterThanEnclosingTable_IsRejected`,
`CmapTable_Format4_OddSegCountX2_IsRejected`, `CmapTable_Format4_ZeroSegments_IsRejected`,
`CmapTable_Format4_SegmentStartCodeExceedsEndCode_IsRejected`,
`CmapTable_Format4_SegmentsNotStrictlyIncreasing_IsRejected`, `CmapTable_Format4_MissingTerminatorSegment_IsRejected`,
`CmapTable_Format4_TerminatorStartCodeNotFFFF_IsRejected`,
`CmapTable_Format4_OverlappingSegmentsWithIncreasingEndCode_IsRejected`,
`CmapTable_Format4_IdRangeOffsetPointsBackward_ReturnsZero`, `CmapTable_Format12_GroupsOverlap_IsRejected`,
`CmapTable_Format12_GroupStartExceedsEnd_IsRejected`,
`CmapTable_Format12_GroupEndCodeExceedsMaxUnicodeCodepoint_IsRejected`

Each test breaks exactly one rule and asserts that the lookup gives 0 rather than the bogus glyph that the broken
subtable would produce (a "foreign" glyph 999 after the declared length, a misaligned 565 for the odd count, 0xBEEF for
the backward address). One test puts a malformed higher-priority subtable before a valid lower-priority one and asserts
that the valid one is used.

##### Fonts-CmapTable-Bounds: Bounded Work And Overflow

**Tests**: `CmapTable_Format12_NumGroupsExceedsCap_IsRejected`, `CmapTable_Format12_NumGroupsAtCap_IsAccepted`,
`CmapTable_Parse_ManyRecordsPointingAtOneMalformedSubtable_ReturnsEmpty`,
`CmapTable_Parse_MoreFailingSubtablesThanTheBound_StopsTrying`,
`CmapTable_SubtableOffsetNearIntMaxValue_GetGlyphIndexReturnsZero`,
`CmapTable_Format4_GlyphIndexAddressArithmeticOverflow_ReturnsZero`,
`CmapTable_Format4_GlyphIndexAddressBoundaries_AreInclusiveStartAndExclusiveEnd`,
`CmapTable_Format4_OffsetChainArithmeticOverflow_ReturnsZero`,
`CmapTable_Format4_OffsetChainForNormalSubtable_ReturnsPositions`,
`CmapTable_Format12_StartGlyphIdPlusOffsetOverflowsUInt32_ReturnsZero`

65537 groups are rejected and 65536 accepted (with a lookup of the first, a middle, and the last group); 2000 records
that name one malformed subtable give the empty table; 40 distinct malformed subtables followed by a valid one of lower
priority stop at the bound; a subtable offset of `0x7FFFFFFF`, a glyph address and an offset chain that overflow 32-bit
arithmetic, and a glyph id of `uint.MaxValue` plus an offset are rejected; the helpers accept the exact boundary
positions.

##### Fonts-CmapTable-Tolerance: Short Tables And Arguments

**Tests**: `CmapTable_TruncatedTable_GetGlyphIndexReturnsZero`,
`CmapTable_MalformedSubtableOffset_GetGlyphIndexReturnsZero`, `CmapTable_Parse_NullData_ThrowsArgumentNullException`,
`CmapTable_Parse_RangeOutsideData_ThrowsArgumentOutOfRangeException`

A 2-byte table and a subtable offset of 100000 give no mapping; a null array, a negative offset, a too-long length, and
a length of `int.MaxValue` are rejected.

##### Intentional Differences From The Source

The tests of the source are ported with the same scenarios, and the two tests that used reflection on private helpers
call the now `internal` helpers directly. The scenarios of the source are written with the raw-array helpers, which
keeps each test to the one rule that it breaks. New tests cover the glyph id array (the source had no positive test of
an `idRangeOffset`), the subtable priority order, equal priorities, a 65536-group table at the bound, a zero segment
count, a group whose start is above its end, the boundary positions of the glyph address, many records for one subtable,
the bound of tried subtables, the binary search against a reference map, a table at a non-zero offset, `Covers`, and the
two argument errors.
