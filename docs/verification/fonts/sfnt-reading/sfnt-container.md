### SfntContainer Unit Verification Design

This document describes the unit-level verification strategy for the `SfntContainer` class.

#### Verification Approach

`SfntContainer` is verified by unit tests that call each member directly. It has no dependencies beyond the .NET base
class library, so nothing is mocked: the inputs are synthetic fonts built in memory by the shared test support
(`SyntheticFontBuilder`), and the malformed inputs (a table directory that is too short, an offset near `uint.MaxValue`,
a collection that declares an impossible number of faces) are written byte by byte in the tests, so that each test
states exactly what is wrong with its input. The class is `internal`; the tests reach it through the internal visibility
of the library to the test assembly.

Unit tests reside in `SfntContainerTests.cs` within the `DemaConsulting.Fonts.Tests` project, in the folder
`SfntReading/`.

#### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on .NET Framework 4.8.1 (Windows) and
  .NET 10 and 11
- **Mocking**: None required
- **Isolation**: Each test builds its own data; no shared state between tests

#### Acceptance Criteria

A unit test run passes when all scenarios below pass without an unexpected exception; a malformed input that fails with
any exception type other than the documented one, or that is accepted, constitutes a failure.

#### Test Scenarios

##### Fonts-SfntContainer-Directory: Tables Are Exposed

**Tests**: `SfntContainer_Parse_WellFormedFont_ExposesTables`,
`SfntContainer_Parse_NoTables_ReturnsContainerWithoutTables`, `SfntContainer_Parse_TableEndsAtDataEnd_Succeeds`,
`SfntContainer_Parse_OttoVersionWithCffTable_Succeeds`, `SfntContainer_Parse_MacTrueVersion_Succeeds`,
`SfntContainer_Parse_DuplicateTag_LastEntryWins`, `SfntContainer_IsRecognizedVersion_Value_MatchesKnownVersions`

Parse fonts of every accepted flavor and assert the table ranges (the 54-byte `head`, a table that ends exactly at the
end of the data, a font with no table, the later of two entries with the same tag), and that exactly the three version
values are recognized (the collection tag is not a face version).

##### Fonts-SfntContainer-Validation: Malformed Structure Is Rejected

**Tests**: `SfntContainer_Parse_NullData_ThrowsArgumentNullException`,
`SfntContainer_Parse_TruncatedOffsetTable_ThrowsInvalidDataException`,
`SfntContainer_Parse_NegativeOffsetTableStart_ThrowsInvalidDataException`,
`SfntContainer_Parse_OffsetTableStartBeyondData_ThrowsInvalidDataException`,
`SfntContainer_Parse_TruncatedTableDirectory_ThrowsInvalidDataException`,
`SfntContainer_Parse_OttoVersion_ThrowsInvalidDataException`,
`SfntContainer_Parse_UnrecognizedVersion_ThrowsInvalidDataException`,
`SfntContainer_Parse_TableDirectoryEntryOverflowsUint_ThrowsInvalidDataException`,
`SfntContainer_Parse_TableDirectoryEntryOutOfBounds_ThrowsInvalidDataException`,
`SfntContainer_Parse_TableOneByteBeyondData_ThrowsInvalidDataException`

Boundary values and error paths: null data, 8 bytes of data, a negative start, a start 11 bytes before the end and at
`int.MaxValue`, a directory that declares five entries and has none, `OTTO` without `CFF ` (the message names `OTTO`),
an unknown version, a table offset of `uint.MaxValue` (a raw `uint` addition would wrap to 53), a table far outside the
data, and a table that is exactly one byte too long.

##### Fonts-SfntContainer-Collections: Collection Header

