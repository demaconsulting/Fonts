## FontFace Unit Verification Design

This document describes the unit-level verification strategy for the `FontFace` class.

### Verification Approach

The `FontFace` unit is verified through unit tests that exercise each public member in isolation, in four groups:

- **Embedded faces**: three tiny embedded sample files in the test assembly (`TestData/Sample-*.bin`, created through
  the `SampleFonts` helper; they are text, not fonts) with a known content, length, and SHA-256 checksum, and a face
  that names a resource that does not exist. They test the data members and the failure of the header members for a
  resource that is not a font. Two Liberation faces (the core test project references the font packages as test data
  only) test the lazy reading of the header of a real embedded font.
- **Synthetic fonts**: valid fonts, collections, and damaged fonts built in memory by `SyntheticFontBuilder` (the table
  contents are chosen per test, so each rule is tested in isolation) and handed to `FromBytes`, `FromFile`, and
  `ReadFaces`. Files are written to a temporary directory that the test deletes.
- **Differential**: for each of the 17 bundled fonts, `FontFaceDifferentialTests` compares the metadata and the coverage
  that the embedded face, a face over a copy of the bytes, and a face over a file report with the independent test
  reader `TrueTypeReader` (and, for coverage, with the in-memory readers of the SfntReading subsystem) for every code
  point of the first two planes and for every 997th code point above.
- **Robustness**: `FontFaceRobustnessTests` damages the 17 bundled fonts with seeded, bounded truncations (40 per font),
  bit flips (200 per font), and random writes into the `cmap` table (40 per font), and asserts that `FromBytes` and
  `ReadFaces` either accept the data or throw `InvalidDataException` and nothing else, that they agree with each other,
  and that the header members and `Covers` of an accepted face never throw. Seeds and counts are constants of the tests;
  no wall-clock assertion is made (the xUnit timeout is only a watchdog).

`FontFace` has no dependencies that need mocking. Unit tests reside in `FontFaceTests.cs`,
`FontFaceIdentityTests.cs`, `FontFaceFamilyTests.cs`, `FontFaceWeightTests.cs`, `FontFaceDifferentialTests.cs`, and
`FontFaceRobustnessTests.cs` within the `DemaConsulting.Fonts.Tests` project; the identity tests reach the internal
sources through `InternalsVisibleTo` to prove that a comparison computes no checksum when it does not need one.

### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline, on .NET Framework 4.8.1 and .NET 10 and 11
- **Mocking**: None required; `FontFace` has no injectable dependencies
- **Isolation**: Each test method constructs its own faces and its own temporary directory; no shared state between
  tests except the immutable bundled font data that the differential and robustness tests read

### Unit-Level Test Scenarios

#### Fonts-FontFace-Properties: Constructor Sets Properties

**Test**: `FontFace_Constructor_ValidArguments_SetsProperties`

Creates a bold italic face and asserts that family, bold flag, italic flag, file name, and license identifier equal the
constructor arguments.

#### Fonts-FontFace-Collections: Embedded Face Has No File Identity

**Test**: `FontFace_Constructor_EmbeddedFace_HasIndexZeroAndNoFilePath`

Asserts that an embedded face has `FaceIndex` 0 and no `FilePath`.

#### Fonts-FontFace-Validation: Constructor Rejects Null Arguments

**Test**: `FontFace_Constructor_NullArguments_ThrowsArgumentNullException`

Passes null for each reference argument in turn and asserts `ArgumentNullException`.

#### Fonts-FontFace-Validation: Constructor Rejects Empty Strings

**Test**: `FontFace_Constructor_EmptyStrings_ThrowsArgumentException`

Passes an empty string for the resource name, family, file name, and license in turn and asserts `ArgumentException`.

#### Fonts-FontFace-Validation: Factory Methods Reject Bad Arguments

**Tests**: `FontFace_FromBytes_InvalidArguments_ThrowArgumentExceptions`,
`FontFace_ReadFaces_BytesInvalidArguments_ThrowArgumentExceptions`,
`FontFace_FromFile_InvalidArguments_ThrowArgumentExceptions`

