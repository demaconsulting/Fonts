### StyleTable Unit Verification Design

This document describes the unit-level verification strategy for the `StyleTable` class.

#### Verification Approach

`StyleTable` is verified by unit tests that call `Parse` and `AllowsEmbedding` directly. It has no dependencies beyond
`SfntContainer` and the .NET base class library, so nothing is mocked. The `OS/2` and `post` tables are built in memory
by the shared test support (`SyntheticFontBuilder.Os2` with the weight, selection bits, embedding permission, family
class, and PANOSE bytes, and `SyntheticFontBuilder.Post`), and tables that are too short are the same bytes cut to a
length. The class is `internal`; the tests reach it through the internal visibility of the library to the test assembly.

Unit tests reside in `StyleTableTests.cs` within the `DemaConsulting.Fonts.Tests` project, in the folder `SfntReading/`.

#### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on .NET Framework 4.8.1 (Windows) and
  .NET 10 and 11
- **Mocking**: None required
- **Isolation**: Each test builds its own tables; no shared state between tests

#### Acceptance Criteria

A unit test run passes when all scenarios below pass without an unexpected exception. Short tables must never throw;
only the documented argument errors do.

#### Test Scenarios

##### Fonts-StyleTable-BoldItalic: Bold And Italic

**Tests**: `StyleTable_Parse_Os2FsSelectionBoldBit_IsBoldTrue`, `StyleTable_Parse_Os2WeightClassHigh_IsBoldTrue`,
`StyleTable_Parse_Os2WeightClassBelowThreshold_IsBoldFalse`,
`StyleTable_Parse_Os2WeightClassAtThreshold_IsBoldFromSixHundred`,
`StyleTable_Parse_Os2FsSelectionItalicBit_IsItalicTrue`, `StyleTable_Parse_PostItalicAngleNonZero_IsItalicTrue`,
`StyleTable_Parse_Os2Absent_FallsBackToMacStyleBits`, `StyleTable_Parse_MacStyleAlwaysContributes_EvenWhenOs2Present`

Each source alone sets the flag (selection bit, weight 700, italic angle of minus 12 degrees, macStyle bits without any
other table), the weight threshold is 599 (not bold) and 600 (bold), a weight of 400 does not set bold, and macStyle
still counts when an OS/2 table exists.

##### Fonts-StyleTable-FixedPitch: Fixed Pitch

**Tests**: `StyleTable_Parse_PostIsFixedPitchNonZero_IsFixedPitchTrue`, `StyleTable_Parse_PostAbsent_IsFixedPitchFalse`,
`StyleTable_Parse_PostTooShortForIsFixedPitch_IsFixedPitchFalse`

A post table with the flag set gives true; no post table, and a post table cut to 10 bytes (before the field), give
false.

##### Fonts-StyleTable-Weight: Weight Class

**Tests**: `StyleTable_Parse_Os2WeightClassValid_IsReported`,
`StyleTable_Parse_Os2WeightClassInvalid_FallsBackToConventionalWeight`,
`StyleTable_Parse_Os2Absent_WeightClassFollowsMacStyle`,
`StyleTable_Parse_Os2TooShortForWeightClass_IgnoresWeightClassField`

The values 1, 100, 400, 700, 900, and 1000 are reported; 0, 1001, and 65535 give 400 or, when the face is bold, 700;
without OS/2 the weight follows macStyle (700 when bold); a table cut to 4 bytes contributes no weight.

##### Fonts-StyleTable-Embedding: Embedding Permission

**Tests**: `StyleTable_Parse_Os2FsType_IsReported`, `StyleTable_Parse_Os2Absent_FsTypeZeroAndEmbeddable`,
`StyleTable_AllowsEmbedding_FsTypeBits_LeastRestrictiveUsagePermissionApplies`

The raw bits `0x0104` are reported and permit embedding; no OS/2 and an OS/2 cut before `fsType` give 0 and permit it;
the rule (the least restrictive usage permission applies; bitmap-only always forbids) is checked for 23 values: `0`, `1`
(the reserved bit), `4`, `6`, `8`, `0xA`, `0xC`, `0xE` (fsType 14, several usage bits), `0x10`, `0x100`, `0x106`,
`0x10E`, and `0xFC00` (permitted) and `2`, `3`, `0x102` (restricted alone, also with the no-subsetting bit), `0x200`,
`0x202`, `0x204`, `0x208`, `0x20E`, `0x30C`, and `0xFFFF` (forbidden). The rule follows the OpenType specification
(`OS/2`, `fsType`: when several of bits 1 to 3 are set, the least restrictive permission applies; bit 8 forbids
subsetting; bit 9 allows bitmaps only) and PdfKit, which accepts `fsType` 14; CanvasNet does not read `fsType`.

##### Fonts-StyleTable-SerifClass: Serif Class

**Tests**: `StyleTable_Parse_Os2FamilyClass_DecidesSerifClass`,
`StyleTable_Parse_PanoseWithoutFamilyClass_DecidesSerifClass`,
`StyleTable_Parse_FamilyClassAndPanoseDisagree_FamilyClassWins`,
`StyleTable_Parse_ScriptFamilyClassWithPanose_FallsThroughToPanose`,
`StyleTable_Parse_Os2AbsentOrTooShortForSerifClass_IsSerifNull`

Family classes 1 to 5 and 7 are serif, 8 is sans serif, and 0, 6, 9, 10, and 12 are unknown; PANOSE family type 2 with
the serif styles 2 and 10 (serif), 11 and 15 (sans serif), and 0, 1, and 16 (unknown), and other family types, give the
matching result; a decisive family class wins over PANOSE, a script class falls through to PANOSE, and an absent table
and tables cut before the family class or before the serif style give unknown.

##### Fonts-StyleTable-Tolerance: Short Tables And Arguments

**Tests**: `StyleTable_Parse_Os2TooShortForFsSelection_IgnoresFsSelectionFields`,
`StyleTable_Parse_TablesAtNonZeroOffsets_AreReadRelativeToTheirOffset`,
`StyleTable_Parse_NullData_ThrowsArgumentNullException`,
`StyleTable_Parse_RangeOutsideData_ThrowsArgumentOutOfRangeException`

An OS/2 table of 6 bytes contributes the weight but not the selection bits; OS/2 and post tables that follow unrelated
bytes are read at their own offsets; a null array and ranges that are not inside the data are rejected.

##### Intentional Differences From The Source

The tests of the source are ported with the same scenarios. New tests cover the weight threshold, the weight class
(valid, invalid, absent), the embedding permission and its rule, the serif class (family class, PANOSE, precedence,
short tables), the tables at non-zero offsets, and the two argument errors.
