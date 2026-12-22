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
    ///             A character that is <b>visually part of the character before it</b> always stays with the
    ///             <b>previous</b> run, whatever its face (a mark must be drawn by the font of its base character, and a
    ///             joiner, a variation selector, or a modifier must not split a glyph), and it does not change the
    ///             <see cref="GlyphRun.IsCovered"/> flag of that run. These are the combining marks (general category
    ///             <c>Mn</c>, <c>Me</c>, <c>Mc</c>), the emoji modifiers (U+1F3FB-U+1F3FF), every character for which
    ///             <see cref="IsIgnorable"/> is <see langword="true"/> (the zero width joiner U+200D and non-joiner U+200C,
    ///             the variation selectors U+FE00-U+FE0F and U+E0100-U+E01EF, the tag characters U+E0020-U+E007F and the
    ///             other format characters, the control characters that are not white space, non-characters), and every
    ///             Unicode <c>Default_Ignorable_Code_Point</c> (U+00AD, U+034F, U+061C, U+115F-U+1160, U+17B4-U+17B5,
    ///             U+180B-U+180F, U+200B-U+200F, U+202A-U+202E, U+2060-U+206F, U+3164, U+FE00-U+FE0F, U+FEFF, U+FFA0,
    ///             U+FFF0-U+FFF8, U+1BCA0-U+1BCA3, U+1D173-U+1D17A, U+E0000-U+E0FFF).
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///             <b>White space</b> (a code point of the Basic Multilingual Plane for which
    ///             <see cref="char.IsWhiteSpace(char)"/> is <see langword="true"/>: the tab and the line breaks
    ///             U+0009-U+000D, the space, U+0085, the no-break space U+00A0, U+1680, U+2000-U+200A such as the em space
    ///             U+2003, U+2028, U+2029, U+202F, U+205F, and U+3000; this is the Unicode <c>White_Space</c> property, and
    ///             <see cref="char.IsWhiteSpace(char)"/> gives the same answer on .NET Framework and on the newer runtimes
    ///             for the Basic Multilingual Plane, except for U+180E, which a runtime with an older Unicode version
    ///             calls white space, and which is a joined character here anyway) belongs to the
    ///             <b>primary</b> face whenever the primary face maps it (<see cref="FontFace.Covers"/>), as a covered
    ///             run, so that the width of a space does not depend on the face of the glyph next to it. Only when the
    ///             primary face does not map the white space character does it follow the previous run and leave its
    ///             <see cref="GlyphRun.IsCovered"/> flag as it is. The white space is not resolved through the chain.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///             At the very start of the text there is no previous run: a character that would attach to it (a joined
    ///             character or white space the primary face does not map) starts a run of the primary face, whose flag says
    ///             whether the primary face maps that character, and the next character joins that run only if it resolves
    ///             to the same face with the same flag.
    ///             </description>
    ///         </item>
    ///         <item>
    ///             <description>
    ///             The rule is per code point and deterministic; it is not a sequence-aware shaping. A character after a
    ///             zero width joiner (an emoji sequence) is an ordinary code point that is resolved on its own, so a
    ///             sequence whose parts need different faces can be split into several runs, and the consumer's shaper has
    ///             to deal with that.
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

            GlyphResolution resolution;
            if (IsJoined(codePoint))
            {
                // A character that is visually part of the glyph before it follows the run before it, whatever its face,
                // and does not decide anything; at the start of the text there is no run, so the primary face has it
                if (runs.Count > 0)
                {
                    Extend(runs, index - start);
                    continue;
                }

                resolution = new GlyphResolution(primary, primary.Covers(codePoint));
            }
            else if (IsWhiteSpace(codePoint))
            {
                // White space belongs to the primary face where that face maps it, so that its width does not depend on
                // the face of the glyph next to it; otherwise (or at the start of the text) the run before it has it
                if (primary.Covers(codePoint))
                {
                    resolution = new GlyphResolution(primary, true);
                }
                else if (runs.Count > 0)
                {
                    Extend(runs, index - start);
                    continue;
                }
                else
                {
                    resolution = new GlyphResolution(primary, false);
                }
            }
            else
            {
                resolution = Resolve(primary, codePoint, chain);
            }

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
    ///     Tells whether a code point is white space: a character in the Basic Multilingual Plane for which
    ///     <see cref="char.IsWhiteSpace(char)"/> is <see langword="true"/>.
    /// </summary>
    /// <param name="codePoint">The code point; a valid code point that is not a surrogate.</param>
    /// <returns>
    ///     <see langword="true"/> for U+0009-U+000D, U+0020, U+0085, U+00A0, and every other member of the Unicode
    ///     categories <c>Zs</c>, <c>Zl</c>, and <c>Zp</c> that the runtime knows (U+1680, U+2000-U+200A, U+2028, U+2029,
    ///     U+202F, U+205F, U+3000); this is the Unicode <c>White_Space</c> property, and the same test as
    ///     <see cref="NeedsGlyph"/> uses.
    /// </returns>
    private static bool IsWhiteSpace(int codePoint) => codePoint <= 0xFFFF && char.IsWhiteSpace((char)codePoint);

    /// <summary>
    ///     Tells whether a code point is visually part of the character before it, so that <see cref="SplitRuns"/> always
    ///     keeps it in the run of that character.
    /// </summary>
    /// <param name="codePoint">The code point; a valid code point that is not a surrogate.</param>
    /// <returns>
    ///     <see langword="true"/> for a combining mark (general category <c>Mn</c>, <c>Me</c>, or <c>Mc</c>), an emoji
    ///     modifier (U+1F3FB-U+1F3FF), a character for which <see cref="IsIgnorable"/> is <see langword="true"/> (a
    ///     zero width joiner or non-joiner, a variation selector, a format character such as a tag character or a
    ///     bidirectional mark, a control character that is not white space), and a Unicode
    ///     <c>Default_Ignorable_Code_Point</c> (see <see cref="IsDefaultIgnorable"/>).
    /// </returns>
    private static bool IsJoined(int codePoint) =>
        GetCategory(codePoint) is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.SpacingCombiningMark
        || codePoint is >= 0x1F3FB and <= 0x1F3FF
        || IsIgnorable(codePoint)
        || IsDefaultIgnorable(codePoint);

    /// <summary>
    ///     Tells whether a code point has the Unicode <c>Default_Ignorable_Code_Point</c> property, from a table of the
    ///     ranges of the property (it does not depend on the Unicode data of the runtime).
    /// </summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>
    ///     <see langword="true"/> for U+00AD, U+034F, U+061C, U+115F-U+1160, U+17B4-U+17B5, U+180B-U+180F,
    ///     U+200B-U+200F, U+202A-U+202E, U+2060-U+206F, U+3164, U+FE00-U+FE0F, U+FEFF, U+FFA0, U+FFF0-U+FFF8,
    ///     U+1BCA0-U+1BCA3, U+1D173-U+1D17A, and U+E0000-U+E0FFF.
    /// </returns>
    private static bool IsDefaultIgnorable(int codePoint) =>
        codePoint is 0x00AD or 0x034F or 0x061C or >= 0x115F and <= 0x1160 or >= 0x17B4 and <= 0x17B5
            or >= 0x180B and <= 0x180F or >= 0x200B and <= 0x200F or >= 0x202A and <= 0x202E
            or >= 0x2060 and <= 0x206F or 0x3164 or >= 0xFE00 and <= 0xFE0F or 0xFEFF or 0xFFA0
            or >= 0xFFF0 and <= 0xFFF8 or >= 0x1BCA0 and <= 0x1BCA3 or >= 0x1D173 and <= 0x1D17A
            or >= 0xE0000 and <= 0xE0FFF;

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