Pass null data, null and empty names, null and empty paths, and a negative face index to `FromBytes`, `FromFile`, and
both `ReadFaces` overloads, and assert `ArgumentNullException`, `ArgumentException`, and `ArgumentOutOfRangeException`
(the face index of `FromFile` is rejected before the file is touched).

#### Fonts-FontFace-Open: Open Returns Read-Only Seekable Stream

**Test**: `FontFace_Open_ValidResource_ReturnsReadOnlySeekableStream`

Opens the Regular sample face and asserts that the stream can read and seek but not write, and that its content equals
the embedded text.

#### Fonts-FontFace-Open: Open Returns Independent Streams

**Test**: `FontFace_Open_CalledTwice_ReturnsIndependentStreams`

Opens two streams, reads one byte from the first, and asserts that the streams are different objects and that only the
first has advanced.

#### Fonts-FontFace-MissingResource: Missing Resource

**Test**: `FontFace_Open_MissingResource_ThrowsInvalidOperationException`

Creates a face that names a missing resource and asserts that `Open`, `Length`, `Sha256`, and `ReadAllBytes` throw
`InvalidOperationException` and that the message names the resource.

#### Fonts-FontFace-Length: Length Reports Resource Length

**Test**: `FontFace_Length_ValidResource_ReturnsResourceLength`

Asserts that `Length` is 15, the size of the Regular sample file, and stays 15 on a second read of the cached value.

#### Fonts-FontFace-Digest: Sha256 Is Lowercase Hexadecimal

**Test**: `FontFace_Sha256_ValidResource_ReturnsLowercaseHexDigest`

Asserts that `Sha256` equals the known checksum of the Regular sample file, has 64 characters, and equals its own
lowercase form.

#### Fonts-FontFace-ReadAllBytes: Fresh Copy

**Test**: `FontFace_ReadAllBytes_ValidResource_ReturnsFreshCopyOfResourceBytes`

Reads the bytes twice, corrupts the first array, and asserts that the second equals the embedded content.

#### Fonts-FontFace-ReadAllBytes: Matches Open, Length, And Digest

**Test**: `FontFace_ReadAllBytes_ValidResource_MatchesOpenLengthAndSha256`

Reads the bytes and the content of an `Open` stream and asserts that they are equal, that the array length equals
`Length`, that the SHA-256 of the array equals `Sha256`, and that a second call returns a different array object.

#### Fonts-FontFace-ThreadSafe: Concurrent Access

**Tests**: `FontFace_Sha256_ConcurrentAccess_ReturnsSameValueOnEveryThread`,
`FontFace_Covers_ConcurrentFirstCalls_ReturnSameAnswers`

Request the checksum and length of a new embedded face, and the coverage of a new face from bytes, from sixteen tasks at
once and assert that every task sees the known values (the complete, correct values rather than a partial result).
Whether the values are computed once is a design decision (see *FontFace Design*), not something that a test relies on.

#### Fonts-FontFace-FromBytes: Valid Font

**Test**: `FontFace_FromBytes_ValidFont_ReadsIdentityStyleAndMetadata`

Creates a bold italic serif font with name, OS/2, and post tables and asserts every property of the face: family,
subfamily, style flags, weight, pitch, serif, `FsType`, embeddable, face index 0, no path, the file name, `NOASSERTION`,
the length, and the SHA-256 of the data.

#### Fonts-FontFace-FromBytes: Family From The Name Of The Data

**Test**: `FontFace_FromBytes_FontWithoutFamilyName_UsesNameWithoutExtension` (theory, seven names)

Creates a font without a name table from names such as `Brand-Regular.ttf`, `fonts/Brand.otf`, `C:\fonts\Brand.ttf`,
`a.b.ttf`, `.ttf`, and `dir/` and asserts the family (the name without directory and extension, or the whole name when
that would leave nothing), the file name, and an empty subfamily.

#### Fonts-FontFace-FromBytes: Private Copy

**Test**: `FontFace_FromBytes_CallerChangesArray_FaceKeepsOriginalData`

