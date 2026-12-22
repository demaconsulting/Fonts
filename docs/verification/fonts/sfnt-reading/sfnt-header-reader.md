### SfntHeaderReader Unit Verification Design

This document describes the unit-level verification strategy for the `SfntHeaderReader` class and the `SfntFaceInfo`
record struct that it returns.

#### Verification Approach

`SfntHeaderReader` is verified by unit tests that call `GetFaceCount`, `ReadFace`, and `ReadCmapTable` over memory
streams. Its collaborators (`SfntContainer`, `NameTable`, `StyleTable`, and `CmapTable`) are real, not mocked: they are
small, deterministic parsers, and the point of this unit is their composition. The fonts are synthetic and built in
memory by the shared test support (`SyntheticFontBuilder`), so each test states exactly which table is missing or
damaged. Two test-local stream types check the I/O behavior: a stream that reports a length larger than the data that it
holds (a file truncated while it is read) and, in the subsystem tests, a stream that records which bytes were read. The
class is `internal`; the tests reach it through the internal visibility of the library to the test assembly.

Unit tests reside in `SfntHeaderReaderTests.cs` within the `DemaConsulting.Fonts.Tests` project, in the folder
`SfntReading/`.

#### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on .NET Framework 4.8.1 (Windows) and
  .NET 10 and 11
- **Mocking**: None; real parsers over memory streams of synthetic fonts
- **Isolation**: Each test builds its own font and stream; no shared state between tests

#### Acceptance Criteria

A unit test run passes when all scenarios below pass without an unexpected exception. Every malformed input must fail
with `InvalidDataException` and with no other exception type.

#### Test Scenarios

##### Fonts-SfntHeaderReader-FaceCount: Face Count

**Tests**: `SfntHeaderReader_GetFaceCount_NonCollection_ReturnsOne`,
`SfntHeaderReader_ReadFace_CollectionFaces_AreReadIndependently`

A plain font, an empty stream, and a three-byte stream count as one face; a two-face collection counts as two.

##### Fonts-SfntHeaderReader-Metadata: Names, Style, Weight, Embedding, Serif

**Tests**: `SfntHeaderReader_ReadFace_ValidFace_ReturnsNamesAndStyle`, `SfntHeaderReader_ReadFace_CffFace_IsAccepted`,
`SfntHeaderReader_ReadFace_OnlyRequiredTables_ReturnsDefaults`,
`SfntHeaderReader_ReadFace_StyleFromSeveralTables_AreCombined`,
`SfntHeaderReader_ReadFace_ShortOs2AndPostTables_AreReadAsFarAsTheyGo`,
`SfntHeaderReader_ReadFace_CollectionFaces_AreReadIndependently`,
`SfntHeaderReader_ReadFace_StreamPositionAnywhere_GivesSameResult`

A bold serif face with names reports every field; a CFF face with a short `maxp` is accepted; a face with only the
required tables has no names and the defaults (italic from `head`); bold from `head`, italic and fixed pitch from
`post`, and a restricted-license `OS/2` combine; `OS/2` and `post` tables cut to 10 and 8 bytes give the fields they
hold; the two faces of a collection have their own names and style; a stream positioned in the middle gives the same
result twice.

##### Fonts-SfntHeaderReader-Usability: Required Tables And Consistency

**Tests**: `SfntHeaderReader_ReadFace_MissingRequiredTable_ThrowsInvalidDataException`,
`SfntHeaderReader_ReadFace_OttoWithoutCffTable_ThrowsInvalidDataException`,
`SfntHeaderReader_ReadFace_TrueTypeVersionWithCffTableButNoGlyf_ThrowsInvalidDataException`,
`SfntHeaderReader_ReadFace_TrueTypeWithStrayCffTable_IsReadAsTrueType`,
`SfntHeaderReader_ReadFace_OttoWithCffTable_IsReadAsCff`,
`SfntHeaderReader_ReadFace_ZeroUnitsPerEm_ThrowsInvalidDataException`,
`SfntHeaderReader_ReadFace_ShortHeadTable_ThrowsInvalidDataException`,
`SfntHeaderReader_ReadFace_InvalidIndexToLocFormat_RejectedForTrueTypeOnly`,
`SfntHeaderReader_ReadFace_InconsistentMaxp_ThrowsInvalidDataException`,
`SfntHeaderReader_ReadFace_OneFaceMalformedInCollection_OtherFaceStillReadable`

Each of `head`, `maxp`, `hhea`, `hmtx`, `loca`, and `glyf` removed in turn (a theory); `OTTO` without `CFF `; a zero
`unitsPerEm`; a 53-byte `head`; a loca format of 2 (rejected with TrueType outlines and accepted for CFF); a `maxp` of
31 bytes, a TrueType face with the CFF `maxp` version, a CFF face with the TrueType version, and a 4-byte `maxp`; a
collection whose second face lacks `head` (rejected) while the first is still read. The outline flavor is the
`sfntVersion`, not the presence of a `CFF ` table: a `0x00010000` or `true` face with a `CFF ` table and no `glyf` (and,
in a second face, no `loca` and the CFF `maxp`) is rejected; a TrueType face with `glyf`, `loca`, and a stray `CFF `
table is read as TrueType (accepted, while the CFF `maxp` version or a loca format of 2 rejects it); an `OTTO` face with
a `CFF ` table is read as CFF with or without `glyf` and `loca` (accepted, a TrueType `maxp` rejects it, and a loca
format of 2 is ignored).

