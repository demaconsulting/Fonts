namespace DemaConsulting.Fonts.NotoSans;

/// <summary>
///     The Noto Sans Regular font as an embedded resource: <c>NotoSansFonts</c> exposes the Regular face as a static
///     property and as one <c>FontCollection</c>. Start at <c>NotoSansFonts</c>; <c>NotoSansFonts.Collection</c> also
///     returns the license text and the provenance document.
/// </summary>
/// <remarks>
///     <para>
///         Key rules: the font file is a static instance (weight 400, width 100) of the upstream Noto Sans 2.015
///         variable font, otherwise unmodified, under the SIL Open Font License 1.1; because the instancer output
///         cannot be reproduced bit for bit, the provenance document records the exact command and the checksum of the
///         file that ships. <c>FontFace.Sha256</c> equals that checksum; <c>FontFace.Open</c> returns a new read-only
///         stream on every call; everything is immutable and thread-safe; touching the class reads no font data until
///         the face is opened. The core types come from the <c>DemaConsulting.Fonts</c> package.
///     </para>
///     <para>
///         Coverage: <c>FontFace.Covers</c> is the authoritative per-code-point query. The face maps all of Basic Latin,
///         Latin-1 Supplement, Latin Extended-A, -B, -C, -E, and -F, IPA Extensions, Cyrillic and its Supplement and
///         Extended-A and -B, Devanagari, Greek Extended, General Punctuation, Superscripts and Subscripts, Currency
///         Symbols, and Letterlike Symbols, nearly all of Greek and Coptic, and part of Number Forms; there is no Arabic,
///         Hebrew, Thai, CJK, or emoji, and almost no symbol blocks. The README of the package lists the blocks with
///         their approximate completeness.
///     </para>
///     <para>
///         License: the package declares <c>OFL-1.1-no-RFN</c>, the SIL Open Font License 1.1 of the font (it states no
///         Reserved Font Name; the core package <c>DemaConsulting.Fonts</c> is MIT and contains no fonts). Get the
///         license text with <c>NotoSansFonts.Collection.LicenseText</c>, the provenance document with
///         <c>NotoSansFonts.Collection.Provenance</c>, and the SPDX identifier of the face with
///         <c>FontFace.License</c>.
///     </para>
///     <para>
///         Why only .NET Standard 2.0: the font is embedded in the assembly, so every additional target framework
///         would embed another copy and multiply the package size (about 0.35 MB now, about 1.1 MB with three target
///         frameworks); one .NET Standard 2.0 assembly loads on .NET Framework and on .NET 10 and 11.
///     </para>
/// </remarks>
/// <example>
///     Open the face and find it by family and style.
///     <code language="csharp">
/// using System;
/// using System.IO;
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.NotoSans;
///
/// using Stream stream = NotoSansFonts.Regular.Open();
/// Console.WriteLine($"{NotoSansFonts.Regular.FileName}: {NotoSansFonts.Regular.Length} bytes");
///
/// FontFace? sans = NotoSansFonts.Collection.Find(NotoSansFonts.Family, bold: false, italic: false);
/// Console.WriteLine(sans?.FileName); // NotoSans-Regular.ttf
///
/// Console.WriteLine(NotoSansFonts.Collection.LicenseText);
/// </code>
/// </example>
internal static class NamespaceDoc
{
}
