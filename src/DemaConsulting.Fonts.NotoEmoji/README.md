# DemaConsulting.Fonts.NotoEmoji

The [Noto Emoji][link-noto-emoji] Regular font (monochrome) as an unmodified TrueType file embedded in the assembly,
with the license text and a provenance document. It covers the emoji as single-color outlines that take the text color.
Part of the [DEMA Consulting font packages][link-repo].

## Installation

```bash
dotnet add package DemaConsulting.Fonts.NotoEmoji
```

Targets .NET Standard 2.0 (runs on .NET Framework and on .NET 8 to 11) and depends on `DemaConsulting.Fonts`.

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

## Coverage

The font maps the cross mark ❌ (U+274C), the check mark button ✅ (U+2705), and the common emoji such as 😀 (U+1F600),
👍 (U+1F44D), ❤ (U+2764), and 🔥 (U+1F525). It has no color tables: every glyph is a single-color outline. It does not
map the Latin alphabet, and it does not map the plain check marks and crosses U+2713, U+2717, and U+2718; the
[Noto Symbols package][link-repo] provides those.

## Fonts and License

- **Version**: Noto Emoji 3.006, monochrome (unmodified; the static file that Google Fonts publishes for the family)
- **License**: SIL Open Font License 1.1 (`OFL-1.1-no-RFN`), without a Reserved Font Name. The package contains
  `licenses/thirdparty/OFL.txt` and `licenses/thirdparty/PROVENANCE.md` (source, version, and SHA-256 of the file);
  redistribution requires the license text.

[link-repo]: https://github.com/demaconsulting/Fonts
[link-noto-emoji]: https://github.com/googlefonts/emoji-bw