##### Fonts-SfntHeaderReader-Coverage: cmap Table

**Tests**: `SfntHeaderReader_ReadCmapTable_FaceWithCmap_ReturnsLookup`,
`SfntHeaderReader_ReadCmapTable_FaceWithoutCmap_ReturnsEmptyTable`,
`SfntHeaderReader_ReadCmapTable_TableAtAndBeyondBound_ReadAndIgnored`,
`SfntHeaderReader_ReadCmapTable_CollectionFaces_AreReadIndependently`,
`SfntHeaderReader_ReadCmapTable_StructurallyValidFaceWithoutRequiredTables_StillReadsCmap`

A face with a `cmap` covers its mapped code points; a face without one gives the shared empty table; a table of exactly
4 MiB is parsed and one byte more is ignored (not allocated); the two faces of a collection cover their own characters;
a font that has only a `cmap` table is still read, since only the directory is checked.

##### Fonts-SfntHeaderReader-CollectionVersion: Collection Header Version

**Tests**: `SfntHeaderReader_Version1And2_CountsAndReadsFaces`,
`SfntHeaderReader_UnsupportedVersion_ThrowsInvalidDataException`,
`SfntHeaderReader_Version2WithoutSignatureFields_ThrowsInvalidDataException`

A two-face collection under a version 1.0 and under a version 2.0 header is counted as two faces and its second face is
read with its own name. The unsupported versions of `SfntContainer` (see there) are rejected by `GetFaceCount`, by
`ReadFace` of faces 0 and 1, and by `ReadCmapTable`; a version 2.0 header without its signature fields is rejected by
`GetFaceCount`.

##### Fonts-SfntHeaderReader-Malformed: Malformed Streams

**Tests**: `SfntHeaderReader_GetFaceCount_MalformedCollectionHeader_ThrowsInvalidDataException`,
`SfntHeaderReader_ReadFace_FaceOffsetBeyondFile_ThrowsInvalidDataException`,
`SfntHeaderReader_ReadFace_MalformedDirectory_ThrowsInvalidDataException`,
`SfntHeaderReader_ReadFace_NonZeroFaceIndexForPlainFont_ThrowsInvalidDataException`,
`SfntHeaderReader_ReadFace_FaceIndexOutsideCollection_ThrowsInvalidDataException`,
`SfntHeaderReader_ReadFace_NameTableAtAndBeyondBound_AcceptedAndRejected`,
`SfntHeaderReader_ReadFace_StreamEndsBeforeItsLength_ThrowsInvalidDataException`,
`SfntHeaderReader_ReadCmapTable_MalformedDirectory_ThrowsInvalidDataException`,
`SfntHeaderReader_NullStream_ThrowsArgumentNullException`,
`TtcFaceCount_HugeDeclaredCountInTinyFile_IsRejectedWithoutLargeAllocation`,
`TtcFaceCount_DeclaredCountAboveCapThatFitsInData_IsCappedWithoutLargeAllocation`

A header that is only the tag, one that declares no face, two faces without an offset table, and `uint.MaxValue` faces;
a face offset beyond the file; an empty stream, truncations inside the offset table and the directory, an unknown
version, and a table offset of `0xFFFFFFFF`; face 1 and -1 of a plain font and faces 2, -1, and `int.MaxValue` of a
two-face collection; a name table of exactly 1 MiB (read) and one byte more (rejected before it is read); a stream that
reports 20 bytes more than it holds (reported as `InvalidDataException`, not `EndOfStreamException`); the same malformed
directory for `ReadCmapTable`; a null stream for the three entry points. A 64-byte collection that declares `0xFFFFFFFF`
or `0x7FFFFFFF` faces is rejected by `GetFaceCount`, `ReadFace`, and `ReadCmapTable` (and by the `SfntContainer` and
`FontFace` entry points, from bytes and from a file) with less than 256 KiB allocated in all; a four-megabyte collection
that declares a million faces is counted as a million by `GetFaceCount` (nothing is allocated from the count, a face
offset is read one at a time) and its last face is rejected on its own offset, again with less than 256 KiB allocated
(the allocation is measured on .NET only).

##### Intentional Differences From The Source

The source had no tests of this class of its own (it was covered through the catalog tests). All tests are new and cover
every branch of the class, including the weight class, the embedding permission, the serif class, `ReadCmapTable`, the
bounds, and the early end of the stream, which are the differences listed in *SfntHeaderReader Design*.
