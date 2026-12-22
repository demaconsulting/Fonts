using System.Globalization;

namespace DemaConsulting.Fonts;

/// <summary>
///     Per-character glyph fallback: finds a face that has a glyph for a character that the face a caller chose has none
///     for, by consulting a <see cref="FontFallbackChain"/>.
/// </summary>
/// <remarks>
///     <para>
///         The Liberation fonts cover Latin, Greek, Cyrillic, and common punctuation, but not many mathematical
///         operators, arrows, or symbols, so a character such as U+221D (proportional to) or U+226B (much greater than)
///         would otherwise be drawn as the missing-glyph box of the font (<c>.notdef</c>) without any diagnostic. With the
///         standard chain (<see cref="FontFallbackChain.CreateStandard(FontCollection[])"/>: Liberation, Noto Sans, Noto
///         Sans Math, Noto Sans Symbols, Noto Sans Symbols 2, Noto Emoji) that character resolves to a face that has it.
///     </para>
///     <para>
///         The result is <em>deterministic and machine independent</em> for a chain of bundled faces: only the faces of
///         the chain are consulted, never an installed font unless the caller put it into the chain. A face is chosen
///         for the design and the style of the primary face (bold, italic) as far as the chain offers it; nothing is
///         synthesized. A character that no face covers stays unresolved (<see cref="Resolve"/> reports
///         <see cref="GlyphResolution.IsCovered"/> as <see langword="false"/> and <see cref="FindMissing"/> lists it) so
///         a caller can report it.
///     </para>
///     <para>
///         A character that has no visible glyph (a control character, white space, a joiner, a variation selector) is
///         never replaced and never reported as missing; see <see cref="NeedsGlyph"/> and <see cref="IsIgnorable"/>. The
///         classification uses the Unicode data of the runtime, so a character that a newer Unicode version added may be
///         classified differently on .NET Framework.
///     </para>
///     <para>
///         This class selects faces only. It does not shape text and does not read glyph outlines: what to draw with the
///         chosen face is the job of the consumer. <see cref="SplitRuns"/> gives the runs of a whole text.
///     </para>
///     <para>
///         <b>Thread safety</b>: every member is pure and thread-safe (the chain is immutable and the faces are
///         immutable).
///     </para>
/// </remarks>
/// <example>
///     Find the face that draws each character of a text.
///     <code language="csharp">
/// using System;
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.Liberation;
/// using DemaConsulting.Fonts.NotoMath;
///
/// FontFallbackChain chain = FontFallbackChain.CreateStandard(LiberationFonts.Collection, NotoMathFonts.Collection);
/// FontFace primary = LiberationFonts.SansRegular;
///
/// foreach (char c in "a \u221D b")
/// {
///     GlyphResolution r = GlyphFallback.Resolve(primary, c, chain);
///     Console.WriteLine($"U+{(int)c:X4}: {r.Face.Family} (covered: {r.IsCovered})");
/// }
///
/// // The characters that no face of the chain covers, for a warning to the user
/// foreach (int codePoint in GlyphFallback.FindMissing(primary, "a \u4E2D b", chain))
/// {
///     Console.WriteLine($"No font has U+{codePoint:X4}");
/// }
/// </code>
/// </example>
public static class GlyphFallback
{
    /// <summary>
    ///     Tells whether a code point is a character that is expected to have a visible glyph.
    /// </summary>
    /// <param name="codePoint">The Unicode code point.</param>
    /// <returns>
    ///     <see langword="false"/> for control characters, white space, format characters (zero-width joiners,
    ///     bidirectional marks), variation selectors, surrogates, non-characters, and values that are not code points,
    ///     which are never replaced by a fallback glyph and never reported as missing; otherwise
    ///     <see langword="true"/>.
    /// </returns>
    public static bool NeedsGlyph(int codePoint)
    {
        // Ignorable characters never have a glyph; checking them first also guarantees that only a valid code point is
        // classified below. Every remaining white-space character (Unicode White_Space is exactly the Control,
        // SpaceSeparator, LineSeparator, and ParagraphSeparator members) is invisible too, so what is left is a
        // character that is expected to draw. No white-space character lies outside the Basic Multilingual Plane.
        return !IsIgnorable(codePoint) && !(codePoint <= 0xFFFF && char.IsWhiteSpace((char)codePoint));
    }

