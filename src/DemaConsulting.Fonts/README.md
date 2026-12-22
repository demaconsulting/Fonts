# DemaConsulting.Fonts

Core API of the [DEMA Consulting font packages][link-repo]: describes embedded font faces and collections of them.
This package contains **no font data**. Install a font package for the fonts; each one depends on this package.

## Installation

```bash
dotnet add package DemaConsulting.Fonts
```

Targets .NET Standard 2.0, .NET 8, .NET 9, .NET 10, and .NET 11.

## Getting Started

The font packages expose their fonts as a `FontCollection` through a static entry point, for example
`LiberationFonts.Collection` in `DemaConsulting.Fonts.Liberation`:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Liberation;

FontFace? face = LiberationFonts.Collection.Find("Liberation Sans", bold: true, italic: false);
using Stream stream = face!.Open();    // new read-only stream over the unmodified font file
Console.WriteLine(face.Sha256);        // matches the checksum in the provenance document
Console.WriteLine(LiberationFonts.Collection.LicenseText);
```

- `FontFace`: family, bold and italic flags, file name, SPDX license identifier, length, SHA-256 checksum, and
  `Open()` for a read-only stream of the font file.
- `FontCollection`: the faces, `Find(family, bold, italic)` (exact style, family compared ignoring case, `null` when
  missing), the license text, and the provenance document.

Fallback and shaping are not part of this library: consumers compose their own chain from the collections.

## The Font Packages

All packages share one version, so a font package always depends on the core package of the same release.

| Package | Contents | License |
| --- | --- | --- |
| [DemaConsulting.Fonts][core] | Core API, no font data | MIT |
| [DemaConsulting.Fonts.Liberation][lib] | Liberation Sans, Serif, and Mono (12 faces) | OFL-1.1-RFN |
| [DemaConsulting.Fonts.NotoSymbols][sym] | Noto Sans Symbols and Noto Sans Symbols 2 | OFL-1.1-no-RFN |
| [DemaConsulting.Fonts.NotoMath][math] | Noto Sans Math | OFL-1.1-no-RFN |
| [DemaConsulting.Fonts.NotoSans][sans] | Noto Sans Regular | OFL-1.1-no-RFN |
| [DemaConsulting.Fonts.NotoEmoji][emoji] | Noto Emoji (monochrome) Regular | OFL-1.1-no-RFN |

## License

The code of this package is licensed under the MIT License. The fonts of the font packages are licensed under the
SIL Open Font License 1.1 (SPDX `OFL-1.1-RFN` for Liberation, `OFL-1.1-no-RFN` for the Noto fonts); each font package
ships the license text and a provenance document.

[link-repo]: https://github.com/demaconsulting/Fonts
[core]: https://www.nuget.org/packages/DemaConsulting.Fonts
[lib]: https://www.nuget.org/packages/DemaConsulting.Fonts.Liberation
[sym]: https://www.nuget.org/packages/DemaConsulting.Fonts.NotoSymbols
[math]: https://www.nuget.org/packages/DemaConsulting.Fonts.NotoMath
[sans]: https://www.nuget.org/packages/DemaConsulting.Fonts.NotoSans
[emoji]: https://www.nuget.org/packages/DemaConsulting.Fonts.NotoEmoji
