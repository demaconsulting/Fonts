namespace DemaConsulting.Fonts;

/// <summary>
///     The font face a request resolved to.
/// </summary>
/// <param name="Face">
///     The selected face; shared (the same face object is returned for the same face of a resolver) and safe to use from
///     several threads. Read its bytes with <see cref="FontFace.Open"/> or <see cref="FontFace.ReadAllBytes"/>.
/// </param>
/// <param name="Family">
///     The family name of the face: for a bundled face, for example, <c>Liberation Sans</c>, <c>Liberation Serif</c> or
///     <c>Liberation Mono</c>; otherwise the family name the font file reports.
/// </param>
/// <param name="Source">Where the face came from.</param>
/// <param name="Bold">Whether the face is bold (the style of the face, which may differ from the style requested).</param>
/// <param name="Italic">Whether the face is italic (the style of the face, which may differ from the style requested).</param>
/// <remarks>
///     The resolver selects a face; it does not build anything that draws. A renderer builds its own font object from the
///     bytes of <paramref name="Face"/>.
/// </remarks>
public sealed record ResolvedFont(FontFace Face, string Family, FontSource Source, bool Bold, bool Italic);
