namespace DemaConsulting.Fonts;

/// <summary>
///     Core API of the DEMA Consulting font packages: <c>FontFace</c> describes one embedded font face and gives
///     read-only access to its bytes, and <c>FontCollection</c> groups faces, finds one by family and style, and
///     carries the license text and the provenance document of the fonts. This package contains no font data; the
///     font packages (<c>DemaConsulting.Fonts.Liberation</c>, <c>DemaConsulting.Fonts.NotoSymbols</c>,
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
///         Fallback (which font to use for a character a font lacks) and shaping are not part of this library;
///         consumers compose their own chain from the collections that the font packages expose.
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
internal static class NamespaceDoc
{
}
