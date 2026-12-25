## FontFace

![Fonts Structure](FontsView.svg)

The `FontFace` class describes one font face and gives read-only access to its font file, whether the font is embedded
in an assembly, lies in a file, or is held in memory. It is a software unit of the Fonts system (the core library). The
internal helper types in `FontDataSource.cs` (`IFontDataSource` and its three implementations) belong to this unit.

### Purpose

`FontFace` is the description of one face of a font file: for a font package it is the family, the weight (or the bold
flag, which stands for a weight), the italic flag, the original file name, and the SPDX license identifier that the
package declares for a font that it embeds as a manifest resource; for a font that comes from a file or from bytes it is
what the font itself declares in its header tables. In both cases it adds the way to get at the bytes and the properties
that a consumer needs to select a face (subfamily, weight, weight class, fixed pitch, serif, embedding permission) and
to ask which characters the face has. Its single responsibility is to turn "a font file and the number of a face in it"
into a safe, uniform handle that consumers can select, open, measure, query, and verify, without ever changing the font
data. Reading the header tables is delegated to the SfntReading subsystem; `FontFace` decides when to read (eagerly or
lazily), what to cache, and which failures to report.

### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `_source` | `IFontDataSource` | Where the bytes come from: resource, file, or private copy of bytes |
| `_header` | `Lazy<SfntFaceInfo>` | The header metadata: known for a file or bytes face, lazy if embedded |
| `_length` | `Lazy<long>` | The length of the font file, computed once on first use |
| `_sha256` | `Lazy<string>` | The lowercase hexadecimal SHA-256 checksum, computed once |
| `_cmapCache` | `CmapCache` | The parsed character map and the lock of its first read; shared by the copies |
| `Family` | `string` | The name that selection uses: declared, from the `name` table, the file name, or the alias |
| `OriginalFamily` | `string` | The family name the face was created with; unchanged by `WithFamily` and `WithStyle` |
| `Weight` | `int` | The effective weight, 1 to 1000: declared, from the font, or set by `WithStyle` |
| `IsBold` | `bool` | Derived, never stored: `Weight >= 600` |
| `IsItalic` | `bool` | Declared or derived from the font (`head`, `OS/2`, `post`), or set by `WithStyle` |
| `FileName` | `string` | The original file name, or the name that the caller gave to the bytes |
| `License` | `string` | The SPDX license identifier; `NOASSERTION` for a face from a file or bytes |
| `FaceIndex` | `int` | The zero-based index of the face in its font file (0 unless a collection) |
| `FilePath` | `string?` | The absolute path of the font file; null for an embedded face and for bytes |
| `SubfamilyName`, ... | various | `WeightClass`, `IsFixedPitch`, `IsSerif`, `FsType`, `IsEmbeddable` from `_header` |

Invariants: the family, the file name, and the license are never null or empty (the family of an alias is not white
space either); `FaceIndex` is not negative; `Weight` is from 1 to 1000 and `IsBold` is `Weight >= 600` always; every
property is fixed at construction or computed once from immutable
data; a face over bytes holds a private copy of the array. The resource of an embedded face is looked up only when data
is requested; a face from a file or from bytes has read its header before it exists.

The weight scale constants (`MinWeight` 1, `MaxWeight` 1000, `RegularWeight` 400, `BoldWeight` 700, and the
`BoldThreshold` 600 of `IsBold`) are internal to the unit and are used by the selection units, together with the
internal `RequireWeight`, which refuses a weight outside the scale with `ArgumentOutOfRangeException`, so that every
weight argument of the library is validated the same way.

`IFontDataSource` has these members: `Stream Open()`, which returns a new, independent, seekable, read-only stream over
the whole font file; and `bool IsSameData(IFontDataSource other)`, which says whether another source describes the same
font file. `ResourceFontSource` opens the manifest resource
(`FontFace.OpenResource`); `FileFontSource` opens a `FileStream` with read, write, and delete sharing and
`FileOptions.RandomAccess`; `BytesFontSource` returns a non-writable `MemoryStream` over its private copy. Sources are
immutable and are shared by the faces of one collection (and by the family and style copies of a face).

#### Identity

A face is a value (`IEquatable<FontFace>`): `Equals` is true for the same object, and otherwise for the same face index,
the same `Family` (compared with `StringComparison.OrdinalIgnoreCase`), the same `Weight` and `IsItalic`, and the same
data. What "the same data" means is decided by the source, through `IsSameData`:

- `ResourceFontSource`: the same data is the same `Assembly` and the same resource name (ordinal), so the bundled faces
  (singletons) equal themselves and a face that names the same resource.
