## FontFace

![Fonts Structure](FontsView.svg)

The `FontFace` class describes one font face and gives read-only access to its font file, whether the font is embedded
in an assembly, lies in a file, or is held in memory. It is a software unit of the Fonts system (the core library). The
internal helper types in `FontDataSource.cs` (`IFontDataSource` and its three implementations) belong to this unit.

### Purpose

`FontFace` is the description of one face of a font file: for a font package it is the family, the bold and italic
flags, the original file name, and the SPDX license identifier that the package declares for a font that it embeds as a
manifest resource; for a font that comes from a file or from bytes it is what the font itself declares in its header
tables. In both cases it adds the way to get at the bytes and the properties that a consumer needs to select a face
(subfamily, weight class, fixed pitch, serif, embedding permission) and to ask which characters the face has. Its single
responsibility is to turn "a font file and the number of a face in it" into a safe, uniform handle that consumers can
select, open, measure, query, and verify, without ever changing the font data. Reading the header tables is delegated to
the SfntReading subsystem; `FontFace` decides when to read (eagerly or lazily), what to cache, and which failures to
report.

### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `_source` | `IFontDataSource` | Where the bytes come from: resource, file, or private copy of bytes |
| `_header` | `Lazy<SfntFaceInfo>` | The header metadata: known for a file or bytes face, lazy if embedded |
| `_length` | `Lazy<long>` | The length of the font file, computed once on first use |
| `_sha256` | `Lazy<string>` | The lowercase hexadecimal SHA-256 checksum, computed once |
| `_cmap` | `CmapTable?` | The parsed character map (volatile), published once after it is read |
| `_cmapLock` | `object` | Serializes the first read of the character map |
| `Family` | `string` | The family name: declared, else from the `name` table, else the file name |
| `IsBold`, `IsItalic` | `bool` | Declared (embedded face) or derived from the font (`head`, `OS/2`, `post`) |
| `FileName` | `string` | The original file name, or the name that the caller gave to the bytes |
| `License` | `string` | The SPDX license identifier; `NOASSERTION` for a face from a file or bytes |
| `FaceIndex` | `int` | The zero-based index of the face in its font file (0 unless a collection) |
| `FilePath` | `string?` | The absolute path of the font file; null for an embedded face and for bytes |
| `SubfamilyName`, ... | various | `WeightClass`, `IsFixedPitch`, `IsSerif`, `FsType`, `IsEmbeddable` from `_header` |

Invariants: the family, the file name, and the license are never null or empty; `FaceIndex` is not negative; every
property is fixed at construction or computed once from immutable data; a face over bytes holds a private copy of the
array. The resource of an embedded face is looked up only when data is requested; a face from a file or from bytes has
read its header before it exists.

`IFontDataSource` has two members: `Stream Open()`, which returns a new, independent, seekable, read-only stream over
the whole font file, and `bool IsSameData(IFontDataSource other)`, which says whether another source describes the same
font file (the same resource of the same assembly, the same path, or the same byte array). `ResourceFontSource` opens
the manifest resource (`FontFace.OpenResource`); `FileFontSource` opens a `FileStream` with read, write, and delete
sharing and `FileOptions.RandomAccess`; `BytesFontSource` returns a non-writable `MemoryStream` over its private copy.
Sources are immutable and are shared by the faces of one collection.

The internal method `IsSameFace(FontFace?)` is true for the same object, or for a face with the same face index over the
same data (as `IsSameData` decides). The FontSelection subsystem uses it to recognize the face that the caller chose
when it meets that face again in a fallback chain; two faces that were made by separate `FromBytes` calls are different
faces, even when their data is equal.

The bound `MaxFacesPerFile` (1024) limits the number of faces that `ReadFaces` returns.

### Key Methods

#### FontFace(Assembly, string, string, bool, bool, string, string)

Validates the arguments (`ArgumentNullException.ThrowIfNull` for the assembly, `ArgumentException.ThrowIfNullOrEmpty`
for the strings) in a static helper that also creates the `ResourceFontSource`, then chains to the private constructor.
No resource is read. The declared family and style are kept as given.

#### FromBytes(byte[], string, int)

Validates the arguments (null data, null or empty name, negative face index), copies the array into a `BytesFontSource`,
reads the header of the requested face from a stream over the copy with `SfntHeaderReader.ReadFace`, and creates the
face. The family is the family name of the font, or, when the font has none, the name that the caller gave without
directory and extension (a manual scan, because the name is a label and not a validated path). The style flags and every
other header member come from the font. Throws `InvalidDataException` for every malformed font and for a face index that
is not a face of the data.

#### FromFile(string, int)

Validates the arguments, makes the path absolute (`Path.GetFullPath`), and reads the header of the requested face from a
`FileStream` that is closed again before the method returns. The face keeps the absolute path (`FilePath`) and a
`FileFontSource`; `Open` and `ReadAllBytes` open the file again on every call, so they show the file as it is then.
`Length` and `Sha256` are computed on the first successful use and then cached (`Lazy<T>` with `PublicationOnly`, so a
first use that fails, for example for a file that is briefly missing, is not cached and the next use tries again). The
failures of opening and reading the file propagate unchanged.

#### ReadFaces(string) and ReadFaces(byte[], string)

