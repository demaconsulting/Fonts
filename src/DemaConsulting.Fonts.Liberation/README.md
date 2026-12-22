# DemaConsulting.Fonts.Liberation

The 12 [Liberation fonts][link-liberation] (Sans, Serif, and Mono; Regular, Bold, Italic, and Bold Italic) as
unmodified TrueType files embedded in the assembly, with the license text and a provenance document. Part of the
[DEMA Consulting font packages][link-repo].

## Installation

```bash
dotnet add package DemaConsulting.Fonts.Liberation
```

Targets .NET Standard 2.0 (runs on .NET Framework and on .NET 8 to 11) and depends on `DemaConsulting.Fonts`.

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

## Fonts and License

- **Version**: Liberation Fonts 2.1.5 (unmodified; byte-identical to the upstream release archive)
- **Metric-compatible with**: Arial (Sans), Times New Roman (Serif), Courier New (Mono)
- **License**: SIL Open Font License 1.1 with Reserved Font Names (`OFL-1.1-RFN`). The package contains
  `licenses/thirdparty/liberation-fonts-2.1.5/LICENSE`, `licenses/thirdparty/liberation-fonts-2.1.5/AUTHORS`, and
  `licenses/thirdparty/PROVENANCE.md` (source, version, and SHA-256 of every file); redistribution requires the license
  text.

[link-repo]: https://github.com/demaconsulting/Fonts
[link-liberation]: https://github.com/liberationfonts/liberation-fonts