Creates a face, clears the caller's array, and asserts that `ReadAllBytes` still returns the original bytes, that the
stream of `Open` is read-only and seekable, and that `Covers` still answers from the original data.

#### Fonts-FontFace-FromBytes: Style From The Font

**Test**: `FontFace_FromBytes_StyleBits_DeriveBoldAndItalic`

Creates fonts that are bold through `head.macStyle`, italic through the `OS/2` selection bit, and italic through the
italic angle of the `post` table, and asserts the flags of the faces.

#### Fonts-FontFace-FromFile: Valid File

**Test**: `FontFace_FromFile_ValidFile_ReadsFaceAndKeepsFileOnDisk`

Writes a font into a subdirectory, passes a path with a `..` segment, and asserts the absolute path, the file name,
the family, the license, the length, the SHA-256, the bytes, and the coverage.

#### Fonts-FontFace-FromFile: File Is Not Held Open

**Test**: `FontFace_FromFile_AfterCreation_DoesNotHoldFileOpen`

Creates a face and deletes the file at once: the delete succeeds, the header members still answer, and `Open`,
`ReadAllBytes`, and `Length` throw an `IOException`.

#### Fonts-FontFace-FromFile: Length And Digest Are Retried After A Failure

**Test**: `FontFace_FromFile_LengthAndSha256_RetryAFailedFirstUseAndCacheSuccess`

Creates a face from a file and deletes the file: the first `Length` and `Sha256` throw an `IOException`. Restores the
file: both answer (the failure was not cached). Deletes the file again: both give the same values (the success is
cached).

#### Fonts-FontFace-FromFile: Missing File Or Directory

**Test**: `FontFace_FromFile_MissingFileOrDirectory_ThrowsIoException`

Asserts `FileNotFoundException` and `DirectoryNotFoundException` from `FromFile` and from `ReadFaces(string)`.

#### Fonts-FontFace-Collections: Member By Face Index

**Tests**: `FontFace_FromBytes_CollectionFaceIndex_SelectsMember`, `FontFace_FromFile_CollectionFaceIndex_SelectsMember`

Create the second and the third face of a collection of three faces and assert the family, the face index, the style,
the coverage of that member (and not of another), and that the length, the SHA-256, and the bytes describe the whole
collection file.

#### Fonts-FontFace-Collections: Face Index Outside The Data

**Test**: `FontFace_FromBytes_FaceIndexOutsideData_ThrowsInvalidDataException`

Asks for face 1 of a plain font and for face 3 and `int.MaxValue` of a collection of three faces and asserts
`InvalidDataException`.

#### Fonts-FontFace-Collections: ReadFaces

**Tests**: `FontFace_ReadFaces_BytesOfPlainFont_ReturnsOneFace`,
`FontFace_ReadFaces_BytesOfCollection_ReturnsEveryMemberWithFaceIndex`,
`FontFace_ReadFaces_File_ReturnsEveryFaceWithPath`,
`FontFace_ReadFaces_CollectionWithDamagedMember_SkipsTheDamagedMember`,
`FontFace_ReadFaces_CollectionBeyondLimit_ReturnsFirst1024Faces`

Assert one face for a plain font; three faces, in order, with their face indexes and the whole-file length, for a
collection (from bytes and from a file, where every face has the path); that a collection whose middle member lacks a
required table yields the first and the third member with their original face indexes; and that a collection of 1030
faces yields 1024.

#### Fonts-FontFace-Metadata: Weight, Pitch, And Serif

**Tests**: `FontFace_WeightClass_FontData_ReportsOs2WeightOrDefault`, `FontFace_IsFixedPitch_FontData_FollowsPostTable`,
`FontFace_IsSerif_FontData_FollowsFamilyClassThenPanose`

Assert the weight of the `OS/2` table, 400 without an `OS/2` table or with a weight of 0, and 700 for a bold font
without an `OS/2` table; the fixed-pitch flag from the `post` table (false without one); and serif-ness from the IBM
family class, from PANOSE when the class says nothing, the precedence of the class over PANOSE, and null when the font
says nothing or has no `OS/2` table.

#### Fonts-FontFace-Metadata: Serif Differential Against The Independent Reader