- `FileFontSource`: the same data is the same normalized absolute path, compared by `FontPathIdentity.Comparer`
  (ignoring case on Windows and macOS, exactly elsewhere: the rule that `FontDirectoryScanner` uses to report a file
  once). The file is never read.
- `BytesFontSource`: the same data is the same source object (no computation), else the same length and the same
  SHA-256, which each source computes once, lazily, under `Lazy<T>`.

`GetHashCode` combines the face index, `StringComparer.OrdinalIgnoreCase.GetHashCode(Family)`, `Weight`, and `IsItalic`
by hand (`System.HashCode` does not exist on .NET Standard 2.0 and .NET Framework, and the Polyfill package does not
provide it): it performs no I/O, never computes a checksum, and never throws, so faces of one family and style over
different data share a hash code and `Equals` tells them apart. Decisions, and why:

- **A file face and a bytes face of equal content are not equal.** Deciding it would read the file (and hash it) on
  every comparison, a file can change between two reads, and the two have different lifetimes (`Open` of a file face
  reads the disk). A consumer that mixes them has two cache entries, which is correct and cheap.
- **The family, the weight, and the italic flag are part of the identity.** They are what selection sees, and two faces
  over one font file
  that differ in them are different values to a consumer that maps a face to a role (a theme slot). A renderer that
  caches one font object for each font file can key its cache by the face when it makes its faces the same way each
  time (the same bytes, the same `WithFamily`, the same `WithStyle` give equal faces), or by the font data through its
  own key. The owner of the API chose this over an identity of the font data alone. The weight replaced the bold flag
  in the identity: two faces have the same bold flag and the same weight or neither, so every face that was equal is
  still equal, and faces of one family that differ only in weight (Light and Regular) are now different values.
- **The font data alone is still needed, and stays internal.** `IsSameData(FontFace)` is true for the same face index
  over the same data whatever the family and the style. The fallback chain uses it (not `Equals`) to skip the primary
  face (`GetCandidates`, `GlyphFallback.Resolve`) and not to add the same font to a chain twice (`Append`, `Prepend`,
  and the constructors), so a copy under another family or style is still recognized as the face that the caller chose.
- **Bytes are compared by content, not by array.** Two `FromBytes` calls over arrays with the same content have the same
  font data; the array is copied, so equal content stays equal. The comparison rejects without hashing when it can (a
  different kind of source, a different length, the same source object, a different index, family, or style) and never
  hashes on every call: the SHA-256 of the copy is computed once by the source, shared by all its faces (a collection
  read from bytes hashes once, and a copy made by `WithFamily` shares the source), and is also the `Sha256` of the face.
  `FontFace.IsChecksumComputed` is an internal seam that lets a test prove it.
- **Cheap and thread-safe.** `Lazy<T>` with its default thread-safety mode publishes the checksum of bytes once for all
  threads.

The previous internal `IsSameFace` helper compared the byte array by reference; `IsSameData` replaces it.

The bound `MaxFacesPerFile` (1024) limits the number of faces that `ReadFaces` returns.

### Key Methods

#### FontFace(Assembly, string, string, bool, bool, string, string) and FontFace(Assembly, string, string, int, bool, string, string)

Validates the arguments (`ArgumentNullException.ThrowIfNull` for the assembly, `ArgumentException.ThrowIfNullOrEmpty`
for the strings, and, for the second constructor, `RequireWeight` for the weight, which refuses a weight outside 1 to
1000 with `ArgumentOutOfRangeException`) in a static helper that also creates the `ResourceFontSource`, then chains to
the private constructor. No resource is read. The declared family and style are kept as given. The constructor with a
bold flag declares the weight 700 for `true` and 400 for `false`; the constructor with a weight declares the weight that
it is given (a Light 300, an ExtraBold 800), and `IsBold` follows (`Weight >= 600`). The weight is declared and not read
from the font, so that constructing the faces of a collection stays free of I/O; the tests of every font package prove
that the declared weight is the `usWeightClass` of the font.

#### Weight and IsBold

`Weight` is a stored property; `IsBold` is the expression `Weight >= 600` (the semibold boundary of CSS and of the
`usWeightClass >= 600` rule of `StyleTable`), so the two can never disagree. The factories set `Weight` from the font:
the weight class (`SfntFaceInfo.WeightClass`), corrected where it disagrees with the bold flag that `StyleTable` derived
(`head.macStyle`, `OS/2.fsSelection`, and the weight class together): a font that is flagged bold with a class below
600 gets 700, and a font that is not flagged bold with a class of 600 or more (which `StyleTable` does not produce, as
the class alone makes a face bold) would get 400. `WeightClass` itself is untouched: it stays the declaration of the
font, and `Weight` is the label that selection uses, so `WithStyle` can change one and not the other.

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
the face has hashed it for its identity, which would silently break `Equals` and the immutability that
the whole library promises; a font is read once per document, so the copy costs little.

