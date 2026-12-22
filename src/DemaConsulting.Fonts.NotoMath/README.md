# DemaConsulting.Fonts.NotoMath

The [Noto Sans Math][link-noto-math] Regular font as an unmodified TrueType file embedded in the assembly, with the
license text and a provenance document. It covers mathematical operators, symbols, and alphanumerics. Part of the
[DEMA Consulting font packages][link-repo].

## Installation

```bash
dotnet add package DemaConsulting.Fonts.NotoMath
```

Targets .NET Standard 2.0 (runs on .NET Framework and on .NET 10 and 11) and depends on `DemaConsulting.Fonts`. It
targets .NET Standard 2.0 only, on purpose: the font is embedded in the assembly, so every additional target framework
would embed another copy and multiply the package size (about 0.5 MB now, about 1.5 MB with the three target frameworks
of the core package).

## Getting Started

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.NotoMath;

// Open the bytes of the face (a new read-only stream each time)
using Stream stream = NotoMathFonts.Math.Open();

// Find the face by family and style (the font is Regular only)
FontFace? math = NotoMathFonts.Collection.Find(NotoMathFonts.MathFamily, bold: false, italic: false);
Console.WriteLine(math?.FileName);   // NotoSansMath-Regular.ttf
Console.WriteLine(math?.Sha256);     // the checksum that PROVENANCE.md records

// The license text that must accompany the font when you redistribute it
Console.WriteLine(NotoMathFonts.Collection.LicenseText);
```

`NotoMathFonts` has a static property for the face (`Math`), the family name, and `Collection` with the face.

## Embedding the Face in a PDF

A PDF library takes the font file as bytes (or as a stream); the face supplies the metadata for the font name, the
style, and your own notices:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.NotoMath;

FontFace face = NotoMathFonts.Math;
byte[] fontBytes = face.ReadAllBytes();   // or: using Stream stream = face.Open();
string name = $"{face.Family}{(face.IsBold ? " Bold" : "")}{(face.IsItalic ? " Italic" : "")}";
Console.WriteLine($"Embed {face.FileName} as {name}: {fontBytes.Length} bytes, SHA-256 {face.Sha256}, license {face.License}");
// pdf.AddTrueTypeFont(fontBytes, name);  // the call of your PDF library
```

## Coverage

The font maps the summation sign ∑ (U+2211), the integral ∫ (U+222B), and the comparisons ≤ (U+2264) and ≥ (U+2265),
together with the printable ASCII characters and many more mathematical symbols; it has an OpenType MATH table.
`FontFace.Covers(codePoint)` is the authoritative per-code-point query (it reads the character map of the font); the
list below is a guide to the Unicode blocks, measured from the character map against the Unicode data of the .NET
runtime (the counts are assigned characters of the block without controls, so they are approximate).

- **All, or nearly all**: Basic Latin, Arrows, Mathematical Operators, Geometric Shapes, Miscellaneous Mathematical
  Symbols-A and -B, Supplemental Arrows-A and -B, Supplemental Mathematical Operators, Mathematical Alphanumeric
  Symbols, Arabic Mathematical Alphabetic Symbols, Combining Diacritical Marks for Symbols (30 of 33), and Geometric
  Shapes Extended (89 of 103)
- **Mostly or partly**: Letterlike Symbols (53 of 80), Miscellaneous Technical (141 of 256), Miscellaneous Symbols and
  Arrows (74 of 253), General Punctuation (42 of 111), Greek and Coptic (59 of 135), Cyrillic (64 of 256), Arabic (62 of
  256), Combining Diacritical Marks (34 of 112), Miscellaneous Symbols (41 of 256), Latin-1 Supplement (22 of 96), and a
  few characters each of Box Drawing, Block Elements, and Dingbats
- **None**: CJK, emoji, and the Indic scripts; apart from Basic Latin it is a symbol font, not a text font

## Fonts and License

- **Version**: Noto Sans Math 3.000 (unmodified; byte-identical to the file published in Google Fonts)
- **License**: SIL Open Font License 1.1 (`OFL-1.1-no-RFN`), without a Reserved Font Name. The package contains
  `licenses/thirdparty/OFL.txt` and `licenses/thirdparty/PROVENANCE.md` (source, version, and SHA-256 of the file);
  redistribution requires the license text. From code, `Collection.LicenseText` returns the license text,
  `Collection.Provenance` the provenance document, and `FontFace.License` the SPDX identifier of the face. The core
  package `DemaConsulting.Fonts` is MIT-licensed and has no fonts; the few lines of code of this package are MIT as
  well.

[link-repo]: https://github.com/demaconsulting/Fonts
[link-noto-math]: https://github.com/notofonts/math
