namespace DemaConsulting.Fonts;

/// <summary>
///     Resolves a CSS <c>font-family</c> list and the bold and italic flags to a font face, deterministically and
///     without ever failing for any text: the default face of the fallback chain (the Liberation Sans of the standard
///     chain) is the last resort. The only exception that <see cref="Resolve(string?, int, bool, out string?)"/> throws for a valid call is the
///     <see cref="OperationCanceledException"/> of a canceled scan of the additional directories (see Directories).
/// </summary>
/// <remarks>
///     <para>
///         <b>Selection only.</b> The resolver chooses a <see cref="FontFace"/>; it does not load a font into a renderer.
///         The consumer reads the bytes of the face (<see cref="FontFace.Open"/>) and builds whatever it draws with.
///     </para>
///     <para>
///         <b>Order.</b> The list is read from left to right and the first family that resolves wins. For each
///         family: (1) a CSS generic keyword (<c>sans-serif</c>, <c>serif</c>, <c>monospace</c>, ...; see
///         <see cref="GenericFontFamilies"/>) resolves to the default face of that design from the chain
///         (<see cref="FontFallbackChain.FindDefault(bool, bool, int, bool)"/>, for the standard chain the Liberation font); (2) otherwise the
///         family is looked up by exact name (ignoring case) among the
///         <see cref="FontResolverOptions.AdditionalFaces"/>, the named faces of the caller (a theme or brand font); (3)
///         then, only when <see cref="FontResolverOptions.MapCommonAliasesToBundled"/> is set and the family is a common
///         alias such as <c>Arial</c> or <c>Times New Roman</c>, it resolves to the default face of the design of the
///         alias, unless the chain itself holds a face of exactly that family name (a font that the caller appended to
///         the chain: it is more specific than the alias, so a real <c>Segoe UI</c> in the chain is found and is not
///         replaced by Liberation Sans); (4) then in the <see cref="FontResolverOptions.AdditionalDirectories"/>; (5)
///         then, only when <see cref="FontResolverOptions.UseSystemFonts"/> is set, among the installed fonts; (6) then
///         among the faces of the chain itself, by family name (for the standard chain: <c>Liberation Sans</c>,
///         <c>Liberation Serif</c>, <c>Liberation Mono</c>, <c>Noto Sans</c>, and so on). The first match wins. A family
///         that is found nowhere is skipped, and an empty list, or a list that is exhausted, resolves to the default
///         sans-serif face of the chain. The generic substitution of <see cref="SystemFontCatalog.FindBestMatch(string?, int, bool, bool, bool, bool)"/> is
///         deliberately not used, because it would make the result depend on what the host has installed. Generic
///         keywords always resolve to the chain first (CSS reserves those names), so a font family literally named
///         <c>serif</c> or <c>monospace</c> in a directory, among the additional faces, or among the installed fonts is
///         never used.
///     </para>
///     <para>
///         <b>Named faces are never the default.</b> A face in <see cref="FontResolverOptions.AdditionalFaces"/> is found
///         only when a list names its family. It is never the default face, never the target of a generic keyword or alias,
///         and not part of the glyph fallback of the chain, so registering a brand font does not change what
///         <c>serif</c> or <c>monospace</c> mean (unlike <see cref="FontFallbackChain.Prepend"/>, which makes a face the
///         default). The face that <see cref="Resolve(string?, int, bool, out string?)"/> returns is the face that the caller then passes as
///         <c>primary</c> to <see cref="GlyphFallback.Resolve"/>, so a requested named face is tried first for every
///         character; a named face that was not requested takes part in glyph fallback only when the caller adds it to the
///         chain with <see cref="FontFallbackChain.Append"/>.
///     </para>
///     <para>
///         <b>Style.</b> Within a family the face whose italic state and weight are closest to the request wins, by the
///         matching of CSS Fonts Level 4 (see
///         <see cref="SystemFontCatalog.FindInFamily(IReadOnlyList{FontFace}, string, int, bool, bool)"/>: the italic
///         state is matched first, then the weight, nearest first; the first of two equal faces wins); a family that
///         lacks the requested style is used as it is. The flags of the <c>bold</c> overload stand for the weights 700
///         and 400, so a family with one face of each style gives the face that the flags name. The weight and the
///         italic flag are those of <see cref="FontFace.Weight"/> and <see cref="FontFace.IsItalic"/>, so a face that
///         <see cref="FontFace.WithStyle(int, bool)"/> restyled is found for the style that it was given.
///         <see cref="ResolvedFont.Bold"/>, <see cref="ResolvedFont.Weight"/> and <see cref="ResolvedFont.Italic"/> tell
///         the style of the face that was chosen.
///     </para>
///     <para>
///         <b>System fonts are opt-in.</b> The operating system's font directories are not scanned unless
///         <see cref="FontResolverOptions.UseSystemFonts"/> is set and a lookup reaches that step; a program that never
///         sets it never depends on, or pays for, the fonts of the machine. With
///         <see cref="FontResolverOptions.EmbeddableOnly"/> a directory face or a system face whose license forbids
///         embedding is treated as not found (the additional faces and the faces of the chain are not filtered: the
///         caller supplied them and decides, for example by checking <see cref="FontFace.IsEmbeddable"/> of the result).
///     </para>
///     <para>
///         <b>Failure reporting.</b> A request that names a family that is found nowhere is reported through the
///         <c>failure</c> output of <see cref="Resolve(string?, int, bool, out string?)"/> (<c>no such font family was found</c>) when no later family in
///         the list was met either. A face that is found is not opened by the resolver, so a font file that has vanished
///         after the scan is reported by the consumer when it reads the face (an <see cref="IOException"/> from
///         <see cref="FontFace.Open"/>).
///     </para>
///     <para>
///         <b>Directories.</b> The additional directories are scanned once, on the first lookup that needs them, with
///         <see cref="FontDirectoryScanner.Scan"/> (deterministic, bounded by
///         <see cref="FontResolverOptions.ScanLimits"/>, header-only, never following a link and skipping linked
///         files); a canceled token (the one given to the constructor) stops the scan with
///         <see cref="OperationCanceledException"/>, and only a lookup that reaches the scan can throw it: a generic
///         keyword or a family of the chain is resolved without a scan and is not affected by the token. A malformed or
///         unknown family text never throws; it resolves to the default face.
///     </para>
///     <para>
///         <b>Request cache.</b> The resolver caches the result of the requests it has answered, so a repeated request
///         is answered without a lookup. There is one entry for each distinct combination of the exact family-list text
///         (compared character for character, so two spellings of one list are two entries), the weight, and the
///         italic flag (the bold flag of the <c>bold</c> overload is the weight 700, and no bold flag is 400, so
///         <c>bold: true</c> and weight 700 share one entry), and a request that found nothing is cached as well. <b>The cache is bounded</b>: it holds at
///         most <see cref="FontResolverOptions.MaxCachedRequests"/> entries (1,024 by default; 0 disables the cache).
///         When it is full, the entry that was used least recently is dropped to make room for a new one (a
///         least-recently-used cache), so a request that is repeated stays and one that is not repeated goes. A family
///         list longer than 4,096 characters is never cached, so one huge string cannot pin memory. The cache is only an
///         optimization: a request gives the same face and the same <c>failure</c> whether its entry is in the cache,
///         was dropped, was never stored, or the cache is disabled. A request that is canceled during the scan is not
///         cached.
///     </para>
///     <para>
///         <b>Untrusted family lists.</b> A resolver may be kept for the life of a process that resolves family lists from
///         untrusted input (a viewer of SVG files, for example): the memory of the cache is bounded by the capacity and
///         by the length limit (at most 1,024 entries of at most 4,096 characters each by default, about 8 MB of keys),
///         however many distinct lists arrive. A flood of distinct lists only makes the cache turn over, so every request
///         is then resolved afresh, which costs time and no memory. The chain, which is immutable, may be shared by
///         resolvers; a resolver costs one scan of the additional directories on its first lookup that needs them.
///     </para>
///     <para>
///         <b>Thread safety</b>: every member may be called concurrently. The one-time directory scan runs under a
///         lock (concurrent first callers wait for one scan), and the request cache described above is guarded by a
///         lock of its own that is held only for the few pointer updates of a lookup or a store, never while a request is
///         resolved (two callers that miss on the same request both resolve it and agree, because the result is
///         deterministic).
///     </para>
/// </remarks>
/// <example>
///     Resolve the family list of a style sheet to a face, as a renderer such as PrintMark does, and draw a character that
///     the face lacks with a face of the chain.
///     <code language="csharp">
/// using System;
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.Liberation;
/// using DemaConsulting.Fonts.NotoEmoji;
/// using DemaConsulting.Fonts.NotoMath;
/// using DemaConsulting.Fonts.NotoSans;
/// using DemaConsulting.Fonts.NotoSymbols;
///
/// FontFallbackChain chain = FontFallbackChain.CreateStandard(
///     LiberationFonts.Collection, NotoSansFonts.Collection, NotoMathFonts.Collection,
///     NotoSymbolsFonts.Collection, NotoEmojiFonts.Collection);
///
/// var resolver = new FontResolver(chain, new FontResolverOptions { MapCommonAliasesToBundled = true });
/// ResolvedFont primary = resolver.Resolve("\"Helvetica Neue\", Arial, sans-serif", bold: false, italic: false, out string? failure);
/// Console.WriteLine($"{primary.Family} ({primary.Source}), failure: {failure ?? "none"}");   // Liberation Sans (Bundled), failure: none
///
/// GlyphResolution r = GlyphFallback.Resolve(primary.Face, 0x221D, chain);   // r.Face is Noto Sans Math
///
/// // Opt into the fonts of the machine, and never choose one that forbids embedding:
/// var withSystemFonts = new FontResolver(chain, new FontResolverOptions { UseSystemFonts = true, EmbeddableOnly = true });
/// </code>
///     Use a theme font, as PrintMark does: the files of the theme are read as bytes through the sandbox of the caller
///     (<c>sandbox</c> stands for the caller's own abstraction), given the family name and the style of the theme slot
///     that they fill, and registered as named faces. They are found by their name, but they are never the default and
///     <c>serif</c> is still Liberation Serif.
///     <code language="csharp">
/// using System;
/// using System.Collections.Generic;
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.Liberation;
/// using DemaConsulting.Fonts.NotoEmoji;
/// using DemaConsulting.Fonts.NotoMath;
/// using DemaConsulting.Fonts.NotoSans;
/// using DemaConsulting.Fonts.NotoSymbols;
///
/// // The theme font files, read through the sandbox of the caller: one face for each slot of the theme, named "Brand"
/// FontFace Theme(string file, bool bold, bool italic) =>
///     FontFace.FromBytes(sandbox.ReadAllBytes(file), file).WithFamily("Brand").WithStyle(bold, italic);
/// var brandFaces = new List&lt;FontFace&gt;
/// {
///     Theme("fonts/Brand-Regular.ttf", bold: false, italic: false),
///     Theme("fonts/Brand-Bold.ttf", bold: true, italic: false),
/// };
///
/// // The standard chain gives the fallback and the generic families; the brand faces are only found by name
/// FontFallbackChain chain = FontFallbackChain.CreateStandard(
///     LiberationFonts.Collection, NotoSansFonts.Collection, NotoMathFonts.Collection,
///     NotoSymbolsFonts.Collection, NotoEmojiFonts.Collection);
/// var resolver = new FontResolver(chain, new FontResolverOptions { AdditionalFaces = brandFaces, MapCommonAliasesToBundled = true });
///
/// ResolvedFont brand = resolver.Resolve("Brand, Arial, sans-serif", bold: true, italic: false, out string? failure);
/// // brand.Family is "Brand", brand.Source is FontSource.AdditionalFace, brand.Bold is true, failure is null
/// if (!brand.Face.IsEmbeddable)
/// {
///     // the additional faces are not filtered by EmbeddableOnly: report the problem of the theme here
/// }
///
/// ResolvedFont serif = resolver.Resolve("serif", bold: false, italic: false, out failure);
/// // serif.Family is "Liberation Serif": the brand font did not become the default or the serif face
///
/// // The runs of a text: the brand face where it has the glyphs, the standard chain for the others; one renderer
/// // object for each face (equal faces are the same key)
/// var renderers = new Dictionary&lt;FontFace, object&gt;();
/// foreach (GlyphRun run in GlyphFallback.SplitRuns(brand.Face, "Status \u2713 \u4E2D", chain))
/// {
///     if (!renderers.ContainsKey(run.Face))
///     {
///         renderers[run.Face] = new object();   // for example the parsed font of run.Face.Open()
///     }
/// }
/// </code>
/// </example>
public sealed class FontResolver
{
    /// <summary>The reason reported when a family is found nowhere.</summary>
    private const string NotFoundReason = "no such font family was found";

