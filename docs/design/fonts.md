# System Design

This document provides the system-level design for Fonts, the core library of the DEMA Consulting font packages
(NuGet package `DemaConsulting.Fonts`).

![Fonts Structure](FontsView.svg)

## Architecture

The core library describes font faces and collections of them. It contains no font data: the font packages (see
*Fonts Liberation System Design* and the other font systems) embed the fonts in their own assemblies and use this
library to describe and expose them. Applications use the same `FontFace` type for fonts of their own (a font file on
disk or the bytes of one). The system consists of two units and two subsystems:

- **FontFace Unit**: one font face, embedded, from a file, or from bytes: family, weight and style flags, file name,
  SPDX license identifier, the header metadata of the font (subfamily, weight class, fixed pitch, serif, embedding
  permission), the question "does this face have a glyph for this character", and read-only access to the font file with
  its length and SHA-256 checksum
- **FontCollection Unit**: a named, immutable set of faces that finds a face by family and style or weight and carries
  the license text and the provenance document
- **SfntReading Subsystem** (internal): the reader of font files. It finds the tables of a TrueType or OpenType file and
  of every face of a TrueType Collection and reads the descriptive metadata and the character coverage of a face from
  them. It is the only code that knows the binary layout of a font file, and it treats every file as untrusted input:
  malformed data is reported as `InvalidDataException` and nothing else
- **FontDiscovery Subsystem**: the discovery of fonts that are not part of a font package. `FontDirectoryScanner` (with
  `FontScanLimits`) finds the fonts in directory trees that the caller names, in a deterministic order, within bounds,
  tolerant of every failure and safe against links, and `SystemFontCatalog` is the **opt-in** discovery of the fonts
  that are installed on the operating system (nothing reads them until the caller asks) with the matching of a family
  name and style or weight (the matching of CSS Fonts Level 4), optionally only among faces whose license allows
  embedding. Everything found is a `FontFace`
- **FontSelection Subsystem**: the choice of fonts. `GenericFontFamilies` reads a CSS font-family list and classifies
  the generic keywords, `FontFallbackChain` assembles the fonts that a program ships into one deterministic chain
  (Liberation, Noto Sans, Noto Sans Math, Noto Sans Symbols, Noto Sans Symbols 2, Noto Emoji), `GlyphFallback` finds the
  face that draws a character that the chosen face lacks, and `FontResolver` resolves a family list and a weight (or the
  bold flag) and the italic flag to a face. It selects faces and shapes no text

`FontCollection` uses `FontFace` (it holds faces and reads its own text resources through the same resource-opening
code); `FontFace` uses the SfntReading subsystem to read the header of a font; the FontDiscovery subsystem uses
`FontFace` and the SfntReading subsystem to describe the fonts that it finds; the FontSelection subsystem uses
`FontFace`, `FontCollection`, and the FontDiscovery subsystem. The SfntReading subsystem depends only on
the .NET base class library. See *SfntReading Design*, *FontDiscovery Design*, and *FontSelection Design* for the
subsystems.

### Chain Assembly Decision

The data packages reference the core library, so the core library cannot reference them (that would be a cycle) and has
no font data. Something outside the core must therefore name the fonts of the chain. Three ways were considered; the
first was chosen.

| Option | Advantages | Disadvantages | Decision |
| --- | --- | --- | --- |
| A. The caller passes the collections | No new package; one order | One line names the packages | Chosen |
| B. A seventh package with a ready chain | One reference | A new system; all fonts forced | Deferred |
| C. Self-registration by the packages | No wiring | Order depends on loading | Rejected |

**Option A** (chosen): the caller passes the font collections to `FontFallbackChain.CreateStandard`, and the core
defines the standard order once. No new package is needed; one place defines the order, so every consumer chooses
identically; the consumer references only the packages it ships; the result is deterministic and easy to test; theme and
system faces join through `Append` and `Prepend`. The cost is that the consumer writes one line that names the
collections (five package references for the full chain).

