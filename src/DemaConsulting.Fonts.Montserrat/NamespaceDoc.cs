namespace DemaConsulting.Fonts.Montserrat;

/// <summary>
///     The Montserrat fonts as embedded resources: <c>MontserratFonts</c> exposes the Light, Regular, Bold, ExtraBold,
///     Italic, and Bold Italic faces as static properties and as one <c>FontCollection</c>. Start at
///     <c>MontserratFonts</c>; <c>MontserratFonts.Collection</c> also returns the license text and the provenance
///     document.
/// </summary>
/// <remarks>
///     <para>
///         Key rules: the six font files are the static files of the upstream Montserrat tag v7.222, unmodified and
///         byte for byte, under the SIL Open Font License 1.1; the weights are 300 (Light), 400 (Regular and Italic),
///         700 (Bold and Bold Italic), and 800 (ExtraBold). Bold and ExtraBold are both bold, and Light and Regular
///         are both not bold, so select a face by weight: <c>FontCollection.Find(family, weight, italic)</c> returns
///         each face exactly, <c>Find(family, bold, italic)</c> returns Bold or Regular (and the Italic faces), and
///         <c>SystemFontCatalog.FindInFamily</c> and <c>FontResolver.Resolve</c> with a weight choose the nearest face
///         for any other weight (600 gives Bold, 500 gives Regular, 900 gives ExtraBold, 200 gives Light). The
///         provenance document records the source, the tag, the commit, and the checksum of every file.
///         <c>FontFace.Sha256</c> equals the checksum of the file; <c>FontFace.Open</c> returns a new read-only
///         stream on every call; everything is immutable and thread-safe; touching the class reads no font data until
///         a face is opened. The core types come from the <c>DemaConsulting.Fonts</c> package.
///     </para>
///     <para>
///         Coverage: <c>FontFace.Covers</c> is the authoritative per-code-point query. All six faces map the same 970
///         characters: all of Basic Latin, Latin-1 Supplement, and Latin Extended-A, the complete Vietnamese alphabet
///         with its tone marks, the basic Cyrillic letters (U+0400 to U+045F: Russian, Ukrainian, Belarusian,
///         Bulgarian, Serbian, and Macedonian), part of Latin Extended-B and Latin Extended Additional, and common
///         punctuation, currency, arrow, and mathematical symbols. There are no Greek letters (only four symbols that
///         are also Greek letters), no Arabic, Hebrew, Thai, CJK, or emoji. The README of the package lists the blocks
///         with their approximate completeness.
///     </para>
///     <para>
///         License: the package declares <c>OFL-1.1-no-RFN</c>, the SIL Open Font License 1.1 of the fonts (they state
///         no Reserved Font Name; the core package <c>DemaConsulting.Fonts</c> is MIT and contains no fonts). Get the
///         license text with <c>MontserratFonts.Collection.LicenseText</c>, the provenance document with
///         <c>MontserratFonts.Collection.Provenance</c>, and the SPDX identifier of a face with
///         <c>FontFace.License</c>.
///     </para>
///     <para>
///         Why only .NET Standard 2.0: the fonts are embedded in the assembly, so every additional target framework
///         would embed another copy and multiply the package size (the six fonts are 1.7 MB per target framework, so
///         5.1 MB with three target frameworks; as a compressed package that is about 0.8 MB now and about 2.5 MB);
///         one .NET Standard 2.0 assembly loads on .NET Framework and on .NET 10 and 11.
///     </para>
/// </remarks>
/// <example>
///     Open a face and find the faces by family, weight, and style.
///     <code language="csharp">
/// using System;
/// using System.IO;
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.Montserrat;
///
/// using Stream stream = MontserratFonts.Light.Open();
/// Console.WriteLine($"{MontserratFonts.Light.FileName}: {MontserratFonts.Light.Length} bytes");
///
/// FontFace? extraBold = MontserratFonts.Collection.Find(MontserratFonts.Family, 800, italic: false);
/// Console.WriteLine(extraBold?.FileName); // Montserrat-ExtraBold.ttf
///
/// FontFace? bold = MontserratFonts.Collection.Find(MontserratFonts.Family, bold: true, italic: false);
/// Console.WriteLine(bold?.FileName); // Montserrat-Bold.ttf
///
/// FontFace? semiBold = SystemFontCatalog.FindInFamily(MontserratFonts.Collection.Faces, MontserratFonts.Family, 600, false);
/// Console.WriteLine(semiBold?.FileName); // Montserrat-Bold.ttf, the nearest weight to 600
///
/// Console.WriteLine(MontserratFonts.Collection.LicenseText);
/// </code>
/// </example>
internal static class NamespaceDoc
{
}
