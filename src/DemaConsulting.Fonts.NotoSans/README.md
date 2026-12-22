# DemaConsulting.Fonts.NotoSans

The [Noto Sans][link-noto-sans] Regular font as a TrueType file embedded in the assembly, with the license text and a
provenance document. Noto Sans covers Latin, Greek, and Cyrillic. Part of the
[DEMA Consulting font packages][link-repo].

## Installation

```bash
dotnet add package DemaConsulting.Fonts.NotoSans
```

Targets .NET Standard 2.0 (runs on .NET Framework and on .NET 8 to 11) and depends on `DemaConsulting.Fonts`.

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

## Coverage

The font maps all printable ASCII characters (U+0020 to U+007E), the basic Latin text range, and many more Latin, Greek,
and Cyrillic characters.

## Fonts and License

- **Version**: Noto Sans 2.015, Regular
- **A derived file**: Noto Sans is published upstream as a variable font. The file in this package is a static instance
  (weight 400, width 100) that was cut from that variable font with the fontTools instancer and is otherwise
  unmodified. The instancer output cannot be reproduced bit for bit (the `head` table carries a timestamp), so this
  package keeps the exact file and `licenses/thirdparty/PROVENANCE.md` records the command, the source variable font,
  and the SHA-256 checksum of the file.
- **License**: SIL Open Font License 1.1 (`OFL-1.1-no-RFN`), without a Reserved Font Name. The package contains
  `licenses/thirdparty/OFL.txt` and `licenses/thirdparty/PROVENANCE.md`; redistribution requires the license text.

[link-repo]: https://github.com/demaconsulting/Fonts
[link-noto-sans]: https://github.com/notofonts/latin-greek-cyrillic
