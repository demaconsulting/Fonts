# DemaConsulting.Fonts

Core API of the [DEMA Consulting font packages][link-repo]: describes font faces (embedded in a font package, read from
a font file, or read from bytes) and collections of them. This package contains **no font data**. Install a font package
for the fonts; each one depends on this package.

## Installation

```bash
dotnet add package DemaConsulting.Fonts
```

Targets .NET Standard 2.0, .NET 10, and .NET 11. The font packages target .NET Standard 2.0 only, on
purpose: they embed the fonts in their assembly, so every additional target framework would embed another copy and
multiply the package size (the Liberation package is about 2.5 MB, and would be about 7.5 MB with three target
frameworks); a .NET Standard 2.0 assembly loads on .NET Framework and on .NET 10 and 11.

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

- `FontFace`: family, weight (1 to 1000) and italic flag (`IsBold` is `Weight >= 600`), file name, SPDX license
  identifier, length, SHA-256 checksum, and
  `Open()` for a read-only stream of the font file; from the font itself the subfamily, weight class, fixed pitch,
  serif, and embedding permission, and `Covers(codePoint)`, which says whether the face has a glyph for a character.
- `FontCollection`: the faces, `Find(family, bold, italic)` (exact style flags, family compared ignoring case, `null`
  when missing), `Find(family, weight, italic)` (the exact weight, for families with several weights such as Light and
  Regular), the license text, and the provenance document.

Selecting fonts (the fallback chain, the face that draws a character, and a CSS font-family list resolved to a face) is
part of this library, see *Selecting Fonts* below. Shaping text is not: consumers do that themselves.

## Selecting By Weight

Every selection can be asked for a weight from 1 to 1000 instead of the bold flag (`bold: true` is 700, `bold: false` is
400): `SystemFontCatalog.FindInFamily` and `FindBestMatch`, `FontFallbackChain.FindDefault` and `GetCandidates`, and
`FontResolver.Resolve`, whose `ResolvedFont` reports the `Weight` of the face that it chose. Within a family the nearest
face is chosen by the font matching of CSS Fonts Level 4: the italic state first, then the weight (from 400 to 500: up
to 500, then lighter, then heavier; below 400: lighter, then heavier; above 500: heavier, then lighter). A weight
outside 1 to 1000 throws `ArgumentOutOfRangeException`.

```csharp
using DemaConsulting.Fonts;

// Label the files of a theme by weight; WithStyle(weight, italic) changes what selection sees, not the font
FontFace[] theme =
[
    FontFace.FromFile("fonts/Brand-Light.ttf").WithFamily("Brand").WithStyle(300, false),
    FontFace.FromFile("fonts/Brand-Regular.ttf").WithFamily("Brand").WithStyle(400, false),
    FontFace.FromFile("fonts/Brand-Bold.ttf").WithFamily("Brand").WithStyle(700, false),
];
FontFace? semibold = SystemFontCatalog.FindInFamily(theme, "Brand", 600, italic: false);   // the 700 face
```

The calls with the bold flag keep working and give the same faces for the families with one face of each bold and italic
combination. Two behaviors differ for families that have several faces of one flag combination (the nearest to 400 or
700 is chosen, not the first one found) and for families that lack the exact style (the italic state is matched first);
see the user guide.

## Using a Font of Your Own

`FontFace` also describes a font that is not part of a font package, from a file or from bytes. `ReadFaces` returns
every readable face of a file (a `.ttc` collection has several, each addressed by `FaceIndex`); `FromFile` and
`FromBytes` describe one face. The header of the font is read at once, so a file that is not a usable font is refused
where it is handed over, with `InvalidDataException` and with no other exception for malformed data:

```csharp
using DemaConsulting.Fonts;

foreach (FontFace face in FontFace.ReadFaces("brand.ttc"))
{
    Console.WriteLine($"#{face.FaceIndex} {face.Family} {face.SubfamilyName}: weight {face.WeightClass}, " +
        $"embeddable {face.IsEmbeddable}, has the euro sign: {face.Covers(0x20AC)}");
}

FontFace regular = FontFace.FromBytes(File.ReadAllBytes("brand.ttf"), "brand.ttf");
```

`IsEmbeddable` is false when the font forbids embedding: the restricted-license bit of its `fsType` without the
preview-and-print or editable bit (the least restrictive usage permission applies, so a font with `fsType` 14 may be
embedded), or the bitmap-only bit (a font that also forbids subsetting, `FsType & 0x0100`, is embedded whole);
`IsSerif` is `null` when the font does not say. `Covers` never throws: a damaged or unreadable font simply covers
nothing.

