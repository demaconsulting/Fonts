using System.Reflection;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Sample font data for the tests: three tiny embedded stand-in files (not real fonts) with known content,
///     length, and SHA-256 checksum, so that the core library is tested without any font package.
/// </summary>
internal static class SampleFonts
{
    /// <summary>
    ///     The prefix of the manifest resource names of the sample data.
    /// </summary>
    private const string ResourcePrefix = "DemaConsulting.Fonts.Tests.TestData.";

    /// <summary>
    ///     The assembly that holds the sample resources (the test assembly).
    /// </summary>
    public static readonly Assembly Assembly = typeof(SampleFonts).Assembly;

    /// <summary>
    ///     The family name of all sample faces.
    /// </summary>
    public const string Family = "Sample Sans";

    /// <summary>
    ///     The resource name of the Regular sample file.
    /// </summary>
    public const string RegularResource = ResourcePrefix + "Sample-Regular.bin";

    /// <summary>
    ///     The resource name of the Bold sample file.
    /// </summary>
    public const string BoldResource = ResourcePrefix + "Sample-Bold.bin";

    /// <summary>
    ///     The resource name of the BoldItalic sample file.
    /// </summary>
    public const string BoldItalicResource = ResourcePrefix + "Sample-BoldItalic.bin";

    /// <summary>
    ///     The resource name of the sample license text.
    /// </summary>
    public const string LicenseResource = ResourcePrefix + "License.txt";

    /// <summary>
    ///     The resource name of the sample provenance document.
    /// </summary>
    public const string ProvenanceResource = ResourcePrefix + "Provenance.md";

    /// <summary>
    ///     The exact content of the Regular sample file (a text with a line feed at the end).
    /// </summary>
    public const string RegularContent = "Sample-Regular\n";

    /// <summary>
    ///     The SHA-256 checksum of the Regular sample file.
    /// </summary>
    public const string RegularSha256 = "eb7a86bb09c9394e37e3529222262a5cc3f6190ddfa94eac8f2c54cdd8511daf";

    /// <summary>
    ///     The text that the sample license resource starts with.
    /// </summary>
    public const string LicenseStart = "Sample license text";

    /// <summary>
    ///     The text that the sample provenance resource starts with.
    /// </summary>
    public const string ProvenanceStart = "Sample provenance document";

    /// <summary>
    ///     Creates the Regular sample face.
    /// </summary>
    /// <returns>A face of family <see cref="Family"/> that is neither bold nor italic.</returns>
    public static FontFace CreateRegular()
    {
        return new FontFace(Assembly, RegularResource, Family, false, false, "Sample-Regular.bin", "OFL-1.1");
    }

    /// <summary>
    ///     Creates the Bold sample face.
    /// </summary>
    /// <returns>A bold face of family <see cref="Family"/>.</returns>
    public static FontFace CreateBold()
    {
        return new FontFace(Assembly, BoldResource, Family, true, false, "Sample-Bold.bin", "OFL-1.1");
    }

    /// <summary>
    ///     Creates the BoldItalic sample face.
    /// </summary>
    /// <returns>A bold italic face of family <see cref="Family"/>.</returns>
    public static FontFace CreateBoldItalic()
    {
        return new FontFace(Assembly, BoldItalicResource, Family, true, true, "Sample-BoldItalic.bin", "OFL-1.1");
    }

    /// <summary>
    ///     Creates a collection of the three sample faces with the sample license and provenance.
    /// </summary>
    /// <returns>A collection named "Sample Fonts" with the Regular, Bold, and BoldItalic faces, in that order.</returns>
    public static FontCollection CreateCollection()
    {
        return new FontCollection(
            "Sample Fonts",
            new[] { CreateRegular(), CreateBold(), CreateBoldItalic() },
            Assembly,
            LicenseResource,
            ProvenanceResource);
    }
}