**Tests**: `SfntContainer_TryReadTtcHeader_WellFormedContainer_ReturnsFaceOffsets`,
`SfntContainer_TryReadTtcHeader_NonTtcFont_ReturnsFalse`,
`SfntContainer_TryReadTtcHeader_FewerThanFourBytes_ReturnsFalse`,
`SfntContainer_TryReadTtcHeader_NullData_ThrowsArgumentNullException`,
`SfntContainer_TryReadTtcHeader_EachFaceIndependentlyParsable`,
`SfntContainer_TryReadTtcHeader_TruncatedHeader_ThrowsInvalidDataException`,
`SfntContainer_TryReadTtcHeader_ZeroFonts_ThrowsInvalidDataException`,
`SfntContainer_TryReadTtcHeader_TruncatedFaceOffsetTable_ThrowsInvalidDataException`,
`SfntContainer_TryReadTtcHeader_FaceCountFarBeyondData_ThrowsInvalidDataException`,
`SfntContainer_TryReadTtcHeader_FaceOffsetBeyondData_RejectedWhenThatFaceIsParsed`,
`TtcFaceCount_HugeDeclaredCountInTinyFile_IsRejectedWithoutLargeAllocation`,
`TtcFaceCount_DeclaredCountAboveCapThatFitsInData_IsCappedWithoutLargeAllocation`,
`TtcFaceCount_CollectionAboveCap_ReportsFirstCapOffsetsInOrder`

A two-face collection reports two increasing offsets and each face parses on its own with its own tables (offsets
absolute in the file); an ordinary font and data shorter than the tag report false; a header that is only the tag, that
declares zero faces, that declares two faces without an offset table, and that declares `uint.MaxValue` faces (rejected
before any allocation) throw `InvalidDataException`; a face offset beyond the data (and one that does not fit an `int`)
is reported by the header, the first face still parses, and parsing the damaged face throws `InvalidDataException`.
A collection that declares more than 1,024 faces and holds them (2,000 real faces, and a four-megabyte header that
declares a million) is not rejected: `TryReadTtcHeader` reports the first 1,024 offsets, in order, allocating less than
256 KiB, as `FontFace.ReadFaces` returns at most 1,024 members; `0xFFFFFFFF` and `0x7FFFFFFF` faces in a 64-byte file
are rejected because the header could never fit.

##### Fonts-SfntContainer-CollectionVersion: Collection Header Version

**Tests**: `SfntContainer_TryReadTtcHeader_Version1And2_ReturnsFaceOffsets`,
`SfntContainer_TryReadTtcHeader_UnsupportedVersion_ThrowsInvalidDataException`,
`SfntContainer_TryReadTtcHeader_Version2WithoutSignatureFields_ThrowsInvalidDataException`

The same two faces are wrapped in a version 1.0 header and in a version 2.0 header with its three signature fields
(every offset moved by their 12 bytes): both report two faces and every face parses. The versions 0.0, 0.1, 1.1, 2.1,
3.0, `0xFFFF`.0, 1.`0xFFFF`, and `0xFFFF`.`0xFFFF` are rejected with `InvalidDataException`. A header of one face that
ends right after its face offset table is complete in version 1.0 and is rejected in version 2.0.

##### Fonts-SfntContainer-RangeCheck: Range Check

**Tests**: `SfntContainer_RequireRange_RangeInsideData_DoesNotThrow`,
`SfntContainer_RequireRange_RangeOutsideData_ThrowsArgumentOutOfRangeException`,
`SfntContainer_RequireRange_NullData_ThrowsArgumentNullException`

The whole data, a middle range, and an empty range at the end pass; a negative offset, a negative length, a range one
byte too long, and `int.MaxValue` for both values are rejected; a null array is rejected.

##### Fonts-SfntContainer-BigEndian: Primitive Readers

**Tests**: `SfntContainer_ReadUInt16_BigEndianRegardlessOfHostEndianness_ReturnsExpectedValue`,
`SfntContainer_ReadInt16_BigEndianRegardlessOfHostEndianness_ReturnsExpectedValue`,
`SfntContainer_ReadUInt32_BigEndianRegardlessOfHostEndianness_ReturnsExpectedValue`,
`SfntContainer_ReadInt32_BigEndianRegardlessOfHostEndianness_ReturnsExpectedValue`

Write boundary values (0, 0x1234, 0xFFFF, the minimum and maximum of each signed type, -1, 0x80FF7F01) as big-endian
bytes and read them back.

##### Intentional Differences From The Source

The tests of the dropped members (`RequireTable`, `ReadF2Dot14`) are not ported. New tests cover the null argument, the
negative and the near-`int.MaxValue` start, the boundary of a table that ends exactly at the data end and one byte
beyond it, the duplicate tag, an absurd face count and a face offset beyond the data, `IsRecognizedVersion`,
`RequireRange`, and `ReadInt32`. The synthetic fonts come from the shared `SyntheticFontBuilder` of this repository.
