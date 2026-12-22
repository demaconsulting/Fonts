using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace DemaConsulting.Fonts.TestSupport;

/// <summary>
///     Helpers shared by the font tests (the OTS tests and the system and unit tests of the font packages): reading a
///     font face, the checksums of a provenance document, and the bytes of an embedded resource.
/// </summary>
/// <remarks>
///     The source file is shared (linked) by every test project of the repository; it lives in <c>test/TestSupport</c>.
/// </remarks>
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

    /// <summary>
    ///     Computes the SHA-256 checksum of some bytes, independently of the <c>FontFace.Sha256</c> property.
    /// </summary>
    /// <param name="data">The bytes.</param>
    /// <returns>The checksum as 64 lowercase hexadecimal characters.</returns>
    public static string Sha256Hex(byte[] data)
    {
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(data);
        var builder = new StringBuilder(hash.Length * 2);
        foreach (var value in hash)
        {
            builder.Append(value.ToString("x2", CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }

    /// <summary>
    ///     Reads the exact bytes of an embedded resource, without any text decoding.
    /// </summary>
    /// <param name="assembly">The assembly that embeds the resource.</param>
    /// <param name="resourceName">The manifest resource name.</param>
    /// <returns>The bytes of the resource.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the assembly has no such resource.</exception>
    public static byte[] ReadResourceBytes(Assembly assembly, string resourceName)
    {
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException("The resource " + resourceName + " is not embedded in " + assembly.GetName().Name);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}
