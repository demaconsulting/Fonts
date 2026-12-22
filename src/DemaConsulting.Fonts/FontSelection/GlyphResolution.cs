namespace DemaConsulting.Fonts;

/// <summary>
///     The outcome of choosing a font for one character: the face to draw it with, and whether that face has a glyph for
///     it.
/// </summary>
/// <param name="Face">
///     The face to use. The face the caller chose (the primary face) when it covers the character, or when no face
///     covers it or the character needs no glyph; otherwise the first face of the fallback chain that covers it.
/// </param>
/// <param name="IsCovered">
///     <see langword="true"/> when <paramref name="Face"/> has a glyph for the character; <see langword="false"/> when
///     the character stays unresolved (it is invisible, such as a joiner, or no face covers it), in which case the
///     caller draws the missing-glyph box of <paramref name="Face"/> or reports the character.
/// </param>
/// <remarks>
///     A value: it holds a reference to an immutable <see cref="FontFace"/> and a flag, so it is safe to copy and share
///     between threads. See <see cref="GlyphFallback.Resolve"/>.
/// </remarks>
public readonly record struct GlyphResolution(FontFace Face, bool IsCovered);