**Option B** (deferred): a seventh package, `DemaConsulting.Fonts.Standard`, with a ready-made chain would give the
consumer one reference. It would be a new system to maintain (requirements, design, verification, SysML2, review sets,
SBOM and package assertions) and would force all five font packages (about 6.7 MB of fonts) on every user. It would be
about 30 lines that call `CreateStandard`, so nothing is lost by waiting.

**Option C** (rejected): self-registration by the data packages (a module initializer or an assembly scan) needs no
wiring, but the order and the members of the chain would depend on which assemblies are loaded and when, it is fragile
under trimming and ahead-of-time compilation, it needs global mutable state, and it cannot be tested in isolation.

Consequences of the chosen option: the order of the chain is part of the contract of the library and is verified against
the real fonts by the system tests (see *System Verification*); a collection that the program does not ship is simply
absent from the chain; the family names of the data packages are part of that contract (a rename fails a system test);
and the system fonts are never part of a chain unless the caller adds them.

The character coverage of the real fonts decides the order in practice, and it differs from what one might assume. Where
several families cover a character, the earliest stage draws it: U+2211 (summation) is covered by all three Liberation
families and so is drawn by Liberation, not by Noto Sans Math; U+2713 (check mark) is covered by Noto Sans Math and Noto
Sans Symbols 2, so Noto Sans Math draws it; U+221D and U+226B (proportional to, much greater than) only by Noto Sans
Math; U+2717 (ballot X) only by Noto Sans Symbols 2; U+2603 (snowman) by Noto Sans Symbols 2 and Noto Emoji, so Symbols
2 draws it; U+274C (cross mark) only by Noto Emoji; U+4E2D (a CJK ideograph) by none of the 17 fonts, so it stays
unresolved. The system tests assert exactly this table.

## External Interfaces

The system exposes the following public API, in the namespace `DemaConsulting.Fonts`, to the font packages and to
applications:

- **FontFace(Assembly assembly, string resourceName, string family, bool isBold, bool isItalic, string fileName, string
  license)**, **FontFace(Assembly assembly, string resourceName, string family, int weight, bool isItalic, string
  fileName, string license)**: Constructors; describe a font file embedded as a manifest resource of `assembly`, with a
  bold flag (the weight 700, or 400) or with a weight from 1 to 1000. Throw
  `ArgumentNullException` for a null argument, `ArgumentException` for an empty string, and
  `ArgumentOutOfRangeException` for a weight outside 1 to 1000.
- **FontFace.FromFile(string path, int faceIndex = 0)**, **FontFace.FromBytes(byte[] data, string name, int faceIndex =
  0)**: Describe one face of a font file on disk or of the bytes of a font file; the header is read at once; the bytes
  are copied. Malformed font data (also a face index that is not a face of the data) is `InvalidDataException`; a bad
  argument is `ArgumentNullException`, `ArgumentException`, or `ArgumentOutOfRangeException`; the file stream exceptions
  pass through for a file that cannot be read.
- **FontFace.ReadFaces(string path)**, **FontFace.ReadFaces(byte[] data, string name)**: Every readable face of a font
  file or collection (at most 1024), each addressed by `FaceIndex`
- **FontFace.Family, Weight, IsBold, IsItalic, FileName, License**: Read-only description of the face (`Weight` is the
  effective weight from 1 to 1000, and `IsBold` is `Weight >= 600`; `License` is
  `NOASSERTION` for a font from a file or from bytes)
- **FontFace.OriginalFamily**, **FontFace.WithFamily(string family)**, **FontFace.WithStyle(bool bold, bool italic)**,
  **FontFace.WithStyle(int weight, bool italic)**:
  The family name that the face was created with; the same font data under another family name, or in another bold and
  italic style or weight, by which selection finds it (the calls commute and read nothing)
- **FontFace.Equals**, **GetHashCode**, **IEquatable\<FontFace\>**: Equal for the same face index, family (ignoring
  case), weight, italic flag, and font data; the hash code uses the face index, the family, the weight, and the italic
  flag only
- **FontFace.FaceIndex, FilePath**: The index of the face in its font file; the absolute path of its file (null for an
  embedded face and for a face from bytes)
