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
| `_cmapCache` | `CmapCache` | The parsed character map and the lock of its first read; shared with the aliases |
| `_dataKey` | `string?` | The `DataKey`, built on first use (an immutable string, so a race is harmless) |
| `Family` | `string` | The name that selection uses: declared, from the `name` table, the file name, or the alias |
| `OriginalFamily` | `string` | The family name the face was created with; unchanged by `WithFamily` |
| `IsBold`, `IsItalic` | `bool` | Declared (embedded face) or derived from the font (`head`, `OS/2`, `post`) |
| `FileName` | `string` | The original file name, or the name that the caller gave to the bytes |
| `License` | `string` | The SPDX license identifier; `NOASSERTION` for a face from a file or bytes |
| `FaceIndex` | `int` | The zero-based index of the face in its font file (0 unless a collection) |
| `FilePath` | `string?` | The absolute path of the font file; null for an embedded face and for bytes |
| `SubfamilyName`, ... | various | `WeightClass`, `IsFixedPitch`, `IsSerif`, `FsType`, `IsEmbeddable` from `_header` |

Invariants: the family, the file name, and the license are never null or empty (the family of an alias is not white
space either); `FaceIndex` is not negative; every property is fixed at construction or computed once from immutable
data; a face over bytes holds a private copy of the array. The resource of an embedded face is looked up only when data
is requested; a face from a file or from bytes has read its header before it exists.

`IFontDataSource` has these members: `Stream Open()`, which returns a new, independent, seekable, read-only stream over
the whole font file; `string Identity`, the identity of the font file; and `bool IsSameData(IFontDataSource other)`,
which says whether another source describes the same font file. `ResourceFontSource` opens the manifest resource
(`FontFace.OpenResource`); `FileFontSource` opens a `FileStream` with read, write, and delete sharing and
`FileOptions.RandomAccess`; `BytesFontSource` returns a non-writable `MemoryStream` over its private copy. Sources are
immutable and are shared by the faces of one collection (and by the aliases of a face).

#### Identity

A face is a value (`IEquatable<FontFace>`): `Equals` is true for the same object, and otherwise for the same face index
over the same data. What "the same data" means is decided by the source, through its `Identity` string and
`IsSameData`:

- `ResourceFontSource`: the identity is `resource:{assembly full name}!{resource name}`; the same data is the same
  assembly name and resource name, so the bundled faces (singletons) equal themselves and a face that names the same
  resource.
- `FileFontSource`: the identity is `file:{full path}`, folded to upper case where paths ignore case; the same data is
  the same normalized absolute path, compared by `FontPathIdentity` (ignoring case on Windows and macOS, exactly
  elsewhere: the rule that `FontDirectoryScanner` uses to report a file once). The file is never read.
- `BytesFontSource`: the identity is `bytes:{SHA-256 of the content}:{length}`; the same data is the same source
  object (no computation), else the same length and the same SHA-256, which each source computes once, lazily, under
  `Lazy<T>`.

`DataKey` is the identity plus `#{FaceIndex}`; two faces are equal exactly when their keys are equal, so a consumer can
use the key where a string key is wanted and the face itself where an object key is; `GetHashCode` is the ordinal hash
of the key. Decisions, and why:

- **A file face and a bytes face of equal content are not equal.** Deciding it would read the file (and hash it) on
  every comparison, a file can change between two reads, and the two have different lifetimes (`Open` of a file face
  reads the disk). A consumer that mixes them has two cache entries, which is correct and cheap.
- **The family is not part of the identity.** The identity is that of the font data and the face in it: the consumers
  cache the objects they build from the font (a parsed TrueType font, an embedded PDF font) by it, and an alias must hit
  the cache entry of its original. An alias is also the same face for the fallback chain: a chain that holds the face
  does not offer the alias as a fallback for it, and `Append` and `Prepend` do not add it again.
- **Bytes are compared by content, not by array.** Two `FromBytes` calls over arrays with the same content are the same
  font; the array is copied, so equal content stays equal. The comparison rejects without hashing when it can (a
  different kind of source, a different length, the same source object) and never hashes on every call: the SHA-256 of
  the copy is computed once by the source, shared by all its faces (a collection read from bytes hashes once), and is
  also the `Sha256` of the face.
- **Cheap and thread-safe.** Resource and file identities are strings built once; `Lazy<T>` with its default
  thread-safety mode publishes the identity and the checksum of bytes once for all threads; `DataKey` is a benign-race
  cache of an immutable string.

`IsSameData` replaces the earlier internal `IsSameFace` helper, which compared the byte array by reference; the
FontSelection subsystem now calls `Equals`. The behavior of the chain exclusion is the same for the cases that worked
before and now also holds for separate copies of equal bytes and for aliases.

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

The copy is deliberate and stays: a `FromBytes(ReadOnlyMemory<byte>)` overload and an overload that takes ownership of
the array were evaluated and **not added**. `ReadOnlyMemory<byte>` needs the System.Memory package on .NET Standard 2.0
(a new shipped dependency, which this library avoids), and an array that the caller still holds could be changed after
the face has hashed it for its identity, which would silently break `DataKey` and `Equals` and the immutability that
the whole library promises; a font is read once per document, so the copy costs little.

#### WithFamily(string)

Validates the name (null: `ArgumentNullException`; empty or white space: `ArgumentException`) and returns the face
itself when the name is already the family (compared exactly), and otherwise a new face made by the private copy
constructor: the same source, face index, flags, file name, license, file path, header (`Lazy`), length, checksum,
character-map cache, and `DataKey`, with the new `Family` and the `OriginalFamily` of the original. Nothing is read or
computed again, and the original is untouched. The alias is not trimmed; selection compares family names ignoring case.
A `FontCollection` checks uniqueness by `Family`, so a face and its alias can share a collection, and two different
fonts with one alias and style cannot; a chain keeps only the first of a face and its aliases, because they are equal.

Alternatives for the family alias: a `family` parameter on `FromBytes` and `FromFile` (and `ReadFaces`) was not added
because `WithFamily` covers every origin (a scanned face, a collection member, a bundled face) with one member and a
parameter would cover only the factories; the parameters can be added later without breaking anything.

#### Equals(FontFace?), Equals(object?), GetHashCode()

`Equals` is `other is not null && (ReferenceEquals(this, other) || (FaceIndex == other.FaceIndex &&
_source.IsSameData(other._source)))`; `GetHashCode` is `StringComparer.Ordinal.GetHashCode(DataKey)`. See *Identity*.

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
`_cmapCache.Table` field, then takes the cache's lock, checks again, opens a stream from the source, and calls
`SfntHeaderReader.ReadCmapTable`. The result is published to `_cmapCache.Table`. A failure that will repeat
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
digits (the format of the provenance documents), once; a face over bytes takes the checksum from its source, which
computed it once for the identity. For a face of a collection all four describe the whole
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
and the .NET base class library (`System.Reflection`, `System.Security.Cryptography`, `System.IO`,
`System.Runtime.InteropServices` for the platform of the path rule). It has no other
dependency.

### Callers

The font packages create one `FontFace` per embedded font (for example `LiberationFonts` in the Fonts Liberation
system), and applications call its members, including the factory methods for fonts of their own. Within the core
library, `FontCollection` holds faces and calls the internal `OpenResource` method, and `FontDirectoryScanner` creates
faces through the internal `Create` method.
