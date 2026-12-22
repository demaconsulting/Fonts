### SfntContainer

![SfntReading Structure](SfntReadingView.svg)

The `SfntContainer` class parses the table directory of a TrueType or OpenType font file and the header of a TrueType
Collection, and hosts the big-endian primitive readers. It is a software unit of the SfntReading subsystem and is
`internal`.

#### Purpose

`SfntContainer` turns "the bytes of a font file" into "the byte range of every table, validated to lie inside the file",
which is what every table reader needs and none should have to re-derive. Its single responsibility is the container
level of the format: the offset table (version and table count), the table directory, and the `ttcf` collection header.
It also provides the few primitives (`ReadUInt16`, `ReadInt16`, `ReadUInt32`, `ReadInt32`) and format constants that the
other units of the subsystem share, so that the byte-order logic exists once.

#### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `_tables` | `Dictionary<string, (int, int)>` | Offset and length of every table, keyed by the tag |
| `TrueTypeVersion` | `uint` constant | The accepted `sfntVersion` `0x00010000` |
| `MacTrueVersion` | `uint` constant | The accepted `sfntVersion` `'true'` |
| `OttoVersion` | `uint` constant | The accepted `sfntVersion` `'OTTO'` (CFF outlines) |
| `TtcTag` | `uint` constant | The collection tag `'ttcf'` |
| `OffsetTableSize` | `int` constant | 12, the size of the offset table |
| `TableDirectoryEntrySize` | `int` constant | 16, the size of one directory entry |
| `TtcHeaderPrefixSize` | `int` constant | 12, the fixed part of the collection header (tag, version, face count) |
| `TtcSignatureFieldsSize` | `int` constant | 12, the three signature fields that a version 2.0 collection header adds |
| `TtcMajorVersion1`, `TtcMajorVersion2` | `ushort` constants | The `majorVersion` of the two defined header versions |

Invariants: an instance exists only for a directory that passed validation; every range in `_tables` lies inside the
data that was parsed (so `Offset + Length` never exceeds the data length, and both fit in an `int`); the instance never
changes after construction. If a tag occurs twice, the later directory entry wins.

#### Key Methods

##### Parse(byte[] data, int offsetTableStart)

Parses the 12-byte offset table at `offsetTableStart` and the table directory that follows it.

1. Rejects a negative start, or a start that leaves fewer than 12 bytes, with `InvalidDataException`.
2. Reads the version; anything but `0x00010000`, `'true'`, or `'OTTO'` is rejected (the check is shared with the stream
   reader through `IsRecognizedVersion`).
3. Reads the table count and checks, in `long` arithmetic, that the declared directory fits in the data.
4. For each entry, reads the tag, offset, and length and checks `offset + length <= data.Length` in `long` arithmetic,
   so that a huge offset cannot wrap around the check.
5. For `'OTTO'`, requires a `CFF ` table.

`Parse(byte[])` is the same with a start of 0. The `data` of a collection is the whole file: table offsets in a `ttcf`
file are absolute, so only the start of the offset table selects the face. Preconditions: `data` is not null
(`ArgumentNullException` otherwise). Postcondition: every returned range is inside `data`.

##### TryReadTtcHeader(byte[] data, out IReadOnlyList\<int\> faceOffsets)

Returns false (with an empty list) unless the data starts with `'ttcf'`. For a collection it reads the header version
and accepts only 1.0 and 2.0 (see `TtcHeaderLength`), reads the face count,
requires at least one face and that the whole header (the face offset table and, for version 2.0, the three signature
fields) fits in the data (checked in `long` arithmetic
**before** the array for the offsets is allocated, so a header that declares four billion faces cannot allocate
anything), and returns the offset of each face, at most the first `FontFace.MaxFacesPerFile` (1024): a collection that
declares more faces and holds them is not rejected (the cap is the one that `FontFace.ReadFaces` applies to the members
it returns), and the array is sized from the smaller of the declared count and the cap, so the declared count never
decides the allocation. An offset is not checked against the data here: an offset that lies
outside the data is reported as it is (clamped to `int.MaxValue` when it does not fit an `int`) and is rejected by
`Parse` when that face is parsed, so that one damaged face does not make the other faces of the collection unusable. It
does not parse any face.

##### TtcHeaderLength(ushort majorVersion, ushort minorVersion, uint numFonts)

