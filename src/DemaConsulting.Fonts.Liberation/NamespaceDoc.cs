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
