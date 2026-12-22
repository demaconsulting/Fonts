# DemaConsulting.Fonts.NotoSymbols

The [Noto Sans Symbols][link-noto-symbols] and Noto Sans Symbols 2 Regular fonts as unmodified TrueType files embedded
in the assembly, with the license text and a provenance document. Together they cover check marks, ballot boxes, warning
signs, and many other symbols. Part of the [DEMA Consulting font packages][link-repo].

## Installation

```bash
dotnet add package DemaConsulting.Fonts.NotoSymbols
```

Targets .NET Standard 2.0 (runs on .NET Framework and on .NET 8 to 11) and depends on `DemaConsulting.Fonts`. It
targets .NET Standard 2.0 only, on purpose: the fonts are embedded in the assembly, so every additional target framework
would embed another copy and multiply the package size (about 0.7 MB now, about 3.3 MB with the five target frameworks
of the core package).

## Getting Started

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.NotoSymbols;

// Open the bytes of one face (a new read-only stream each time)
using Stream stream = NotoSymbolsFonts.Symbols2.Open();

// Find a face by family and style (both faces are Regular)
FontFace? symbols = NotoSymbolsFonts.Collection.Find(NotoSymbolsFonts.SymbolsFamily, bold: false, italic: false);
Console.WriteLine(symbols?.FileName);   // NotoSansSymbols-Regular.ttf
Console.WriteLine(symbols?.Sha256);     // the checksum that PROVENANCE.md records

// The license text that must accompany the fonts when you redistribute them
Console.WriteLine(NotoSymbolsFonts.Collection.LicenseText);
```

`NotoSymbolsFonts` has a static property for each of the two faces (`Symbols` and `Symbols2`), the family names, and
`Collection` with both of them.

## Embedding a Face in a PDF

A PDF library takes the font file as bytes (or as a stream); the face supplies the metadata for the font name, the
style, and your own notices:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.NotoSymbols;

FontFace face = NotoSymbolsFonts.Symbols2;
byte[] fontBytes = face.ReadAllBytes();   // or: using Stream stream = face.Open();
string name = $"{face.Family}{(face.IsBold ? " Bold" : "")}{(face.IsItalic ? " Italic" : "")}";
Console.WriteLine($"Embed {face.FileName} as {name}: {fontBytes.Length} bytes, SHA-256 {face.Sha256}, license {face.License}");
// pdf.AddTrueTypeFont(fontBytes, name);  // the call of your PDF library
```

## Coverage

The two fonts cover different symbols, so look a character up across the collection (a consumer typically tries each
face in turn). Noto Sans Symbols 2 has the check marks (✓ U+2713, ✔ U+2714, ✗ U+2717, ✘ U+2718), the warning sign
(⚠ U+26A0), and the ballot boxes (☐ U+2610, ☑ U+2611, ☒ U+2612); Noto Sans Symbols does not have any of these.

## Fonts and License

- **Versions**: Noto Sans Symbols 2.003 and Noto Sans Symbols 2 2.008 (unmodified; byte-identical to the upstream
  release files)
- **License**: SIL Open Font License 1.1 (`OFL-1.1-no-RFN`), without a Reserved Font Name. The package contains
  `licenses/thirdparty/OFL.txt` and `licenses/thirdparty/PROVENANCE.md` (source, version, and SHA-256 of every file);
  redistribution requires the license text. From code, `Collection.LicenseText` returns the license text,
  `Collection.Provenance` the provenance document, and `FontFace.License` the SPDX identifier of a face. The core
  package `DemaConsulting.Fonts` is MIT-licensed and has no fonts; the few lines of code of this package are MIT as
  well.

[link-repo]: https://github.com/demaconsulting/Fonts
[link-noto-symbols]: https://github.com/notofonts/symbols