## Discovering Fonts

`FontDirectoryScanner.Scan` describes every font in the directory trees that you name, as `FontFace` objects, in a
deterministic order (a folder's own fonts first, then its subfolders, each in path order) and within bounds
(`FontScanLimits`). A missing folder, an unreadable directory, or a damaged font is skipped, and a link to a directory
is never followed.

**System fonts are opt-in.** The library never looks at the fonts that are installed on the machine unless your code
uses `SystemFontCatalog`; its first use scans the well-known font directories of the platform once per process, so a
document that must look the same everywhere is not affected by what is installed. Pass `embeddableOnly: true` when you
embed the fonts you use, so that a font whose license forbids embedding is never chosen:

```csharp
using DemaConsulting.Fonts;

foreach (FontFace face in FontDirectoryScanner.Scan(new[] { "brand-fonts" }))
{
    Console.WriteLine($"{face.Family} {face.SubfamilyName}: {face.FilePath}");
}

// Opts in to system fonts (scans the font directories of the machine once per process)
FontFace? arial = SystemFontCatalog.FindBestMatch(
    "Arial", bold: false, italic: false, serif: false, fixedPitch: false, embeddableOnly: true);
```

## Selecting Fonts

A renderer has two questions for every piece of text: which font does the author's `font-family` list mean, and which
font draws a character that this font lacks. The core package answers both, the same way on every machine, and only
**selects** faces; shaping and glyph outlines stay in your renderer.

`FontFallbackChain.CreateStandard` assembles the font collections of the packages that you ship into one chain, in a
fixed order: Liberation (Sans, Serif, and Mono, matched to the design and style of the chosen face), Noto Sans, Noto
Sans Math, Noto Sans Symbols, Noto Sans Symbols 2, and Noto Emoji. The order of the arguments does not matter, and a
package that you do not use is simply absent. Where two fonts cover a character, the earlier one draws it (U+2713 check
mark resolves to Noto Sans Math, which comes before Noto Sans Symbols 2). `Append` and `Prepend` add faces of your own,
such as a theme font; each returns a new chain.

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Liberation;
using DemaConsulting.Fonts.NotoEmoji;
using DemaConsulting.Fonts.NotoMath;
using DemaConsulting.Fonts.NotoSans;
using DemaConsulting.Fonts.NotoSymbols;

FontFallbackChain chain = FontFallbackChain.CreateStandard(
    LiberationFonts.Collection, NotoSansFonts.Collection, NotoMathFonts.Collection,
    NotoSymbolsFonts.Collection, NotoEmojiFonts.Collection);

var resolver = new FontResolver(chain, new FontResolverOptions { MapCommonAliasesToBundled = true });
ResolvedFont primary = resolver.Resolve("\"Helvetica Neue\", Arial, sans-serif", bold: false, italic: false, out string? failure);

GlyphResolution r = GlyphFallback.Resolve(primary.Face, 0x221D, chain);   // U+221D, proportional to
Console.WriteLine($"{r.Face.Family}, covered: {r.IsCovered}");            // Noto Sans Math, covered: True

// The characters that no face covers (for example a CJK ideograph), for a warning to the user
foreach (int codePoint in GlyphFallback.FindMissing(primary.Face, "a \u4E2D", chain))
{
    Console.WriteLine($"No font has U+{codePoint:X4}");
}

// The runs of a text that are each drawn with one face (white space the primary face maps belongs to the primary face;
// marks, joiners, and variation selectors stay with the glyph before them)
foreach (GlyphRun run in GlyphFallback.SplitRuns(primary.Face, "a \u221D b", chain))
{
    Console.WriteLine($"{run.Face.Family}: {run.Start}+{run.Length}, covered: {run.IsCovered}");
}
```

`FontResolver` reads the list left to right: a generic keyword (`sans-serif`, `serif`, `monospace`, ...) resolves to the
default face of that design in the chain (the first stage of the chain supplies it), then the named faces in
`AdditionalFaces` (see *Using a Theme Font*), then, if you set `MapCommonAliasesToBundled`, a common alias such as
`Arial` or `Georgia` (the bundled design stands for it, unless a face of the chain has exactly that name), then the
folders in `AdditionalDirectories`, then, **only if you set `UseSystemFonts`**, the installed fonts, then the families
of the chain; nothing found gives the chain's sans-serif default and a reason in `failure`. Set `EmbeddableOnly` so that
a font of a folder or an installed font whose license forbids embedding is never chosen (the named faces and the faces
of the chain are yours: check `IsEmbeddable` of the result). With the standard chain above, the first stage is
Liberation, so the generic keywords resolve to Liberation Sans, Liberation Serif, and Liberation Mono, and an unresolved
request gives Liberation Sans; a chain that you build or prepend to (`Prepend` with a theme font, for example) supplies
its own defaults, which is why a theme font that should only be found by name goes into `AdditionalFaces` and not into
`Prepend`. `Resolve` gives a face for any text; its only exception is the `OperationCanceledException` of a canceled
token, and only when a lookup reaches the scan of an additional directory.

A consumer that holds a font of its own (not a `FontFace`) and knows its design and style asks for the fallback list
with `chain.GetCandidates(serif, fixedPitch, bold, italic)`: the same list that a face with those traits gets.

**The resolver caches the requests that it answers** (the exact family-list text, the weight, and italic), but the cache
is bounded: `FontResolverOptions.MaxCachedRequests` entries at most (1,024 by default; `0` disables the cache), the
least recently used entry is dropped when it is full, and a list longer than 4,096 characters is never cached. The cache
changes no result, so a long-lived resolver can resolve family lists from untrusted input without its memory growing
beyond that bound.

## Using a Theme Font

A theme or brand font has to be found by the name that the document uses, without changing what `serif`, `sans-serif`,
and `monospace` mean. Read the font files as bytes (here through a sandbox of your own, `sandbox` standing for whatever
abstraction hands you the bytes), describe each with `FontFace.FromBytes`, give the faces the family name and the style
of their slot of the theme with `WithFamily` and `WithStyle` (the name table and the style bits of the font file rarely
say it, and neither call reads anything), and register them as `FontResolverOptions.AdditionalFaces`. These **named
faces are found by their family name and style, searched before a common alias, the additional directories, the
installed fonts, and the chain, but they never become the default**: they are not part of the chain, so `serif` is still
Liberation Serif, and a character that the theme font lacks is drawn by the standard chain. The standard chain stays the
fallback and the source of the generic families:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Liberation;
using DemaConsulting.Fonts.NotoEmoji;
using DemaConsulting.Fonts.NotoMath;
using DemaConsulting.Fonts.NotoSans;
using DemaConsulting.Fonts.NotoSymbols;

// One face for each slot of the theme, read through the sandbox
FontFace Theme(string file, bool bold, bool italic) =>
    FontFace.FromBytes(sandbox.ReadAllBytes(file), file).WithFamily("Brand").WithStyle(bold, italic);
FontFace[] brandFaces =
[
    Theme("fonts/Brand-Regular.ttf", bold: false, italic: false),
    Theme("fonts/Brand-Bold.ttf", bold: true, italic: false),
];

FontFallbackChain chain = FontFallbackChain.CreateStandard(
    LiberationFonts.Collection, NotoSansFonts.Collection, NotoMathFonts.Collection,
    NotoSymbolsFonts.Collection, NotoEmojiFonts.Collection);
var resolver = new FontResolver(chain, new FontResolverOptions { AdditionalFaces = brandFaces, MapCommonAliasesToBundled = true });

ResolvedFont brand = resolver.Resolve("Brand, Arial, sans-serif", bold: true, italic: false, out string? failure);
// brand.Family is "Brand", brand.Source is FontSource.AdditionalFace, brand.Bold is true, failure is null
ResolvedFont serif = resolver.Resolve("serif", bold: false, italic: false, out failure);
// serif.Family is "Liberation Serif": the brand font did not become the default or the serif face

// The runs of a text: the brand face where it has the glyphs, the standard chain for the rest; keep one renderer
// object for each face (equal faces are the same key)
var renderers = new Dictionary<FontFace, object>();
foreach (GlyphRun run in GlyphFallback.SplitRuns(brand.Face, "Status \u2713 \u4E2D", chain))
{
    if (!renderers.ContainsKey(run.Face))
    {
        renderers[run.Face] = new object();   // for example the parsed font of run.Face.Open()
    }
}
```

Of two faces with the same family and style the first in the list wins; a `null` face is refused when the resolver is
created. `EmbeddableOnly` does **not** apply to the named faces (you supplied them: check `brand.Face.IsEmbeddable` and
report it), and a theme face that should also draw the characters that the standard fonts lack is added to the chain
too, with `chain.Append(brandFaces)`. A face of the chain or of the named faces that has exactly the name of a common
alias (a real `Segoe UI`) is found instead of the alias when `MapCommonAliasesToBundled` is on.

**Faces are values.** Two faces are equal (`Equals`, `GetHashCode`, and `IEquatable<FontFace>`) when they have the same
face index, the same family (ignoring case), the same weight and italic flag, and the same font data: the embedded
resource of the same assembly, the same file path (compared ignoring case on Windows and macOS), or bytes with the same
SHA-256 checksum and length, whichever object or array they are made from. The hash code reads no data. A face and its
`WithFamily` or `WithStyle` copy are different values over the same font data (`OriginalFamily` keeps the name that the
font was created with), so make the faces of a theme the same way each time and a dictionary keyed by the face finds
them again. A face from a file and a face from bytes of the same content are different faces, because comparing them
would mean reading the file.

## Embedding a Face in a PDF

A PDF library takes the font file as bytes (or as a stream); the face supplies the metadata for the font name, the
style, and your own notices. Any font package works the same way; this example uses the Liberation package:

```csharp
using DemaConsulting.Fonts;
using DemaConsulting.Fonts.Liberation;

FontFace face = LiberationFonts.SansBold;
byte[] fontBytes = face.ReadAllBytes();   // or: using Stream stream = face.Open();
string name = $"{face.Family}{(face.IsBold ? " Bold" : "")}{(face.IsItalic ? " Italic" : "")}";
Console.WriteLine($"Embed {face.FileName} as {name}: {fontBytes.Length} bytes, SHA-256 {face.Sha256}, license {face.License}");
// pdf.AddTrueTypeFont(fontBytes, name);  // the call of your PDF library
```

## The Font Packages

All packages share one version, so a font package always depends on the core package of the same release.

| Package | Contents | License |
| --- | --- | --- |
| [DemaConsulting.Fonts][core] | Core API, no font data | MIT |
| [DemaConsulting.Fonts.Liberation][lib] | Liberation Sans, Serif, and Mono (12 faces) | OFL-1.1-RFN |
| [DemaConsulting.Fonts.Montserrat][mont] | Montserrat (6 faces, Light to ExtraBold) | OFL-1.1-no-RFN |
| [DemaConsulting.Fonts.NotoSymbols][sym] | Noto Sans Symbols and Noto Sans Symbols 2 | OFL-1.1-no-RFN |
| [DemaConsulting.Fonts.NotoMath][math] | Noto Sans Math | OFL-1.1-no-RFN |
| [DemaConsulting.Fonts.NotoSans][sans] | Noto Sans (Regular, Bold, Italic, Bold Italic) | OFL-1.1-no-RFN |
| [DemaConsulting.Fonts.NotoEmoji][emoji] | Noto Emoji (monochrome) Regular | OFL-1.1-no-RFN |

## License

The code of this package is licensed under the MIT License, and the package contains no font data. The fonts of the font
packages are licensed under the SIL Open Font License 1.1 (SPDX `OFL-1.1-RFN` for Liberation, `OFL-1.1-no-RFN` for the
Noto fonts and Montserrat); each font package declares that license, ships the license text and a provenance document,
and returns them from code: `FontCollection.LicenseText` is the license text of the fonts of a collection,
`FontCollection.Provenance` the provenance document, and `FontFace.License` the SPDX identifier of one face. The core
package has no license text accessor of its own: its MIT license is declared in the package metadata and in the
`LICENSE` file of the repository.

[link-repo]: https://github.com/demaconsulting/Fonts
[core]: https://www.nuget.org/packages/DemaConsulting.Fonts
[lib]: https://www.nuget.org/packages/DemaConsulting.Fonts.Liberation
[mont]: https://www.nuget.org/packages/DemaConsulting.Fonts.Montserrat
[sym]: https://www.nuget.org/packages/DemaConsulting.Fonts.NotoSymbols
[math]: https://www.nuget.org/packages/DemaConsulting.Fonts.NotoMath
[sans]: https://www.nuget.org/packages/DemaConsulting.Fonts.NotoSans
[emoji]: https://www.nuget.org/packages/DemaConsulting.Fonts.NotoEmoji