**Tests**: `FontFace_Differential_BundledFonts_IsSerifMatchesIndependentReader`,
`FontFace_Differential_SyntheticFonts_IsSerifMatchesIndependentReader`,
`FontFace_Differential_SyntheticFontWithoutOs2_IsSerifIsUnknown`

The independent test reader decodes the `OS/2` family class and PANOSE bytes from the OpenType specification (it shares
no code with the library). `IsSerif` of each of the 17 bundled fonts, read as the embedded face, from bytes, and from a
file, equals the independent value, and the bundled fonts include both a serif and a sans serif design (so the
comparison is not vacuous). A synthetic font is built for each decision of the rule (22 theory rows: every serif class
1 to 5 and 7, sans class 8, the class deciding over a disagreeing PANOSE serif style in both directions, PANOSE serif
styles 2 to 10 and sans styles 11 to 15 when the class says nothing, classes that say nothing, and PANOSE values that
say nothing: any, no fit, beyond 15, and a family type that is not Latin text); the independent reader and the library
both give the specified value. A font without an `OS/2` table is unknown to both.

#### Fonts-FontFace-Metadata: Embedded Face Header

**Test**: `FontFace_HeaderMembers_EmbeddedLiberationFaces_ReadFontHeader`

Asserts the subfamily, weight, pitch, serif-ness, embedding, and coverage of embedded Liberation Sans Bold, Serif
Regular, and Mono Regular, read lazily from the resource.

#### Fonts-FontFace-Embeddable: Embedding Permission

**Test**: `FontFace_IsEmbeddable_FsTypeBits_LeastRestrictiveUsagePermissionApplies` (theory, twelve values)

Creates fonts with `fsType` 0, 2, 4, 6, 8, 10, 14, 0x100, 0x102, 0x200, 0x202, and 0x20E and asserts the raw value and
the OpenType rule: the restricted-license bit (0x2) forbids embedding only without the preview-and-print (0x4) and
editable (0x8) bits (so 6, 10, and 14 are embeddable), the bitmap-only bit (0x200) always forbids it, and the
no-subsetting bit (0x100) changes nothing. The unit test of `StyleTable.AllowsEmbedding` repeats the rule for 23 values
(see the StyleTable verification), and the differential test compares `IsEmbeddable` of the 17 bundled fonts with an
independent implementation of the rule over the raw bits that the independent reader reads.

#### Fonts-FontFace-Identity: The Same Face

**Test**: `FontFace_Equals_ByObjectResourceFileMemberAndContent_IdentifiesTheSameFontFace`

Asserts that a face equals itself and another face object over the same embedded resource, that a face from a file
equals another face read from the same path and the same collection member, that two faces from arrays with the same
content equal each other whatever their names, that another resource, another path, another member, a null, an object of
another type, and a face from a file and a face from bytes of the same content are not equal.

**Tests**: `FontFace_Equals_BytesWithSameContent_AreEqualWithSameHash`,
`FontFace_Equals_Files_AreEqualByPathAndNeverEqualToBytes`,
`FontFace_Equals_CollectionMembers_AreDistinguishedByFaceIndex`, `FontFace_Equals_EmbeddedFaces_AreEqualByResource`

The same, per kind of source: equal faces have equal hash codes, the members of a collection (as a file and as bytes,
of one family and style, so that only the index differs) differ by face index, and the bundled Liberation faces equal
themselves and the face that the collection finds. Two copies of equal bytes are equal; another content, another family
(`WithFamily`), and another style (`WithStyle`) are not.

**Tests**: `FontFace_Equals_FamilyDifferingInCase_IsEqualWithSameHash`, `FontFace_Equals_Style_IsPartOfTheIdentity`

The family is compared ignoring case and the hash code agrees (`BRAND`, `brand`, and `Brand` are equal, another family
is not); the style takes part (a bold copy and an italic copy differ from the original, bold and bold italic differ, a
copy that sets the style it already has is equal), and the restyle and the alias give the same face in either order,
with the same hash code.

