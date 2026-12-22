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
