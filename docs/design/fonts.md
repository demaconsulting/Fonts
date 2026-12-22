# System Design

This document provides the system-level design for Fonts, the core library of the DEMA Consulting font packages
(NuGet package `DemaConsulting.Fonts`).

![Fonts Structure](FontsView.svg)

## Architecture

The core library describes font faces and collections of them. It contains no font data: the font packages (see
*Fonts Liberation System Design* and the other font systems) embed the fonts in their own assemblies and use this
library to describe and expose them. Applications use the same `FontFace` type for fonts of their own (a font file on
disk or the bytes of one). The system consists of two units and two subsystems:

- **FontFace Unit**: one font face, embedded, from a file, or from bytes: family, style flags, file name, SPDX license
  identifier, the header metadata of the font (subfamily, weight class, fixed pitch, serif, embedding permission),
  the question "does this face have a glyph for this character", and read-only access to the font file with its length
  and SHA-256 checksum
- **FontCollection Unit**: a named, immutable set of faces that finds a face by family and style and carries the license
  text and the provenance document
- **SfntReading Subsystem** (internal): the reader of font files. It finds the tables of a TrueType or OpenType file and
  of every face of a TrueType Collection and reads the descriptive metadata and the character coverage of a face from
  them. It is the only code that knows the binary layout of a font file, and it treats every file as untrusted input:
  malformed data is reported as `InvalidDataException` and nothing else
- **FontDiscovery Subsystem**: the discovery of fonts that are not part of a font package. `FontDirectoryScanner` (with
  `FontScanLimits`) finds the fonts in directory trees that the caller names, in a deterministic order, within bounds,
  tolerant of every failure and safe against links, and `SystemFontCatalog` is the **opt-in** discovery of the fonts
  that are installed on the operating system (nothing reads them until the caller asks) with the matching of a family
  name and style, optionally only among faces whose license allows embedding. Everything found is a `FontFace`

`FontCollection` uses `FontFace` (it holds faces and reads its own text resources through the same resource-opening
code); `FontFace` uses the SfntReading subsystem to read the header of a font; the FontDiscovery subsystem uses
`FontFace` and the SfntReading subsystem to describe the fonts that it finds. The SfntReading subsystem depends only on
the .NET base class library. See *SfntReading Design* and *FontDiscovery Design* for the subsystems.

## External Interfaces

The system exposes the following public API, in the namespace `DemaConsulting.Fonts`, to the font packages and to
applications:

- **FontFace(Assembly assembly, string resourceName, string family, bool isBold, bool isItalic, string fileName, string
  license)**: Constructor; describes a font file embedded as a manifest resource of `assembly`. Throws
  `ArgumentNullException` for a null argument and `ArgumentException` for an empty string.
- **FontFace.FromFile(string path, int faceIndex = 0)**, **FontFace.FromBytes(byte[] data, string name, int faceIndex =
  0)**: Describe one face of a font file on disk or of the bytes of a font file; the header is read at once; the bytes
  are copied. Malformed font data (also a face index that is not a face of the data) is `InvalidDataException`; a bad
  argument is `ArgumentNullException`, `ArgumentException`, or `ArgumentOutOfRangeException`; the file stream exceptions
  pass through for a file that cannot be read.
- **FontFace.ReadFaces(string path)**, **FontFace.ReadFaces(byte[] data, string name)**: Every readable face of a font
  file or collection (at most 1024), each addressed by `FaceIndex`
- **FontFace.Family, IsBold, IsItalic, FileName, License**: Read-only description of the face (`License` is
  `NOASSERTION` for a font from a file or from bytes)
- **FontFace.FaceIndex, FilePath**: The index of the face in its font file; the absolute path of its file (null for an
  embedded face and for a face from bytes)
- **FontFace.SubfamilyName, WeightClass, IsFixedPitch, IsSerif, FsType, IsEmbeddable**: The header metadata of the font
  (`IsSerif` is null when the font does not say); read at once for a face from a file or from bytes and on first use for
  an embedded face
- **FontFace.Covers(int codePoint)**: Whether the font has a glyph for the code point; never throws
- **FontDirectoryScanner.Scan(IEnumerable\<string\> directories, FontScanLimits? limits = null, bool trustLinkedFiles =
  false, CancellationToken cancellationToken = default)**: The faces of the font files in the directory trees, in a
  deterministic order and within the bounds; a missing, unreadable, or malformed directory, file, or collection member
  is skipped, a subdirectory that is a link is never followed; `ArgumentNullException` for a null list and
  `OperationCanceledException` for a canceled token
