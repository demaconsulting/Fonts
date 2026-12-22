namespace DemaConsulting.Fonts.NotoSymbols;

/// <summary>
///     The Noto Sans Symbols and Noto Sans Symbols 2 fonts as embedded resources: <c>NotoSymbolsFonts</c> exposes the
///     two Regular faces as static properties and as one <c>FontCollection</c>. Start at <c>NotoSymbolsFonts</c>;
///     <c>NotoSymbolsFonts.Collection</c> also returns the license text and the provenance document.
/// </summary>
/// <remarks>
///     <para>
///         Key rules: the font files are the unmodified upstream files (Noto Sans Symbols 2.003 and Noto Sans Symbols 2
///         2.008, SIL Open Font License 1.1); each <c>FontFace.Sha256</c> equals the checksum in the provenance
///         document; <c>FontFace.Open</c> returns a new read-only stream on every call; everything is immutable and
///         thread-safe; touching the class reads no font data until a face is opened. Only Noto Sans Symbols 2 has the
///         check marks, the warning sign, and the ballot boxes, so look characters up across the collection. The core
///         types come from the <c>DemaConsulting.Fonts</c> package.
///     </para>
/// </remarks>
/// <example>
///     Open a face and find another one by family and style.
///     <code language="csharp">
/// using System;
/// using System.IO;
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.NotoSymbols;
///
/// using Stream stream = NotoSymbolsFonts.Symbols2.Open();
/// Console.WriteLine($"{NotoSymbolsFonts.Symbols2.FileName}: {NotoSymbolsFonts.Symbols2.Length} bytes");
///
/// FontFace? symbols = NotoSymbolsFonts.Collection.Find(NotoSymbolsFonts.SymbolsFamily, bold: false, italic: false);
/// Console.WriteLine(symbols?.FileName); // NotoSansSymbols-Regular.ttf
///
/// Console.WriteLine(NotoSymbolsFonts.Collection.LicenseText);
/// </code>
/// </example>
internal static class NamespaceDoc
{
}