- **FontFace.SubfamilyName, WeightClass, IsFixedPitch, IsSerif, FsType, IsEmbeddable**: The header metadata of the font
  (`IsSerif` is null when the font does not say; `IsEmbeddable` applies the least restrictive of the `fsType` usage
  permissions); read at once for a face from a file or from bytes and on first use for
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
- **SystemFontCatalog.FindBestMatch(string? familyNameHint, bool bold, bool italic, bool serif, bool fixedPitch, bool
  embeddableOnly = false)**, **FindBestMatch(string? familyNameHint, int weight, bool italic, bool serif, bool
  fixedPitch, bool embeddableOnly = false)**: The face of the family in the closest style (or the nearest weight), else
  of the first present generic family; `null` when there is none
- **SystemFontCatalog.FindInFamily(IReadOnlyList\<FontFace\> faces, string family, bool bold, bool italic, bool
  embeddableOnly = false)**, **FindInFamily(IReadOnlyList\<FontFace\> faces, string family, int weight, bool italic,
  bool embeddableOnly = false)**: The face of exactly that family (ignoring case) in the closest style, by the matching
  of CSS Fonts Level 4 (the italic state first, then the nearest weight), or `null`
- **GenericFontFamilies.SplitFamilyList(string? cssFontFamily)**, **GenericFontFamilies.TryClassify(string? familyName,
  bool includeCommonAliases, out bool serif, out bool fixedPitch)**: The names of a CSS font-family list (quotes and
  backslash escapes decoded) and the design that a generic keyword or common alias stands for; no input throws
- **FontFallbackChain.CreateStandard(params FontCollection[] collections)**,
  **CreateStandard(IEnumerable\<FontCollection\>)**: The standard chain (Liberation, Noto Sans, Noto Sans Math, Noto
  Sans Symbols, Noto Sans Symbols 2, Noto Emoji) from the collections that the program ships, in any order; a missing
  collection is skipped
- **new FontFallbackChain(IEnumerable\<FontCollection\> stagesInOrder)**, **FontFallbackChain.Empty**,
  **StandardFamilyOrder**, **StageCount**, **Faces**: A chain in the order that the caller defines, the empty chain, and
  the description of a chain
- **FontFallbackChain.Append(IEnumerable\<FontFace\>)**, **Prepend(IEnumerable\<FontFace\>)**: A new chain with the
  faces of a caller (one stage for each family) after or before the stages
- **FontFallbackChain.FindDefault(bool serif, bool fixedPitch, bool bold, bool italic)**, **FindDefault(bool serif, bool
  fixedPitch, int weight, bool italic)**, **GetCandidates(FontFace
  primary)**, **GetCandidates(bool serif, bool fixedPitch, bool bold, bool italic)**, **GetCandidates(bool serif, bool
  fixedPitch, int weight, bool italic)**: The default face of the first
  stage; the best face of each stage for the design, weight, and style of a face, or of a font that is only described
  by its design and style flags or weight
- **GlyphFallback.NeedsGlyph(int)**, **IsIgnorable(int)**: Whether a code point is expected to have a visible glyph;
  whether it is invisible and zero width
- **GlyphFallback.Resolve(FontFace primary, int codePoint, FontFallbackChain chain)**: A `GlyphResolution` (the face and
  whether it covers the character); **GlyphFallback.FindMissing(FontFace primary, string text, FontFallbackChain
  chain)**: The distinct code points that no face covers, ascending; **GlyphFallback.SplitRuns(FontFace primary, string
  text, FontFallbackChain chain)**: The `GlyphRun` list (`Face`, `Start`, `Length`, `IsCovered`) of runs that each have
  one face
- **FontResolver(FontFallbackChain bundled, FontResolverOptions? options = null, CancellationToken cancellationToken =
  default)**, **Resolve(string? cssFamilyList, bool bold, bool italic, out string? failure)**, **Resolve(string?
  cssFamilyList, int weight, bool italic, out string? failure)**: A `ResolvedFont` (face, family, `FontSource`, style,
  and the `Weight` of the face) for a family list; never fails for the text, and refuses a weight outside 1 to 1000
