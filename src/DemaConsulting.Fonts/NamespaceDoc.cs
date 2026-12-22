namespace DemaConsulting.Fonts;

/// <summary>
///     Core API of the DEMA Consulting font packages: <c>FontFace</c> describes one font face (embedded in a font
///     package, read from a font file, or read from bytes), gives read-only access to its bytes, and reads its style,
///     weight, embedding permission, and character coverage from the font; <c>FontCollection</c> groups faces, finds one
///     by family and style, and carries the license text and the provenance document of the fonts. This package contains
///     no font data; the font packages (<c>DemaConsulting.Fonts.Liberation</c>, <c>DemaConsulting.Fonts.NotoSymbols</c>,
///     <c>DemaConsulting.Fonts.NotoMath</c>, <c>DemaConsulting.Fonts.NotoSans</c>, and
///     <c>DemaConsulting.Fonts.NotoEmoji</c>) depend on it and provide the fonts.
/// </summary>
/// <remarks>
///     <para>
///         Key rules: a font is always the unmodified upstream file; <c>FontFace.Open</c> returns a new read-only
///         stream on every call; <c>FontFace.Sha256</c> is the checksum that the provenance document records;
///         <c>FontCollection.Find</c> matches family (ignoring case) and style exactly and never synthesizes a face,
///         returning <see langword="null"/> for a missing style. All types are immutable and thread-safe.
///     </para>
///     <para>
///         Font files are untrusted input: <c>FontFace.FromFile</c>, <c>FontFace.FromBytes</c>, and
///         <c>FontFace.ReadFaces</c> report a font whose data is malformed as <see cref="System.IO.InvalidDataException"/>
///         and as nothing else, and <c>FontFace.Covers</c> never throws. <c>FontFace.Covers</c> is the building block of
///         a fallback chain (which font to use for a character a font lacks); the chain itself and shaping are not part
///         of this library, and consumers compose their own chain from the collections that the font packages expose.
///     </para>
///     <para>
///         Discovery: <c>FontDirectoryScanner</c> describes every font in the directory trees that you name (in a
///         deterministic order, within the bounds of <c>FontScanLimits</c>, skipping what cannot be read and never
///         following links to directories). <b>System fonts are opt-in</b>: the library never looks at the fonts that
///         are installed on the machine unless your code uses <c>SystemFontCatalog</c>, whose <c>Faces</c> and
///         <c>FindBestMatch</c> scan the well-known font directories of the platform once per process. Pass
///         <c>embeddableOnly: true</c> to leave out the fonts whose license forbids embedding.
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
///         Target frameworks: this package targets .NET Standard 2.0 and .NET 8 to 11. The font packages target
///         .NET Standard 2.0 only, on purpose: they embed the fonts in their assembly, so every additional target
///         framework would embed another copy and multiply the package size (the Liberation package is about 2.5 MB
///         and would be about 12 MB with five target frameworks), and one .NET Standard 2.0 assembly loads on
///         .NET Framework and on .NET 8 to 11.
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
internal static class NamespaceDoc
{
}