- **FontScanLimits**: The bounds of one scan (`MaxDirectories`, `MaxEntries`, `MaxFontFiles`, `MaxFaces`); each is at
  least one
- **SystemFontCatalog.Faces**: The faces of the fonts that are installed on the operating system; the first read scans
  the well-known font directories, once per process (this is the opt-in)
- **SystemFontCatalog.FindBestMatch(string familyNameHint, bool bold, bool italic, bool serif, bool fixedPitch, bool
  embeddableOnly = false)**: The face of the family in the closest style, else of the first present generic family;
  `null` when there is none
- **SystemFontCatalog.FindInFamily(IReadOnlyList\<FontFace\> faces, string family, bool bold, bool italic, bool
  embeddableOnly = false)**: The face of exactly that family (ignoring case) in the closest style, or `null`
- **FontFace.Length**: Length of the font file in bytes (computed once on first use)
- **FontFace.Sha256**: SHA-256 checksum of the font file as 64 lowercase hexadecimal characters (computed once)
- **FontFace.Open()**: A new, independent, seekable, read-only stream over the font file; throws
  `InvalidOperationException` when the resource does not exist
- **FontFace.ReadAllBytes()**: The font file as a new byte array
- **FontCollection(string name, IEnumerable\<FontFace\> faces, Assembly assembly, string licenseResourceName, string
  provenanceResourceName)**: Constructor; rejects null arguments, empty strings, an empty or null-containing face list,
  and two faces of the same family and style
- **FontCollection.Name, Faces**: The display name and the faces in their supplied order
- **FontCollection.Find(string family, bool bold, bool italic)**: The face with the family (ignoring case) and exact
  style, or `null`
- **FontCollection.LicenseText, Provenance**: The text of the embedded license and provenance resources

| Interface | Direction | Format | Constraints |
| --- | --- | --- | --- |
| `FontFace(...)` | Inbound | Constructor call | Non-null arguments; non-empty strings |
| `FontFace.FromFile`, `ReadFaces(path)` | Inbound/Outbound | Path / face(s) | Non-empty path; index >= 0 |
| `FontFace.FromBytes`, `ReadFaces(bytes)` | Inbound/Outbound | Bytes, name / face(s) | Non-null data; non-empty name |
| `FontFace.Open()` | Outbound | `Stream` (read-only, seekable) | Resource or file must exist |
| `FontFace.ReadAllBytes()` | Outbound | `byte[]` | Resource or file must exist |
| `FontFace.Length`, `FontFace.Sha256` | Outbound | `long`, lowercase hex `string` | Resource or file must exist |
| `FontFace.SubfamilyName`, ... | Outbound | `string`, `int`, `bool`, `bool?` | Embedded face: a font |
| `FontFace.Covers(...)` | Inbound/Outbound | `int` / `bool` | Any value; never throws |
| `FontDirectoryScanner.Scan(...)` | Inbound/Outbound | Directories / faces | Roots in order; never fails on content |
| `SystemFontCatalog.Faces` | Outbound | `IReadOnlyList<FontFace>` | Opt-in; scanned once per process |
| `SystemFontCatalog.FindBestMatch` | Inbound/Outbound | Hint / `FontFace` or `null` | Two tiers; no bundled fonts |
| `FontCollection(...)` | Inbound | Constructor call | At least one face; no duplicate family and style |
| `FontCollection.Find(...)` | Inbound/Outbound | Method call / `FontFace` or `null` | Family non-null, non-empty |
| `FontCollection.LicenseText`, `Provenance` | Outbound | UTF-8 `string` | Resource must exist |

## Dependencies

The core library has no runtime OTS items and no Shared Packages: it is implemented exclusively against the .NET Base
Class Library (assembly resources, `System.IO`, `System.Security.Cryptography`, `System.Text`). Its package references
(analyzers, SourceLink, SbomMark, Polyfill, and ApiMark) are private build-time assets that do not flow to consumers.
Polyfill is source-only (compiled into the assembly) and supplies newer .NET APIs on `netstandard2.0`. ApiMark generates
the Markdown API reference shipped in the package's `api/` folder from the XML documentation comments; the namespace
page comes from the internal `NamespaceDoc` class in `NamespaceDoc.cs`. The OTS tools that build, test, and document the
library never ship; they are the parts of the `Toolchain` described in *OTS Integration Design*.

## Risk Control Measures

N/A - the core library is a passive data-access library with no safety-critical functionality requiring risk control
measures (IEC 62304 §5.3.3).

