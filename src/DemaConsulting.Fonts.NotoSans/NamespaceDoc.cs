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