    /// <summary>
    ///     The longest family-list text, in characters, whose result is cached (4,096). A longer text is resolved every
    ///     time and never kept, so that one huge string cannot pin memory as a cache key.
    /// </summary>
    internal const int MaxCachedListLength = 4096;

    /// <summary>The faces of the fallback chain.</summary>
    private readonly FontFallbackChain _chain;

    /// <summary>The additional directories, in search order (a private copy).</summary>
    private readonly string[] _directories;

    /// <summary>The named faces of the caller, in search order (a private copy); never in the chain.</summary>
    private readonly FontFace[] _additionalFaces;

    /// <summary>Whether the installed fonts are consulted.</summary>
    private readonly bool _useSystemFonts;

    /// <summary>Whether common aliases resolve to the bundled design before the directories and the installed fonts.</summary>
    private readonly bool _mapAliases;

    /// <summary>Whether a face that forbids embedding is skipped.</summary>
    private readonly bool _embeddableOnly;

    /// <summary>The bounds of the scan of the additional directories.</summary>
    private readonly FontScanLimits _limits;

    /// <summary>The token that cancels the scan of the additional directories.</summary>
    private readonly CancellationToken _cancellation;

    /// <summary>Supplies the installed faces; read only when <see cref="_useSystemFonts"/> is set and a lookup needs it.</summary>
    private readonly Func<IReadOnlyList<FontFace>> _systemFaces;

