# DemaConsulting.Fonts.NotoSans

The [Noto Sans][link-noto-sans] Regular font as a TrueType file embedded in the assembly, with the license text and a
provenance document. Noto Sans covers Latin, Greek, and Cyrillic. Part of the
[DEMA Consulting font packages][link-repo].

## Installation

```bash
dotnet add package DemaConsulting.Fonts.NotoSans
```

Targets .NET Standard 2.0 (runs on .NET Framework and on .NET 10 and 11) and depends on `DemaConsulting.Fonts`. It
targets .NET Standard 2.0 only, on purpose: the font is embedded in the assembly, so every additional target framework
would embed another copy and multiply the package size (about 0.35 MB now, about 1.1 MB with the three target frameworks
of the core package).

## Getting Started

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.NotoSans;

// Open the bytes of the face (a new read-only stream each time)
using Stream stream = NotoSansFonts.Regular.Open();

// Find the face by family and style (the font is Regular only)
FontFace? sans = NotoSansFonts.Collection.Find(NotoSansFonts.Family, bold: false, italic: false);
Console.WriteLine(sans?.FileName);   // NotoSans-Regular.ttf
Console.WriteLine(sans?.Sha256);     // the checksum that PROVENANCE.md records

// The license text that must accompany the font when you redistribute it
Console.WriteLine(NotoSansFonts.Collection.LicenseText);
```

`NotoSansFonts` has a static property for the face (`Regular`), the family name, and `Collection` with the face.

## Embedding the Face in a PDF

A PDF library takes the font file as bytes (or as a stream); the face supplies the metadata for the font name, the
style, and your own notices:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.NotoSans;

FontFace face = NotoSansFonts.Regular;
byte[] fontBytes = face.ReadAllBytes();   // or: using Stream stream = face.Open();
string name = $"{face.Family}{(face.IsBold ? " Bold" : "")}{(face.IsItalic ? " Italic" : "")}";
Console.WriteLine($"Embed {face.FileName} as {name}: {fontBytes.Length} bytes, SHA-256 {face.Sha256}, license {face.License}");
// pdf.AddTrueTypeFont(fontBytes, name);  // the call of your PDF library
```

## Coverage

The font maps all printable ASCII characters (U+0020 to U+007E), the basic Latin text range, and many more Latin, Greek,
and Cyrillic characters. `FontFace.Covers(codePoint)` is the authoritative per-code-point query (it reads the character
map of the font); the list below is a guide to the Unicode blocks, measured from the character map against the Unicode
data of the .NET runtime (the counts are assigned characters of the block without controls, so they are approximate).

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

- **Version**: Noto Sans 2.015, Regular
- **A derived file**: Noto Sans is published upstream as a variable font. The file in this package is a static instance
  (weight 400, width 100) that was cut from that variable font with the fontTools instancer and is otherwise
  unmodified. The instancer output cannot be reproduced bit for bit (the `head` table carries a timestamp), so this
  package keeps the exact file and `licenses/thirdparty/PROVENANCE.md` records the command, the source variable font,
  and the SHA-256 checksum of the file.
- **License**: SIL Open Font License 1.1 (`OFL-1.1-no-RFN`), without a Reserved Font Name. The package contains
  `licenses/thirdparty/OFL.txt` and `licenses/thirdparty/PROVENANCE.md`; redistribution requires the license text. From
  code, `Collection.LicenseText` returns the license text, `Collection.Provenance` the provenance document, and
  `FontFace.License` the SPDX identifier of the face. The core package `DemaConsulting.Fonts` is MIT-licensed and has no
  fonts; the few lines of code of this package are MIT as well.

[link-repo]: https://github.com/demaconsulting/Fonts
[link-noto-sans]: https://github.com/notofonts/latin-greek-cyrillic
