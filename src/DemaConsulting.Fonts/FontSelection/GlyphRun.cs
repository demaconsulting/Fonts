namespace DemaConsulting.Fonts;

/// <summary>
///     A run of a text that is drawn with one face: a part of the text, in UTF-16 units, and the face that has the
///     glyphs for it.
/// </summary>
/// <param name="Face">
///     The face for the run: the face the caller chose (the primary face) or the face of the fallback chain that
///     <see cref="GlyphFallback.Resolve"/> chose for the characters of the run.
/// </param>
/// <param name="Start">The index of the first UTF-16 character of the run in the text; never inside a surrogate pair.</param>
/// <param name="Length">The number of UTF-16 characters of the run; at least 1, and never ends inside a surrogate pair.</param>
/// <param name="IsCovered">
///     <see langword="true"/> when <paramref name="Face"/> has a glyph for the characters that decided the run (see
///     <see cref="GlyphResolution.IsCovered"/>); <see langword="false"/> for a run of characters that no face covers,
///     which the caller draws with the missing-glyph box of <paramref name="Face"/> or reports. The characters that
///     follow the previous run (a combining mark, a joiner, a variation selector, and the other characters that are part of
///     the glyph before them; white space that the primary face does not map) do not change the flag of the run they
///     belong to; white space that the primary face maps is a covered run of the primary face. See
///     <see cref="GlyphFallback.SplitRuns"/>.
/// </param>
/// <remarks>
///     A value: it holds a reference to an immutable <see cref="FontFace"/> and three numbers, so it is safe to copy and
///     share between threads. Two runs are equal when their faces are equal (<see cref="FontFace.Equals(FontFace)"/>) and
///     the numbers and the flag are the same. The text of the run is <c>text.Substring(Start, Length)</c>.
/// </remarks>
public readonly record struct GlyphRun(FontFace Face, int Start, int Length, bool IsCovered);
