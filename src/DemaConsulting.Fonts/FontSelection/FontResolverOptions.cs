namespace DemaConsulting.Fonts;

/// <summary>
///     Controls where a <see cref="FontResolver"/> looks for a named font family.
/// </summary>
/// <remarks>
///     <para>
///         The defaults make resolution independent of the host: only the faces of the fallback chain (normally the
///         bundled Liberation fonts) and the additional directories, when given, are candidates. The instance is a record
///         with <see langword="init"/>-only properties and is not modified by the resolver (which copies what it needs),
///         so it may be shared between threads and resolvers.
///     </para>
///     <para>
///         <b>Thread safety</b>: immutable once initialized, provided the list given as
///         <see cref="AdditionalDirectories"/> is not modified afterwards (the resolver copies it when it is created).
///     </para>
/// </remarks>
/// <example>
///     Make the names of the common fonts resolve to the bundled designs on every machine, and add a folder of brand
///     fonts that is searched first.
///     <code language="csharp">
/// using DemaConsulting.Fonts;
///
/// var options = new FontResolverOptions
/// {
///     MapCommonAliasesToBundled = true,
///     AdditionalDirectories = new[] { "/srv/brand-fonts" },
/// };
/// </code>
/// </example>
public sealed record FontResolverOptions
{
    /// <summary>
    ///     Gets the directories scanned (recursively) for fonts before the installed fonts, in search order; empty by
    ///     default. A missing or unreadable directory and a file that is not a usable font are skipped silently; see
    ///     <see cref="FontDirectoryScanner"/> for the traversal order and link policy.
    /// </summary>
    public IReadOnlyList<string> AdditionalDirectories { get; init; } = Array.Empty<string>();

    /// <summary>
    ///     Gets a value indicating whether the fonts installed on the host (<see cref="SystemFontCatalog.Faces"/>)
    ///     are consulted for a family that the additional directories do not have; <see langword="false"/> by
    ///     default, so resolution does not depend on the machine and the operating system's font directories are never
    ///     scanned. This is the opt-in to system fonts.
    /// </summary>
    public bool UseSystemFonts { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the well-known family names that
    ///     <see cref="GenericFontFamilies.TryClassify"/> recognizes as aliases (<c>Arial</c>, <c>Helvetica</c>,
    ///     <c>Times New Roman</c>, <c>Courier New</c>, ...) resolve to the bundled Liberation font of their design
    ///     <i>before</i> any directory or installed font is consulted, so that those names give the same result on
    ///     every machine; <see langword="false"/> by default (the names are then looked up like any other family).
    ///     The CSS generic keywords always resolve to the bundled fonts.
    /// </summary>
    public bool MapCommonAliasesToBundled { get; init; }

    /// <summary>
    ///     Gets the bounds of the scan of <see cref="AdditionalDirectories"/>; the defaults of
    ///     <see cref="FontScanLimits"/> by default.
    /// </summary>
    public FontScanLimits ScanLimits { get; init; } = new();

    /// <summary>
    ///     Gets a value indicating whether a face from an additional directory or from the installed fonts is used only
    ///     when its font license allows embedding (<see cref="FontFace.IsEmbeddable"/>); <see langword="false"/> by
    ///     default. Set it when the result is embedded in a document (a PDF, for example): a face that forbids embedding
    ///     then behaves as if it were not found, and the resolver goes on with the next family of the list. The faces of
    ///     the fallback chain are not filtered; the caller decides what the chain holds.
    /// </summary>
    public bool EmbeddableOnly { get; init; }
}