## Data Flow

**Construction path:**

1. **Input**: A font package passes the assembly, the resource name, and the description of each font to `FontFace`,
   then the faces and the names of the license and provenance resources to `FontCollection`
2. **Validation**: Both constructors reject null arguments and empty strings; `FontCollection` also rejects an empty
   face list, a null face, and two faces of the same family and style
3. **Storage**: The arguments are stored; no resource is read

**Data path:**

1. **Input**: A request for the stream, bytes, length, checksum, license text, or provenance
2. **Lookup**: The manifest resource is opened from the assembly; a missing resource is reported as
   `InvalidOperationException` naming the resource
3. **Processing**: Length and checksum are computed once and cached (`Lazy<T>`, thread-safe); the text resources are
   decoded as UTF-8 once and cached
4. **Output**: A new read-only stream or byte array per request; the cached values otherwise

**Find path:** `Find` compares the family (ignoring case) and both style flags with each face and returns the match or
`null`; it never synthesizes or substitutes a face.

**Font file reading path (internal):** font bytes (or a stream) enter the SfntReading subsystem, which validates the
table directory against the length of the data, then reads only the tables that it needs (names, style, coverage); the
results are plain values. A malformed file stops the path with `InvalidDataException`. For a face from a file or from
bytes, `FontFace` runs this path when the face is created (a file is opened, read, and closed again; bytes are copied
first), so a malformed font fails at the factory method. For an embedded face it runs on first use of a header member,
and for coverage on the first `Covers` call; the result is cached. A failure to read the character map is reported as
"not covered", and only a failure that will repeat is cached.

**Discovery path:** the roots that the caller names (or, when the caller opts in by using `SystemFontCatalog`, the
well-known font directories of the platform) enter the FontDiscovery subsystem, which lists each directory once, in a
deterministic order and within the bounds, skipping links to directories; for each font file it reads the headers of
every face through the SfntReading subsystem and creates a `FontFace` that keeps only the path. A directory, file, or
face that cannot be read is skipped. The faces leave in traversal order; the catalog keeps them for the life of the
process and matches a family name and style against them.

## Design Constraints

- **Small API**: only face description, data access, lookup, and discovery of fonts; text shaping stays in the consuming
  libraries
- **System fonts are opt-in**: the library never reads the fonts of the machine unless the caller uses
  `SystemFontCatalog`, so the result of every other API is the same on every machine
- **Deterministic discovery**: the same directory tree always gives the same faces in the same order, and a scan is
  bounded whatever the tree contains
- **Unmodified data**: the library never changes font bytes; every request returns the embedded bytes exactly
- **Untrusted input**: font files are parsed as untrusted binary data; every offset and count read from a file is
  checked against the length of the data before it is used, and a malformed file is reported as `InvalidDataException`
- **Immutability and thread safety**: all types are immutable after construction; lazily computed values are computed
  once, also under concurrent first access
- **Compliance**: All functionality must be traceable to requirements
- **Quality**: Zero warnings, full test coverage, complete documentation
- **Portability**: Only Base Class Library APIs available on every target framework are used

### Platform Support

The library targets the following frameworks, enabling broad compatibility across modern .NET runtimes and legacy
environments. The font packages target `netstandard2.0` only. A font is embedded in the assembly of every target
framework, so a package with five target frameworks would carry each font five times (the Liberation package would grow
from about 2.5 MB to about 12 MB). Every supported framework (.NET Framework 4.8.1 and .NET 8 to 11) can use a
`netstandard2.0` assembly, so one embedding serves all consumers; this library is what they all depend on.

| Target Framework | Runtime / Environment |
| --- | --- |
| `netstandard2.0` | .NET Standard 2.0 (implemented by .NET FX 4.8.1+) |
| `net8.0` | .NET 8 LTS |
| `net9.0` | .NET 9 |
| `net10.0` | .NET 10 LTS |
| `net11.0` | .NET 11 |

The library is supported on Windows (primary developer and CI platform), Linux (CI/CD and containerized environments),
and macOS (developer workstations using Apple platforms). Portability is achieved by restricting the implementation
exclusively to Base Class Library APIs; no platform-specific native interop or OS-specific APIs are used.

### Integration Patterns

- **NuGet Packaging**: One package per `src/` project, all released together with one shared version; every font package
  has a package dependency on this package of the same version
- **CI/CD Integration**: Automated build, test, and quality validation
- **Requirements Traceability**: All features linked to passing tests
- **Review Management**: Systematic file review using ReviewMark patterns