    /// <summary>The bounded cache of the resolutions already made; <see langword="null"/> when caching is disabled.</summary>
    private readonly RequestCache? _cache;

    /// <summary>Guards the one-time scan of the additional directories.</summary>
    private readonly object _scanLock = new();

    /// <summary>The faces of the additional directories; <see langword="null"/> until the first lookup that needs them.</summary>
    private IReadOnlyList<FontFace>? _directoryFaces;

    /// <summary>
    ///     Initializes a resolver.
    /// </summary>
    /// <param name="bundled">
    ///     The fallback chain whose faces are the bundled fonts: the source of the generic keywords and the last resort. Use
    ///     <see cref="FontFallbackChain.CreateStandard(FontCollection[])"/> with the collections of the font packages you
    ///     ship. Must not be <see langword="null"/> and must offer a default face (see
    ///     <see cref="FontFallbackChain.FindDefault(bool, bool, int, bool)"/>), so it must not be empty.
    /// </param>
    /// <param name="options">The options, or <see langword="null"/> for the defaults (the chain only).</param>
    /// <param name="cancellationToken">
    ///     A token that cancels the scan of the additional directories: while the scan runs (on the first lookup that
    ///     needs it) a canceled token makes <c>Resolve</c> throw <see cref="OperationCanceledException"/>, and
    ///     the scan is not kept, so a later call scans again.
    /// </param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="bundled"/> is <see langword="null"/>, or a list or limit of
    ///     <paramref name="options"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when <paramref name="bundled"/> has no face, so that there is no last resort, and when
    ///     <see cref="FontResolverOptions.AdditionalFaces"/> contains a <see langword="null"/> face.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when <see cref="FontResolverOptions.MaxCachedRequests"/> of <paramref name="options"/> is negative.
    /// </exception>
    public FontResolver(
        FontFallbackChain bundled,
        FontResolverOptions? options = null,
        CancellationToken cancellationToken = default)
        : this(bundled, options, cancellationToken, static () => SystemFontCatalog.Faces)
    {
    }

