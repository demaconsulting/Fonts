# Introduction

The following diagram shows how an application uses the core library and the font packages, and where the font files,
the license text, and the provenance document live.

![Fonts architecture: an application uses the core library and the font packages, which embed the font files, the license text, and the provenance document](architecture.svg)

## Purpose

This document is the user guide for Fonts, DEMA Consulting's single source of bundled fonts for .NET libraries. Fonts is
one repository that builds six NuGet packages with one shared version: the core library `DemaConsulting.Fonts` and five
font packages that embed OFL-licensed fonts as resources of their own assemblies. Libraries such as
PrintMark and CanvasNet use the packages instead of bundling their own copies of the same fonts.

## Scope

This user guide covers:

- Choosing and installing the packages
- Basic usage and examples
- API reference of the core types and the Liberation, Noto Emoji, Noto Math, Noto Sans, and Noto Symbols font packages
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
| `DemaConsulting.Fonts` | Core API (`FontFace`, `FontCollection`); contains no font data | MIT |
| `DemaConsulting.Fonts.Liberation` | Liberation Sans, Serif, Mono; 4 styles each (12 faces); 2.1.5 | OFL-1.1-RFN |
| `DemaConsulting.Fonts.NotoSymbols` | Noto Sans Symbols and Symbols 2 (Regular; 2.003 and 2.008) | OFL-1.1-no-RFN |
| `DemaConsulting.Fonts.NotoMath` | Noto Sans Math (Regular; 3.000) | OFL-1.1-no-RFN |
| `DemaConsulting.Fonts.NotoSans` | Noto Sans Regular (2.015, instanced from variable font) | OFL-1.1-no-RFN |
| `DemaConsulting.Fonts.NotoEmoji` | Noto Emoji, monochrome (3.006) | OFL-1.1-no-RFN |

The font packages are pure data with a minimal API: font files, their license text, and their provenance. Choosing a
fallback font for a missing character, shaping text, and reading the font tables stay in the consuming library.

Install a package using the .NET CLI, for example the Liberation fonts:

```bash
dotnet add package DemaConsulting.Fonts.Liberation
```

The core package targets .NET Standard 2.0, .NET 8, 9, 10, and 11. The font packages target .NET Standard 2.0 only, on
purpose: the fonts are embedded in the assembly, so every additional target framework would embed another copy of them
and multiply the package size (the Liberation package is about 2.5 MB and would be about 12 MB with five target
frameworks). A .NET Standard 2.0 assembly loads on .NET Framework and on .NET 8 or later, so one assembly serves every
supported runtime. All packages are tested on .NET Framework 4.8.1 (Windows) and on .NET 8 to 11 on Windows, Linux, and
macOS.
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

Nothing reads font data until a face is opened, and all members are immutable and thread-safe.

## API Reference

### FontFace

`FontFace` (namespace `DemaConsulting.Fonts`, sealed class) describes one font face: embedded in a font package, read
from a font file, or read from bytes. All members are immutable and thread-safe.

#### Properties

| Property | Type | Description |
| --- | --- | --- |
| `Family` | `string` | The family name, for example "Liberation Sans" |
| `IsBold` | `bool` | Whether the face is a bold face |
| `IsItalic` | `bool` | Whether the face is an italic (or oblique) face |
| `FileName` | `string` | The original file name, for example "LiberationSans-Bold.ttf" |
| `License` | `string` | The SPDX license identifier, for example "OFL-1.1-no-RFN"; `NOASSERTION` for a file or bytes |
| `Length` | `long` | The length of the font file in bytes (computed once; the whole file for a collection) |
| `Sha256` | `string` | The SHA-256 checksum as 64 lowercase hexadecimal characters (computed once) |
| `FaceIndex` | `int` | The index of the face in its font file; 0 unless the file is a collection |
| `FilePath` | `string?` | The absolute path of the font file; null for an embedded face and for a face from bytes |
| `SubfamilyName` | `string` | The style name that the font declares, such as "Bold Italic"; empty when none |
| `WeightClass` | `int` | The weight from 1 to 1000 (400 regular, 700 bold) |
| `IsFixedPitch` | `bool` | Whether the font declares itself as monospaced |
| `IsSerif` | `bool?` | Whether the font is a serif design; null when the font does not say |
| `FsType` | `ushort` | The raw embedding permission bits of the font |
| `IsEmbeddable` | `bool` | False when the font forbids embedding (restricted-license or bitmap-only bit) |

The properties from `SubfamilyName` on are read from the header tables of the font, never from the glyph data: at once
for a face from a file or from bytes, and on first use for an embedded face.

#### Methods

- `Stream Open()`: A new, independent, seekable, read-only stream over the font file. Dispose it when done. Throws
  `InvalidOperationException` when the embedded resource does not exist. A face from a file opens the file again.
- `byte[] ReadAllBytes()`: The whole font file as a new array that you may change freely.
- `bool Covers(int codePoint)`: Whether the font has a glyph for the Unicode code point. It never throws: a value that
  is not a Unicode scalar value, a font without a character map, and a font that cannot be read all give `false`. The
  character map is read on the first call and cached.