**Tests**: `FontFace_Equals_PathsDifferingInCase_FollowThePlatformRule`,
`FontFace_Equals_Resources_AreEqualByAssemblyAndName`,
`FontFace_Equals_AsDictionaryAndHashSetKey_FindsTheSameFace`, `FontFace_Equals_NullAndOtherTypes_AreNotEqual`

Two file sources over paths that differ only in case (never opened) compare equal exactly where
`FontPathIdentity.IgnoreCase`; two resource sources are the same data only for the same assembly and the same resource
name (case-sensitive); faces are keys of a dictionary and a hash set that a copy, and an alias that is made the same way
twice, find, while the alias is a different key from the original; null and another type are not equal, and equality is
symmetric.

**Test**: `FontFace_IsSameData_FamilyAndStyleCopies_AreTheSameData`

The internal data-only check, which the chain and the glyph fallback use to skip the primary face, is true for a face
and its `WithFamily` and `WithStyle` copies (which are not equal to it) and for a copy of the bytes under another alias,
and false for other content and for a bundled face. The chain behavior is verified by
`FontFallbackChain_GetCandidates_AliasOrCopyOfAChainFace_IsTheSameFace`.

#### Fonts-FontFace-IdentityCost: Stable And Cheap

**Tests**: `FontFace_Equals_Bytes_ComputeTheChecksumLazilyAndOnce`,
`FontFace_GetHashCode_Bytes_NeverComputesTheChecksum`,
`FontFace_Equals_ConcurrentFirstUse_GivesTheSameAnswerOnEveryThread`

Assert that a comparison of a source with itself, with a source of another kind, or of another length computes no
checksum (the internal seams `IsSha256Computed` and `IsChecksumComputed`), that equal lengths compute it once for each
copy and reuse it however often they are compared; that hashing a face (and a comparison that the family or the style
decides) computes nothing, and that a comparison that needs the data computes the checksum once for the data that a
face and its copies share; and that 64 concurrent first uses give the same equality and hash code.

#### Fonts-FontFace-FamilyAlias: Family Alias

**Tests**: `FontFace_WithFamily_ValidName_ReturnsTheSameFontUnderTheAlias`,
`FontFace_WithFamily_FileAndEmbeddedFaces_KeepTheirDescriptionAndTheOriginalFamily`,
`FontFace_WithFamily_SameName_ReturnsTheSameFace`, `FontFace_WithFamily_InvalidName_ThrowsArgumentExceptions`,
`FontFace_WithFamily_Alias_IsAnotherValueOverTheSameData`,
`FontFace_WithFamily_InCollection_UsesTheAliasForUniqueness`

Assert that the alias has the new `Family`, the original `OriginalFamily` (also through two aliases), and the style,
file name, license, face index, file path, weight, embedding, length, checksum, bytes, and coverage of the original;
that the same name returns the same face and another case a new one; that null, empty, and white-space names are refused
with the documented exceptions; that the alias is not equal to the original (and not to an alias of another name) but
equals an alias of the same name made from a copy of the bytes, with the same hash code, and is the same data; and that
a collection accepts a face and its alias and refuses two different fonts with one alias and style.

#### Fonts-FontFace-StyleOverride: Style Override

**Tests**: `FontFace_WithStyle_Flags_ReturnTheSameFontInTheGivenStyle`,
`FontFace_WithStyle_SameStyleOrFileFace_ReturnsTheSameFaceOrKeepsTheDescription`,
`FontFace_WithFamilyAndWithStyle_EitherOrder_GiveTheSameFace`,
`FontFace_WithStyle_Override_IsHonoredByFindAndFindInFamily`,
`FontFace_WithStyle_InCollection_UsesTheOverrideForUniqueness`

Assert that the restyled face has the given flags and the family, original family, subfamily name, weight class, file
name,
checksum, bytes, and coverage of the original; that the same style returns the same face and that the index and the path
of a collection file are kept; that the order of `WithFamily` and `WithStyle` does not matter; that a collection and
`SystemFontCatalog.FindInFamily` find a face by the overridden style (two regular files restyled as bold and italic are
found for those styles and not for regular); and that the uniqueness rule of a collection uses the overridden style (one
file in two styles is accepted, two files restyled into one style are refused). The resolver and the chain use the same
flags and are verified by `FontResolver_Resolve_AdditionalFacesWithStyleOverride_AreMatchedByTheOverride` and
`FontFallbackChain_GetCandidates_PrimaryWithStyleOverride_IsMatchedByTheOverride`.