    /// <summary>
    ///     Initializes a resolver over an explicit list of installed faces (a test seam, so the installed-font step
    ///     can be exercised without depending on the host).
    /// </summary>
    /// <param name="bundled">The fallback chain.</param>
    /// <param name="options">The options, or <see langword="null"/> for the defaults.</param>
    /// <param name="cancellationToken">The token that cancels the scan of the additional directories.</param>
    /// <param name="systemFaces">Supplies the installed faces.</param>
    internal FontResolver(
        FontFallbackChain bundled,
        FontResolverOptions? options,
        CancellationToken cancellationToken,
        Func<IReadOnlyList<FontFace>> systemFaces)
    {
        ArgumentNullException.ThrowIfNull(bundled);
        options ??= new FontResolverOptions();
        ArgumentNullException.ThrowIfNull(options.AdditionalDirectories);
        ArgumentNullException.ThrowIfNull(options.AdditionalFaces);
        ArgumentNullException.ThrowIfNull(options.ScanLimits);
        if (options.MaxCachedRequests < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.MaxCachedRequests,
                "FontResolverOptions.MaxCachedRequests must not be negative (0 disables the request cache).");
        }

        if (bundled.FindDefault(serif: false, fixedPitch: false, bold: false, italic: false) is null)
        {
            throw new ArgumentException("The fallback chain has no face, so there is no default font.", nameof(bundled));
        }