#### WithFamily(string)

Validates the name (null: `ArgumentNullException`; empty or white space: `ArgumentException`) and returns the face
itself when the name is already the family (compared exactly), and otherwise a new face made by the private copy
constructor: the same source, face index, weight, italic flag, file name, license, file path, header (`Lazy`), length,
checksum, and
character-map cache, with the new `Family` and the `OriginalFamily` of the original. Nothing is read or computed again,
and the original is untouched. The alias is not trimmed; selection compares family names ignoring case. A
`FontCollection` checks uniqueness by `Family` and style, so a face and its alias can share a collection, and two
different fonts with one alias and style cannot; a chain keeps only the first of a face and its aliases, because it
compares the font data.

Alternatives for the family alias: a `family` parameter on `FromBytes` and `FromFile` (and `ReadFaces`) was not added
because `WithFamily` covers every origin (a scanned face, a collection member, a bundled face) with one member and a
parameter would cover only the factories; the parameters can be added later without breaking anything.

#### WithStyle(bool, bool) and WithStyle(int, bool)

`WithStyle(int weight, bool italic)` validates the weight (`RequireWeight`: `ArgumentOutOfRangeException` outside 1 to
1000), returns the face itself when it has that weight and italic flag already, and otherwise a new face through the
same private copy constructor with the given `Weight` and `IsItalic`, the same family and `OriginalFamily`, and
everything shared as for `WithFamily`. `WithStyle(bool bold, bool italic)` computes the weight and then acts the same
way: when `bold` equals `IsBold` the weight is kept (so `Light.WithStyle(false, false)` is the same face, and
`ExtraBold.WithStyle(true, false)` is the same face), and when it differs the weight is 700 for `true` and 400 for
`false`; the result for a face that has one weight for each flag (every face before weights existed) is what it always
was. Every selection reads `Weight` and `IsItalic` of the face (`FontCollection`, `SystemFontCatalog.FindInFamily`, the
resolver sources, and the stage choice of the chain for the style of a primary), so the override is what they see; the
properties that describe the font data (`SubfamilyName`, `WeightClass`, `IsFixedPitch`, `IsSerif`, `FsType`) are not
changed, and nothing is synthesized. The two calls commute with `WithFamily`: the result of
`WithFamily(a).WithStyle(b, i)` equals the result of `WithStyle(b, i).WithFamily(a)`. The style exists because a theme
assigns the style of a font by the slot in which the file is listed, whatever the file declares, and a theme with a
light or a black font labels it by weight.

#### Equals(FontFace?), Equals(object?), GetHashCode()

`Equals` is `other is not null && (ReferenceEquals(this, other) || (FaceIndex == other.FaceIndex && Weight ==
other.Weight && IsItalic == other.IsItalic && Family equals other.Family ignoring case && _source.IsSameData(
other._source)))`; `GetHashCode` is the hand-written combination of the face index, the family hash (ignoring case),
the weight, and the italic flag. See *Identity*.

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
mode, so one read serves all threads). `IsEmbeddable` is `StyleTable.AllowsEmbedding(FsType)`: the OpenType rule that of
the usage permissions (`fsType` bits 1 to 3) the least restrictive one applies, so the restricted-license bit forbids
embedding only without the preview-and-print and editable bits, and the bitmap-only bit (bit 9) always forbids it; the
reserved bit 0 and the no-subsetting bit (bit 8) do not change the result (a consumer that subsets reads bit 8 from
`FsType`). The specification says that fonts of version 3 or later `OS/2` tables must set at most one of bits 1 to 3,
and that the older versions may rely on the least restrictive one; the library applies the rule to every table version,
as PdfKit does (it accepts fonts such as Engravers MT, `fsType` 14), while CanvasNet does not read `fsType` at all.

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
without its extension when the font has none, the weight is the weight class of the font corrected to agree with the
bold flag (see *Weight and IsBold*), and the license is `NOASSERTION`. The factory methods and `ReadMembers`
use it, and so does `FontDirectoryScanner` of the FontDiscovery subsystem, which reads the faces of a file through one
open stream under a bound on the number of faces and so cannot call `ReadFaces` (whose cap and failure rules are
different).

### Error Handling

Argument errors are detected at the call and propagate uncaught (`ArgumentNullException` for null,
`ArgumentException` for an empty string, `ArgumentOutOfRangeException` for a negative face index and for a weight
outside 1 to 1000); no state is created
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
