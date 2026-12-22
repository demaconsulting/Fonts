namespace DemaConsulting.Fonts.Liberation;

/// <summary>
///     The Liberation fonts as embedded resources: <c>LiberationFonts</c> exposes the twelve faces (Sans, Serif, and
///     Mono in Regular, Bold, Italic, and Bold Italic) as static properties and as one <c>FontCollection</c>. Start at
///     <c>LiberationFonts</c>; <c>LiberationFonts.Collection</c> also returns the license text and the provenance
///     document.
/// </summary>
/// <remarks>
///     <para>
///         Key rules: the font files are the unmodified upstream files (version 2.1.5, SIL Open Font License 1.1); each
///         <c>FontFace.Sha256</c> equals the checksum in the provenance document; <c>FontFace.Open</c> returns a new
///         read-only stream on every call; everything is immutable and thread-safe; touching the class reads no font
///         data until a face is opened. The core types come from the <c>DemaConsulting.Fonts</c> package.
///     </para>
///     <para>
///         Coverage: <c>FontFace.Covers</c> is the authoritative per-code-point query. The faces map all of Basic Latin,
///         Latin-1 Supplement, Latin Extended-A and -B, IPA Extensions, Cyrillic, and Greek Extended, nearly all of Greek
///         and Coptic and Hebrew, most of Latin Extended Additional, and parts of General Punctuation, Currency
///         Symbols, Box Drawing, Geometric Shapes, and a few other symbol blocks; there is no Arabic, Indic, Thai, CJK,
///         or emoji. The README of the package lists the blocks with their approximate completeness.
///     </para>
///     <para>
///         License: the package declares <c>OFL-1.1-RFN</c>, the SIL Open Font License 1.1 of the fonts (the core package
///         <c>DemaConsulting.Fonts</c> is MIT and contains no fonts). Get the license text with
///         <c>LiberationFonts.Collection.LicenseText</c>, the provenance document with
///         <c>LiberationFonts.Collection.Provenance</c>, and the SPDX identifier of a face with
///         <c>FontFace.License</c>.
///     </para>
///     <para>
///         Why only .NET Standard 2.0: the fonts are embedded in the assembly, so every additional target framework
///         would embed another copy and multiply the package size (about 2.5 MB now, about 7.5 MB with three target
///         frameworks); one .NET Standard 2.0 assembly loads on .NET Framework and on .NET 10 and 11.
///     </para>
/// </remarks>
/// <example>
///     Open a face and find another one by family and style.
///     <code language="csharp">
/// using System;
/// using System.IO;
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.Liberation;
///
/// using Stream stream = LiberationFonts.SansBold.Open();
/// Console.WriteLine($"{LiberationFonts.SansBold.FileName}: {LiberationFonts.SansBold.Length} bytes");
///
/// FontFace? mono = LiberationFonts.Collection.Find(LiberationFonts.MonoFamily, bold: false, italic: true);
/// Console.WriteLine(mono?.FileName); // LiberationMono-Italic.ttf
///
/// Console.WriteLine(LiberationFonts.Collection.LicenseText);
/// </code>
/// </example>
internal static class NamespaceDoc
{
}