        _chain = bundled;
        _directories = options.AdditionalDirectories.ToArray();
        _additionalFaces = CopyAdditionalFaces(options.AdditionalFaces);
        _useSystemFonts = options.UseSystemFonts;
        _mapAliases = options.MapCommonAliasesToBundled;
        _embeddableOnly = options.EmbeddableOnly;
        _limits = options.ScanLimits;
        _cancellation = cancellationToken;
        _systemFaces = systemFaces;
        _cache = options.MaxCachedRequests > 0 ? new RequestCache(options.MaxCachedRequests) : null;
    }

    /// <summary>
    ///     Gets the number of requests that the request cache holds now (a test seam; never more than
    ///     <see cref="FontResolverOptions.MaxCachedRequests"/>).
    /// </summary>
    internal int CachedRequestCount => _cache?.Count ?? 0;

    /// <summary>
    ///     Resolves a family list and the bold and italic flags to a font face.
    /// </summary>
    /// <param name="cssFamilyList">
    ///     The CSS family list (<c>"Helvetica Neue", Arial, sans-serif</c>); <see langword="null"/>, empty or white
    ///     space means the default, the sans-serif default face of the chain.
    /// </param>
    /// <param name="bold">Whether a bold face is requested.</param>
    /// <param name="italic">Whether an italic (or oblique) face is requested.</param>
    /// <param name="failure">
    ///     Receives <see langword="null"/> when the request was met (or named no family); otherwise a short reason
    ///     the default face was used instead - <c>no such font family was found</c>.
    /// </param>
    /// <returns>The face; never <see langword="null"/>, because the default face of the chain is the last resort.</returns>
    /// <exception cref="OperationCanceledException">Thrown when the token of the resolver is canceled while the additional directories are scanned.</exception>
    public ResolvedFont Resolve(string? cssFamilyList, bool bold, bool italic, out string? failure) =>
        Resolve(cssFamilyList, bold ? FontFace.BoldWeight : FontFace.RegularWeight, italic, out failure);

    /// <summary>
    ///     Resolves a family list, a weight, and the italic flag to a font face.
    /// </summary>
    /// <param name="cssFamilyList">
    ///     The CSS family list (<c>"Montserrat", Arial, sans-serif</c>); <see langword="null"/>, empty or white
    ///     space means the default, the sans-serif default face of the chain.
    /// </param>
    /// <param name="weight">
    ///     The requested weight from 1 to 1000 (400 regular, 700 bold; 300 light, 800 extra bold, as in the CSS
    ///     <c>font-weight</c> property).
    /// </param>
    /// <param name="italic">Whether an italic (or oblique) face is requested.</param>
    /// <param name="failure">
    ///     Receives <see langword="null"/> when the request was met (or named no family); otherwise a short reason
    ///     the default face was used instead - <c>no such font family was found</c>.
    /// </param>
    /// <returns>
    ///     The face; never <see langword="null"/>, because the default face of the chain is the last resort. Within the
    ///     family that was found, the face is the nearest to the request by the matching of CSS Fonts Level 4 (the italic
    ///     state first, then the weight; see
    ///     <see cref="SystemFontCatalog.FindInFamily(IReadOnlyList{FontFace}, string, int, bool, bool)"/>); the weight
    ///     that was chosen is <see cref="ResolvedFont.Weight"/>.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="weight"/> is less than 1 or more than 1000.</exception>
    /// <exception cref="OperationCanceledException">Thrown when the token of the resolver is canceled while the additional directories are scanned.</exception>
    /// <remarks>
    ///     The weight overload of <see cref="Resolve(string?, bool, bool, out string?)"/>, which delegates here with 700
    ///     for <c>bold: true</c> and 400 for <c>bold: false</c>, so the two share one cache entry for a request. A
    ///     weight outside the scale is a programming error and is refused before anything is resolved.
    /// </remarks>
    public ResolvedFont Resolve(string? cssFamilyList, int weight, bool italic, out string? failure)
    {
        FontFace.RequireWeight(weight, nameof(weight));
        var text = cssFamilyList ?? string.Empty;
        var resolution = _cache is null || text.Length > MaxCachedListLength
            ? ResolveUncached(text, weight, italic)
            : ResolveCached(_cache, text, weight, italic);
        failure = resolution.Failure;
        return resolution.Font;
    }

    /// <summary>
    ///     Resolves a request through the cache: a hit is answered without a lookup, a miss is resolved (outside the lock of
    ///     the cache, because the lookup may scan the directories) and then remembered.
    /// </summary>
    /// <param name="cache">The request cache.</param>
    /// <param name="cssFamilyList">The family list; not longer than <see cref="MaxCachedListLength"/>.</param>
    /// <param name="weight">The requested weight.</param>
    /// <param name="italic">Whether italic is requested.</param>
    /// <returns>The resolution.</returns>
    private Resolution ResolveCached(RequestCache cache, string cssFamilyList, int weight, bool italic)
    {
        var key = (cssFamilyList, weight, italic);
        if (cache.TryGet(key, out var cached))
        {
            return cached;
        }

        // A canceled scan throws here, before anything is stored. Two threads that miss together both resolve (the result
        // is deterministic, so they agree) and the first store wins, as in GetOrAdd.
        var resolution = ResolveUncached(cssFamilyList, weight, italic);
        return cache.Add(key, resolution);
    }

    /// <summary>
    ///     Gets the face that a generic design stands for in the chain.
    /// </summary>
    /// <param name="serif">Whether the serif design is requested.</param>
    /// <param name="fixedPitch">Whether the monospace design is requested.</param>
    /// <param name="weight">The requested weight.</param>
    /// <param name="italic">Whether italic is requested.</param>
    /// <returns>The face.</returns>
    private ResolvedFont Bundled(bool serif, bool fixedPitch, int weight, bool italic)
    {
        // The constructor proved that the chain has a default face
        var face = _chain.FindDefault(serif, fixedPitch, weight, italic)!;
        return new ResolvedFont(face, face.Family, FontSource.Bundled, face.IsBold, face.IsItalic);
    }

    /// <summary>
    ///     Resolves a family list that is not in the cache.
    /// </summary>
    /// <param name="cssFamilyList">The family list.</param>
    /// <param name="weight">The requested weight.</param>
    /// <param name="italic">Whether italic is requested.</param>
    /// <returns>The resolution.</returns>
    private Resolution ResolveUncached(string cssFamilyList, int weight, bool italic)
    {
        string? firstFailure = null;
        foreach (var resolved in GenericFontFamilies.SplitFamilyList(cssFamilyList)
                     .Select(family => TryResolveFamily(family, weight, italic)))
        {
            if (resolved is not null)
            {
                return new Resolution(resolved, null);
            }

            firstFailure ??= NotFoundReason;
        }

        // Nothing named was met: the default, with the reason when a family was asked for
        return new Resolution(Bundled(serif: false, fixedPitch: false, weight, italic), firstFailure);
    }

    /// <summary>
    ///     Looks one family name up, in the documented order: a generic keyword, the additional faces, a common alias
    ///     (when enabled), the additional directories, the installed fonts, then the chain.
    /// </summary>
    /// <param name="family">The family name.</param>
    /// <param name="weight">The requested weight.</param>
    /// <param name="italic">Whether italic is requested.</param>
    /// <returns>The face, or <see langword="null"/> when the family is not found.</returns>
    private ResolvedFont? TryResolveFamily(string family, int weight, bool italic)
    {
        // CSS reserves the generic keywords, so they win over everything, including a face of that name
        if (GenericFontFamilies.TryClassify(family, includeCommonAliases: false, out var serif, out var fixedPitch))
        {
            return Bundled(serif, fixedPitch, weight, italic);
        }

        // The faces that the caller named are never filtered: the caller supplied them and reports the problem
        if (_additionalFaces.Length > 0
            && SystemFontCatalog.FindInFamilyCore(_additionalFaces, family, weight, italic, embeddableOnly: false) is { } named)
        {
            return From(named, FontSource.AdditionalFace);
        }

        // A common alias resolves to the bundled design before any directory or installed font, but a face of the chain
        // that has this very family name (a font that the caller appended) is more specific than the alias
        if (_mapAliases && GenericFontFamilies.TryClassify(family, includeCommonAliases: true, out serif, out fixedPitch))
        {
            return SystemFontCatalog.FindInFamilyCore(_chain.Faces, family, weight, italic, embeddableOnly: false) is { } chainFace
                ? From(chainFace, FontSource.Bundled)
                : Bundled(serif, fixedPitch, weight, italic);
        }

        return TryResolveNamed(family, weight, italic);
    }

    /// <summary>
    ///     Looks a family up by name: the additional directories, then the installed fonts, then the chain.
    /// </summary>
    /// <param name="family">The family name.</param>
    /// <param name="weight">The requested weight.</param>
    /// <param name="italic">Whether italic is requested.</param>
    /// <returns>The face, or <see langword="null"/> when the family is not found.</returns>
    private ResolvedFont? TryResolveNamed(string family, int weight, bool italic)
    {
        if (_directories.Length > 0
            && SystemFontCatalog.FindInFamilyCore(DirectoryFaces(), family, weight, italic, _embeddableOnly) is { } fromDirectory)
        {
            return From(fromDirectory, FontSource.AdditionalDirectory);
        }

        if (_useSystemFonts
            && SystemFontCatalog.FindInFamilyCore(_systemFaces(), family, weight, italic, _embeddableOnly) is { } installed)
        {
            return From(installed, FontSource.System);
        }

        return SystemFontCatalog.FindInFamilyCore(_chain.Faces, family, weight, italic, embeddableOnly: false) is { } bundled
            ? From(bundled, FontSource.Bundled)
            : null;
    }

    /// <summary>
    ///     Copies the additional faces and checks them.
    /// </summary>
    /// <param name="faces">The faces of the options.</param>
    /// <returns>A private copy of the faces, in the order given.</returns>
    /// <exception cref="ArgumentException">Thrown when a face is <see langword="null"/>.</exception>
    private static FontFace[] CopyAdditionalFaces(IReadOnlyList<FontFace> faces)
    {
        var copy = new List<FontFace>(faces.Count);
        foreach (var face in faces)
        {
            if (face is null)
            {
                throw new ArgumentException("The additional faces must not contain a null face.", nameof(faces));
            }

            // Two faces of one family and style are allowed: the first wins, as in every other source
            copy.Add(face);
        }

        return copy.ToArray();
    }

    /// <summary>
    ///     Describes a found face.
    /// </summary>
    /// <param name="face">The face.</param>
    /// <param name="source">Where the face was found.</param>
    /// <returns>The resolved font.</returns>
    private static ResolvedFont From(FontFace face, FontSource source) =>
        new(face, face.Family, source, face.IsBold, face.IsItalic);

    /// <summary>
    ///     Gets the faces of the additional directories, scanning them on the first call.
    /// </summary>
    /// <returns>The faces, in scan order.</returns>
    /// <exception cref="OperationCanceledException">Thrown when the token of the resolver is canceled during the scan.</exception>
    private IReadOnlyList<FontFace> DirectoryFaces()
    {
        var faces = Volatile.Read(ref _directoryFaces);
        if (faces is not null)
        {
            return faces;
        }

        lock (_scanLock)
        {
            // A canceled scan throws before the field is assigned, so the next call scans again
            _directoryFaces ??= FontDirectoryScanner.Scan(_directories, _limits, trustLinkedFiles: false, _cancellation);
            return _directoryFaces;
        }
    }

    /// <summary>
    ///     A cached resolution: the face and the reason it is the fallback, if it is.
    /// </summary>
    /// <param name="Font">The face.</param>
    /// <param name="Failure">The reason, or <see langword="null"/> when the request was met.</param>
    private sealed record Resolution(ResolvedFont Font, string? Failure);

    /// <summary>
    ///     A least-recently-used cache of resolutions with a fixed capacity. A dictionary finds an entry and a linked list
    ///     keeps the order of use (the most recent first); both are guarded by one lock whose critical sections are a few
    ///     pointer updates, so the lock is never held while a request is resolved. When the cache is full, adding an entry
    ///     evicts the least recently used one and reuses its list node, so a full cache allocates one entry for each miss
    ///     and never grows.
    /// </summary>
    private sealed class RequestCache
    {
        /// <summary>The most entries that the cache holds.</summary>
        private readonly int _capacity;

        /// <summary>The nodes by request.</summary>
        private readonly Dictionary<(string Family, int Weight, bool Italic), LinkedListNode<Entry>> _nodes = new();

        /// <summary>The entries, the most recently used first.</summary>
        private readonly LinkedList<Entry> _order = new();

        /// <summary>Guards the dictionary and the list.</summary>
        private readonly object _lock = new();

        /// <summary>
        ///     Initializes an empty cache.
        /// </summary>
        /// <param name="capacity">The most entries that the cache holds; positive.</param>
        public RequestCache(int capacity) => _capacity = capacity;

        /// <summary>
        ///     Gets the number of entries.
        /// </summary>
        public int Count
        {
            get
            {
                lock (_lock)
                {
                    return _nodes.Count;
                }
            }
        }

        /// <summary>
        ///     Looks a request up and, when it is found, marks it as the most recently used.
        /// </summary>
        /// <param name="key">The request.</param>
        /// <param name="resolution">Receives the resolution when found.</param>
        /// <returns><see langword="true"/> when the request is in the cache.</returns>
        public bool TryGet((string Family, int Weight, bool Italic) key, out Resolution resolution)
        {
            lock (_lock)
            {
                if (_nodes.TryGetValue(key, out var node))
                {
                    Touch(node);
                    resolution = node.Value.Resolution;
                    return true;
                }
            }

            resolution = null!;
            return false;
        }

        /// <summary>
        ///     Stores a resolution as the most recently used one, evicting the least recently used entry when the cache is
        ///     full. A request that another thread stored meanwhile keeps its earlier resolution.
        /// </summary>
        /// <param name="key">The request.</param>
        /// <param name="resolution">The resolution.</param>
        /// <returns>The resolution that the cache now holds for the request.</returns>
        public Resolution Add((string Family, int Weight, bool Italic) key, Resolution resolution)
        {
            lock (_lock)
            {
                if (_nodes.TryGetValue(key, out var existing))
                {
                    Touch(existing);
                    return existing.Value.Resolution;
                }

                LinkedListNode<Entry> node;
                if (_nodes.Count >= _capacity)
                {
                    // Reuse the node of the least recently used entry
                    node = _order.Last!;
                    _order.RemoveLast();
                    _nodes.Remove(node.Value.Key);
                    node.Value = new Entry(key, resolution);
                    _order.AddFirst(node);
                }
                else
                {
                    node = _order.AddFirst(new Entry(key, resolution));
                }

                _nodes.Add(key, node);
                return resolution;
            }
        }

        /// <summary>
        ///     Marks an entry as the most recently used; the caller holds the lock.
        /// </summary>
        /// <param name="node">The node of the entry.</param>
        private void Touch(LinkedListNode<Entry> node)
        {
            if (!ReferenceEquals(_order.First, node))
            {
                _order.Remove(node);
                _order.AddFirst(node);
            }
        }

        /// <summary>
        ///     An entry of the cache.
        /// </summary>
        /// <param name="Key">The request.</param>
        /// <param name="Resolution">The resolution.</param>
        private readonly record struct Entry((string Family, int Weight, bool Italic) Key, Resolution Resolution);
    }
}