**Tests**: `FontFace_WithStyle_Weight_ReturnsTheSameFontWithTheGivenWeight`,
`FontFace_WithStyle_BoldFlag_ChangesTheWeightOnlyWhenTheFlagDiffers`,
`FontFace_WithStyle_SameWeightAndItalic_ReturnsTheSameFace`

Assert (in `FontFaceWeightTests.cs`) that `WithStyle(weight, italic)` gives a face with that weight and italic flag over
the same data, keeping the family, the original family, the checksum, and the data identity, and equal to another face
made the same way; that `WithStyle(bold, italic)` gives the weight 700 or 400 only when the flag differs from the face
and keeps a Light (300) or an ExtraBold (800) face when the flag agrees; and that the same weight and italic flag return
the same face object while another weight (301) or italic flag returns another.

#### Fonts-FontFace-Weight: Weight

**Tests**: `FontFace_Weight_EmbeddedFaceWithBoldFlag_IsSevenHundredOrFourHundred`,
`FontFace_Weight_EmbeddedFaceWithWeight_IsTheDeclaredWeightAndBoldFollowsIt`

Assert that the embedded constructor with a bold flag declares the weight 700 or 400, and that the constructor with a
weight reports the declared weight for 1, 300, 400, 500, 599, 600, 700, 800, and 1000 with `IsBold` exactly at 600 and
above, for a face whose resource is not a font (so that the weight is known without reading the font).

**Tests**: `FontFace_Weight_FileAndBytesFaces_FollowTheWeightClassOfTheFont`,
`FontFace_Weight_BoldFontWithLightClass_IsRaisedToSevenHundred`,
`FontFace_Weight_WithStyleOverride_KeepsTheWeightClassOfTheFont`

Build synthetic fonts whose `usWeightClass` is 300, 450, 700, and 800 (and one whose bold bit is set with the class 300)
and assert that the face from bytes and from a file reports the class as `Weight`, that the bold-flagged font with a
light class is 700 while its `WeightClass` stays 300, and that `WithStyle` changes `Weight` and never `WeightClass` or
the subfamily name.

**Test**: `FontFace_Weight_BundledFaces_EqualTheWeightClassOfTheFont`

For every face of the five font packages asserts that the declared weight equals the weight class that the font itself
declares and that `IsBold` is `Weight >= 600`, so that a declared weight can be trusted without reading the font.

#### Fonts-FontFace-Identity: Weight

**Test**: `FontFace_Equals_Weight_IsPartOfTheIdentity`

Asserts that two faces over one resource with the same weight are equal with the same hash code, that another weight is
not equal (300 and 400, 400 and 700, and a `WithStyle` copy), and that the constructor with the bold flag equals the
constructor with the weight 700.

#### Fonts-FontFace-Validation: Weight

**Tests**: `FontFace_Weight_OutOfRange_ThrowsArgumentOutOfRangeException`,
`FontFace_Constructor_WeightOverloadNullAndEmptyArguments_Throw`

Assert that the embedded constructor and `WithStyle` refuse the weights 0, 1001, and a negative weight with
`ArgumentOutOfRangeException` and accept 1 and 1000, and that the constructor with a weight validates the other
arguments as the constructor with the bold flag does.

#### Fonts-FontFace-Coverage: Character Map

**Tests**: `FontFace_Covers_CharacterMap_ReportsMappedCodePoints`,
`FontFace_Covers_InvalidCodePointsAndNoCharacterMap_ReturnsFalse`

Assert coverage for a BMP map and a supplementary-plane map (inside and just outside a range), and `false` for negative
values, surrogates, values above U+10FFFF, `int.MinValue`, `int.MaxValue`, and a font without a `cmap` table.

#### Fonts-FontFace-Coverage: Caching And Retry

**Test**: `FontFace_Covers_FileGoneAndBack_CachesSuccessAndRetriesFailure`

