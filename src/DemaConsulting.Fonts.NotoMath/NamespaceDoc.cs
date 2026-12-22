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