- **FontResolverOptions**: `AdditionalFaces` (the named faces of the caller, such as a theme font: found by family name
  and style, never the default, not filtered by `EmbeddableOnly`), `AdditionalDirectories`, `UseSystemFonts` (the
  opt-in, false by default), `MapCommonAliasesToBundled`, `ScanLimits`, `EmbeddableOnly`, `MaxCachedRequests` (the
  bound of the request cache, 1,024 by default, 0 disables it)
- **FontFace.Length**: Length of the font file in bytes (computed on the first successful use, then cached)
- **FontFace.Sha256**: SHA-256 checksum of the font file as 64 lowercase hexadecimal characters (computed on the first
  successful use, then cached)
- **FontFace.Open()**: A new, independent, seekable, read-only stream over the font file; throws
  `InvalidOperationException` when the resource does not exist
- **FontFace.ReadAllBytes()**: The font file as a new byte array
- **FontCollection(string name, IEnumerable\<FontFace\> faces, Assembly assembly, string licenseResourceName, string
  provenanceResourceName)**: Constructor; rejects null arguments, empty strings, an empty or null-containing face list,
  and two faces of the same family, weight, and italic flag
- **FontCollection.Name, Faces**: The display name and the faces in their supplied order
- **FontCollection.Find(string family, bool bold, bool italic)**, **Find(string family, int weight, bool italic)**: The
  face with the family (ignoring case) and exact style flags (the nearest to 700 or 400 when several faces have them),
  or the exact weight, or `null`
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
| `FontFace.WithFamily`, `WithStyle` | Inbound/Outbound | Name, style / `FontFace` | Name not blank; weight 1-1000 |
| `FontFace.Equals`, `GetHashCode` | Outbound | `bool`, `int` | A file is never read; the hash reads no data |
| `FontDirectoryScanner.Scan(...)` | Inbound/Outbound | Directories / faces | Roots in order; never fails on content |
| `SystemFontCatalog.Faces` | Outbound | `IReadOnlyList<FontFace>` | Opt-in; scanned once per process |
| `SystemFontCatalog.Find...` | Inbound/Outbound | Hint / `FontFace` or `null` | Two tiers; no bundled fonts |
| `FontFallbackChain` factories | In and out | Collections or faces / chain | Fixed order; immutable |
| `GlyphFallback.Resolve`, `FindMissing`, `SplitRuns` | In and out | Face, character or text, chain | No input throws |
| `FontResolver.Resolve` | In and out | Family list, flag or weight / `ResolvedFont` | Never fails; weight 1-1000 |
| `GenericFontFamilies` split | In and out | CSS text / names | Any text |
| `FontCollection(...)` | Inbound | Constructor call | At least one face; no duplicate weight and style |
| `FontCollection.Find(...)` | Inbound/Outbound | Method call / `FontFace` or `null` | Family non-empty; weight 1-1000 |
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
   face list, a null face, and two faces of the same family, weight, and italic flag
3. **Storage**: The arguments are stored; no resource is read

**Data path:**

1. **Input**: A request for the stream, bytes, length, checksum, license text, or provenance
2. **Lookup**: The manifest resource is opened from the assembly; a missing resource is reported as
   `InvalidOperationException` naming the resource
3. **Processing**: Length and checksum are computed on the first successful use and then cached (`Lazy<T>` with
   `PublicationOnly`, thread-safe; a failure is not cached); the text resources are
   decoded as UTF-8 once and cached
4. **Output**: A new read-only stream or byte array per request; the cached values otherwise

**Find path:** `Find` compares the family (ignoring case) and the weight and italic flag (or both style flags) with each
face and returns the match or `null`; it never synthesizes or substitutes a face.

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