Creates a face from a file, deletes the file, and asks: `false` and no exception. Restores the file: the next call is
`true` (the failure was not cached). Deletes the file again: the answer stays `true` (the success is cached).

#### Fonts-FontFace-Coverage: Differential Against The Independent Reader

**Tests**: `FontFace_Differential_BundledFonts_MatchIndependentReader`,
`FontFace_Differential_BundledFonts_NonScalarValuesAreNeverCovered`

For each bundled font, read the font with `TrueTypeReader` and describe it as the embedded face, from bytes, and from a
file. Assert that the subfamily, weight, `fsType`, embedding, pitch, bold, italic, family, and face index agree, and
that `Covers` agrees with the reader for 0 to 0x1FFFF and for every 997th code point above (the in-memory `CmapTable` is
compared too). Assert that no bundled font covers a surrogate, a negative value, or a value above U+10FFFF.

#### Fonts-FontFace-LazyHeader: Resource Is Not A Font Or Is Missing

**Tests**: `FontFace_HeaderMembers_EmbeddedResourceIsNotFont_ThrowsInvalidDataAndCoversNothing`,
`FontFace_HeaderMembers_MissingResource_ThrowsInvalidOperationAndCoversNothing`

For a sample resource that is text, assert that every header member throws `InvalidDataException`, that `Covers` is
`false` without an exception, and that the face still reports its length and declared style. For a face that names a
missing resource, assert `InvalidOperationException` from the header members and `false` from `Covers`.

#### Fonts-FontFace-MalformedData: Malformed Data

**Tests**: `FontFace_FromBytes_MalformedData_ThrowsInvalidDataException`,
`FontFace_ReadFaces_NoReadableFace_ThrowsInvalidDataException`,
`FontFace_FromFile_MalformedFile_ThrowsInvalidDataException`

Pass empty data, a short header, text, a collection header with an impossible face count and with none, a font without a
required table, an OpenType font without CFF data, and a font with a zero units-per-em to `FromBytes`; collections whose
members are all damaged, a damaged plain font, and the impossible header to `ReadFaces`; and a text file, an empty file,
and a truncated font to `FromFile` and `ReadFaces(string)`. Assert `InvalidDataException` exactly, every time.

**Tests**: `FontFace_FromBytesAndReadFaces_Version1And2_ReturnTheFaces`,
`FontFace_FromBytesAndReadFaces_UnsupportedVersion_ThrowsInvalidDataException`,
`FontFace_FromFileAndReadFaces_Version1And2_ReturnTheFaces`,
`FontFace_FromFileAndReadFaces_UnsupportedVersion_ThrowsInvalidDataException`

A two-face collection with a version 1.0 and with a version 2.0 header is read from bytes and from a file (`FromBytes`,
`FromFile`, and `ReadFaces`), and every face is returned in order. The same collection with each unsupported header
version (0.0, 0.1, 1.1, 2.1, 3.0, `0xFFFF`.0, 1.`0xFFFF`, `0xFFFF`.`0xFFFF`) is rejected by every entry point with
`InvalidDataException`.

#### Fonts-FontFace-MalformedData: Robustness

**Tests**: `FontFace_Robustness_TruncatedBundledFonts_FailOnlyWithInvalidData`,
`FontFace_Robustness_BitFlippedBundledFonts_FailOnlyWithInvalidData`,
`FontFace_Robustness_CorruptedCharacterMaps_NeverBreakCovers`, `FontFace_Robustness_UndamagedBundledFonts_AreAccepted`

Damage the 17 bundled fonts as described under *Verification Approach* and assert that `FromBytes` and `ReadFaces` throw
only `InvalidDataException`, that they agree, that an accepted face answers every header member, `Length`, and `Covers`
for fixed and seeded probes (including invalid values) without an exception, and that the mutations both spared and
broke fonts (so the test is neither vacuous nor hopeless). The undamaged fonts are accepted.

### Acceptance Criteria

A unit test run passes when all scenarios above pass without error or unexpected exception; any unexpected exception
type or wrong return value constitutes a failure.
