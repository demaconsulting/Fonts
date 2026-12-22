namespace DemaConsulting.Fonts;

/// <summary>
///     Controls where a <see cref="FontResolver"/> looks for a named font family.
/// </summary>
/// <remarks>
///     <para>
///         The defaults make resolution independent of the host: only the faces of the fallback chain (normally the
///         bundled Liberation fonts), the additional faces, and the additional directories, when given, are candidates. The instance is a record
///         with <see langword="init"/>-only properties and is not modified by the resolver (which copies what it needs),
///         so it may be shared between threads and resolvers.
///     </para>
///     <para>
///         <b>Thread safety</b>: immutable once initialized, provided the lists given as
///         <see cref="AdditionalFaces"/> and <see cref="AdditionalDirectories"/> are not modified afterwards (the
///         resolver copies them when it is created).
///     </para>
/// </remarks>
/// <example>
///     Make the names of the common fonts resolve to the bundled designs on every machine, register a brand font by name,
///     and add a folder of more fonts that is searched next.
///     <code language="csharp">
/// using DemaConsulting.Fonts;
///
/// var options = new FontResolverOptions
/// {
///     MapCommonAliasesToBundled = true,
///     AdditionalFaces = new[] { FontFace.FromFile("brand/Brand-Regular.ttf").WithFamily("Brand") },
///     AdditionalDirectories = new[] { "/srv/brand-fonts" },
/// };
/// </code>
/// </example>
public sealed record FontResolverOptions
{
    /// <summary>
    ///     Gets the named faces of the caller, searched by family name before the additional directories, the installed
    ///     fonts, and the chain; empty by default. A theme or brand font goes here.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///     A face is found when a family list names its <see cref="FontFace.Family"/> (compared ignoring case; use
    ///     <see cref="FontFace.WithFamily"/> to give a face the name that the documents use), in the style that is closest
    ///     to the request, the first face of equal closeness winning, exactly as in the other sources. The result has the
    ///     source <see cref="FontSource.AdditionalFace"/>.
    ///     </para>
    ///     <para>
    ///     These faces are <b>never the default</b>: they are not part of the fallback chain, so they never answer the
    ///     generic keywords (<c>serif</c>, <c>sans-serif</c>, <c>monospace</c>, and the aliases that
    ///     <see cref="MapCommonAliasesToBundled"/> maps), never become the face of an empty family list or of an
    ///     unknown family, and are not asked for a character that another face lacks. A face that the resolver returned
    ///     is the face that the caller gives to <see cref="GlyphFallback.Resolve"/> as the primary face, so it is tried
    ///     first; a face that was not requested takes part in the glyph fallback only if the caller also adds it to the
    ///     chain with <see cref="FontFallbackChain.Append"/>. (<see cref="FontFallbackChain.Append"/> alone would put
    ///     the face after the directories and the installed fonts in the search, count it as bundled, and make it a
    ///     fallback for every character; <see cref="FontFallbackChain.Prepend"/> would make it the default.)
    ///     </para>
    ///     <para>
    ///     <see cref="EmbeddableOnly"/> applies: a face that forbids embedding is treated as not found. The faces must
    ///     not contain <see langword="null"/>, and not two faces of the same family (ignoring case) and the same bold and
    ///     italic flags, the rule of <see cref="FontCollection"/>; the resolver throws <see cref="ArgumentException"/>
    ///     when it is created. The resolver copies the list, so changing it afterwards has no effect. Faces made by
    ///     <see cref="FontFace.FromBytes(byte[], string, int)"/>, <see cref="FontFace.FromFile"/>, and
    ///     <see cref="FontFace.ReadFaces(string)"/> have read their headers already.
    ///     </para>
    /// </remarks>
    public IReadOnlyList<FontFace> AdditionalFaces { get; init; } = Array.Empty<FontFace>();

    /// <summary>
    ///     Gets the directories scanned (recursively) for fonts before the installed fonts, in search order; empty by
    ///     default. A missing or unreadable directory and a file that is not a usable font are skipped silently; see
    ///     <see cref="FontDirectoryScanner"/> for the traversal order and link policy. They are searched after
    ///     <see cref="AdditionalFaces"/>.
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
    ///     Gets a value indicating whether a face from the additional faces, from an additional directory, or from the
    ///     installed fonts is used only when its font license allows embedding (<see cref="FontFace.IsEmbeddable"/>);
    ///     <see langword="false"/> by default. Set it when the result is embedded in a document (a PDF, for example): a
    ///     face that forbids embedding then behaves as if it were not found, and the resolver goes on with the next family
    ///     of the list. The faces of the fallback chain are not filtered; the caller decides what the chain holds.
    /// </summary>
    public bool EmbeddableOnly { get; init; }
}