    /// <summary>
    ///     Tells whether a code point is invisible and zero width, so that a text layout must skip it
    ///     without drawing a glyph, without advancing the pen, and without breaking kerning.
    /// </summary>
    /// <param name="codePoint">The Unicode code point.</param>
    /// <returns>
    ///     <see langword="true"/> for an out-of-range value, a surrogate, a non-character, a variation
    ///     selector (U+FE00-U+FE0F, U+E0100-U+E01EF), a format character (zero-width joiners, bidirectional
    ///     marks, U+00AD soft hyphen, U+FEFF), or a control character that is not white space; otherwise
    ///     <see langword="false"/>. White space (including the tab and line-break controls) is
    ///     <em>not</em> ignorable: a layout handles it itself.
    /// </returns>
    /// <remarks>
    ///     This is the single definition shared by <see cref="NeedsGlyph"/> and the text layouts, so an
    ///     invisible character is never drawn as the missing-glyph box (<c>.notdef</c>) and never
    ///     reported as missing. Pure and thread-safe.
    /// </remarks>
    public static bool IsIgnorable(int codePoint)
    {
        // Out-of-range values are not Unicode scalar values at all.
        if (codePoint < 0 || codePoint > 0x10FFFF)
        {
            return true;
        }

        // A surrogate is half of a character, never a character
        if (codePoint is >= 0xD800 and <= 0xDFFF)
        {
            return true;
        }

        // Variation selectors modify the previous character and have no glyph of their own.
        if (codePoint is >= 0xFE00 and <= 0xFE0F or >= 0xE0100 and <= 0xE01EF)
        {
            return true;
        }

        // Non-characters are never assigned.
        if (codePoint is >= 0xFDD0 and <= 0xFDEF || (codePoint & 0xFFFE) == 0xFFFE)
        {
            return true;
        }

        // Format characters (joiners, bidirectional marks, soft hyphen, BOM) are invisible; a control character is
        // too unless it is white space, which a layout treats as a space or line break itself.
        var category = GetCategory(codePoint);
        return category == UnicodeCategory.Format
            || (category == UnicodeCategory.Control && !char.IsWhiteSpace((char)codePoint));
    }

    /// <summary>
    ///     Resolves the face to use for a code point, falling back to the faces of a chain when the primary face has
    ///     no glyph for it.
    /// </summary>
    /// <param name="primary">The face the caller chose. Must not be <see langword="null"/>.</param>
    /// <param name="codePoint">The Unicode code point to draw.</param>
    /// <param name="chain">The fallback chain. Must not be <see langword="null"/>; <see cref="FontFallbackChain.Empty"/> offers no fallback.</param>
    /// <returns>
    ///     The primary face, covered, when it has a glyph for the code point; otherwise, when
    ///     <see cref="NeedsGlyph"/> accepts the code point, the first face of
    ///     <see cref="FontFallbackChain.GetCandidates(FontFace)"/> that covers it, covered; otherwise the primary face,
    ///     not covered (its missing-glyph glyph is the one to draw).
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="primary"/> or <paramref name="chain"/> is <see langword="null"/>.</exception>
    public static GlyphResolution Resolve(FontFace primary, int codePoint, FontFallbackChain chain)
    {
        ArgumentNullException.ThrowIfNull(primary);
        ArgumentNullException.ThrowIfNull(chain);

        // Fast path: nothing is read from the chain for a character the primary face covers
        if (primary.Covers(codePoint))
        {
            return new GlyphResolution(primary, true);
        }

        if (!NeedsGlyph(codePoint))
        {
            return new GlyphResolution(primary, false);
        }

        var covering = chain.BestFaces(primary).FirstOrDefault(candidate => !candidate.IsSameData(primary) && candidate.Covers(codePoint));
        return covering is null ? new GlyphResolution(primary, false) : new GlyphResolution(covering, true);
    }

