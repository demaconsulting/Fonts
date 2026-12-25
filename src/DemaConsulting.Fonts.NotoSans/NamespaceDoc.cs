namespace DemaConsulting.Fonts.NotoSans;

/// <summary>
///     The Noto Sans fonts as embedded resources: <c>NotoSansFonts</c> exposes the Regular, Bold, Italic, and Bold
///     Italic faces as static properties and as one <c>FontCollection</c>. Start at <c>NotoSansFonts</c>;
///     <c>NotoSansFonts.Collection</c> also returns the license text and the provenance document.
/// </summary>
/// <remarks>
///     <para>
///         Key rules: the four font files are the static <c>full/ttf</c> files of the upstream Noto Sans 2.015 release,
///         unmodified and byte for byte, under the SIL Open Font License 1.1; the weights are 400 (Regular and Italic)
///         and 700 (Bold and Bold Italic), so <c>FontCollection.Find(family, weight, italic)</c> and the bool overload
///         both select each face. The provenance document records the release, the path of every file in the release
///         archive, the checksum of the archive, and the checksum of every file. <c>FontFace.Sha256</c> equals the
///         checksum of the file; <c>FontFace.Open</c> returns a new read-only stream on every call; everything is
///         immutable and thread-safe; touching the class reads no font data until a face is opened. The core types
///         come from the <c>DemaConsulting.Fonts</c> package.
///     </para>
///     <para>
///         Coverage: <c>FontFace.Covers</c> is the authoritative per-code-point query. The Regular and Bold faces map
///         all of Basic Latin, Latin-1 Supplement, Latin Extended-A, -B, -C, -E, and -F, IPA Extensions, Cyrillic and
///         its Supplement and Extended-A and -B, Devanagari, Greek Extended, General Punctuation, Superscripts and
///         Subscripts, Currency Symbols, and Letterlike Symbols, nearly all of Greek and Coptic, and part of Number
///         Forms; the Italic and Bold Italic faces map the same characters except three (U+10FB, U+20C0, and U+2183).
///         There is no Arabic, Hebrew, Thai, CJK, or emoji, and almost no symbol blocks. The README of the package
///         lists the blocks with their approximate completeness.
///     </para>
///     <para>
///         License: the package declares <c>OFL-1.1-no-RFN</c>, the SIL Open Font License 1.1 of the fonts (they state
///         no Reserved Font Name; the core package <c>DemaConsulting.Fonts</c> is MIT and contains no fonts). Get the
///         license text with <c>NotoSansFonts.Collection.LicenseText</c>, the provenance document with
///         <c>NotoSansFonts.Collection.Provenance</c>, and the SPDX identifier of a face with
///         <c>FontFace.License</c>.
///     </para>
///     <para>
///         Why only .NET Standard 2.0: the fonts are embedded in the assembly, so every additional target framework
///         would embed another copy and multiply the package size (the four fonts are 3.4 MB per target framework, so
///         10.1 MB with three target frameworks; as a compressed package that is about 1.7 MB now and about 5.1 MB);
///         one .NET Standard 2.0 assembly loads on .NET Framework and on .NET 10 and 11.
///     </para>
/// </remarks>
/// <example>
///     Open a face and find the faces by family, weight, and style.
///     <code language="csharp">
/// using System;
/// using System.IO;
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.NotoSans;
///
/// using Stream stream = NotoSansFonts.Regular.Open();
/// Console.WriteLine($"{NotoSansFonts.Regular.FileName}: {NotoSansFonts.Regular.Length} bytes");
///
/// FontFace? bold = NotoSansFonts.Collection.Find(NotoSansFonts.Family, 700, italic: false);
/// Console.WriteLine(bold?.FileName); // NotoSans-Bold.ttf
///
/// FontFace? italic = NotoSansFonts.Collection.Find(NotoSansFonts.Family, bold: false, italic: true);
/// Console.WriteLine(italic?.FileName); // NotoSans-Italic.ttf
///
/// Console.WriteLine(NotoSansFonts.Collection.LicenseText);
/// </code>
/// </example>
internal static class NamespaceDoc
{
}
