## SfntReading

![SfntReading Structure](SfntReadingView.svg)

The SfntReading subsystem is the internal reader of font files of the Fonts system (the core library). It finds the
tables of a TrueType or OpenType font file and of every face of a TrueType Collection, and, as the subsystem grows, it
reads the descriptive metadata and the character coverage of a face from those tables. It is a software subsystem of
the Fonts system.

### Overview

SfntReading is the only part of the library that knows the binary layout of a font file. Everything else in the library
(the public face description, the discovery of system fonts, the selection of a face for a character) works with the
results that this subsystem produces: names, style flags, weight, embedding permission, serif class, and the set of
characters that a face covers. The subsystem is `internal`; the public API reaches it only through `FontFace`.

It contains these units:

- **SfntContainer Unit**: the offset table, the table directory, the TrueType Collection header, and the big-endian
  primitive readers and range check that every other unit uses
- **NameTable Unit**: the family, subfamily, full, and PostScript names from the `name` table
- **StyleTable Unit**: bold, italic, fixed pitch, weight class, embedding permission, and serif class from the `head`,
  `OS/2`, and `post` tables
- **CmapTable Unit**: the mapping of Unicode code points to glyphs, and so the character coverage, from the `cmap` table
- **SfntHeaderReader Unit**: the face count, the names and style, and the `cmap` table of a face, read from a seekable
  stream by reading only header data

The subsystem exists as a separate item (and not as part of `FontFace`) because the reading of untrusted binary data is
a distinct responsibility with its own failure modes, its own robustness requirements, and its own tests; keeping it
apart lets `FontFace` stay a small description of a face.

### Interfaces

The subsystem exposes internal types in the namespace `DemaConsulting.Fonts` (the folder `SfntReading/` is not a
namespace). It consumes only the .NET base class library.

| Interface | Direction | Constraints |
| --- | --- | --- |
| `SfntContainer.Parse(byte[], int)` | In and out | The whole font file is in memory |
| `SfntContainer.TryReadTtcHeader(...)` | In and out | False for data that is not a collection |
| `SfntContainer.TryGetTable(...)` | Out | Ranges lie inside the font data |
| `SfntContainer.ReadUInt16` and the other readers | Out | The caller guarantees that the bytes exist |
| `NameTable.Parse(byte[], int, int)` | In and out | A table range inside the data; returns the four names |
| `StyleTable.Parse(byte[], int, ranges)` | In and out | Table ranges inside the data; returns the style |
| `CmapTable.Parse(byte[], int, int)` | In and out | A table range inside the data; returns the lookup |
| `CmapTable.GetGlyphIndex(int)` and `Covers(int)` | Out | Any `int`; non-scalar values are not covered |
| `SfntHeaderReader.GetFaceCount(Stream)` | In and out | A readable, seekable stream; returns the face count |
| `SfntHeaderReader.ReadFace(Stream, int)` | In and out | A face index; returns the `SfntFaceInfo` of the face |
| `SfntHeaderReader.ReadCmapTable(Stream, int)` | In and out | A face index; returns the parsed `cmap` table |

Every malformed input is reported as `InvalidDataException`; no other exception type is part of the contract for font
data (see *Error Handling* of each unit).

### Design

The subsystem is a set of small, stateless parsers around one shared primitive layer. `SfntContainer` validates the
structure of the file once (every table range lies inside the data, checked in `long` arithmetic) and hands out ranges;
`NameTable` and `StyleTable` receive the byte array and a range and trust nothing beyond it: they check the range with
the shared range check first. `CmapTable` does the same, and its lookup keeps a reference to the array that holds the
table (see its design), so a caller that reads the `cmap` table from a stream passes a buffer that holds only that
table. The name and style readers keep no reference to the data: the results are plain strings and numbers, so they can
outlive it.

The caller combines the units for one face: it parses the container (for a collection, once for each face through its
offset), reads the `head` table for `macStyle`, parses the `name` table with `NameTable` and the `OS/2` and `post`
tables with `StyleTable`, and, when it needs coverage, the `cmap` table with `CmapTable`. `SfntHeaderReader` does this
composition over a seekable stream: it reads the directory, checks that the face has the tables of a usable font, and
reads only the header bytes that the three table readers need (the `cmap` table on demand), never the outline or metrics
data, so that the face of a file or of a resource can be described without loading it. The tables `name`, `OS/2`,
`post`, and `cmap` are optional, so a face without them yields no names, the default style, and no coverage instead of
an error; only a structural problem of the container, or a face that lacks the tables of a usable font, is an error.

**Robustness is a design property of the subsystem.** Each unit validates every offset and every count against the data
length before it sizes an allocation or a loop from it, never uses unchecked 32-bit arithmetic on file values, bounds
its work whatever the file declares (a name table above 1 MiB makes a face malformed, a `cmap` table above 4 MiB is
ignored, at most 32 distinct `cmap` subtables are tried, and a format 12 subtable of more than 65536 groups is
rejected), and reports malformed data as `InvalidDataException`. There are two paths that read the same format: the
in-memory readers (the container with the table readers, for data that is already in memory) and the stream reader (for
files, resources, and bytes alike, reading header bytes only; `FontFace` uses only this one, over a memory stream for
bytes). They share the table readers and the primitives, and they must give the same answer for every face that the
stream reader accepts; the subsystem tests (see *SfntReading Verification Design*) check this, and the exception
contract, on damaged copies of the real fonts of the font packages and of synthetic collections. A `ttcf` header is
accepted only in the two versions that the collection format defines (1.0, and 2.0 with its three digital-signature
fields after the face offset table); the rule lives in `SfntContainer.TtcHeaderLength` and both paths use it, so an
undefined version cannot be a collection on one path and an error on the other.

**Threading:** all units are immutable or stateless, so they are safe to use from several threads at once.