**Selection path:** a CSS family list enters `FontResolver`, which splits it with `GenericFontFamilies` and, for each
name in order, takes the first of: the default face of the design from the `FontFallbackChain` for a generic keyword, a
face of the additional faces of the caller (found by family name and style; never the default), the default face of the
design of a common alias (when asked, unless the chain holds a face of exactly that name), a face of the additional
directories (scanned once with the FontDiscovery subsystem), a face of the installed fonts (only when the caller opted
in), a face of the chain by family name; nothing found gives the default face of the chain. The face leaves as a
`ResolvedFont`. For a character that this face lacks, `GlyphFallback` asks the chain for the best face of each stage for
the design and style of the face and returns the first that covers the character, or reports that none does; `SplitRuns`
does this for a whole text and groups the characters into runs of one face. No step reads glyph outlines or shapes text.

## Design Constraints

- **Small API**: only face description, data access, lookup, discovery, and the selection of fonts; text shaping stays
  in the consuming libraries
- **System fonts are opt-in**: the library never reads the fonts of the machine unless the caller uses
  `SystemFontCatalog` or sets `FontResolverOptions.UseSystemFonts`, so the result of every other API is the same on
  every machine
- **Deterministic selection**: the order of the fallback chain is fixed by the library, whatever the order in which the
  caller names the font collections
- **Deterministic discovery**: the same directory tree always gives the same faces in the same order, and a scan is
  bounded whatever the tree contains
- **Unmodified data**: the library never changes font bytes; every request returns the embedded bytes exactly
- **Untrusted input**: font files are parsed as untrusted binary data; every offset and count read from a file is
  checked against the length of the data before it is used, no allocation is sized from a value of the file that is
  not bounded first (the reader refuses a table length above the bound that a real font never reaches, and a
  collection is read for at most 1024 faces), and a malformed file is reported as `InvalidDataException` and as no
  other exception. This is how the system requirements `Fonts-Core-MalformedFontData` and
  `Fonts-Core-MalformedFontOnlyInvalidData` are met
- **Header-only description**: a face is described from the header tables of its font file (the offset table, the table
  directory, the header parts of `head`, `maxp`, `name`, `OS/2`, and `post`) and its coverage from the `cmap` table
  (the BMP, full-repertoire, and Windows Symbol encodings); the glyph and metrics data are never read, so describing
  thousands of font files costs only their headers. This is how `Fonts-Core-FontIdentity` and `Fonts-Core-FontCoverage`
  are met (verified by `SfntReading_HeaderRead_LargeGlyphData_IsNotRead`)
- **Runtime-independent classification**: the classification of characters in `GlyphFallback` uses the Unicode data of
  the runtime through APIs that exist on .NET Standard 2.0 (`CharUnicodeInfo`, not `System.Text.Rune`), so that every
  supported runtime gives the same result (see the GlyphFallback design)
- **Face identity is a value**: two `FontFace` objects are equal (`Equals` and `GetHashCode`) when they have the same
  face index, family (ignoring case), weight, italic flag, and font data (the same embedded resource, the same file,
  or bytes with the same content); a file and bytes of equal content are different faces, because a file is never read
  to decide it (see the FontFace design). The hash code uses the face index, the family, the weight, and the italic flag
  only. The
  fallback chain compares the font data alone to leave the chosen face (and its copies under another family or style)
  out of its own candidates (`Fonts-Core-FallbackChainSelf`), and a consumer uses the value to cache what it builds from
  a face (`Fonts-Core-FaceIdentity`)
- **Immutability and thread safety**: all types are immutable after construction; lazily computed values are computed
  once, also under concurrent first access
- **Compliance**: All functionality must be traceable to requirements
- **Quality**: Zero warnings, full test coverage, complete documentation
- **Portability**: Only Base Class Library APIs available on every target framework are used

### Platform Support

The library targets the following frameworks, enabling broad compatibility across modern .NET runtimes and legacy
environments. The font packages target `netstandard2.0` only. A font is embedded in the assembly of every target
framework, so a package with three target frameworks would carry each font three times (the Liberation package would
grow from about 2.5 MB to about 7.5 MB). Every supported framework (.NET Framework 4.8.1, .NET 10, and .NET 11) can use
a `netstandard2.0` assembly, so one embedding serves all consumers; this library is what they all depend on.

| Target Framework | Runtime / Environment |
| --- | --- |
| `netstandard2.0` | .NET Standard 2.0 (implemented by .NET FX 4.8.1+) |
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
