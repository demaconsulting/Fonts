### SfntHeaderReader

![SfntReading Structure](SfntReadingView.svg)

The `SfntHeaderReader` static class reads the face count, the identity and style, and the `cmap` table of a face from a
seekable stream, reading only header data. It is a software unit of the SfntReading subsystem and is `internal`. The
record struct `SfntFaceInfo` that it returns is documented here with it.

#### Purpose

Describing the fonts of a folder or of a system means opening thousands of files; loading each whole (megabytes of
outlines) to learn a name and a style is not acceptable. `SfntHeaderReader` is the stream-based path of the SfntReading
subsystem: it composes `SfntContainer`-level rules, `NameTable`, `StyleTable`, and `CmapTable` over a stream, and reads
from the stream only the bytes that those readers need. Its single responsibility is that composition and the bounded
I/O.

#### Data Model

`SfntFaceInfo` (immutable record struct):

| Member | Type | Description |
| --- | --- | --- |
| `FamilyName` | `string?` | The family name of the `name` table, or null |
| `SubfamilyName` | `string?` | The subfamily name of the `name` table, or null |
| `Bold`, `Italic`, `FixedPitch` | `bool` | The style flags of `StyleTable` |
| `WeightClass` | `int` | The weight class of `StyleTable` |
| `FsType` | `ushort` | The raw embedding permission bits |
| `Serif` | `bool?` | The serif class of `StyleTable`, or null when unknown |
| `IsEmbeddable` | `bool` (computed) | Whether `FsType` permits embedding |

`SfntHeaderReader` has no state. Its constants are `MaxNameTableBytes` (1 MiB) and `MaxCmapTableBytes` (4 MiB), the
bytes that are read of `head` (54), `maxp` (6), `OS/2` (64), and `post` (16), and the list of required tables.

#### Key Methods

##### GetFaceCount(Stream stream)

Returns 1 unless the stream starts with `'ttcf'`; for a collection, validates the header (at least 12 bytes, a version
of 1.0 or 2.0 by the rule of `SfntContainer.TtcHeaderLength`, a non-zero count, and a header, including the signature
fields of version 2.0, that fits the stream) and returns the count. `ReadFace` and `ReadCmapTable` apply the same
validation before they read a face offset, so an unsupported collection version is rejected on the stream path too. The
count is not capped here and nothing is allocated from it (only the one face offset that is asked for is read); the
callers that return faces cap their own work (`FontFace.ReadFaces` at `MaxFacesPerFile`).

##### ReadFace(Stream stream, int faceIndex)

1. Resolves the face: for a collection reads only the offset of that face (after checking the index against the count),
   otherwise the index must be 0.
2. Reads the offset table and the table directory (at most 65535 entries of 16 bytes) and validates every entry against
   the stream length in `long` arithmetic; rejects an unknown version, and `'OTTO'` without a `CFF ` table. The
   directory reader returns the `sfntVersion` with the table directory.
3. Decides the outline flavor from that version: `'OTTO'` is CFF, `0x00010000` and `'true'` are TrueType. A `CFF `
   table does not make a face CFF: a TrueType face with a stray `CFF ` table is read as TrueType (and needs `glyf`,
   `loca`, and the version 1.0 `maxp`), and an `'OTTO'` face with `glyf` and `loca` as well as `CFF ` is read as CFF.
   Requires `head`, `maxp`, `hhea`, `hmtx`, and (for TrueType outlines) `loca` and `glyf`, a `head` of at least 54 bytes
   with a non-zero `unitsPerEm` and (for TrueType outlines) an `indexToLocFormat` of 0 or 1, and a `maxp` that matches
   the outline flavor (version 0.5 for CFF; version 1.0 and at least 32 bytes otherwise). The outline data is not looked
   at.
4. Reads the `name` table whole (rejecting more than `MaxNameTableBytes` before allocating) and parses it with
   `NameTable`.
5. Reads the first 64 bytes of `OS/2` and the first 16 bytes of `post` into one small buffer and parses them, with
   `head.macStyle`, with `StyleTable`.
6. Returns the `SfntFaceInfo`.

##### ReadCmapTable(Stream stream, int faceIndex)

Reads the directory of the face (step 1 and 2 above, without the usability checks), and returns `CmapTable.Empty` for a
face without a `cmap` table or with one longer than `MaxCmapTableBytes`; otherwise reads exactly the table into a buffer
and parses it with `CmapTable`. The buffer holds only the table, so the lookup that `CmapTable` returns keeps only that
(not the font file) alive.

##### ReadAt(Stream, long, int)

Seeks and reads exactly the requested number of bytes. A stream that ends early (a file that was truncated after its
length was taken) is reported as `InvalidDataException`, not as `EndOfStreamException`, so that a damaged font has one
failure type. Other I/O failures (`IOException` and its relatives) are not caught: they are not malformed data.

#### Error Handling

Malformed data (any structural problem, a missing or inconsistent required table, a face index outside the file, a name
table above the bound, or a stream that ends early) throws `InvalidDataException`; a null stream throws
`ArgumentNullException`. The `cmap` and the optional tables are not errors when absent, too long (`cmap`), or short.
Every declared count, offset, and length is checked against the stream length and against the bounds before it sizes a
buffer or a loop. The stream must be readable and seekable; its position is changed and no position is assumed on entry.
I/O exceptions of the stream itself pass through unchanged.

#### Dependencies

`SfntContainer` (constants, primitive readers, and the version check), `NameTable`, `StyleTable`, `CmapTable`. The .NET
base class library (`System.IO.Stream`; `ReadExactly` comes from the Polyfill package on .NET Standard 2.0).

#### Callers

`FontFace` of the Fonts system (for the metadata and the coverage of every face: of a file, of bytes, and of an embedded
resource), and through it the discovery of system fonts.

#### Origin and Intentional Differences

The unit is a port of the stream-based header reader of the CanvasNet font code; its table gate (which tables a face
needs, and the consistency of `head` and `maxp`) is identical, so the faces that are accepted are the faces that the
CanvasNet loader accepts. The differences are:

- `SfntFaceInfo` also reports the weight class, the embedding permission bits, and the serif class.
- `ReadCmapTable` is new: the source read the `cmap` table with the whole-file loader. The table is read on demand into
  its own buffer, and one longer than 4 MiB is treated as having no coverage and is never allocated.
- A stream that ends early is reported as `InvalidDataException` (the source let `EndOfStreamException` escape).
- A null stream throws `ArgumentNullException`.
- The format constants, the version check, and the tag reading are shared with `SfntContainer` instead of being declared
  again, and the check of `'OTTO'` without `CFF ` exists once (in the directory reader).