    /// <summary>
    ///     Splits a text into runs that are each drawn with one face: the primary face where it has the glyphs, and the
    ///     face of the chain that <see cref="Resolve"/> chooses for the characters that it lacks.
    /// </summary>
    /// <param name="primary">The face the caller chose. Must not be <see langword="null"/>.</param>
    /// <param name="text">The text to split. Must not be <see langword="null"/>; it may be empty and may hold any characters.</param>
    /// <param name="chain">The fallback chain. Must not be <see langword="null"/>; <see cref="FontFallbackChain.Empty"/> offers no fallback.</param>
    /// <returns>
    ///     The runs in text order; they follow each other without a gap and together hold every character of
    ///     <paramref name="text"/> (the lengths add up to its length), so an empty list for an empty text. The rules:
    ///     <list type="bullet">
    ///         <item>
    ///             <description>
    ///             Each code point is resolved exactly as <see cref="Resolve"/> resolves it for the primary face and the
    ///             chain, and adjacent code points that resolve to the same face (<see cref="FontFace.Equals(FontFace)"/>)
    ///             with the same <see cref="GlyphResolution.IsCovered"/> are one run.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///             A surrogate pair is one code point and is never split (<see cref="GlyphRun.Start"/> and
    ///             <see cref="GlyphRun.Length"/> count UTF-16 characters); a surrogate that is not part of a pair counts as
    ///             U+FFFD, as it does in <see cref="FindMissing"/>.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///             A character that needs no glyph (white space, a control character, a joiner, a variation selector, a
    ///             format character; see <see cref="NeedsGlyph"/> and <see cref="IsIgnorable"/>) and a combining mark
    ///             (general category <c>Mn</c>, <c>Me</c>, or <c>Mc</c>) stay with the <b>previous</b> run, whatever its face
    ///             (a mark must be drawn by the font of its base character, and a joiner must not split a sequence), and
    ///             they do not change the <see cref="GlyphRun.IsCovered"/> flag of that run. At the very start of the text
    ///             there is no previous run: such a character starts a run of the primary face, whose flag says whether the
    ///             primary face maps that character, and the next character joins that run only if it resolves to the
    ///             same face with the same flag.
    ///             </description>
    ///         </item>
    ///     </list>
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="primary"/>, <paramref name="text"/>, or <paramref name="chain"/> is <see langword="null"/>.</exception>
    /// <remarks>
    ///     Never throws for a text, whatever it holds. Reading the data of an embedded face can throw what
    ///     <see cref="FontFace.Covers"/> and the descriptive properties of <see cref="FontFace"/> document. The runs are the
    ///     unit that a renderer hands to its shaper: one font object for each run, which it can keep in a cache that is
    ///     keyed by the face (equal faces are the same key).
    /// </remarks>
    /// <example>
    ///     Draw a text in the face that a style sheet chose and draw the characters that this face lacks with the faces of
    ///     the chain, keeping one renderer font for each face.
    ///     <code language="csharp">
    /// using System;
    /// using System.Collections.Generic;
    /// using DemaConsulting.Fonts;
    /// using DemaConsulting.Fonts.Liberation;
    /// using DemaConsulting.Fonts.NotoEmoji;
    /// using DemaConsulting.Fonts.NotoMath;
    ///
    /// FontFallbackChain chain = FontFallbackChain.CreateStandard(
    ///     LiberationFonts.Collection, NotoMathFonts.Collection, NotoEmojiFonts.Collection);
    /// FontFace primary = LiberationFonts.SansBold;
    /// var renderers = new Dictionary&lt;FontFace, object&gt;();   // your renderer font objects, keyed by face
    ///
    /// string text = "Status \u2713 \u274C \u4E2D end";
    /// foreach (GlyphRun run in GlyphFallback.SplitRuns(primary, text, chain))
    /// {
    ///     if (!renderers.TryGetValue(run.Face, out object? font))
    ///     {
    ///         renderers[run.Face] = font = new object();   // for example the parsed font of run.Face.Open()
    ///     }
    ///
    ///     Console.WriteLine($"{run.Face.Family}: \"{text.Substring(run.Start, run.Length)}\" (covered: {run.IsCovered})");
    /// }
    /// </code>
    /// </example>
    public static IReadOnlyList<GlyphRun> SplitRuns(FontFace primary, string text, FontFallbackChain chain)
    {
        ArgumentNullException.ThrowIfNull(primary);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(chain);

        var runs = new List<GlyphRun>();
        var index = 0;
        while (index < text.Length)
        {
            var start = index;
            var codePoint = ReadCodePoint(text, ref index);

            // An attached character follows the face of the run before it, and does not decide anything
            var attached = !NeedsGlyph(codePoint) || IsCombiningMark(codePoint);
            if (attached && runs.Count > 0)
            {
                Extend(runs, index - start);
                continue;
            }

            var resolution = Resolve(primary, codePoint, chain);
            if (runs.Count > 0 && runs[^1].IsCovered == resolution.IsCovered && runs[^1].Face.Equals(resolution.Face))
            {
                Extend(runs, index - start);
                continue;
            }

            runs.Add(new GlyphRun(resolution.Face, start, index - start, resolution.IsCovered));
        }

        return runs.AsReadOnly();
    }

