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
///     <see langword="true"/> when <paramref name="Face"/> maps the character to a glyph, which is the only thing that
///     this flag reports; <see langword="false"/> when the character stays unresolved because no face covers it, or
///     because it is invisible (such as a joiner or a variation selector) and the primary face does not map it, in which
///     case the caller draws the missing-glyph box of <paramref name="Face"/> or reports the character.
///     The flag is not a statement about whether the character is drawn: a primary face that maps an invisible
///     character (many fonts map the zero width joiner or a variation selector) gives <see langword="true"/> because the
///     face covers it, so a caller that wants to know whether a character needs a glyph at all asks
///     <see cref="GlyphFallback.NeedsGlyph"/> (an invisible character is normally not drawn, whatever this flag says),
///     and a caller that lists the characters that no face can draw uses <see cref="GlyphFallback.FindMissing"/>.
/// </param>
/// <remarks>
///     A value: it holds a reference to an immutable <see cref="FontFace"/> and a flag, so it is safe to copy and share
///     between threads. See <see cref="GlyphFallback.Resolve"/>.
/// </remarks>
public readonly record struct GlyphResolution(FontFace Face, bool IsCovered);