- `static FontFace FromFile(string path, int faceIndex = 0)`: Describes one face of a font file on disk.
- `static FontFace FromBytes(byte[] data, string name, int faceIndex = 0)`: Describes one face of a font file in memory
  (the array is copied; `name` becomes the file name and, without extension, the family of a font that has none).
- `static IReadOnlyList<FontFace> ReadFaces(string path)` and `ReadFaces(byte[] data, string name)`: Every readable face
  of a font file (at most 1024): one for a plain font, one per member for a `.ttc` or `.otc` collection. A member whose
  own tables are malformed is skipped.

#### Exceptions

Font files are untrusted input. A font whose data is malformed (an unknown format, a truncated header, a table that lies
outside the data, a required table that is missing, a face index that the file does not have, or a file from which no
face can be read) is reported as `InvalidDataException` and as no other exception type. Bad arguments throw
`ArgumentNullException` (null data, name, or path), `ArgumentException` (an empty name or path), and
`ArgumentOutOfRangeException` (a negative face index). A file that cannot be read throws what `FileStream` throws
(`FileNotFoundException`, `DirectoryNotFoundException`, `UnauthorizedAccessException`, and other `IOException`s). The
header members of an embedded face throw `InvalidDataException` when the resource is not a font, and
`InvalidOperationException` when it does not exist; `Covers` never throws.

#### Constructor

`FontFace(Assembly assembly, string resourceName, string family, bool isBold, bool isItalic, string fileName, string license)`
describes a font file that is embedded as a manifest resource of `assembly`. The font packages call it for you; you only
need it for fonts that your own assembly embeds (for a font file or bytes use the factory methods). Null arguments throw
`ArgumentNullException`, empty strings throw `ArgumentException`.

### FontCollection

`FontCollection` (namespace `DemaConsulting.Fonts`, sealed class) is a named, immutable set of faces.

| Member | Description |
| --- | --- |
| `Name` | The display name, for example "Liberation Fonts" |
| `Faces` | The faces (`IReadOnlyList<FontFace>`) in the order in which they were supplied |
| `Find(family, bold, italic)` | The face with that family (ignoring case) and exact style, or `null` |
| `LicenseText` | The text of the license that covers the fonts |
| `Provenance` | The provenance document: source, version, and SHA-256 of every font file |

The constructor rejects null arguments, empty strings, an empty face list, a null face, and two faces of the same family
and style.

### LiberationFonts

`LiberationFonts` (namespace `DemaConsulting.Fonts.Liberation`, static class) has these members:

| Member | Description |
| --- | --- |
| `SansRegular`, `SansBold`, `SansItalic`, `SansBoldItalic` | The Liberation Sans faces |
| `SerifRegular`, `SerifBold`, `SerifItalic`, `SerifBoldItalic` | The Liberation Serif faces |
| `MonoRegular`, `MonoBold`, `MonoItalic`, `MonoBoldItalic` | The Liberation Mono faces |
| `SansFamily`, `SerifFamily`, `MonoFamily` | The family names as constants for `Find` |
| `Collection` | All twelve faces, with the license text and the provenance |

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
| `Regular` | The Noto Sans Regular face (2.015) |
| `Family` | The family name as a constant for `Find` |
| `Collection` | The face, with the license text and the provenance |

The font file is a static instance (weight 400, width 100) that was cut from the upstream variable font; the provenance
document records the exact command and the checksum, because the file cannot be reproduced bit for bit.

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
| `DemaConsulting.Fonts.NotoEmoji` | Cross mark U+274C, check mark button U+2705, U+1F600, U+1F44D, U+2764, U+1F525 |
| `DemaConsulting.Fonts.NotoMath` | ∑ U+2211, ∫ U+222B, ≤ U+2264, ≥ U+2265 |
| `DemaConsulting.Fonts.NotoSans` | Every face maps all printable ASCII characters (U+0020 to U+007E) |
| `DemaConsulting.Fonts.NotoSymbols` | Collection: U+2713, U+2714, U+2717, U+2718, U+26A0, U+2610, U+2611, U+2612 |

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

# Licensing and Attribution

The code of the packages is licensed under the MIT License. The fonts are licensed under the SIL Open Font License 1.1,
which allows you to use, embed, and redistribute the fonts with your software provided that the copyright notices and
the license text accompany them and that you do not sell the fonts by themselves. The SPDX expression of the Liberation
package is `OFL-1.1-RFN` (the license reserves the font names Liberation, Arimo, Tinos, and Cousine), and that of the
four Noto packages is `OFL-1.1-no-RFN` (their license texts reserve no font name). The fonts are embedded as the
upstream files (Noto Sans is a static instance that was cut from the upstream variable font, as its provenance
document states), so the Reserved Font Names of Liberation do not restrict you.

- Every font package returns the license text from `Collection.LicenseText` and contains it as a file under `licenses/`
  in the package, together with a `PROVENANCE.md` that records the upstream source, the version, and the SHA-256
  checksum of every font file.
- When you redistribute the fonts (for example by embedding them in a document or an application), include the license
  text of the packages that you use.

# References

- [REF-1] Continuous Compliance Methodology (<https://github.com/demaconsulting/ContinuousCompliance>)
- [REF-2] SIL Open Font License 1.1 (<https://openfontlicense.org>)