    /// <summary>
    ///     Makes the last run longer.
    /// </summary>
    /// <param name="runs">The runs; not empty.</param>
    /// <param name="length">The number of UTF-16 characters to add.</param>
    private static void Extend(List<GlyphRun> runs, int length)
    {
        var last = runs[^1];
        runs[^1] = last with { Length = last.Length + length };
    }

    /// <summary>
    ///     Tells whether a code point is a combining mark (general category <c>Mn</c>, <c>Me</c>, or <c>Mc</c>).
    /// </summary>
    /// <param name="codePoint">The code point; a valid code point that is not a surrogate.</param>
    /// <returns><see langword="true"/> for a non-spacing, enclosing, or spacing combining mark.</returns>
    private static bool IsCombiningMark(int codePoint) =>
        GetCategory(codePoint) is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.SpacingCombiningMark;

    /// <summary>
    ///     Lists the characters of a text that neither the primary face nor the faces of the chain cover.
    /// </summary>
    /// <param name="primary">The face the caller chose. Must not be <see langword="null"/>.</param>
    /// <param name="text">The text to check. Must not be <see langword="null"/>.</param>
    /// <param name="chain">The fallback chain. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     The distinct code points of <paramref name="text"/> that would be drawn as the missing-glyph box,
    ///     in ascending order; empty when every visible character resolves. A lone surrogate counts as
    ///     U+FFFD, as it does when the text is drawn.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="primary"/>, <paramref name="text"/>, or <paramref name="chain"/> is <see langword="null"/>.</exception>
    public static IReadOnlyList<int> FindMissing(FontFace primary, string text, FontFallbackChain chain)
    {
        ArgumentNullException.ThrowIfNull(primary);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(chain);

        var missing = new SortedSet<int>();
        var index = 0;
        while (index < text.Length)
        {
            var codePoint = ReadCodePoint(text, ref index);
            if (!NeedsGlyph(codePoint) || missing.Contains(codePoint))
            {
                continue;
            }

            if (!Resolve(primary, codePoint, chain).IsCovered)
            {
                missing.Add(codePoint);
            }
        }

        return new List<int>(missing);
    }

    /// <summary>
    ///     Reads the code point at an index of a text and moves the index past it.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of the character to read; receives the index after it (after both halves of a pair).</param>
    /// <returns>The code point; U+FFFD for a surrogate that is not part of a valid pair.</returns>
    private static int ReadCodePoint(string text, ref int index)
    {
        var first = text[index++];
        if (!char.IsSurrogate(first))
        {
            return first;
        }

        if (char.IsHighSurrogate(first) && index < text.Length && char.IsLowSurrogate(text[index]))
        {
            return char.ConvertToUtf32(first, text[index++]);
        }

        return 0xFFFD;
    }

    /// <summary>
    ///     Gets the Unicode category of a valid code point that is not a surrogate.
    /// </summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The category.</returns>
    private static UnicodeCategory GetCategory(int codePoint) =>
        codePoint <= 0xFFFF
            ? CharUnicodeInfo.GetUnicodeCategory((char)codePoint)
            : CharUnicodeInfo.GetUnicodeCategory(char.ConvertFromUtf32(codePoint), 0);
}
