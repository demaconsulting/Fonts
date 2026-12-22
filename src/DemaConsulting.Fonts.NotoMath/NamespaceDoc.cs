namespace DemaConsulting.Fonts.NotoMath;

/// <summary>
///     The Noto Sans Math font as an embedded resource: <c>NotoMathFonts</c> exposes the Regular face as a static
///     property and as one <c>FontCollection</c>. Start at <c>NotoMathFonts</c>; <c>NotoMathFonts.Collection</c> also
///     returns the license text and the provenance document.
/// </summary>
/// <remarks>
///     <para>
///         Key rules: the font file is the unmodified upstream file (Noto Sans Math 3.000, SIL Open Font License 1.1);
///         <c>FontFace.Sha256</c> equals the checksum in the provenance document; <c>FontFace.Open</c> returns a new
///         read-only stream on every call; everything is immutable and thread-safe; touching the class reads no font
///         data until the face is opened. The core types come from the <c>DemaConsulting.Fonts</c> package.
///     </para>
///     <para>
///         Coverage: <c>FontFace.Covers</c> is the authoritative per-code-point query. The face maps all of Basic Latin,
///         Arrows, Mathematical Operators, Geometric Shapes, Miscellaneous Mathematical Symbols-A and -B, Supplemental
///         Arrows-A and -B, Supplemental Mathematical Operators, Mathematical Alphanumeric Symbols, and Arabic
///         Mathematical Alphabetic Symbols, and part of Letterlike Symbols, Miscellaneous Technical, Miscellaneous
///         Symbols and Arrows, and the Greek, Cyrillic, and Arabic letters that mathematics uses; it is a symbol font and
///         has no text alphabets, CJK, or emoji. The README of the package lists the blocks with their approximate
///         completeness.
///     </para>
///     <para>
///         License: the package declares <c>OFL-1.1-no-RFN</c>, the SIL Open Font License 1.1 of the font (it states no
///         Reserved Font Name; the core package <c>DemaConsulting.Fonts</c> is MIT and contains no fonts). Get the
///         license text with <c>NotoMathFonts.Collection.LicenseText</c>, the provenance document with
///         <c>NotoMathFonts.Collection.Provenance</c>, and the SPDX identifier of the face with
///         <c>FontFace.License</c>.
///     </para>
///     <para>
///         Why only .NET Standard 2.0: the font is embedded in the assembly, so every additional target framework
///         would embed another copy and multiply the package size (about 0.5 MB now, about 1.5 MB with three target
///         frameworks); one .NET Standard 2.0 assembly loads on .NET Framework and on .NET 10 and 11.
///     </para>
/// </remarks>
/// <example>
///     Open the face and find it by family and style.
///     <code language="csharp">
/// using System;
/// using System.IO;
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.NotoMath;
///
/// using Stream stream = NotoMathFonts.Math.Open();
/// Console.WriteLine($"{NotoMathFonts.Math.FileName}: {NotoMathFonts.Math.Length} bytes");
///
/// FontFace? math = NotoMathFonts.Collection.Find(NotoMathFonts.MathFamily, bold: false, italic: false);
/// Console.WriteLine(math?.FileName); // NotoSansMath-Regular.ttf
///
/// Console.WriteLine(NotoMathFonts.Collection.LicenseText);
/// </code>
/// </example>
internal static class NamespaceDoc
{
}
