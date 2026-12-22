using System.Text.RegularExpressions;
using DemaConsulting.Fonts;

namespace OtsSoftwareTests;

/// <summary>
///     Helpers shared by the OTS font tests: reading a font face and the checksums of a provenance document.
/// </summary>
internal static class FontTestSupport
{
    /// <summary>
    ///     Reads a font face with the minimal TrueType reader.
    /// </summary>
    /// <param name="face">The face to read.</param>
    /// <returns>The reader over the font file of the face.</returns>
    public static TrueTypeReader Read(FontFace face)
    {
        return new TrueTypeReader(face.ReadAllBytes());
    }

    /// <summary>
    ///     Parses the checksum lines of a provenance document.
    /// </summary>
    /// <param name="provenance">The provenance text.</param>
    /// <returns>The recorded lowercase SHA-256 checksum for each file name.</returns>
    /// <remarks>
    ///     A checksum line is 64 lowercase hexadecimal characters, two spaces, and the file name, on a line of its own.
    /// </remarks>
    public static Dictionary<string, string> ParseChecksums(string provenance)
    {
        var checksums = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match match in Regex.Matches(provenance, @"^([0-9a-f]{64})  (\S+)\s*$", RegexOptions.Multiline))
        {
            checksums[match.Groups[2].Value] = match.Groups[1].Value;
        }

        return checksums;
    }
}