Both validate the arguments, create a source, and call the shared `ReadMembers` over one stream: ask
`SfntHeaderReader.GetFaceCount` (1 for a file that is not a collection), cap the count at `MaxFacesPerFile`, and read
the header of each member in order. For a collection (count greater than 1) a member whose tables are malformed is
skipped, and the first failure is remembered; if no member could be read, `InvalidDataException` is thrown with that
failure as its inner exception. For a file of one face (and for a collection of one) the failure of that face is thrown
as it is. All members share one source.

#### Covers(int)

Returns `GetCmapTable().Covers(codePoint)`. `GetCmapTable` reads the table on the first call: it checks the volatile
`_cmap` field, then takes `_cmapLock`, checks again, opens a stream from the source, and calls
`SfntHeaderReader.ReadCmapTable`. The result is published to `_cmap`. A failure that will repeat
(`InvalidDataException`) publishes the empty table, so the face does not read a damaged table again. A failure that may
go away (`IOException`, `UnauthorizedAccessException`, `InvalidOperationException`, `NotSupportedException`,
`SecurityException`) returns the empty table without publishing it, so a later call retries. `CmapTable.Covers` itself
returns false for a value that is not a Unicode scalar value, so no argument can make the method throw.

#### Header members

`SubfamilyName`, `WeightClass`, `IsFixedPitch`, `IsSerif`, `FsType`, and `IsEmbeddable` read `_header.Value`. For an
embedded face the `Lazy` reads the header through `SfntHeaderReader.ReadFace` on first use (the default thread-safety
mode, so one read serves all threads).

#### Open(), ReadAllBytes(), Length, Sha256

`Open` returns `_source.Open()`: a new stream on every call, so readers are independent; it throws
`InvalidOperationException` when an embedded resource does not exist and the `FileStream` exceptions when a file can no
longer be opened. `ReadAllBytes` opens the stream, checks its length against the bound of the source (`MaxReadBytes`:
the size of a .NET array, 2,147,483,591 bytes, for every source, and for a face that `FontDirectoryScanner` found the
smaller `FontScanLimits.MaxFileBytes` of that scan), throws `IOException` before anything is allocated when the file is
larger, and otherwise reads exactly that many bytes into one new array (never a doubling buffer), so a caller can change
the array without affecting later callers; the array has exactly the bytes of `Open()`, and a file that shrinks while it
is read is an `EndOfStreamException`, which is an `IOException`. `Open` is not bounded, because it allocates nothing
for the file. `Length` reports the length of a
stream once and caches it. `Sha256` hashes the stream with SHA-256 and renders each byte as two lowercase hexadecimal
digits (the format of the provenance documents), once. For a face of a collection all four describe the whole
collection file.

#### OpenResource(Assembly, string) (internal, static)

Shared by `FontCollection` for its text resources and by `ResourceFontSource`. Returns the resource stream, or throws
`InvalidOperationException` whose message names the resource and the assembly.

#### Create(IFontDataSource, int, SfntFaceInfo, string, string?) (internal, static)

Creates the face of a font file whose header has already been read: the family is the name of the font, or the file name
without its extension when the font has none, and the license is `NOASSERTION`. The factory methods and `ReadMembers`
use it, and so does `FontDirectoryScanner` of the FontDiscovery subsystem, which reads the faces of a file through one
open stream under a bound on the number of faces and so cannot call `ReadFaces` (whose cap and failure rules are
different).

### Error Handling

Argument errors are detected at the call and propagate uncaught (`ArgumentNullException` for null,
`ArgumentException` for an empty string, `ArgumentOutOfRangeException` for a negative face index); no state is created
before validation completes.

Malformed font data is reported only as `InvalidDataException`: the readers of the SfntReading subsystem validate every
offset and length against the data and are the only place that parses it; `FontFace` adds no blanket `catch`, so a
defect in a parser that raises another exception type is a defect to fix there (the robustness tests assert it). A face
index that is not a face of the data is invalid data too. The only `catch` clauses are the documented ones:
`ReadMembers` skips a damaged member of a collection, and `GetCmapTable` turns every failure to read the character map
into "no coverage" because `Covers` must not throw.

A missing resource is a packaging defect, not a caller error: it is reported as `InvalidOperationException` naming the
resource and the assembly. Errors of reading a file (`FileNotFoundException`, `DirectoryNotFoundException`,
`UnauthorizedAccessException`, `IOException`, `NotSupportedException`, `SecurityException`) propagate unchanged from
`FileStream`. `Lazy<T>` caches the exception of the header, the length, and the checksum, so every later request for the
same value fails the same way; the character map is the exception to that, as described under `Covers`.

### Dependencies

`FontFace` uses the SfntReading subsystem (`SfntHeaderReader`, `SfntFaceInfo`, `CmapTable`; see *SfntReading Design*)
and the .NET base class library (`System.Reflection`, `System.Security.Cryptography`, `System.IO`). It has no other
dependency.

### Callers

The font packages create one `FontFace` per embedded font (for example `LiberationFonts` in the Fonts Liberation
system), and applications call its members, including the factory methods for fonts of their own. Within the core
library, `FontCollection` holds faces and calls the internal `OpenResource` method, and `FontDirectoryScanner` creates
faces through the internal `Create` method.
