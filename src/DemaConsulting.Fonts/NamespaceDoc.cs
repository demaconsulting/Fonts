namespace DemaConsulting.Fonts;

/// <summary>
///     Core API of the DEMA Consulting font packages: <c>FontFace</c> describes one font face (embedded in a font
///     package, read from a font file, or read from bytes), gives read-only access to its bytes, and reads its style,
///     weight, embedding permission, and character coverage from the font; <c>FontCollection</c> groups faces, finds one
///     by family and style or weight, and carries the license text and the provenance document of the fonts. This package contains
///     no font data; the font packages (<c>DemaConsulting.Fonts.Liberation</c>, <c>DemaConsulting.Fonts.Montserrat</c>,
///     <c>DemaConsulting.Fonts.NotoSymbols</c>, <c>DemaConsulting.Fonts.NotoMath</c>, <c>DemaConsulting.Fonts.NotoSans</c>, and
///     <c>DemaConsulting.Fonts.NotoEmoji</c>) depend on it and provide the fonts.
/// </summary>
/// <remarks>
///     <para>
///         Key rules: a font is always the unmodified upstream file; <c>FontFace.Open</c> returns a new read-only
///         stream on every call; <c>FontFace.Sha256</c> is the checksum that the provenance document records;
///         <c>FontCollection.Find</c> matches family (ignoring case) and style exactly and never synthesizes a face,
///         returning <see langword="null"/> for a missing style. Faces are values: faces are equal when they have the same
///         face index, family (ignoring case), weight and italic flag, and the same font data (the same embedded resource,
///         the same file, or bytes with the same content), so a renderer can cache its font objects by face. The family,
///         the weight, and the style can be overridden without reading anything (<c>FontFace.WithFamily</c>,
///         <c>FontFace.WithStyle</c>). Every face has a <c>Weight</c> from 1 to 1000 (<c>IsBold</c> is a weight of 600 or
///         more), and the selections (<c>SystemFontCatalog</c>, <c>FontFallbackChain</c>, <c>FontResolver</c>) accept a
///         weight in place of the bold flag and choose the nearest weight by the font matching of CSS Fonts Level 4
///         (the italic state first, then the weight); <c>FontCollection.Find</c> by weight is exact. All types are
///         thread-safe and, except for
///         <c>FontResolver</c> (which keeps a request cache, see below), immutable.
///     </para>
///     <para>
///         Font files are untrusted input: <c>FontFace.FromFile</c>, <c>FontFace.FromBytes</c>, and
///         <c>FontFace.ReadFaces</c> report a font whose data is malformed as <see cref="System.IO.InvalidDataException"/>
///         and as nothing else, and <c>FontFace.Covers</c> never throws. <c>FontFace.Covers</c> is the building block of
///         font selection (which font to use for a character a font lacks).
///     </para>
///     <para>
///         Selection: <c>FontFallbackChain.CreateStandard</c> assembles the font collections of the font packages that
///         your program ships into one deterministic chain (Liberation, Noto Sans, Noto Sans Math, Noto Sans Symbols,
///         Noto Sans Symbols 2, Noto Emoji) whatever the order in which you pass them; a package that you do not use is
///         simply absent. <c>GlyphFallback.Resolve</c> finds the face that draws a character that the face you chose
///         lacks, <c>GlyphFallback.SplitRuns</c> splits a whole text into runs that each have one face, and
///         <c>GlyphFallback.FindMissing</c> lists the characters that no face covers.
///         <c>FontResolver</c> resolves a CSS <c>font-family</c> list and a weight (or the bold flag) and the italic flag to a face
///         (<c>GenericFontFamilies</c> reads the list); a canceled token stops only the scan of an additional directory,
///         with <c>OperationCanceledException</c>, and no family text ever throws. A theme or brand font is registered as
///         <c>FontResolverOptions.AdditionalFaces</c> (named faces: found by family name, after a generic keyword and
///         before a common alias, the directories, the installed fonts, and the chain, but never the default and never
///         the face of a generic keyword); give a face the family name and the style of the theme with
///         <c>FontFace.WithFamily</c> and <c>FontFace.WithStyle</c>. <b>A <c>FontResolver</c> caches the requests that it
///         answers (family-list text, weight, italic), but the cache is bounded</b>: at most
///         <c>FontResolverOptions.MaxCachedRequests</c> entries (1,024 by default; 0 disables the cache), the least
///         recently used entry is dropped when it is full, and a list longer than 4,096 characters is never cached; the
///         cache changes no result, so a long-lived resolver can resolve family lists from untrusted input without its
///         memory growing beyond that bound. This library selects faces; shaping and glyph outlines stay in
///         the consuming libraries, such as PrintMark and CanvasNet.
///     </para>
///     <para>
///         Discovery: <c>FontDirectoryScanner</c> describes every font in the directory trees that you name (in a
///         deterministic order, within the bounds of <c>FontScanLimits</c>, skipping what cannot be read and never
///         following links to directories). <b>System fonts are opt-in</b>: the library never looks at the fonts that
///         are installed on the machine unless your code uses <c>SystemFontCatalog</c> or sets
///         <c>FontResolverOptions.UseSystemFonts</c>; those scan the well-known font directories of the platform once per
///         process. Pass <c>embeddableOnly: true</c> (or <c>FontResolverOptions.EmbeddableOnly</c>) to leave out the
///         directory and installed fonts whose license forbids embedding (the faces that you supply yourself are not
///         filtered: check <c>FontFace.IsEmbeddable</c>).
///     </para>
///     <para>
///         Licenses: this core package is MIT (the license of the repository code) and contains no font data. The font
///         packages declare the license of their fonts: <c>OFL-1.1-RFN</c> for Liberation and <c>OFL-1.1-no-RFN</c> for
///         the four Noto packages, both the SIL Open Font License 1.1. Get the license text from code with
///         <c>FontCollection.LicenseText</c>, the provenance document with <c>FontCollection.Provenance</c>, and the
///         SPDX identifier of one font with <c>FontFace.License</c>; the core package has no license text accessor of
///         its own (its MIT license is declared in the package metadata and in the LICENSE file of the repository).
///     </para>
///     <para>
///         Target frameworks: this package targets .NET Standard 2.0, .NET 10, and .NET 11. The font packages target
///         .NET Standard 2.0 only, on purpose: they embed the fonts in their assembly, so every additional target
///         framework would embed another copy and multiply the package size (the Liberation package is about 2.5 MB
///         and would be about 7.5 MB with three target frameworks), and one .NET Standard 2.0 assembly loads on
///         .NET Framework and on .NET 10 and 11.
///     </para>
/// </remarks>
/// <example>
///     Use the Liberation fonts from the <c>DemaConsulting.Fonts.Liberation</c> package: find a face, read its
///     metadata, and open its font file.
///     <code language="csharp">
/// using System;
/// using System.IO;
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.Liberation;
///
/// FontCollection fonts = LiberationFonts.Collection;
/// FontFace? face = fonts.Find("Liberation Sans", bold: true, italic: false);
/// if (face is not null)
/// {
///     using Stream stream = face.Open();
///     Console.WriteLine($"{face.FileName}: {face.Length} bytes, {face.License}, SHA-256 {face.Sha256}");
/// }
///
/// Console.WriteLine(fonts.LicenseText);
/// </code>
/// </example>
/// <example>
///     Embed a face in a PDF: a PDF library takes the font file as bytes (or as a stream), and the face supplies the
///     metadata for the font name, the style, and your own notices.
///     <code language="csharp">
/// using System;
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.Liberation;
///
/// FontFace face = LiberationFonts.SansBold;
/// byte[] fontBytes = face.ReadAllBytes();   // or: using Stream stream = face.Open();
/// string name = $"{face.Family}{(face.IsBold ? " Bold" : "")}{(face.IsItalic ? " Italic" : "")}";
/// Console.WriteLine($"Embed {face.FileName} as {name}: {fontBytes.Length} bytes, SHA-256 {face.Sha256}, license {face.License}");
/// // pdf.AddTrueTypeFont(fontBytes, name);  // the call of your PDF library
/// </code>
/// </example>
/// <example>
///     Use a font of your own, from a file or from bytes: every face of a font file (a <c>.ttc</c> collection has
///     several) is described, and each face tells whether it covers a character.
///     <code language="csharp">
/// using System;
/// using DemaConsulting.Fonts;
///
/// foreach (FontFace face in FontFace.ReadFaces("brand.ttc"))
/// {
///     Console.WriteLine($"#{face.FaceIndex} {face.Family} {face.SubfamilyName}: weight {face.WeightClass}, " +
///         $"serif {face.IsSerif?.ToString() ?? "unknown"}, fixed pitch {face.IsFixedPitch}, embeddable {face.IsEmbeddable}");
/// }
///
/// FontFace regular = FontFace.FromBytes(System.IO.File.ReadAllBytes("brand.ttf"), "brand.ttf");
/// Console.WriteLine($"Covers the euro sign: {regular.Covers(0x20AC)}");
/// </code>
/// </example>
/// <example>
///     Discover fonts: the fonts of a folder, and (opting in to system fonts) the closest installed font for a family.
///     <code language="csharp">
/// using System;
/// using DemaConsulting.Fonts;
///
/// foreach (FontFace face in FontDirectoryScanner.Scan(new[] { "brand-fonts" }))
/// {
///     Console.WriteLine($"{face.Family} {face.SubfamilyName}: {face.FilePath}");
/// }
///
/// // Opts in to system fonts (the font directories of the machine are scanned once per process)
/// FontFace? arial = SystemFontCatalog.FindBestMatch(
///     "Arial", bold: false, italic: false, serif: false, fixedPitch: false, embeddableOnly: true);
/// Console.WriteLine(arial is null ? "Not installed or not embeddable" : arial.FilePath);
/// </code>
/// </example>
/// <example>
///     Select fonts the way a renderer such as PrintMark does: build the fallback chain from the font packages that your
///     program ships, resolve a CSS family list to a face, and find the face that draws a character that it lacks. To
///     use the fonts that are installed on the machine too, opt in with <c>UseSystemFonts</c>, and add a brand font to the
///     chain with <c>Append</c>.
///     <code language="csharp">
/// using System;
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.Liberation;
/// using DemaConsulting.Fonts.NotoEmoji;
/// using DemaConsulting.Fonts.NotoMath;
/// using DemaConsulting.Fonts.NotoSans;
/// using DemaConsulting.Fonts.NotoSymbols;
///
/// // The order of the arguments does not matter; the chain is always Liberation, Noto Sans, Math, Symbols, Emoji
/// FontFallbackChain chain = FontFallbackChain.CreateStandard(
///     LiberationFonts.Collection, NotoSansFonts.Collection, NotoMathFonts.Collection,
///     NotoSymbolsFonts.Collection, NotoEmojiFonts.Collection);
/// chain = chain.Append(new[] { FontFace.FromFile("brand.ttf") });   // optional: a theme or brand font
///
/// var resolver = new FontResolver(chain, new FontResolverOptions { MapCommonAliasesToBundled = true });
/// ResolvedFont primary = resolver.Resolve("\"Helvetica Neue\", Arial, sans-serif", bold: false, italic: false, out string? failure);
///
/// GlyphResolution r = GlyphFallback.Resolve(primary.Face, 0x221D, chain);   // U+221D, proportional to
/// Console.WriteLine($"{r.Face.Family}, covered: {r.IsCovered}");            // Noto Sans Math, covered: True
///
/// // Opt in to the fonts of the machine, and never choose one whose license forbids embedding
/// var withSystemFonts = new FontResolver(chain, new FontResolverOptions { UseSystemFonts = true, EmbeddableOnly = true });
/// </code>
/// </example>
/// <example>
///     Use a theme font, as PrintMark does: the files of the theme are read as bytes through the sandbox of the caller
///     (<c>sandbox</c> stands for your own abstraction), given the family name and the style of their slot of the theme
///     with <c>WithFamily</c> and <c>WithStyle</c>, and registered as <c>AdditionalFaces</c>. They are found by their
///     name, but they never become the default: <c>serif</c> is still Liberation Serif. Faces are values, so a cache
///     keyed by <c>FontFace</c> keeps one renderer object for each face.
///     <code language="csharp">
/// using System;
/// using System.Collections.Generic;
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.Liberation;
/// using DemaConsulting.Fonts.NotoMath;
///
/// FontFace Theme(string file, bool bold, bool italic) =>
///     FontFace.FromBytes(sandbox.ReadAllBytes(file), file).WithFamily("Brand").WithStyle(bold, italic);
/// FontFace[] brandFaces =
/// [
///     Theme("fonts/Brand-Regular.ttf", bold: false, italic: false),
///     Theme("fonts/Brand-Bold.ttf", bold: true, italic: false),
/// ];
///
/// FontFallbackChain chain = FontFallbackChain.CreateStandard(LiberationFonts.Collection, NotoMathFonts.Collection);
/// var resolver = new FontResolver(chain, new FontResolverOptions { AdditionalFaces = brandFaces, MapCommonAliasesToBundled = true });
///
/// ResolvedFont brand = resolver.Resolve("Brand, Arial, sans-serif", bold: true, italic: false, out string? failure);
/// Console.WriteLine($"{brand.Family} from {brand.Source}");   // Brand from AdditionalFace
/// Console.WriteLine(resolver.Resolve("serif", bold: false, italic: false, out _).Family);   // Liberation Serif
///
/// // The runs of a text, one renderer object for each face
/// var renderers = new Dictionary&lt;FontFace, object&gt;();
/// foreach (GlyphRun run in GlyphFallback.SplitRuns(brand.Face, "a \u221D b", chain))
/// {
///     if (!renderers.ContainsKey(run.Face))
///     {
///         renderers[run.Face] = new object();   // for example the parsed font of run.Face.Open()
///     }
/// }
/// </code>
/// </example>
internal static class NamespaceDoc
{
}
