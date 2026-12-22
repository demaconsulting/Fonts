# DemaConsulting.Fonts.Liberation

The 12 [Liberation fonts][link-liberation] (Sans, Serif, and Mono; Regular, Bold, Italic, and Bold Italic) as
unmodified TrueType files embedded in the assembly, with the license text and a provenance document. Part of the
[DEMA Consulting font packages][link-repo].

## Installation

```bash
dotnet add package DemaConsulting.Fonts.Liberation
```

Targets .NET Standard 2.0 (runs on .NET Framework and on .NET 8 to 11) and depends on `DemaConsulting.Fonts`. It
targets .NET Standard 2.0 only, on purpose: the fonts are embedded in the assembly, so every additional target framework
would embed another copy and multiply the package size (about 2.5 MB now, about 12 MB with the five target frameworks
of the core package).

## Getting Started

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Liberation;

// Open the bytes of one face (a new read-only stream each time)
using Stream stream = LiberationFonts.SansBold.Open();

// Find a face by family and style
FontFace? mono = LiberationFonts.Collection.Find(LiberationFonts.MonoFamily, bold: false, italic: true);
Console.WriteLine(mono?.FileName);   // LiberationMono-Italic.ttf
Console.WriteLine(mono?.Sha256);     // the checksum that PROVENANCE.md records

// The license text that must accompany the fonts when you redistribute them
Console.WriteLine(LiberationFonts.Collection.LicenseText);
```

`LiberationFonts` has a static property for each of the 12 faces (`SansRegular`, `SansBold`, `SansItalic`,
`SansBoldItalic`, `SerifRegular`, ..., `MonoBoldItalic`), the family names, and `Collection` with all of them.

## Embedding a Face in a PDF

A PDF library takes the font file as bytes (or as a stream); the face supplies the metadata for the font name, the
style, and your own notices:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Liberation;

FontFace face = LiberationFonts.SansBold;
byte[] fontBytes = face.ReadAllBytes();   // or: using Stream stream = face.Open();
string name = $"{face.Family}{(face.IsBold ? " Bold" : "")}{(face.IsItalic ? " Italic" : "")}";
Console.WriteLine($"Embed {face.FileName} as {name}: {fontBytes.Length} bytes, SHA-256 {face.Sha256}, license {face.License}");
// pdf.AddTrueTypeFont(fontBytes, name);  // the call of your PDF library
```

## Fonts and License

- **Version**: Liberation Fonts 2.1.5 (unmodified; byte-identical to the upstream release archive)
- **Metric-compatible with**: Arial (Sans), Times New Roman (Serif), Courier New (Mono)
- **License**: SIL Open Font License 1.1 with Reserved Font Names (`OFL-1.1-RFN`). The package contains
  `licenses/thirdparty/liberation-fonts-2.1.5/LICENSE`, `licenses/thirdparty/liberation-fonts-2.1.5/AUTHORS`, and
  `licenses/thirdparty/PROVENANCE.md` (source, version, and SHA-256 of every file); redistribution requires the license
  text. From code, `Collection.LicenseText` returns the license text, `Collection.Provenance` the provenance document,
  and `FontFace.License` the SPDX identifier of a face. The core package `DemaConsulting.Fonts` is MIT-licensed and has
  no fonts; the few lines of code of this package are MIT as well.

[link-repo]: https://github.com/demaconsulting/Fonts
[link-liberation]: https://github.com/liberationfonts/liberation-fonts
