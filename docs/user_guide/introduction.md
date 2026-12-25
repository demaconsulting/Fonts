# Introduction

The following diagram shows how an application uses the core library and the font packages, and where the font files,
the license text, and the provenance document live.

![Fonts architecture: an application uses the core library and the font packages, which embed the font files, the license text, and the provenance document](architecture.svg)

## Purpose

This document is the user guide for Fonts, DEMA Consulting's single source of bundled fonts for .NET libraries. Fonts is
one repository that builds seven NuGet packages with one shared version: the core library `DemaConsulting.Fonts` and six
font packages that embed OFL-licensed fonts as resources of their own assemblies. Libraries such as
PrintMark and CanvasNet use the packages instead of bundling their own copies of the same fonts.

## Scope

This user guide covers:

- Choosing and installing the packages
- Basic usage and examples
- API reference of the core types and the Liberation, Montserrat, Noto Emoji, Noto Math, Noto Sans, and Noto Symbols
  font packages
- Font selection: the fallback chain, glyph fallback, and the font resolver, with the opt-in to system fonts
- Licensing and attribution when you redistribute the fonts

# Continuous Compliance

This repository follows the
[Continuous Compliance](https://github.com/demaconsulting/ContinuousCompliance) methodology, which ensures
compliance evidence is generated automatically on every CI run.

## Key Practices

- **Requirements Traceability**: Every requirement is linked to passing tests, and a trace matrix is
  auto-generated on each release
- **Font Verification**: Tests parse every font as TrueType, check the promised character coverage, and compare the
  SHA-256 of every font file with the provenance document
- **Package Assertions**: FileAssert checks the contents of every NuGet package: the fonts are embedded, no loose font
  file ships, and the license and provenance files are included
- **Linting Enforcement**: LintMark, TextLint, and YamlLint are enforced before any build proceeds
- **Automated Audit Documentation**: Each release ships with generated requirements, justifications,
  trace matrix, and quality reports
- **CodeQL and SonarCloud**: Security and quality analysis runs on every build
- **Continuous Integration**: GitHub Actions workflows run the quality checks, builds, and xUnit v3 tests
  on Windows, Linux, and macOS

# Installation

## Choosing Packages

All packages share one version. A font package depends on `DemaConsulting.Fonts` of the same version, so installing a
font package installs the core library too. Install only the fonts that you need:

| Package | Contents | License |
| --- | --- | --- |
| `DemaConsulting.Fonts` | Core API (faces, collections, discovery, font selection); contains no font data | MIT |
| `DemaConsulting.Fonts.Liberation` | Liberation Sans, Serif, Mono; 4 styles each (12 faces); 2.1.5 | OFL-1.1-RFN |
| `DemaConsulting.Fonts.Montserrat` | Montserrat, 6 faces from Light to ExtraBold (7.222) | OFL-1.1-no-RFN |
| `DemaConsulting.Fonts.NotoSymbols` | Noto Sans Symbols and Symbols 2 (Regular; 2.003 and 2.008) | OFL-1.1-no-RFN |
| `DemaConsulting.Fonts.NotoMath` | Noto Sans Math (Regular; 3.000) | OFL-1.1-no-RFN |
| `DemaConsulting.Fonts.NotoSans` | Noto Sans Regular, Bold, Italic, and Bold Italic (2.015) | OFL-1.1-no-RFN |
| `DemaConsulting.Fonts.NotoEmoji` | Noto Emoji, monochrome (3.006) | OFL-1.1-no-RFN |

The font packages are pure data: font files, their license text, and their provenance. The core package also selects
fonts for you: the fallback order, the face that draws a character that another face lacks, and a CSS font-family list
resolved to a face (see *API Reference* and *Examples*). Shaping text and reading the font tables stay in the consuming
library.

Install a package using the .NET CLI, for example the Liberation fonts:

```bash
dotnet add package DemaConsulting.Fonts.Liberation
```

The core package targets .NET Standard 2.0, .NET 10, and .NET 11. The font packages target .NET Standard 2.0 only, on
purpose: the fonts are embedded in the assembly, so every additional target framework would embed another copy of them
and multiply the package size (the Liberation package is about 2.5 MB and would be about 7.5 MB with three target
frameworks). A .NET Standard 2.0 assembly loads on .NET Framework and on .NET 10 and 11, so one assembly serves every
supported runtime. All packages are tested on .NET Framework 4.8.1 (Windows) and on .NET 10 and 11 on Windows, Linux,
and macOS.
Building and packing from source needs the .NET 10 SDK or later: the SbomMark generator that embeds the SBOMs runs on
.NET 10 or later, even though the packages themselves support the targets above.

# Usage

## Basic Usage

Each font package has a static entry point with a property for each face and a `Collection` with all faces. For the
Liberation fonts it is `LiberationFonts` in the namespace `DemaConsulting.Fonts.Liberation`:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Liberation;

// Open one face: a new, read-only, seekable stream over the unmodified font file
using Stream stream = LiberationFonts.SansRegular.Open();

// Or find a face by family and style
FontFace? serifItalic = LiberationFonts.Collection.Find(LiberationFonts.SerifFamily, bold: false, italic: true);
```

Nothing reads font data until a face is opened, and all types are thread-safe and immutable (except that a
`FontResolver` keeps a bounded request cache, see below).

## API Reference

### FontFace

`FontFace` (namespace `DemaConsulting.Fonts`, sealed class) describes one font face: embedded in a font package, read
from a font file, or read from bytes. All members are immutable and thread-safe.

#### Properties

| Property | Type | Description |
| --- | --- | --- |
| `Family` | `string` | The family name, for example "Liberation Sans"; the name by which selection finds the face |
| `OriginalFamily` | `string` | The family name that the face was created with, before any `WithFamily` |
| `IsBold` | `bool` | Whether the face is bold: always `Weight >= 600` |
| `Weight` | `int` | The effective weight, 1 to 1000 (400 regular, 700 bold); see below |
| `IsItalic` | `bool` | Whether the face is italic or oblique (what the font declares, or `WithStyle` gave it) |
| `FileName` | `string` | The original file name, for example "LiberationSans-Bold.ttf" |
| `License` | `string` | The SPDX license identifier, for example "OFL-1.1-no-RFN"; `NOASSERTION` for a file or bytes |
| `Length` | `long` | The length of the font file in bytes (computed once; the whole file for a collection) |
| `Sha256` | `string` | The SHA-256 checksum as 64 lowercase hexadecimal characters (computed once) |
| `FaceIndex` | `int` | The index of the face in its font file; 0 unless the file is a collection |
| `FilePath` | `string?` | The absolute path of the font file; null for an embedded face and for a face from bytes |
| `SubfamilyName` | `string` | The style name that the font declares, such as "Bold Italic"; empty when none |
| `WeightClass` | `int` | The weight class that the font declares; `WithStyle` never changes it |
| `IsFixedPitch` | `bool` | Whether the font declares itself as monospaced |
| `IsSerif` | `bool?` | Whether the font is a serif design; null when the font does not say |
| `FsType` | `ushort` | The raw embedding permission bits of the font |
| `IsEmbeddable` | `bool` | False when the font forbids embedding (see below) |

The properties from `SubfamilyName` on are read from the header tables of the font, never from the glyph data: at once
for a face from a file or from bytes, and on first use for an embedded face. `Weight` is the weight that selection
matches: declared by the font package for an embedded face, the weight class of the font for a face from a file or from
bytes (raised to 700 for a font that is flagged bold with a lighter class, so that `IsBold` is always `Weight >= 600`),
or what `WithStyle` gave it; `WeightClass` stays what the font file declares. `IsEmbeddable` is false for the
restricted-license bit of `fsType` without the preview-and-print or editable bit (the least restrictive usage permission
applies, so a font with `fsType` 14 may be embedded) and for the bitmap-only bit; a font that forbids subsetting
(`FsType & 0x0100`) is embedded whole.

#### Methods

- `Stream Open()`: A new, independent, seekable, read-only stream over the font file. Dispose it when done. Throws
  `InvalidOperationException` when the embedded resource does not exist. A face from a file opens the file again.
- `byte[] ReadAllBytes()`: The whole font file as a new array that you may change freely.
- `bool Covers(int codePoint)`: Whether the font has a glyph for the Unicode code point. It never throws: a value that
  is not a Unicode scalar value, a font without a character map, and a font that cannot be read all give `false`. The
  character map is read on the first call and cached.
- `FontFace WithFamily(string family)`: The same font data under another family name, by which the
  resolver and the chain find it; `OriginalFamily` keeps the name that the face was created with. Null throws
  `ArgumentNullException`, an empty or white-space name throws `ArgumentException`. Nothing is read.
- `FontFace WithStyle(bool bold, bool italic)`: The same font data with another bold and italic style (a theme assigns
  the style by the slot of the file), which every selection then uses. When `bold` differs from `IsBold` the weight
  becomes 700 (bold) or 400; when it agrees, the weight is kept (a Light face stays 300 for `bold: false`). It combines
  with `WithFamily` in either order.
- `FontFace WithStyle(int weight, bool italic)`: The same font data labeled with any weight from 1 to 1000 (a theme
  with a light or a black font: `WithStyle(300, false)`); a weight outside the range throws
  `ArgumentOutOfRangeException`. `WeightClass` still says what the font file declares.
- `Equals`, `GetHashCode`, and `IEquatable<FontFace>`: Faces are values. Two faces are equal when they have the same
  face index, the same family (ignoring case), the same weight and italic flag, and the same font data: the same
  embedded resource, the same file (the absolute path, compared ignoring case
  on Windows and macOS; the file is not read), or bytes with the same SHA-256 checksum and length, whichever array they
  came from. A face and its `WithFamily` or `WithStyle` copy are different values. A file and bytes of equal content are
  different faces. The checksum of bytes is computed once and kept, so comparing is cheap and thread-safe, and the hash
  code never reads data.
- `static FontFace FromFile(string path, int faceIndex = 0)`: Describes one face of a font file on disk.
- `static FontFace FromBytes(byte[] data, string name, int faceIndex = 0)`: Describes one face of a font file in memory
  (the array is copied, so that the identity of the face cannot change under it; `name` becomes the file name and,
  without extension, the family of a font that has none).
- `static IReadOnlyList<FontFace> ReadFaces(string path)` and `ReadFaces(byte[] data, string name)`: Every readable face
  of a font file (at most 1024): one for a plain font, one per member for a `.ttc` or `.otc` collection. A member whose
  own tables are malformed is skipped.

#### Exceptions

Font files are untrusted input. A font whose data is malformed (an unknown format, a truncated header, a table that lies
outside the data, a required table that is missing, a face index that the file does not have, or a file from which no
face can be read) is reported as `InvalidDataException` and as no other exception type. Bad arguments throw
`ArgumentNullException` (null data, name, or path), `ArgumentException` (an empty name or path), and
`ArgumentOutOfRangeException` (a negative face index, or a weight outside 1 to 1000). A file that cannot be read throws
what `FileStream` throws (`FileNotFoundException`, `DirectoryNotFoundException`, `UnauthorizedAccessException`, and
other `IOException`s). The header members of an embedded face throw `InvalidDataException` when the resource is not a
font, and `InvalidOperationException` when it does not exist; `Covers` never throws.

#### Constructor

`FontFace(Assembly assembly, string resourceName, string family, bool isBold, bool isItalic, string fileName, string license)`
describes a font file that is embedded as a manifest resource of `assembly` (the weight is 700 for `isBold` and 400
otherwise);
`FontFace(Assembly assembly, string resourceName, string family, int weight, bool isItalic, string fileName, string license)`
declares any weight from 1 to 1000, for a family with a Light (300) or an ExtraBold (800) face. The font packages call
them for you; you only need them for fonts that your own assembly embeds (for a font file or bytes use the factory
methods). Null arguments throw `ArgumentNullException`, empty strings throw `ArgumentException`, and a weight outside 1
to 1000 throws `ArgumentOutOfRangeException`.

### Selecting By Weight

Every face has a `Weight` (1 to 1000), and every selection can be asked for a weight instead of the bold flag. The
`bold` overloads stay: `bold: true` is the weight 700 and `bold: false` is 400, so existing code keeps working.

| Call | By weight |
| --- | --- |
| `collection.Find(family, bold, italic)` | `Find(family, weight, italic)`: exactly that weight |
| `SystemFontCatalog.FindInFamily(faces, family, bold, italic)` | `FindInFamily(faces, family, weight, italic)` |
| `SystemFontCatalog.FindBestMatch(hint, bold, italic, ...)` | `FindBestMatch(hint, weight, italic, ...)` |
| `chain.FindDefault(serif, fixedPitch, bold, italic)` | `FindDefault(serif, fixedPitch, weight, italic)` |
| `chain.GetCandidates(serif, fixedPitch, bold, italic)` | `GetCandidates(serif, fixedPitch, weight, italic)` |
| `resolver.Resolve(list, bold, italic, out failure)` | `Resolve(list, weight, italic, out failure)` |

`FontCollection.Find` by weight is exact; the other calls choose the nearest weight (below), and the result of
`Resolve` has a `Weight`.

A weight outside 1 to 1000 throws `ArgumentOutOfRangeException`. A family often lacks the weight that is asked for (a
style sheet asks for 600, the family has 400 and 700), so the selections choose the nearest face by the font matching of
CSS Fonts Level 4, within one family:

1. **The italic state first.** For an italic request only the italic faces of the family are considered, and for an
   upright request only the upright faces; a family that has no face of the requested state is used as it is.
2. **Then the weight, nearest first.** For a weight from 400 to 500: the weights from the request up to 500 ascending,
   then the weights below the request descending, then the weights above 500 ascending. For a weight below 400: the
   weights at or below it descending, then the weights above it ascending. For a weight above 500: the weights at or
   above it ascending, then the weights below it descending. Of two faces of the same weight the first one wins.

So 600 in a family of 300, 400, and 700 gives 700; 500 gives 400 (the family has no 500, so the weights below are
tried); 800 gives 700 when nothing is heavier; and 400 in a family that has 500 but no 400 gives 500.
`FontCollection.Find(family, weight, italic)` is the exception: it never substitutes, and returns `null` when the
collection has no face of exactly that weight and italic flag.

Weights and the bold flag: a collection may hold faces of one family that differ only in weight (Light 300 and Regular
400, or Bold 700 and ExtraBold 800), and `Find(family, bold, italic)` returns, among the faces that have the flags, the
face that the matching order reaches first for 400 or 700, so a caller that asks by flags gets the regular and the bold
face of such a family.

**For existing code.** For a family with at most one face of each bold and italic combination (every family of the
font packages that have one weight of a style) the calls with the bold flag give the same faces as before. Two corners
differ, because the bold flag now stands for a weight in the matching above: a family that has *several* faces of one
flag combination (a system font family such as Segoe UI with Light, Regular, Semibold, Bold, and Black) gives the face
that comes first in the order for 400 or 700 and no longer the first one that was found; and when a family lacks the
exact style, the italic state is matched first, so a bold italic request in a family that has only an Italic and a Bold
face now gives the Italic face (earlier, the first of the two that was found).

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Liberation;

// A theme with a light, a regular, a bold, and a black file of one font: label each file with its weight
FontFace[] theme =
[
    FontFace.FromFile("fonts/Brand-Light.ttf").WithFamily("Brand").WithStyle(300, false),
    FontFace.FromFile("fonts/Brand-Regular.ttf").WithFamily("Brand").WithStyle(400, false),
    FontFace.FromFile("fonts/Brand-Bold.ttf").WithFamily("Brand").WithStyle(700, false),
    FontFace.FromFile("fonts/Brand-Black.ttf").WithFamily("Brand").WithStyle(900, false),
];
var chain = FontFallbackChain.CreateStandard(LiberationFonts.Collection);
var resolver = new FontResolver(chain, new FontResolverOptions { AdditionalFaces = theme });

ResolvedFont semibold = resolver.Resolve("Brand, sans-serif", 600, italic: false, out _);
// semibold.Weight is 700 (600 is missing, and the weights above it come first), semibold.Bold is true
ResolvedFont thin = resolver.Resolve("Brand, sans-serif", 100, italic: false, out _);   // thin.Weight is 300
```

### FontCollection

`FontCollection` (namespace `DemaConsulting.Fonts`, sealed class) is a named, immutable set of faces.

| Member | Description |
| --- | --- |
| `Name` | The display name, for example "Liberation Fonts" |
| `Faces` | The faces (`IReadOnlyList<FontFace>`) in the order in which they were supplied |
| `Find(family, bold, italic)` | The face with that family (ignoring case) and exact flags, or `null` |
| `Find(family, weight, italic)` | The face with that family, exactly that weight and italic flag, or `null` |
| `LicenseText` | The text of the license that covers the fonts |
| `Provenance` | The provenance document: source, version, and SHA-256 of every font file |

`Find` by flags returns, when several faces of the family have the flags, the one that the weight matching reaches first
for 700 (bold) or 400.

The constructor rejects null arguments, empty strings, an empty face list, a null face, and two faces of the same
family, weight, and italic flag (a family may hold Light 300 and Regular 400).

### FontDirectoryScanner and FontScanLimits

`FontDirectoryScanner` (namespace `DemaConsulting.Fonts`, static class) finds the fonts in directory trees that you
name:

| Member | Description |
| --- | --- |
| `Scan(directories, limits, trustLinkedFiles, cancellationToken)` | The faces of every font file in the trees |

The scan recognizes `.ttf`, `.otf`, `.ttc`, and `.otc` files in any case and describes every well-formed face (each
member of a collection) by reading only the headers. The order is deterministic: the roots in the order given; in a
root, a directory's own font files before its subdirectories, depth first, each in path order (ordinal, ignoring case);
a file reachable from two roots is reported once. It is tolerant: a missing, empty, or malformed root, an unreadable
directory, a damaged font, or a damaged member of a collection is skipped, never an error, and an empty result is valid.
A subdirectory that is a link (a symbolic link, a junction, or another reparse point) is never followed; a root or a
font file that is a link is skipped unless you pass `trustLinkedFiles: true`. A scan throws only `ArgumentNullException`
for a null list of directories and `OperationCanceledException` for a canceled token. Every face has `FilePath`
(absolute), `License` `NOASSERTION`, and the metadata of the font; the scan does not leave out a face because its
license forbids embedding, so check `IsEmbeddable`.

`FontScanLimits` (sealed record) bounds one scan, so that a huge or hostile tree cannot make it run without end: the
scan stops at the first bound that it reaches and keeps what it found before that, in the same deterministic order.

| Property | Default | Description |
| --- | --- | --- |
| `MaxDirectories` | 10,000 | Directories listed |
| `MaxEntries` | 200,000 | Directory entries examined (a directory counts as a whole) |
| `MaxFontFiles` | 5,000 | Font files accepted |
| `MaxFaces` | 20,000 | Faces examined |

Each bound must be at least one, otherwise `ArgumentOutOfRangeException`.

### SystemFontCatalog

`SystemFontCatalog` (namespace `DemaConsulting.Fonts`, static class) is the **opt-in** access to the fonts that are
installed on the operating system. The library never reads them on its own: nothing is scanned until your code first
uses a member of this class.

| Member | Description |
| --- | --- |
| `Faces` | Every face in the well-known font directories of the platform, scanned once per process |
| `FindBestMatch(hint, bold, italic, serif, fixedPitch, embeddableOnly)` | The closest face, or `null` |
| `FindBestMatch(hint, weight, italic, serif, fixedPitch, embeddableOnly)` | The same, for a weight (1 to 1000) |
| `FindInFamily(faces, family, bold, italic, embeddableOnly)` | The face of exactly that family, or `null` |
| `FindInFamily(faces, family, weight, italic, embeddableOnly)` | The same, for a weight |

The well-known directories are the Windows `Fonts` folder and `%LOCALAPPDATA%\Microsoft\Windows\Fonts`; on macOS
`/System/Library/Fonts`, `/Library/Fonts`, and `~/Library/Fonts`; elsewhere `/usr/share/fonts`,
`/usr/local/share/fonts`, `~/.local/share/fonts`, and `~/.fonts`. A font installed or removed while the process runs is
not detected, and a missing directory, an unreadable font, and an empty machine are ordinary outcomes and never an
error. `FindBestMatch` looks for the exact family (ignoring case) in the closest style (the italic state first, then the
nearest weight; see *Selecting By Weight*; the first of equal faces wins); when the family is not installed it looks for
the first installed family of a generic list (fixed pitch first, then serif or sans-serif: Arial, Helvetica, Liberation
Sans, DejaVu Sans, Nimbus Sans, Segoe UI for sans-serif; Times New Roman, Times, Liberation Serif, DejaVu Serif, Nimbus
Roman for serif; Courier New, Courier, Liberation Mono, DejaVu Sans Mono, Consolas for monospace). It never consults the
bundled fonts; combine it with them yourself. With `embeddableOnly: true` a face whose license forbids embedding behaves
as if it were not installed, in both steps. `FindInFamily` never substitutes another family and accepts any list of
faces, for example the result of a scan of your own folders.

### GenericFontFamilies

`GenericFontFamilies` (namespace `DemaConsulting.Fonts`, static class) reads a CSS `font-family` list:

| Member | Description |
| --- | --- |
| `SplitFamilyList(list)` | The family names of the list: quotes dropped, escapes decoded |
| `TryClassify(name, includeCommonAliases, out serif, out fixedPitch)` | The design of a keyword or alias |

The generic keywords are `sans-serif`, `system-ui`, `ui-sans-serif`, `cursive`, and `fantasy` (sans-serif), `serif` and
`ui-serif`, and `monospace` and `ui-monospace`; with `includeCommonAliases` names such as `Arial`, `Helvetica`,
`Times New Roman`, `Georgia`, `Noto Serif`, `DejaVu Serif`, `Courier New`, `Consolas`, `Noto Sans Mono`, `Source Code
Pro`, and the Liberation family names are recognized too (`Noto Sans` is not an alias: the Noto Sans package provides
the real font, which a resolver finds by name). A list that is not valid CSS gives
an empty list and no input throws.

### FontFallbackChain

`FontFallbackChain` (namespace `DemaConsulting.Fonts`, sealed class) is an immutable, ordered list of stages of faces
that are tried, in order, for a character that the chosen face lacks. A stage is a group of faces of one design family,
and offers one face for a request: the one whose design (monospace, serif, sans-serif) is the requested one and whose
italic state and weight are closest to the chosen face (see *Selecting By Weight*).

| Member | Description |
| --- | --- |
| `CreateStandard(collections)` | The standard chain from the collections that you ship, in any order |
| `FontFallbackChain(collections)` | A chain in the order that you choose, one stage for each collection |
| `Append(faces)`, `Prepend(faces)` | A new chain with the faces after or before the stages, one stage per family |
| `FindDefault(serif, fixedPitch, bold, italic)` | The face of the first stage that is closest to a design and style |
| `FindDefault(serif, fixedPitch, weight, italic)` | The same, asking for a weight from 1 to 1000 |
| `GetCandidates(primary)` | The best face of each stage for the design and style of a face, without that face |
| `GetCandidates(serif, fixedPitch, bold, italic)` | The same list for a font known only by its design and style |
| `GetCandidates(serif, fixedPitch, weight, italic)` | The same list, for a weight |
| `Empty`, `StandardFamilyOrder`, `StageCount`, `Faces` | The empty chain, the standard order, the description |

The standard order is **Liberation** (Sans, Serif, and Mono as one stage), **Noto Sans**, **Noto Sans Math**, **Noto
Sans Symbols**, **Noto Sans Symbols 2**, and **Noto Emoji**. The order in which you pass the collections does not
matter; a package that you do not use is simply absent. The order decides which font draws a character that several
fonts cover: Liberation covers U+2211 (summation), so Liberation draws it; U+2713 (check mark) is covered by Noto Sans
Math and Noto Sans Symbols 2, so Noto Sans Math draws it; U+221D (proportional to) only by Noto Sans Math; U+2717
(ballot X) only by Noto Sans Symbols 2; U+274C (cross mark) only by Noto Emoji; a CJK ideograph by none of the bundled
fonts. System fonts are never part of the chain unless you add them with `Append`. The first stage of a chain supplies
the default face, so a face that you `Prepend` becomes the default face and the face of every generic keyword; a face
that should only be found by name belongs in `FontResolverOptions.AdditionalFaces` (see Example 9).

### GlyphFallback and GlyphResolution

`GlyphFallback` (namespace `DemaConsulting.Fonts`, static class) finds the face that draws a character:

| Member | Description |
| --- | --- |
| `Resolve(primary, codePoint, chain)` | A `GlyphResolution`: the face to use and whether it covers the character |
| `FindMissing(primary, text, chain)` | The distinct code points that no face covers, ascending |
| `SplitRuns(primary, text, chain)` | The `GlyphRun` list (`Face`, `Start`, `Length`, `IsCovered`): runs of one face |
| `NeedsGlyph(codePoint)` | `false` for white space, controls, joiners, variation selectors, and invalid values |
| `IsIgnorable(codePoint)` | `true` for an invisible, zero-width character that a layout skips |

`Resolve` returns the primary face when it covers the character, otherwise the first candidate of the chain that covers
it, otherwise the primary face with `IsCovered` false (draw its missing-glyph box, or report the character). It selects
faces; reading glyph outlines and shaping are yours.

`SplitRuns` resolves each code point as `Resolve` does and merges adjacent code points with the same face and coverage
into one run. `Start` and `Length` count UTF-16 characters; a surrogate pair is never split and a lone surrogate counts
as U+FFFD. White space belongs to the primary face whenever the primary face maps it (so the space after a fallback
glyph is not measured with the fallback font's space: U+274C, a space, and `x` give the cross mark from Noto Emoji and
then `" x"` in the primary face); only white space that the primary face lacks follows the run before it, with its
`IsCovered` flag unchanged. White space is a code point of the Basic Multilingual Plane for which `char.IsWhiteSpace` is
true: the tab and the line breaks, the space, U+0085, the no-break space U+00A0, and the Unicode space characters such
as U+2003. A character that is visually part of the glyph before it always stays with the run before it, whatever its
face, and does not change its `IsCovered` flag: a combining mark, a zero width joiner or non-joiner, a variation
selector, an emoji modifier (U+1F3FB-U+1F3FF), a tag character, and the other default-ignorable format characters
(`IsIgnorable` and the Unicode `Default_Ignorable_Code_Point` ranges); at the very start of the text they begin a run of
the primary face. The rule is per code point and not sequence-aware: the glyph after a zero width joiner is resolved on
its own, so an emoji sequence whose parts are in different faces of the chain is split there, and the shaping of a
sequence is yours. An empty text gives an empty list, and no text throws. The faces of the runs are compared with
`Equals`, so a dictionary keyed by the face is a cache of your renderer fonts.

### FontResolver, FontResolverOptions, ResolvedFont, and FontSource

`FontResolver` (namespace `DemaConsulting.Fonts`, sealed class) resolves a CSS family list and the bold and italic flags
(or a weight and the italic flag)
to a face, and gives a face for any text (the only exception is the `OperationCanceledException` of a canceled scan, see
below):

| Member | Description |
| --- | --- |
| `FontResolver(chain, options, cancellationToken)` | The chain supplies the bundled faces; not empty |
| `Resolve(cssFamilyList, bold, italic, out failure)` | A `ResolvedFont` (`Face`, `Family`, `Source`, style, `Weight`) |
| `Resolve(cssFamilyList, weight, italic, out failure)` | The same, for a weight from 1 to 1000 |

`bold: true` is the weight 700 and `bold: false` is 400; a weight outside 1 to 1000 throws
`ArgumentOutOfRangeException`.

`FontResolverOptions` has `AdditionalFaces` (named faces of the caller, such as a theme font: found by family name and
style, searched before a common alias and the folders, and never the default face; see Example 9),
`AdditionalDirectories` (folders searched next), `UseSystemFonts` (the opt-in to the fonts of the machine, `false` by
default), `MapCommonAliasesToBundled` (names such as `Arial` resolve to the chain's face of that design before any
folder is looked at, unless you supplied a face with exactly that name), `ScanLimits`, `EmbeddableOnly` (a folder
face or a system face whose license forbids embedding behaves as not found; the additional faces and the faces of the
chain are not filtered, so check `IsEmbeddable` of the result), and `MaxCachedRequests` (the size of the request cache,
1,024 by default, 0 disables it; see below). The list is read left to right and the first family that
resolves wins: a generic keyword resolves to the chain's default face of that design; otherwise the additional faces,
then (when asked) a common alias, resolving to the chain's default face of that design unless the chain holds a face of
exactly that family name (a real `Segoe UI` that you appended is found, and is not replaced by Liberation Sans), then
the folders, then the installed fonts (only with `UseSystemFonts`), then the families of the chain; nothing found gives
the sans-serif default of the chain and `failure` says `no such font family was found`. The additional faces must not
hold a null face (`ArgumentException` when the resolver is created); of two faces of one family (ignoring case) and
style the first wins. `FontSource` says where the face came from: `Bundled`, `AdditionalDirectory`, `System`, or
`AdditionalFace`. A family that has no face of the requested style or weight gives the nearest face (see *Selecting By
Weight*), and `Bold`, `Italic`, and `Weight` of
the result are the style that the face really has (or that you gave it with `WithStyle`).

The token that you give to the constructor cancels the scan of the `AdditionalDirectories`: `Resolve` throws
`OperationCanceledException` only when a lookup reaches that scan and the token is canceled (a generic keyword or a
family of the chain needs no scan and is not affected), and a malformed or unknown family text never throws; it gives
the default face. **The resolver caches the result of the requests that it answers** (the exact family-list text, the
weight, and the italic flag: `bold: true` and the weight 700 are one request), including a request that found nothing,
but **the cache is bounded**: it holds at most `FontResolverOptions.MaxCachedRequests` entries (1,024 by default; `0`
disables the cache; a negative value makes the constructor throw `ArgumentOutOfRangeException`) and drops the entry that
was used least recently when it is full, and a list longer than 4,096 characters is never cached. A cache never changes
a result, only the time a request takes, so a long-lived resolver may resolve family lists from untrusted input (a
viewer of SVG files, for example) without its memory growing beyond the bound (by default at most about 8 MB of keys),
however many distinct lists arrive.

### LiberationFonts

`LiberationFonts` (namespace `DemaConsulting.Fonts.Liberation`, static class) has these members:

| Member | Description |
| --- | --- |
| `SansRegular`, `SansBold`, `SansItalic`, `SansBoldItalic` | The Liberation Sans faces |
| `SerifRegular`, `SerifBold`, `SerifItalic`, `SerifBoldItalic` | The Liberation Serif faces |
| `MonoRegular`, `MonoBold`, `MonoItalic`, `MonoBoldItalic` | The Liberation Mono faces |
| `SansFamily`, `SerifFamily`, `MonoFamily` | The family names as constants for `Find` |
| `Collection` | All twelve faces, with the license text and the provenance |

### MontserratFonts

`MontserratFonts` (namespace `DemaConsulting.Fonts.Montserrat`, static class) has these members:

| Member | Description |
| --- | --- |
| `Light` | The Montserrat Light face (7.222, weight 300) |
| `Regular` | The Montserrat Regular face (weight 400) |
| `Bold` | The Montserrat Bold face (weight 700) |
| `ExtraBold` | The Montserrat ExtraBold face (weight 800) |
| `Italic` | The Montserrat Italic face (weight 400, italic) |
| `BoldItalic` | The Montserrat Bold Italic face (weight 700, italic) |
| `Family` | The family name as a constant for `Find` |
| `Collection` | The six faces in the order above, with the license text and the provenance |

The six font files are the unmodified static files of the upstream tag `v7.222`; the provenance document records the
project, the tag, the commit, the source of every file, and the checksum of every file. Light and Regular both have the
bold flag off, and Bold and ExtraBold both have it on, so choose a face by its weight:
`Find(MontserratFonts.Family, 300, false)` gives Light, `Find(MontserratFonts.Family, 800, false)` gives ExtraBold, and
the overload with the bold flag gives Bold and Regular (the faces of the weights 700 and 400). A weight that the family
lacks gives the nearest face in the selection of the core library (see *Selecting By Weight*): 600 gives Bold, 500 gives
Regular, 900 gives ExtraBold, and 200 gives Light.

### NotoEmojiFonts

`NotoEmojiFonts` (namespace `DemaConsulting.Fonts.NotoEmoji`, static class) has these members:

| Member | Description |
| --- | --- |
| `Regular` | The Noto Emoji Regular face (3.006, monochrome) |
| `Family` | The family name as a constant for `Find` |
| `Collection` | The face, with the license text and the provenance |

The font has single-color outlines and no color tables, so the emoji take the text color and need no color-capable
renderer. It does not map the Latin alphabet: use it together with a text font.

### NotoMathFonts

`NotoMathFonts` (namespace `DemaConsulting.Fonts.NotoMath`, static class) has these members:

| Member | Description |
| --- | --- |
| `Math` | The Noto Sans Math Regular face (3.000) |
| `MathFamily` | The family name as a constant for `Find` |
| `Collection` | The face, with the license text and the provenance |

### NotoSansFonts

`NotoSansFonts` (namespace `DemaConsulting.Fonts.NotoSans`, static class) has these members:

| Member | Description |
| --- | --- |
| `Regular` | The Noto Sans Regular face (2.015, weight 400) |
| `Bold` | The Noto Sans Bold face (weight 700) |
| `Italic` | The Noto Sans Italic face (weight 400, italic) |
| `BoldItalic` | The Noto Sans Bold Italic face (weight 700, italic) |
| `Family` | The family name as a constant for `Find` |
| `Collection` | The four faces in the order above, with the license text and the provenance |

The four font files are the unmodified static files of the upstream release `NotoSans-v2.015`; the provenance document
records the release, the checksum of the release archive, the path of every file in it, and the checksum of every file.
`Find(NotoSansFonts.Family, 700, false)` and `Find(NotoSansFonts.Family, true, false)` both give the Bold face.

### NotoSymbolsFonts

`NotoSymbolsFonts` (namespace `DemaConsulting.Fonts.NotoSymbols`, static class) has these members:

| Member | Description |
| --- | --- |
| `Symbols` | The Noto Sans Symbols Regular face (2.003) |
| `Symbols2` | The Noto Sans Symbols 2 Regular face (2.008) |
| `SymbolsFamily`, `Symbols2Family` | The family names as constants for `Find` |
| `Collection` | Both faces, with the license text and the provenance |

The two fonts cover different symbols: look a character up across the collection (try each face in turn) and do not
assume that one face has it.

### Coverage

Each package promises the character coverage in this table, and its tests verify it; other characters that a font
happens to cover are not part of the promise.

| Package | Promised coverage |
| --- | --- |
| `DemaConsulting.Fonts.Liberation` | Every face maps all printable ASCII characters (U+0020 to U+007E) |
| `DemaConsulting.Fonts.Montserrat` | Every face: ASCII, Latin-1, Latin Extended-A, Vietnamese, U+0400-U+045F |
| `DemaConsulting.Fonts.NotoEmoji` | Cross mark U+274C, check mark button U+2705, U+1F600, U+1F44D, U+2764, U+1F525 |
| `DemaConsulting.Fonts.NotoMath` | ∑ U+2211, ∫ U+222B, ≤ U+2264, ≥ U+2265 |
| `DemaConsulting.Fonts.NotoSans` | Every face maps all printable ASCII characters (U+0020 to U+007E) |
| `DemaConsulting.Fonts.NotoSymbols` | Collection: U+2713, U+2714, U+2717, U+2718, U+26A0, U+2610, U+2611, U+2612 |

Beyond the promise, the Unicode blocks that each font covers are listed in the README of its package (measured from the
character maps, approximate); in short:

- **`DemaConsulting.Fonts.Liberation`**: all of Basic Latin, Latin-1 Supplement, Latin Extended-A and -B, IPA
  Extensions, Cyrillic, and Greek Extended; nearly all of Greek and Coptic and Hebrew; parts of General Punctuation,
  Currency Symbols, Box Drawing, and Geometric Shapes; no Arabic, Indic, Thai, CJK, or emoji
- **`DemaConsulting.Fonts.Montserrat`**: all of Basic Latin, Latin-1 Supplement, and Latin Extended-A, the complete
  Vietnamese alphabet, and the basic Cyrillic letters; parts of Latin Extended-B (75 of 208), Latin Extended Additional,
  Cyrillic (219 of 256), General Punctuation, Currency Symbols, Arrows, and Mathematical Operators; no Greek letters
  (four symbols only), Arabic, Hebrew, Thai, CJK, or emoji
- **`DemaConsulting.Fonts.NotoSans`**: all of Basic Latin, Latin-1 Supplement, Latin Extended-A, -B, -C, -E, and -F, IPA
  Extensions, Cyrillic with its Supplement and Extended-A and -B, Devanagari, General Punctuation, Currency Symbols,
  and Letterlike Symbols; nearly all of Greek and Coptic; no Arabic, Hebrew, Thai, CJK, or emoji
- **`DemaConsulting.Fonts.NotoMath`**: all of Basic Latin, Arrows, Mathematical Operators, Geometric Shapes, the
  Miscellaneous Mathematical Symbols, Supplemental Arrows and Operators, and Mathematical Alphanumeric Symbols; parts of
  Letterlike Symbols and Miscellaneous Technical; no text alphabets, CJK, or emoji
- **`DemaConsulting.Fonts.NotoSymbols`**: together all of Enclosed Alphanumerics, Geometric Shapes, Miscellaneous
  Symbols, Braille Patterns, Alchemical Symbols, and the game tiles and cards; nearly all of Dingbats and Miscellaneous
  Symbols and Arrows; parts of Miscellaneous Technical and the pictograph blocks; no text scripts or CJK
- **`DemaConsulting.Fonts.NotoEmoji`**: all of Emoticons and Symbols and Pictographs Extended-A; nearly all of
  Supplemental Symbols and Pictographs and Transport and Map Symbols; most of Miscellaneous Symbols and Pictographs; no
  text script, not even the Latin alphabet

`FontFace.Covers(codePoint)` is the authoritative per-code-point query: use it (or `GlyphFallback.FindMissing` for a
whole text) instead of assuming that a block is complete.

# Examples

## Example 1: Open a Font

```csharp
using DemaConsulting.Fonts.Liberation;

using var stream = LiberationFonts.MonoRegular.Open();
var font = new byte[stream.Length];
stream.ReadExactly(font);   // .NET 7 or later; use a read loop on older runtimes
Console.WriteLine($"{LiberationFonts.MonoRegular.FileName}: {font.Length} bytes");
```

## Example 2: Choose a Face by Style

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Liberation;

static FontFace Choose(bool bold, bool italic) =>
    LiberationFonts.Collection.Find(LiberationFonts.SansFamily, bold, italic)
    ?? LiberationFonts.SansRegular;   // your own fallback: Find never invents a face
```

## Example 3: Verify and Report the License

```csharp
using DemaConsulting.Fonts.Liberation;

var collection = LiberationFonts.Collection;
foreach (var face in collection.Faces)
{
    // The checksum equals the line for this file in collection.Provenance
    Console.WriteLine($"{face.FileName}  {face.Sha256}  {face.License}");
}

Console.WriteLine(collection.LicenseText);
```

## Example 4: Embed a Face in a PDF

A PDF library takes the font file as bytes (or as a stream), and the face supplies the metadata for the font name, the
style, and your own notices (`Family`, `IsBold`, `IsItalic`, `FileName`, `Sha256`, and `License`). The last line is the
call of your PDF library, which this repository does not provide:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Liberation;

FontFace face = LiberationFonts.SansBold;
byte[] fontBytes = face.ReadAllBytes();   // or: using Stream stream = face.Open();
string name = $"{face.Family}{(face.IsBold ? " Bold" : "")}{(face.IsItalic ? " Italic" : "")}";
Console.WriteLine($"Embed {face.FileName} as {name}: {fontBytes.Length} bytes, SHA-256 {face.Sha256}, license {face.License}");
// pdf.AddTrueTypeFont(fontBytes, name);
```

## Example 5: Use a Font of Your Own

`ReadFaces` describes every face of a font file, including every member of a `.ttc` collection; `FromFile` and
`FromBytes` describe one face. Check `IsEmbeddable` before you embed a font in a document, and use `Covers` to find a
face that can draw a character:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Liberation;

try
{
    foreach (FontFace face in FontFace.ReadFaces("brand.ttc"))
    {
        Console.WriteLine($"#{face.FaceIndex} {face.Family} {face.SubfamilyName}: weight {face.WeightClass}, " +
            $"serif {face.IsSerif?.ToString() ?? "unknown"}, embeddable {face.IsEmbeddable}");
    }

    FontFace brand = FontFace.FromFile("brand.ttf");
    FontFace chosen = brand.Covers(0x20AC) ? brand : LiberationFonts.SansRegular;   // your own fallback
    Console.WriteLine($"Draw the euro sign with {chosen.Family}");
}
catch (InvalidDataException exception)
{
    Console.WriteLine($"Not a usable font: {exception.Message}");   // the only exception for malformed font data
}
```

## Example 6: Discover Fonts, and Opt In to System Fonts

The fonts of a folder are always safe to use; the fonts of the machine are an explicit choice, because they make a
document depend on what is installed. Pass `embeddableOnly: true` when you embed the fonts you use:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Liberation;

// The fonts of a brand folder: deterministic order, bounded, damaged files skipped
var limits = new FontScanLimits { MaxFontFiles = 100 };
foreach (FontFace face in FontDirectoryScanner.Scan(new[] { "brand-fonts" }, limits))
{
    Console.WriteLine($"{face.Family} {face.SubfamilyName}: {face.FilePath}");
}

// Opts in to system fonts: this scans the font directories of the machine, once per process.
// Use the installed Arial if there is one that may be embedded, else a bundled font.
FontFace chosen = SystemFontCatalog.FindBestMatch(
    "Arial", bold: false, italic: false, serif: false, fixedPitch: false, embeddableOnly: true)
    ?? LiberationFonts.SansRegular;
Console.WriteLine($"Using {chosen.Family} {chosen.SubfamilyName}");
```

## Example 7: Select Fonts the Way a Renderer Does

Build the fallback chain from the packages that you ship, resolve the `font-family` list of a style sheet to a face, and
find the face that draws each character that this face lacks. This is how a consumer such as PrintMark uses the library:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Liberation;
using DemaConsulting.Fonts.NotoEmoji;
using DemaConsulting.Fonts.NotoMath;
using DemaConsulting.Fonts.NotoSans;
using DemaConsulting.Fonts.NotoSymbols;

// The order of the arguments does not matter; the chain is always Liberation, Noto Sans, Math, Symbols, Emoji
FontFallbackChain chain = FontFallbackChain.CreateStandard(
    LiberationFonts.Collection, NotoSansFonts.Collection, NotoMathFonts.Collection,
    NotoSymbolsFonts.Collection, NotoEmojiFonts.Collection);

var resolver = new FontResolver(chain, new FontResolverOptions { MapCommonAliasesToBundled = true });
ResolvedFont primary = resolver.Resolve("\"Helvetica Neue\", Arial, sans-serif", bold: false, italic: false, out string? failure);
Console.WriteLine($"{primary.Family} ({primary.Source}), failure: {failure ?? "none"}");

foreach (char character in "x \u221D \u2717 \u274C")
{
    if (!GlyphFallback.NeedsGlyph(character))
    {
        continue;   // white space: your layout handles it
    }

    GlyphResolution r = GlyphFallback.Resolve(primary.Face, character, chain);
    Console.WriteLine($"U+{(int)character:X4}: {r.Face.Family}");   // Liberation Sans, Noto Sans Math, Noto Sans Symbols 2, Noto Emoji
}

// The characters that no face covers, for a warning
foreach (int codePoint in GlyphFallback.FindMissing(primary.Face, "a \u4E2D", chain))
{
    Console.WriteLine($"No font has U+{codePoint:X4}");
}
```

## Example 8: Opt In to System Fonts, Add a Theme Font

System fonts are never used unless you opt in. `EmbeddableOnly` keeps a font whose license forbids embedding out of the
result, and `Append` puts a theme or brand font after the standard stages of the chain:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Liberation;

FontFallbackChain chain = FontFallbackChain.CreateStandard(LiberationFonts.Collection);

// A theme font that covers characters that the bundled fonts lack (for example CJK)
chain = chain.Append(new[] { FontFace.FromFile("theme-cjk.ttf") });

var options = new FontResolverOptions
{
    UseSystemFonts = true,      // the opt-in: the font directories of the machine are scanned, once per process
    EmbeddableOnly = true,      // never choose a font that forbids embedding
    AdditionalDirectories = new[] { "brand-fonts" },
};
var resolver = new FontResolver(chain, options);
ResolvedFont font = resolver.Resolve("Segoe UI, Arial, sans-serif", bold: true, italic: false, out _);
Console.WriteLine($"{font.Family} from {font.Source}");   // System, AdditionalDirectory, or Bundled
```

The result of a resolver that does not set `UseSystemFonts` is the same on every machine. A document that must look the
same everywhere should leave it off.

## Example 9: Use a Theme Font Without Making It the Default

A theme font that a style sheet names (`font-family: Brand, Arial, sans-serif`) is registered as a named face. The files
are read as bytes through your own sandbox (`sandbox` stands for whatever abstraction hands you the bytes),
`WithFamily` and `WithStyle` give each face the name and the style of its slot of the theme (neither reads anything),
and `FontResolverOptions.AdditionalFaces` makes the resolver find them by that name, before a common alias, the folders,
the installed fonts, and the chain. They never become the default face and are not a fallback that nobody
asked for, so `serif` is still Liberation Serif. (`Prepend` would make the brand face the first stage, and with it the
default face of every generic keyword; `Append` would put it after the installed fonts and make it a fallback for every
character.) `EmbeddableOnly` does not filter these faces: you supplied them, so check `IsEmbeddable` of the result.

```csharp
using System.Collections.Generic;
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Liberation;
using DemaConsulting.Fonts.NotoMath;

// One face for each slot of the theme, read through the sandbox
FontFace Theme(string file, bool bold, bool italic) =>
    FontFace.FromBytes(sandbox.ReadAllBytes(file), file).WithFamily("Brand").WithStyle(bold, italic);
FontFace[] brandFaces =
[
    Theme("fonts/Brand-Regular.ttf", bold: false, italic: false),
    Theme("fonts/Brand-Bold.ttf", bold: true, italic: false),
];

FontFallbackChain chain = FontFallbackChain.CreateStandard(LiberationFonts.Collection, NotoMathFonts.Collection);
var resolver = new FontResolver(chain, new FontResolverOptions { AdditionalFaces = brandFaces, MapCommonAliasesToBundled = true });

ResolvedFont brand = resolver.Resolve("Brand, Arial, sans-serif", bold: true, italic: false, out string? failure);
Console.WriteLine($"{brand.Family} from {brand.Source}");   // Brand from AdditionalFace
if (!brand.Face.IsEmbeddable)
{
    // report the problem of the theme here
}

ResolvedFont serif = resolver.Resolve("serif", bold: false, italic: false, out _);
Console.WriteLine(serif.Family);                           // Liberation Serif

// The runs of a text: the brand face where it has the glyphs, the chain for the others
var renderers = new Dictionary<FontFace, object>();        // one renderer font for each face (see Example 10)
foreach (GlyphRun run in GlyphFallback.SplitRuns(brand.Face, "Status \u2713 \u221D", chain))
{
    if (!renderers.ContainsKey(run.Face))
    {
        renderers[run.Face] = new object();               // for example the parsed font of run.Face.Open()
    }

    Console.WriteLine($"{run.Face.Family}: {run.Start}+{run.Length}");
}
```

If you supply a real `Segoe UI` (as a named face, or appended to the chain) and `MapCommonAliasesToBundled` is on,
`Resolve("Segoe UI")` returns your face and not Liberation Sans: the face that you supplied wins over the alias map,
while a generic keyword such as `serif` always wins over everything.

## Example 10: Cache Renderer Objects by Face

Faces are values: two faces are equal when they have the same face index, family (ignoring case), style, and font data.
Faces that are made the same way from the same font data (the same file read twice, two copies of the same bytes with
the same `WithFamily` and `WithStyle`, a bundled face found two ways) are equal, so a cache that is keyed by the face
holds one renderer object for each face. A face and its `WithFamily` or `WithStyle` copy are different keys over the
same font data: key your cache by the face as you made it (the usual case is one face for each slot of the theme).

```csharp
using System.Collections.Generic;
using DemaConsulting.Fonts;

var cache = new Dictionary<FontFace, object>();          // your renderer font objects (a parsed font, a PDF font)

FontFace a = FontFace.FromBytes(bytes, "Brand-Regular.ttf").WithFamily("Brand");
FontFace b = FontFace.FromBytes((byte[])bytes.Clone(), "other-name.ttf").WithFamily("Brand");

cache[a] = new object();
bool found = cache.ContainsKey(b);                        // true: the same font data, family, and style
bool original = cache.ContainsKey(FontFace.FromBytes(bytes, "Brand-Regular.ttf"));   // false: another family
```

## Example 11: Choose Light and ExtraBold from Montserrat

Montserrat has faces that the bold flag cannot name: Light (300) and ExtraBold (800). Choose them by weight. A weight
that the family does not have gives the nearest face, so a request for 600 gives Bold:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Montserrat;

// Exactly the face of that weight (null when the family has none)
FontFace? light = MontserratFonts.Collection.Find(MontserratFonts.Family, 300, italic: false);
FontFace? extraBold = MontserratFonts.Collection.Find(MontserratFonts.Family, 800, italic: false);
Console.WriteLine($"{light?.FileName}, {extraBold?.FileName}");   // Montserrat-Light.ttf, Montserrat-ExtraBold.ttf

// The nearest face for any other weight
FontFace? semiBold = SystemFontCatalog.FindInFamily(MontserratFonts.Collection.Faces, MontserratFonts.Family, 600, false);
Console.WriteLine(semiBold?.FileName);   // Montserrat-Bold.ttf

// A resolver gives the same answer for a CSS family list; the faces of Montserrat are the bundled chain here
var resolver = new FontResolver(new FontFallbackChain(new[] { MontserratFonts.Collection }));
ResolvedFont title = resolver.Resolve("Montserrat, sans-serif", 800, italic: false, out string? failure);
Console.WriteLine($"{title.Face.FileName}, weight {title.Weight}");   // Montserrat-ExtraBold.ttf, weight 800
```

# Licensing and Attribution

The code of the packages is licensed under the MIT License. The fonts are licensed under the SIL Open Font License 1.1,
which allows you to use, embed, and redistribute the fonts with your software provided that the copyright notices and
the license text accompany them and that you do not sell the fonts by themselves. The SPDX expression of the Liberation
package is `OFL-1.1-RFN` (the license reserves the font names Liberation, Arimo, Tinos, and Cousine), and that of the
four Noto packages and of the Montserrat package is `OFL-1.1-no-RFN` (their license texts reserve no font name; the
copyright line of Montserrat is "Copyright 2011 The Montserrat Project Authors"). The fonts are embedded as the
upstream files (so the Reserved Font Names of Liberation do not restrict you).

- Every font package returns the license text from `Collection.LicenseText` and contains it as a file under `licenses/`
  in the package, together with a `PROVENANCE.md` that records the upstream source, the version, and the SHA-256
  checksum of every font file.
- When you redistribute the fonts (for example by embedding them in a document or an application), include the license
  text of the packages that you use.

# References

- [REF-1] Continuous Compliance Methodology (<https://github.com/demaconsulting/ContinuousCompliance>)
- [REF-2] SIL Open Font License 1.1 (<https://openfontlicense.org>)