Validates the collection header version and returns the length of the header in `long` arithmetic. The OpenType
specification defines two versions of the `ttcf` header: 1.0 (the tag, the version, the face count, and the face offset
table) and 2.0 (the same, followed by the three fields (tag, length, and offset) of a digital
signature). Any other version (a major version other than 1 or 2, or a minor version other than 0) has a layout that is
not known, so a reader cannot tell where its face offset table ends or what follows it: it is rejected with
`InvalidDataException`, never guessed at. For version 2.0 the signature fields are required to be present (they are part
of the header), but the signature is not verified and its values are not used: the library makes no trust decision from
a signature, and a face offset is validated against the data like any other. The rule is shared with the stream reader,
so that both reading paths accept the same versions and require the same header length.

##### TryGetTable(string tag, out (int Offset, int Length) range)

Looks the tag up in the directory; returns false when the face has no such table.

##### IsRecognizedVersion(uint version)

True for the three accepted `sfntVersion` values. Exists so that the in-memory parser and the stream reader accept
exactly the same versions.

##### RequireRange(byte[] data, int offset, int length)

The shared precondition check of the table readers: throws `ArgumentNullException` for a null array and
`ArgumentOutOfRangeException` for a negative offset or length, or a range that is not inside the data (in `long`
arithmetic, so that `int.MaxValue` values cannot overflow). A range that comes from `Parse` always passes; the check
exists so that a range that did not come from a validated directory is reported at once and never read.

##### ReadUInt16, ReadInt16, ReadUInt32, ReadInt32, ReadTag

Compose the value from single bytes, big-endian, so that the result is independent of the host byte order and no
`BinaryPrimitives` (absent on .NET Framework and .NET Standard 2.0) is needed. The caller guarantees that the bytes
exist: these are the lowest layer, called only after a range has been validated. `ReadTag` builds the four-character tag
from four bytes, one character per byte.

#### Error Handling

Malformed font data is detected by the explicit checks above and reported as `InvalidDataException` with a message that
names what is wrong (the table tag and the declared range, or the unrecognized version in hexadecimal). A null argument
is a programming error and throws `ArgumentNullException`. No other exception can escape for any input: every value read
from the file is compared against the data length before it indexes or sizes anything, in `long` arithmetic, and the
`checked` conversions to `int` follow a bound that makes them safe. Nothing is caught inside the unit and nothing is
retried.

#### Dependencies

N/A - `SfntContainer` has no dependencies beyond the .NET base class library (`System.Collections.Generic`,
`System.IO.InvalidDataException`).

#### Callers

The other units of the SfntReading subsystem (the table readers use the primitive readers; the stream reader shares the
constants and `IsRecognizedVersion`), and the in-memory parser of data that is already in memory. `FontFace` of the
Fonts system reads every source (a resource, a file, and bytes) through the stream reader, so the in-memory path is used
by the subsystem tests as the reference that the stream path is compared with.

#### Origin and Intentional Differences

The unit is a port of the table directory reader of the font code of the CanvasNet library. The behavior of `Parse` and
`TryReadTtcHeader` is unchanged. The differences are:

- Members that serve rendering or PDF embedding and have no caller in this library are not ported: `LooksLikeSfnt`,
  `RequireTable`, and `ReadF2Dot14`.
- The format constants are `internal` members of this class and are shared with the stream reader, instead of being
  declared twice, and `IsRecognizedVersion` and `RequireRange` are new for the same sharing.
- `Parse` and `TryReadTtcHeader` now throw `ArgumentNullException` for a null array (the source threw
  `NullReferenceException`), so that a null is a documented programming error.
- `ReadTag` builds the tag with a character array because `string.Create` does not exist on .NET Standard 2.0, and the
  empty face offset list is `Array.Empty<int>()` because collection expressions for `IReadOnlyList<T>` are not used in
  the library.
- `TryReadTtcHeader` does not reject a face offset that lies outside the data (the source did): the offset is reported
  and `Parse` rejects it when that face is parsed. This makes the in-memory reader behave like the stream reader, which
  reads one face offset at a time (reading the whole offset table of a collection would make the I/O depend on the
  file), and one damaged face no longer makes the other faces of the collection unreadable.
- The documentation no longer refers to renderer types.
