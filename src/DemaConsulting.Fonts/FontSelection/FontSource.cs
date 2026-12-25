namespace DemaConsulting.Fonts;

/// <summary>
///     Where a font returned by <see cref="FontResolver.Resolve(string?, int, bool, out string?)"/> came from.
/// </summary>
public enum FontSource
{
    /// <summary>
    ///     A face of the fallback chain that the resolver was created with (normally the bundled Liberation fonts): the
    ///     same on every machine.
    /// </summary>
    Bundled,

    /// <summary>A font file found in one of <see cref="FontResolverOptions.AdditionalDirectories"/>.</summary>
    AdditionalDirectory,

    /// <summary>A font installed on the host, consulted because <see cref="FontResolverOptions.UseSystemFonts"/> is set.</summary>
    System,

    /// <summary>
    ///     A named face that the caller registered in <see cref="FontResolverOptions.AdditionalFaces"/> (a theme or brand
    ///     font): found by its family name, never the default and never the face of a generic keyword.
    /// </summary>
    AdditionalFace,
}
