using System.Text;

namespace DemaConsulting.Fonts.Fuzz.Targets;

/// <summary>
///     Fuzz target for <see cref="GenericFontFamilies"/>: the splitter of a CSS <c>font-family</c> list, with its quote,
///     comma, and backslash-escape handling, and the classifier of a family name.
/// </summary>
/// <remarks>
///     <para>
///         The input is text, decoded twice: as UTF-8 and as UTF-16 (little endian), so that both well-formed text and
///         unpaired surrogates reach the parser. A family list is untrusted text in a program that reads a style sheet or
///         an SVG file, so no input may make <see cref="GenericFontFamilies.SplitFamilyList"/> or
///         <see cref="GenericFontFamilies.TryClassify"/> throw.
///     </para>
///     <para>
///         Besides not throwing, the target checks what the documentation promises: every returned name is not empty and
///         has no surrounding white space, the result does not change when the same text is split again, and a name that
///         the classifier recognizes without the aliases is recognized with them too, as the same design. A broken promise
///         throws <see cref="InvalidOperationException"/>, which is a finding like any other exception.
///     </para>
/// </remarks>
internal static class FamiliesTarget
{
    /// <summary>
    ///     Splits and classifies the text of one input.
    /// </summary>
    /// <param name="data">The bytes of the input.</param>
    internal static void Run(byte[] data)
    {
        Inspect(Encoding.UTF8.GetString(data));
        Inspect(Encoding.Unicode.GetString(data));
    }

    /// <summary>
    ///     Splits one text and checks the result.
    /// </summary>
    /// <param name="text">The text.</param>
    private static void Inspect(string text)
    {
        var names = GenericFontFamilies.SplitFamilyList(text);
        var again = GenericFontFamilies.SplitFamilyList(text);
        if (!names.SequenceEqual(again, StringComparer.Ordinal))
        {
            throw new InvalidOperationException("Splitting the same text twice gave different lists.");
        }

        foreach (var name in names)
        {
            if (name.Length == 0 || name != name.Trim())
            {
                throw new InvalidOperationException($"The splitter returned a name that is empty or not trimmed: '{name}'.");
            }

            var keyword = GenericFontFamilies.TryClassify(name, false, out var keywordSerif, out var keywordFixedPitch);
            var alias = GenericFontFamilies.TryClassify(name, true, out var aliasSerif, out var aliasFixedPitch);
            if (keyword && (!alias || keywordSerif != aliasSerif || keywordFixedPitch != aliasFixedPitch))
            {
                throw new InvalidOperationException($"The aliases changed the class of the keyword '{name}'.");
            }
        }

        // The classifier takes any string, not only a name that the splitter returned
        GenericFontFamilies.TryClassify(text, true, out _, out _);
    }
}
