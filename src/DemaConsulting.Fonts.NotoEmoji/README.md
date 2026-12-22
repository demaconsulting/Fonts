# DemaConsulting.Fonts.NotoEmoji

The [Noto Emoji][link-noto-emoji] Regular font (monochrome) as an unmodified TrueType file embedded in the assembly,
with the license text and a provenance document. It covers the emoji as single-color outlines that take the text color.
Part of the [DEMA Consulting font packages][link-repo].

## Installation

```bash
dotnet add package DemaConsulting.Fonts.NotoEmoji
```

Targets .NET Standard 2.0 (runs on .NET Framework and on .NET 10 and 11) and depends on `DemaConsulting.Fonts`. It
targets .NET Standard 2.0 only, on purpose: the font is embedded in the assembly, so every additional target framework
would embed another copy and multiply the package size (about 0.6 MB now, about 1.8 MB with the three target frameworks
of the core package).

## Getting Started

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.NotoEmoji;

// Open the bytes of the face (a new read-only stream each time)
using Stream stream = NotoEmojiFonts.Regular.Open();

// Find the face by family and style (the font is Regular only)
FontFace? emoji = NotoEmojiFonts.Collection.Find(NotoEmojiFonts.Family, bold: false, italic: false);
Console.WriteLine(emoji?.FileName);   // NotoEmoji-Regular.ttf
Console.WriteLine(emoji?.Sha256);     // the checksum that PROVENANCE.md records

// The license text that must accompany the font when you redistribute it
Console.WriteLine(NotoEmojiFonts.Collection.LicenseText);
```

`NotoEmojiFonts` has a static property for the face (`Regular`), the family name, and `Collection` with the face.

## Embedding the Face in a PDF

A PDF library takes the font file as bytes (or as a stream); the face supplies the metadata for the font name, the
style, and your own notices. The font is monochrome, so a PDF library draws the emoji as single-color outlines:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.NotoEmoji;

FontFace face = NotoEmojiFonts.Regular;
byte[] fontBytes = face.ReadAllBytes();   // or: using Stream stream = face.Open();
string name = $"{face.Family}{(face.IsBold ? " Bold" : "")}{(face.IsItalic ? " Italic" : "")}";
Console.WriteLine($"Embed {face.FileName} as {name}: {fontBytes.Length} bytes, SHA-256 {face.Sha256}, license {face.License}");
// pdf.AddTrueTypeFont(fontBytes, name);  // the call of your PDF library
```

## Coverage

The font maps the cross mark ❌ (U+274C), the check mark button ✅ (U+2705), and the common emoji such as 😀 (U+1F600),
👍 (U+1F44D), ❤ (U+2764), and 🔥 (U+1F525). It has no color tables: every glyph is a single-color outline. It does not
map the Latin alphabet, and it does not map the plain check marks and crosses U+2713, U+2717, and U+2718; the
[Noto Symbols package][link-repo] provides those. `FontFace.Covers(codePoint)` is the authoritative per-code-point query
(it reads the character map of the font); the list below is a guide to the Unicode blocks, measured from the character
map against the Unicode data of the .NET runtime (the counts are assigned characters of the block without controls, so
they are approximate).

- **Most or all**: Emoticons (80 of 80), Symbols and Pictographs Extended-A (114 of 114), Supplemental Symbols
  and Pictographs (242 of 256), Transport and Map Symbols (105 of 118), and Miscellaneous Symbols and Pictographs (637
  of 768)
- **Partly**: Miscellaneous Symbols (83 of 256), Dingbats (33 of 192), Enclosed Alphanumeric Supplement (41 of 200, the
  regional indicators and some squared letters), Enclosed Ideographic Supplement (15 of 64), Tags (37 of 97), Geometric
  Shapes Extended (13 of 103), Miscellaneous Technical (18 of 256), Arrows (8 of 112), and a few characters each of
  Basic Latin (digits and a few signs only), Latin-1 Supplement, General Punctuation, Letterlike Symbols, and CJK
  Symbols
- **None**: every text script, including the Latin alphabet

## Fonts and License

- **Version**: Noto Emoji 3.006, monochrome (unmodified; the static file that Google Fonts publishes for the family)
- **License**: SIL Open Font License 1.1 (`OFL-1.1-no-RFN`), without a Reserved Font Name. The package contains
  `licenses/thirdparty/OFL.txt` and `licenses/thirdparty/PROVENANCE.md` (source, version, and SHA-256 of the file);
  redistribution requires the license text. From code, `Collection.LicenseText` returns the license text,
  `Collection.Provenance` the provenance document, and `FontFace.License` the SPDX identifier of the face. The core
  package `DemaConsulting.Fonts` is MIT-licensed and has no fonts; the few lines of code of this package are MIT as
  well.

[link-repo]: https://github.com/demaconsulting/Fonts
[link-noto-emoji]: https://github.com/googlefonts/emoji-bw
