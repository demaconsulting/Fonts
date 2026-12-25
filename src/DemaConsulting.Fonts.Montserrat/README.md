# DemaConsulting.Fonts.Montserrat

The [Montserrat][link-montserrat] fonts (Light, Regular, Bold, ExtraBold, Italic, and Bold Italic) as TrueType files
embedded in the assembly, with the license text and a provenance document. Montserrat covers Latin (including
Vietnamese) and Cyrillic. Part of the [DEMA Consulting font packages][link-repo].

## Installation

```bash
dotnet add package DemaConsulting.Fonts.Montserrat
```

Targets .NET Standard 2.0 (runs on .NET Framework and on .NET 10 and 11) and depends on `DemaConsulting.Fonts`. It
targets .NET Standard 2.0 only, on purpose: the fonts are embedded in the assembly, so every additional target framework
would embed another copy and multiply the package size (the six fonts are 1.7 MB per target framework, so 5.1 MB with
the three target frameworks of the core package; as a compressed package that is about 0.8 MB now and about 2.5 MB).

## Getting Started

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Montserrat;

// Open the bytes of a face (a new read-only stream each time)
using Stream stream = MontserratFonts.Light.Open();

// Find a face by family, weight, and style
FontFace? extraBold = MontserratFonts.Collection.Find(MontserratFonts.Family, 800, italic: false);
Console.WriteLine(extraBold?.FileName);   // Montserrat-ExtraBold.ttf
Console.WriteLine(extraBold?.Sha256);     // the checksum that PROVENANCE.md records

// Or by the bold and italic flags: Bold (700) is the bold face, Regular (400) the regular face
FontFace? bold = MontserratFonts.Collection.Find(MontserratFonts.Family, bold: true, italic: false);
Console.WriteLine(bold?.FileName);        // Montserrat-Bold.ttf

// The license text that must accompany the font when you redistribute it
Console.WriteLine(MontserratFonts.Collection.LicenseText);
```

`MontserratFonts` has a static property for each face (`Light`, `Regular`, `Bold`, `ExtraBold`, `Italic`, and
`BoldItalic`), the family name, and `Collection` with the six faces in that order. The weights are 300 (Light), 400
(Regular and Italic), 700 (Bold and Bold Italic), and 800 (ExtraBold).

## Choosing a Weight

Light and ExtraBold are not a Regular and Bold pair: Light (300) and Regular (400) are both "not bold", and Bold (700)
and ExtraBold (800) are both "bold". Select a face by its weight, not by the bold flag. `Find(family, weight, italic)`
returns exactly the face of that weight, and `null` when the family has none; `SystemFontCatalog.FindInFamily` and
`FontResolver.Resolve` with a weight pick the nearest face (the CSS font matching rules) for any other weight:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Montserrat;

IReadOnlyList<FontFace> faces = MontserratFonts.Collection.Faces;
Console.WriteLine(SystemFontCatalog.FindInFamily(faces, "Montserrat", 600, false)?.FileName); // Montserrat-Bold.ttf
Console.WriteLine(SystemFontCatalog.FindInFamily(faces, "Montserrat", 500, false)?.FileName); // Montserrat-Regular.ttf
Console.WriteLine(SystemFontCatalog.FindInFamily(faces, "Montserrat", 900, false)?.FileName); // Montserrat-ExtraBold.ttf
Console.WriteLine(SystemFontCatalog.FindInFamily(faces, "Montserrat", 200, false)?.FileName); // Montserrat-Light.ttf
```

## Embedding a Face in a PDF

A PDF library takes the font file as bytes (or as a stream); a face supplies the metadata for the font name, the
style, and your own notices:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Montserrat;

FontFace face = MontserratFonts.ExtraBold;
byte[] fontBytes = face.ReadAllBytes();   // or: using Stream stream = face.Open();
Console.WriteLine($"Embed {face.FileName} (weight {face.Weight}): {fontBytes.Length} bytes, SHA-256 {face.Sha256}, license {face.License}");
// pdf.AddTrueTypeFont(fontBytes, "Montserrat-ExtraBold");  // the call of your PDF library
```

## Coverage

Each font maps all printable ASCII characters (U+0020 to U+007E), the basic Latin text range, and the same 970
characters in total. `FontFace.Covers(codePoint)` is the authoritative per-code-point query (it reads the character map
of the font); the list below is a guide to the Unicode blocks, measured from the character map of Regular against the
Unicode data of Python 3 (Unicode 15.1; the counts are assigned characters of the block without controls, so they are
approximate).

- **All**: Basic Latin, Latin-1 Supplement, Latin Extended-A, the complete Vietnamese alphabet (the 102 letters with
  their tone marks, in Latin Extended-A, Latin Extended-B, and Latin Extended Additional), and the basic Cyrillic
  letters of Russian, Ukrainian, Belarusian, Bulgarian, Serbian, and Macedonian (U+0400 to U+045F)
- **Partly**: Cyrillic (219 of 256), Cyrillic Supplement (16 of 48), Latin Extended-B (75 of 208), Latin Extended
  Additional (166 of 256), General Punctuation (27 of 111), Superscripts and Subscripts (17 of 42), Currency Symbols
  (20 of 33, including the euro and ruble signs), Spacing Modifier Letters (19 of 80), Combining Diacritical Marks (27
  of 112), Arrows (10 of 112), Mathematical Operators (15 of 256), Geometric Shapes (13 of 96), and a few characters in
  several other blocks
- **None**: Greek letters (only four symbols that are also Greek letters: U+0394, U+03A9, U+03BC, and U+03C0), Arabic,
  Hebrew, Thai, CJK, and emoji; the other font packages and `FontFallbackChain` provide those

## Fonts and License

- **Version**: Montserrat 7.222, Light (300), Regular (400), Bold (700), ExtraBold (800), Italic (400, italic), and Bold
  Italic (700, italic)
- **Unmodified upstream files**: the six fonts are the static files of the upstream tag `v7.222` (folder `fonts/ttf`),
  byte for byte. `licenses/thirdparty/PROVENANCE.md` records the source, the tag, the commit, and the SHA-256 checksum
  of every file, so that the files can be reproduced by downloading them. The other faces of the family (Thin, Extra
  Light, Medium, Semi Bold, Black, and the italic faces of those weights) are not part of this package.
- **License**: SIL Open Font License 1.1 (`OFL-1.1-no-RFN`), without a Reserved Font Name. The package contains
  `licenses/thirdparty/OFL.txt` and `licenses/thirdparty/PROVENANCE.md`; redistribution requires the license text. From
  code, `Collection.LicenseText` returns the license text, `Collection.Provenance` the provenance document, and
  `FontFace.License` the SPDX identifier of a face. The core package `DemaConsulting.Fonts` is MIT-licensed and has no
  fonts; the few lines of code of this package are MIT as well.

[link-repo]: https://github.com/demaconsulting/Fonts
[link-montserrat]: https://github.com/JulietaUla/Montserrat
