namespace DemaConsulting.Fonts.NotoEmoji;

/// <summary>
///     The Noto Emoji font (monochrome) as an embedded resource: <c>NotoEmojiFonts</c> exposes the Regular face as a
///     static property and as one <c>FontCollection</c>. Start at <c>NotoEmojiFonts</c>;
///     <c>NotoEmojiFonts.Collection</c> also returns the license text and the provenance document.
/// </summary>
/// <remarks>
///     <para>
///         Key rules: the font file is the unmodified static file that Google Fonts publishes (Noto Emoji 3.006, SIL
///         Open Font License 1.1) and has single-color outlines without color tables; <c>FontFace.Sha256</c> equals the
///         checksum in the provenance document; <c>FontFace.Open</c> returns a new read-only stream on every call;
///         everything is immutable and thread-safe; touching the class reads no font data until the face is opened.
///         The core types come from the <c>DemaConsulting.Fonts</c> package.
///     </para>
///     <para>
///         Coverage: <c>FontFace.Covers</c> is the authoritative per-code-point query. The face maps all of Emoticons and
///         Symbols and Pictographs Extended-A, nearly all of Supplemental Symbols and Pictographs and Transport and Map
///         Symbols, most of Miscellaneous Symbols and Pictographs, and part of Miscellaneous Symbols, Dingbats, and the
///         enclosed alphanumeric blocks; it maps no text script (not even the Latin alphabet). The README of the package
///         lists the blocks with their approximate completeness.
///     </para>
///     <para>
///         License: the package declares <c>OFL-1.1-no-RFN</c>, the SIL Open Font License 1.1 of the font (it states no
///         Reserved Font Name; the core package <c>DemaConsulting.Fonts</c> is MIT and contains no fonts). Get the
///         license text with <c>NotoEmojiFonts.Collection.LicenseText</c>, the provenance document with
///         <c>NotoEmojiFonts.Collection.Provenance</c>, and the SPDX identifier of the face with
///         <c>FontFace.License</c>.
///     </para>
///     <para>
///         Why only .NET Standard 2.0: the font is embedded in the assembly, so every additional target framework
///         would embed another copy and multiply the package size (about 0.6 MB now, about 1.8 MB with three target
///         frameworks); one .NET Standard 2.0 assembly loads on .NET Framework and on .NET 10 and 11.
///     </para>
/// </remarks>
/// <example>
///     Open the face and find it by family and style.
///     <code language="csharp">
/// using System;
/// using System.IO;
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.NotoEmoji;
///
/// using Stream stream = NotoEmojiFonts.Regular.Open();
/// Console.WriteLine($"{NotoEmojiFonts.Regular.FileName}: {NotoEmojiFonts.Regular.Length} bytes");
///
/// FontFace? emoji = NotoEmojiFonts.Collection.Find(NotoEmojiFonts.Family, bold: false, italic: false);
/// Console.WriteLine(emoji?.FileName); // NotoEmoji-Regular.ttf
///
/// Console.WriteLine(NotoEmojiFonts.Collection.LicenseText);
/// </code>
/// </example>
internal static class NamespaceDoc
{
}
