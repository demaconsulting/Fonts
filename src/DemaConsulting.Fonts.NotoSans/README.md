# DemaConsulting.Fonts.NotoSans

The [Noto Sans][link-noto-sans] fonts (Regular, Bold, Italic, and Bold Italic) as TrueType files embedded in the
assembly, with the license text and a provenance document. Noto Sans covers Latin, Greek, and Cyrillic. Part of the
[DEMA Consulting font packages][link-repo].

## Installation

```bash
dotnet add package DemaConsulting.Fonts.NotoSans
```

Targets .NET Standard 2.0 (runs on .NET Framework and on .NET 10 and 11) and depends on `DemaConsulting.Fonts`. It
targets .NET Standard 2.0 only, on purpose: the fonts are embedded in the assembly, so every additional target framework
would embed another copy and multiply the package size (the four fonts are 3.4 MB per target framework, so 10.1 MB
with the three target frameworks of the core package; as a compressed package that is about 1.7 MB now and about
5.1 MB).

## Getting Started

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.NotoSans;

// Open the bytes of a face (a new read-only stream each time)
using Stream stream = NotoSansFonts.Regular.Open();

// Find a face by family, weight, and style
FontFace? bold = NotoSansFonts.Collection.Find(NotoSansFonts.Family, 700, italic: false);
Console.WriteLine(bold?.FileName);   // NotoSans-Bold.ttf
Console.WriteLine(bold?.Sha256);     // the checksum that PROVENANCE.md records

// Or by the bold and italic flags
FontFace? italic = NotoSansFonts.Collection.Find(NotoSansFonts.Family, bold: false, italic: true);
Console.WriteLine(italic?.FileName); // NotoSans-Italic.ttf

// The license text that must accompany the font when you redistribute it
Console.WriteLine(NotoSansFonts.Collection.LicenseText);
```

`NotoSansFonts` has a static property for each face (`Regular`, `Bold`, `Italic`, and `BoldItalic`), the family name,
and `Collection` with the four faces in that order. The weights are 400 (Regular and Italic) and 700 (Bold and Bold
Italic).

## Embedding a Face in a PDF

A PDF library takes the font file as bytes (or as a stream); a face supplies the metadata for the font name, the
style, and your own notices:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.NotoSans;

FontFace face = NotoSansFonts.BoldItalic;
byte[] fontBytes = face.ReadAllBytes();   // or: using Stream stream = face.Open();
string name = $"{face.Family}{(face.IsBold ? " Bold" : "")}{(face.IsItalic ? " Italic" : "")}";
Console.WriteLine($"Embed {face.FileName} as {name}: {fontBytes.Length} bytes, SHA-256 {face.Sha256}, license {face.License}");
// pdf.AddTrueTypeFont(fontBytes, name);  // the call of your PDF library
```

## Coverage

Each font maps all printable ASCII characters (U+0020 to U+007E), the basic Latin text range, and many more Latin,
Greek, and Cyrillic characters. The Regular and Bold faces map 3,094 characters; the Italic and Bold Italic faces map
the same characters except three (U+10FB, U+20C0, and U+2183). `FontFace.Covers(codePoint)` is the authoritative
per-code-point query (it reads the character map of the font); the list below is a guide to the Unicode blocks, measured
from the character map of Regular against the Unicode data of the .NET runtime (the counts are assigned characters of
the block without controls, so they are approximate).

- **All, or nearly all**: Basic Latin, Latin-1 Supplement, Latin Extended-A, Latin Extended-B, IPA Extensions,
  Spacing Modifier Letters, Combining Diacritical Marks, Cyrillic, Cyrillic Supplement, Devanagari, Phonetic Extensions
  and their Supplement, Latin Extended Additional, Greek Extended, General Punctuation, Superscripts and Subscripts,
  Currency Symbols, Letterlike Symbols, Latin Extended-C, -E, and -F, Cyrillic Extended-A and -B, Supplemental
  Punctuation, Modifier Tone Letters, Combining Half Marks, Greek and Coptic (121 of 135), Latin Extended-D (193 of
  199), and Latin Extended-G (31 of 37)
- **Partly**: Number Forms (19 of 60), Combining Diacritical Marks Extended (26 of 31), Alphabetic Presentation Forms (7
  of 58), and a single character in each of several other blocks
- **None**: Arabic, Hebrew, Thai, CJK, and the symbol blocks (arrows, mathematical operators, geometric shapes, emoji);
  the other font packages and `FontFallbackChain` provide those

## Fonts and License

- **Version**: Noto Sans 2.015, Regular (400), Bold (700), Italic (400, italic), and Bold Italic (700, italic)
- **Unmodified upstream files**: the four fonts are the static `full/ttf` files of the upstream release
  `NotoSans-v2.015`, byte for byte. `licenses/thirdparty/PROVENANCE.md` records the release, the checksum of the release
  archive, the path of every file in the archive, and the SHA-256 checksum of every file, so that the files can be
  reproduced by downloading the archive. An earlier version of this package shipped a Regular instance that was cut from
  the variable font; it was replaced by the upstream file (see the provenance document).
- **License**: SIL Open Font License 1.1 (`OFL-1.1-no-RFN`), without a Reserved Font Name. The package contains
  `licenses/thirdparty/OFL.txt` and `licenses/thirdparty/PROVENANCE.md`; redistribution requires the license text. From
  code, `Collection.LicenseText` returns the license text, `Collection.Provenance` the provenance document, and
  `FontFace.License` the SPDX identifier of a face. The core package `DemaConsulting.Fonts` is MIT-licensed and has no
  fonts; the few lines of code of this package are MIT as well.

[link-repo]: https://github.com/demaconsulting/Fonts
[link-noto-sans]: https://github.com/notofonts/latin-greek-cyrillic
