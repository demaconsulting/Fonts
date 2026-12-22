# DemaConsulting.Fonts.Liberation

The 12 [Liberation fonts][link-liberation] (Sans, Serif, and Mono; Regular, Bold, Italic, and Bold Italic) as
unmodified TrueType files embedded in the assembly, with the license text and a provenance document. Part of the
[DEMA Consulting font packages][link-repo].

## Installation

```bash
dotnet add package DemaConsulting.Fonts.Liberation
```

Targets .NET Standard 2.0 (runs on .NET Framework and on .NET 10 and 11) and depends on `DemaConsulting.Fonts`. It
targets .NET Standard 2.0 only, on purpose: the fonts are embedded in the assembly, so every additional target framework
would embed another copy and multiply the package size (about 2.5 MB now, about 7.5 MB with the three target frameworks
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

## Coverage

Which characters a face has is a property of the font, and `FontFace.Covers(codePoint)` is the authoritative
per-code-point query (it reads the character map of the font); the list below is a guide to the Unicode blocks, measured
from the character maps of the 12 faces against the Unicode data of the .NET runtime (the counts are assigned characters
of the block without controls, so the figures are approximate). The package promises only that every face maps the
printable ASCII characters (U+0020 to U+007E).

- **All, or nearly all**: Basic Latin, Latin-1 Supplement, Latin Extended-A, Latin Extended-B (every character in at
  least one face, all but one in every face), IPA Extensions, Spacing Modifier Letters, Combining Diacritical Marks,
  Cyrillic, Phonetic Extensions and their Supplement, Greek Extended, Latin Extended Additional (247 of 256), Greek and
  Coptic (127 of 135), and Hebrew (87 of 88)
- **Partly**: Cyrillic Supplement (24 of 48), General Punctuation (57 of 111), Superscripts and Subscripts (22 of 42),
  Currency Symbols (23 of 33), Latin Extended-C (21 of 32), Alphabetic Presentation Forms (48 of 58, the Latin
  ligatures), Box Drawing (40 of 128), Geometric Shapes (24 of 96), Block Elements (8 of 32), Miscellaneous Symbols (21
  of 256), and a few characters each of Letterlike Symbols, Number Forms, Arrows, Mathematical Operators, and
  Miscellaneous Technical
- **None**: scripts other than Latin, Greek, Cyrillic, and Hebrew (no Arabic, Indic, Thai, or CJK), and no emoji; the
  other font packages and `FontFallbackChain` cover symbols and emoji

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
