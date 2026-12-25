using System.Collections.Concurrent;

namespace DemaConsulting.Fonts;

/// <summary>
///     An ordered list of font faces that are consulted, in a fixed order, for a character that the font a caller chose
///     has no glyph for.
/// </summary>
/// <remarks>
///     <para>
///         <b>Stages.</b> A chain is a list of <i>stages</i>; a stage is a group of faces of one design family (all the
///         styles of Noto Sans, or the twelve Liberation faces). For a request, a stage offers <i>one</i> face: the one
///         whose design (sans-serif, serif, or monospace) is the requested one and whose italic state and weight are
///         closest to the face the caller chose (the matching of CSS Fonts Level 4, see
///         <see cref="SystemFontCatalog.FindInFamily(IReadOnlyList{FontFace}, string, int, bool, bool)"/>), the first of
///         equals winning. The candidates of a chain are therefore the best face of each stage, in
///         stage order, without the chosen face itself (see <see cref="GetCandidates(FontFace)"/>).
///     </para>
///     <para>
///         <b>The standard chain.</b> <see cref="CreateStandard(FontCollection[])"/> builds the chain that this library
///         documents and tests, from the font collections of the font packages you reference: Liberation (Sans, Serif,
///         and Mono, matched to the design of the chosen face), Noto Sans, Noto Sans Math, Noto Sans Symbols, Noto Sans
///         Symbols 2, and Noto Emoji (see <see cref="StandardFamilyOrder"/>). The order in which you pass the
///         collections does not matter, and a package you do not reference is simply absent from the chain, so the
///         result is the same on every machine and in every program that builds the chain the same way. The order is part
///         of the contract: where two stages cover a character, the earlier stage wins, so a character such as U+2713
///         (check mark), which Noto Sans Math and Noto Sans Symbols 2 both cover, resolves to Noto Sans Math.
///     </para>
///     <para>
///         <b>Your own faces.</b> <see cref="Append"/> and <see cref="Prepend"/> return a new chain with more faces: a
///         theme or brand font, a font you read with <see cref="FontFace.FromFile"/>, or the faces that
///         <see cref="SystemFontCatalog"/> found (system fonts are never part of a chain unless you add them). Each
///         family of the added faces becomes one stage. The chain is never changed; it is immutable.
///     </para>
///     <para>
///         <b>Thread safety</b>: a chain is immutable and every member may be called concurrently. The per-request
///         selection is cached in a <see cref="ConcurrentDictionary{TKey, TValue}"/> with one entry for each distinct
///         design, weight, and italic flag that was asked for (at most 6,000 entries: three designs, weights 1 to 1000,
///         italic or not; twelve when only the bold and italic flags are used).
///     </para>
/// </remarks>
/// <example>
///     Build the standard chain from the font packages that your program ships, add a brand font, and draw a character
///     that the chosen face lacks.
///     <code language="csharp">
/// using DemaConsulting.Fonts;
/// using DemaConsulting.Fonts.Liberation;
/// using DemaConsulting.Fonts.NotoEmoji;
/// using DemaConsulting.Fonts.NotoMath;
/// using DemaConsulting.Fonts.NotoSans;
/// using DemaConsulting.Fonts.NotoSymbols;
///
/// // The order of the arguments does not matter; the chain is always Liberation, Noto Sans, Math, Symbols, Emoji
/// FontFallbackChain chain = FontFallbackChain.CreateStandard(
///     LiberationFonts.Collection, NotoSansFonts.Collection, NotoMathFonts.Collection,
///     NotoSymbolsFonts.Collection, NotoEmojiFonts.Collection);
///
/// // A brand font goes after the standard stages
/// chain = chain.Append(new[] { FontFace.FromFile("brand.ttf") });
///
/// GlyphResolution r = GlyphFallback.Resolve(LiberationFonts.SansRegular, 0x221D, chain);   // U+221D, proportional to
/// // r.Face is Noto Sans Math, r.IsCovered is true
/// </code>
/// </example>
public sealed class FontFallbackChain
{
    /// <summary>
    ///     The families of each standard stage, in stage order. The three Liberation families form one stage so that the
    ///     design of the chosen face selects among them.
    /// </summary>
    private static readonly string[][] StandardStages =
    [
        ["Liberation Sans", "Liberation Serif", "Liberation Mono"],
        ["Noto Sans"],
        ["Noto Sans Math"],
        ["Noto Sans Symbols"],
        ["Noto Sans Symbols 2"],
        ["Noto Emoji"],
    ];

    /// <summary>
    ///     The empty chain.
    /// </summary>
    private static readonly FontFallbackChain EmptyChain = new(Array.Empty<FontFace[]>());

    /// <summary>
    ///     The stages, in order; no stage is empty. Never changed after construction.
    /// </summary>
    private readonly FontFace[][] _stages;

    /// <summary>
    ///     The best face of each stage, by design, weight, and italic flag of the request.
    /// </summary>
    private readonly ConcurrentDictionary<(FaceDesign Design, int Weight, bool Italic), FontFace[]> _best = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="FontFallbackChain"/> class from stages.
    /// </summary>
    /// <param name="stages">The stages, in order; the array and the arrays in it are kept.</param>
    private FontFallbackChain(FontFace[][] stages)
    {
        _stages = stages;
        Faces = stages.SelectMany(stage => stage).ToList().AsReadOnly();
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="FontFallbackChain"/> class with the stages in the order that you
    ///     choose: one stage for each collection, holding all faces of the collection.
    /// </summary>
    /// <param name="stagesInOrder">
    ///     The collections, in the order in which they are consulted. Must not be <see langword="null"/> and must not
    ///     contain a <see langword="null"/> collection. A face that an earlier collection already contributed (the same
    ///     face of the same font file) is not added again, and a collection that has nothing new adds no stage.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stagesInOrder"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="stagesInOrder"/> contains a <see langword="null"/> collection.</exception>
    /// <remarks>
    ///     Use this constructor for an order of your own; <see cref="CreateStandard(FontCollection[])"/> gives the
    ///     documented standard order. The collection that holds several families (such as Liberation, with Sans, Serif,
    ///     and Mono) is one stage, and the design of the chosen face selects the family inside it.
    /// </remarks>
    public FontFallbackChain(IEnumerable<FontCollection> stagesInOrder)
        : this(BuildStages(stagesInOrder))
    {
    }

    /// <summary>
    ///     Gets the empty chain: no stage, no candidate.
    /// </summary>
    /// <value>A chain with no face; no character is ever resolved through it.</value>
    public static FontFallbackChain Empty => EmptyChain;

    /// <summary>
    ///     Gets the family names of the standard chain, in the order in which they are consulted.
    /// </summary>
    /// <value>
    ///     <c>Liberation Sans</c>, <c>Liberation Serif</c>, <c>Liberation Mono</c> (one stage: the design of the chosen
    ///     face selects among them), <c>Noto Sans</c>, <c>Noto Sans Math</c>, <c>Noto Sans Symbols</c>,
    ///     <c>Noto Sans Symbols 2</c>, <c>Noto Emoji</c>. Family names are compared ignoring case.
    /// </value>
    public static IReadOnlyList<string> StandardFamilyOrder { get; } =
        StandardStages.SelectMany(stage => stage).ToList().AsReadOnly();

    /// <summary>
    ///     Gets the number of stages.
    /// </summary>
    /// <value>The number of stages; <c>0</c> for <see cref="Empty"/>.</value>
    public int StageCount => _stages.Length;

    /// <summary>
    ///     Gets every face of the chain, in stage order.
    /// </summary>
    /// <value>The faces of the first stage, then those of the second stage, and so on.</value>
    public IReadOnlyList<FontFace> Faces { get; }

    /// <summary>
    ///     Creates the standard chain from font collections: Liberation, Noto Sans, Noto Sans Math, Noto Sans Symbols,
    ///     Noto Sans Symbols 2, Noto Emoji.
    /// </summary>
    /// <param name="collections">
    ///     The collections of the font packages that the program ships, in any order, each at most once.
    ///     A collection that is not given (a package that is not referenced) is simply absent from the chain.
    /// </param>
    /// <returns>
    ///     A chain with one stage for each of the standard families that the collections contain (see
    ///     <see cref="StandardFamilyOrder"/>). The faces of a collection whose family is not a standard family follow the
    ///     standard stages, one stage per family, in the order given. A chain made from no collection is
    ///     <see cref="Empty"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="collections"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="collections"/> contains a <see langword="null"/> collection.</exception>
    /// <remarks>
    ///     Faces are assigned to stages by <see cref="FontFace.Family"/>, compared ignoring case; the end-to-end tests of
    ///     this library check that the family names of the five font packages are the names of the standard order. A face
    ///     that appears twice (the same face of the same font file) is used once.
    /// </remarks>
    /// <example>
    ///     <code language="csharp">
    /// using DemaConsulting.Fonts;
    /// using DemaConsulting.Fonts.Liberation;
    /// using DemaConsulting.Fonts.NotoMath;
    ///
    /// // Only two packages are referenced: the chain is Liberation, then Noto Sans Math
    /// FontFallbackChain chain = FontFallbackChain.CreateStandard(NotoMathFonts.Collection, LiberationFonts.Collection);
    /// </code>
    /// </example>
    public static FontFallbackChain CreateStandard(params FontCollection[] collections)
    {
        ArgumentNullException.ThrowIfNull(collections);
        return CreateStandard((IEnumerable<FontCollection>)collections);
    }

    /// <summary>
    ///     Creates the standard chain from font collections: Liberation, Noto Sans, Noto Sans Math, Noto Sans Symbols,
    ///     Noto Sans Symbols 2, Noto Emoji.
    /// </summary>
    /// <param name="collections">The collections of the font packages that the program ships, in any order.</param>
    /// <returns>The chain; see <see cref="CreateStandard(FontCollection[])"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="collections"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="collections"/> contains a <see langword="null"/> collection.</exception>
    public static FontFallbackChain CreateStandard(IEnumerable<FontCollection> collections)
    {
        var supplied = Flatten(collections);
        if (supplied.Count == 0)
        {
            return EmptyChain;
        }

        var stages = new List<FontFace[]>();
        var placed = new List<FontFace>();

        // The standard stages first, in the documented order; a stage that no supplied face belongs to is left out
        var standardStages = StandardStages
            .Select(families => supplied
                .Where(face => families.Any(family => SameFamily(face.Family, family)))
                .ToArray())
            .Where(stage => stage.Length > 0);
        foreach (var stage in standardStages)
        {
            stages.Add(stage);
            placed.AddRange(stage);
        }

        // Faces of other families follow, one stage per family, in the order in which they were given
        stages.AddRange(GroupByFamily(supplied.Where(face => !placed.Contains(face))));
        return new FontFallbackChain(stages.ToArray());
    }

    /// <summary>
    ///     Returns a chain with more faces after the faces of this chain.
    /// </summary>
    /// <param name="faces">
    ///     The faces to add, for example a theme font or a face read with <see cref="FontFace.FromFile"/>, or the faces
    ///     of <see cref="SystemFontCatalog.Faces"/> (which is how a program opts into system fonts for the glyphs that the
    ///     bundled fonts lack). Must not be <see langword="null"/> or contain a <see langword="null"/> face.
    /// </param>
    /// <returns>
    ///     A new chain: the stages of this chain, then one stage for each family of <paramref name="faces"/>, in the order
    ///     in which the families first appear. A face that the chain already holds is not added again; this chain is not
    ///     changed.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="faces"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="faces"/> contains a <see langword="null"/> face.</exception>
    /// <remarks>
    ///     Every family becomes a stage of its own, and a stage offers one face for each request, so the order of the
    ///     families decides which family wins where several cover a character. A large list (every installed font) makes a
    ///     long chain; the faces of a family are only asked when the earlier stages do not cover the character. The faces
    ///     of the chain take part in the glyph fallback for every request, and a <see cref="FontResolver"/> searches
    ///     them by name only after its additional faces, directories, and installed fonts (and a common alias such as
    ///     <c>Segoe UI</c> does not hide a face of the chain with that family name): a font that should be found
    ///     by name first and take part in no fallback belongs in <see cref="FontResolverOptions.AdditionalFaces"/>. A
    ///     face whose font data the chain holds already is not added again, whatever its family or style
    ///     (<see cref="FontFace.WithFamily"/>, <see cref="FontFace.WithStyle(int, bool)"/>): the chain would add the same glyphs
    ///     twice.
    /// </remarks>
    public FontFallbackChain Append(IEnumerable<FontFace> faces)
    {
        var added = GroupByFamily(Distinct(faces, Faces));
        return added.Count == 0 ? this : new FontFallbackChain(_stages.Concat(added).ToArray());
    }

    /// <summary>
    ///     Returns a chain with more faces before the faces of this chain.
    /// </summary>
    /// <param name="faces">
    ///     The faces to add, such as a theme font that must win over the standard fonts. Must not be
    ///     <see langword="null"/> or contain a <see langword="null"/> face.
    /// </param>
    /// <returns>
    ///     A new chain: one stage for each family of <paramref name="faces"/>, in the order in which the families first
    ///     appear, then the stages of this chain. A face that the chain already holds is not added again; this chain is not
    ///     changed.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="faces"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="faces"/> contains a <see langword="null"/> face.</exception>
    /// <remarks>
    ///     The first stage of a chain also supplies <see cref="FindDefault(bool, bool, int, bool)"/>, so a face that is prepended becomes the
    ///     default face of a <see cref="FontResolver"/> that uses the chain, and the face that every generic keyword
    ///     (<c>serif</c>, <c>sans-serif</c>, <c>monospace</c>) resolves to when its design is the closest. To make a font
    ///     findable by name without that effect, register it in <see cref="FontResolverOptions.AdditionalFaces"/> instead.
    /// </remarks>
    public FontFallbackChain Prepend(IEnumerable<FontFace> faces)
    {
        var added = GroupByFamily(Distinct(faces, Faces));
        return added.Count == 0 ? this : new FontFallbackChain(added.Concat(_stages).ToArray());
    }

    /// <summary>
    ///     Finds the face of the first stage of the chain that is closest to a design and a style: the default face.
    /// </summary>
    /// <param name="serif"><see langword="true"/> to prefer a serif design.</param>
    /// <param name="fixedPitch"><see langword="true"/> to prefer a monospace design; wins over <paramref name="serif"/>.</param>
    /// <param name="bold"><see langword="true"/> to prefer a bold face.</param>
    /// <param name="italic"><see langword="true"/> to prefer an italic face.</param>
    /// <returns>
    ///     The face of the first stage whose design matches, then whose italic state and weight are the closest (a bold
    ///     flag stands for the weight 700, no bold flag for 400; see the weight overload; the first of
    ///     equals wins); <see langword="null"/> when the chain is empty. For the standard chain that holds the Liberation
    ///     package, this is the Liberation Sans, Serif, or Mono face of the style.
    /// </returns>
    public FontFace? FindDefault(bool serif, bool fixedPitch, bool bold, bool italic) =>
        FindDefault(serif, fixedPitch, bold ? FontFace.BoldWeight : FontFace.RegularWeight, italic);

    /// <summary>
    ///     Finds the face of the first stage of the chain that is closest to a design, a weight, and an italic flag: the
    ///     default face.
    /// </summary>
    /// <param name="serif"><see langword="true"/> to prefer a serif design.</param>
    /// <param name="fixedPitch"><see langword="true"/> to prefer a monospace design; wins over <paramref name="serif"/>.</param>
    /// <param name="weight">The requested weight from 1 to 1000 (400 regular, 700 bold).</param>
    /// <param name="italic"><see langword="true"/> to prefer an italic face.</param>
    /// <returns>
    ///     The face of the first stage whose design matches, then whose italic state and weight are the closest by the
    ///     matching of CSS Fonts Level 4 (see
    ///     <see cref="SystemFontCatalog.FindInFamily(IReadOnlyList{FontFace}, string, int, bool, bool)"/>; the first of
    ///     equals wins); <see langword="null"/> when the chain is empty.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="weight"/> is less than 1 or more than 1000.</exception>
    /// <remarks>
    ///     The weight overload of <see cref="FindDefault(bool, bool, bool, bool)"/>, which delegates here with 700 for
    ///     <c>bold: true</c> and 400 for <c>bold: false</c>.
    /// </remarks>
    public FontFace? FindDefault(bool serif, bool fixedPitch, int weight, bool italic)
    {
        FontFace.RequireWeight(weight, nameof(weight));
        if (_stages.Length == 0)
        {
            return null;
        }

        return Choose(_stages[0], DesignOf(serif, fixedPitch), weight, italic);
    }

    /// <summary>
    ///     Gets the faces to try, in order, for a character that a face lacks: the best face of each stage for the design
    ///     and the style of that face.
    /// </summary>
    /// <param name="primary">The face that the caller chose. Must not be <see langword="null"/>.</param>
    /// <returns>
    ///     At most one face for each stage, in stage order. The design of <paramref name="primary"/> is monospace when
    ///     <see cref="FontFace.IsFixedPitch"/> is true, serif when <see cref="FontFace.IsSerif"/> is true, and sans-serif
    ///     otherwise); a stage chooses the face of that design whose italic state and <see cref="FontFace.Weight"/> are
    ///     closest to those of <paramref name="primary"/> (the matching of CSS Fonts Level 4), the first of equals winning. A stage whose choice
    ///     is <paramref name="primary"/> itself (the same face of the same font data, whatever its family or style
    ///     override) offers nothing.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="primary"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidDataException">Thrown when the font data of a face is malformed (only possible for an embedded face).</exception>
    /// <exception cref="InvalidOperationException">Thrown when the font resource of an embedded face does not exist.</exception>
    public IReadOnlyList<FontFace> GetCandidates(FontFace primary)
    {
        ArgumentNullException.ThrowIfNull(primary);
        return BestFaces(primary).Where(face => !face.IsSameData(primary)).ToList().AsReadOnly();
    }

    /// <summary>
    ///     Gets the faces to try, in order, for a character that a font lacks, when the caller has no
    ///     <see cref="FontFace"/> for that font but knows its design and style: the best face of each stage.
    /// </summary>
    /// <param name="serif"><see langword="true"/> when the font is a serif design.</param>
    /// <param name="fixedPitch"><see langword="true"/> when the font is a monospace design; wins over <paramref name="serif"/>.</param>
    /// <param name="bold"><see langword="true"/> when the font is bold.</param>
    /// <param name="italic"><see langword="true"/> when the font is italic.</param>
    /// <returns>
    ///     The list that <see cref="GetCandidates(FontFace)"/> returns for a primary face that is not in the chain and
    ///     has these traits (monospace when <paramref name="fixedPitch"/>, otherwise serif when
    ///     <paramref name="serif"/>, otherwise sans-serif, and the style of <paramref name="bold"/> and
    ///     <paramref name="italic"/>): at most one face for each stage, in stage order. Nothing is excluded, because
    ///     there is no primary face to skip.
    /// </returns>
    /// <remarks>
    ///     For a caller whose font is not a <see cref="FontFace"/>, such as a font that its own library loaded from bytes
    ///     (CanvasNet holds a parsed font), and that reads the flags from that font. The choice is the one that
    ///     <see cref="FindDefault(bool, bool, bool, bool)"/> makes for the first stage, made for every stage. Never throws.
    /// </remarks>
    /// <example>
    ///     <code language="csharp">
    /// using System.Collections.Generic;
    /// using DemaConsulting.Fonts;
    /// using DemaConsulting.Fonts.Liberation;
    ///
    /// FontFallbackChain chain = FontFallbackChain.CreateStandard(LiberationFonts.Collection);
    /// IReadOnlyList&lt;FontFace&gt; candidates = chain.GetCandidates(serif: false, fixedPitch: false, bold: true, italic: false);
    /// </code>
    /// </example>
    public IReadOnlyList<FontFace> GetCandidates(bool serif, bool fixedPitch, bool bold, bool italic) =>
        BestFaces(DesignOf(serif, fixedPitch), bold ? FontFace.BoldWeight : FontFace.RegularWeight, italic)
            .ToList().AsReadOnly();

    /// <summary>
    ///     Gets the faces to try, in order, for a character that a font lacks, when the caller has no
    ///     <see cref="FontFace"/> for that font but knows its design, weight, and style: the best face of each stage.
    /// </summary>
    /// <param name="serif"><see langword="true"/> when the font is a serif design.</param>
    /// <param name="fixedPitch"><see langword="true"/> when the font is a monospace design; wins over <paramref name="serif"/>.</param>
    /// <param name="weight">The weight of the font from 1 to 1000 (400 regular, 700 bold).</param>
    /// <param name="italic"><see langword="true"/> when the font is italic.</param>
    /// <returns>
    ///     The list that <see cref="GetCandidates(FontFace)"/> returns for a primary face that is not in the chain and
    ///     has these traits: at most one face for each stage, in stage order, chosen by the design and then by the
    ///     italic state and the weight in the matching of CSS Fonts Level 4. Nothing is excluded, because there is no
    ///     primary face to skip.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="weight"/> is less than 1 or more than 1000.</exception>
    /// <remarks>
    ///     The weight overload of <see cref="GetCandidates(bool, bool, bool, bool)"/>, which delegates here with 700 for
    ///     <c>bold: true</c> and 400 for <c>bold: false</c>. A font that is a Light (300) or an ExtraBold (800) face asks
    ///     for the same weight here, so the stage offers its own nearest weight.
    /// </remarks>
    public IReadOnlyList<FontFace> GetCandidates(bool serif, bool fixedPitch, int weight, bool italic)
    {
        FontFace.RequireWeight(weight, nameof(weight));
        return BestFaces(DesignOf(serif, fixedPitch), weight, italic).ToList().AsReadOnly();
    }

    /// <summary>
    ///     Gets the best face of every stage for the design and the style of a face, without removing the face itself.
    /// </summary>
    /// <param name="primary">The face that the caller chose.</param>
    /// <returns>The best face of each stage, in stage order; shared and not to be changed.</returns>
    internal FontFace[] BestFaces(FontFace primary) => BestFaces(DesignOf(primary), primary.Weight, primary.IsItalic);

    /// <summary>
    ///     Gets the best face of every stage for a design, a weight, and an italic flag.
    /// </summary>
    /// <param name="design">The design.</param>
    /// <param name="weight">The requested weight, 1 to 1000.</param>
    /// <param name="italic">Whether italic is requested.</param>
    /// <returns>The best face of each stage, in stage order; shared and not to be changed.</returns>
    private FontFace[] BestFaces(FaceDesign design, int weight, bool italic) =>
        _best.GetOrAdd(
            (design, weight, italic),
            key => _stages.Select(stage => Choose(stage, key.Design, key.Weight, key.Italic)).ToArray());

    /// <summary>
    ///     Chooses the face of a stage that is closest to a design, a weight, and an italic flag.
    /// </summary>
    /// <param name="stage">The faces of the stage; not empty.</param>
    /// <param name="design">The design that is requested.</param>
    /// <param name="weight">The requested weight, 1 to 1000.</param>
    /// <param name="italic">Whether italic is requested.</param>
    /// <returns>
    ///     A face of the requested design when the stage has one (otherwise any face of the stage), and among those the
    ///     face that the matching of <see cref="SystemFontCatalog"/> chooses for the italic state and the weight; the
    ///     first of equals.
    /// </returns>
    private static FontFace Choose(FontFace[] stage, FaceDesign design, int weight, bool italic)
    {
        // The design counts more than the style: a mismatch of design outweighs any difference of weight or italic, so
        // the faces of the design are the candidates, unless the stage has none
        var ofDesign = stage.Where(face => DesignOf(face) == design).ToList();
        var candidates = ofDesign.Count > 0 ? ofDesign : stage.ToList();

        // The constructor of a stage never makes an empty one, so a face is always chosen
        return SystemFontCatalog.SelectNearest(candidates, weight, italic)!;
    }

    /// <summary>
    ///     Gets the design of a face.
    /// </summary>
    /// <param name="face">The face.</param>
    /// <returns>Monospace for a fixed-pitch face, serif for a face that says it is serif, and sans-serif otherwise.</returns>
    private static FaceDesign DesignOf(FontFace face) => DesignOf(face.IsSerif == true, face.IsFixedPitch);

    /// <summary>
    ///     Gets the design that a request for a serif or monospace font stands for.
    /// </summary>
    /// <param name="serif">Whether the font is a serif design.</param>
    /// <param name="fixedPitch">Whether the font is fixed pitch; wins over <paramref name="serif"/>.</param>
    /// <returns>Monospace for a fixed-pitch font, serif for a serif font, and sans-serif otherwise.</returns>
    private static FaceDesign DesignOf(bool serif, bool fixedPitch)
    {
        if (fixedPitch)
        {
            return FaceDesign.Mono;
        }

        return serif ? FaceDesign.Serif : FaceDesign.Sans;
    }

    /// <summary>
    ///     Gets whether two family names are the same family.
    /// </summary>
    /// <param name="first">One family name.</param>
    /// <param name="second">The other family name.</param>
    /// <returns><see langword="true"/> when the names are equal, ignoring case.</returns>
    private static bool SameFamily(string first, string second) =>
        string.Equals(first, second, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     Builds the stages of the constructor that takes the collections in order.
    /// </summary>
    /// <param name="stagesInOrder">The collections.</param>
    /// <returns>One stage for each collection that adds a face.</returns>
    private static FontFace[][] BuildStages(IEnumerable<FontCollection> stagesInOrder)
    {
        ArgumentNullException.ThrowIfNull(stagesInOrder);
        var stages = new List<FontFace[]>();
        var seen = new List<FontFace>();
        foreach (var collection in stagesInOrder)
        {
            if (collection is null)
            {
                throw new ArgumentException("The collections must not contain a null collection.", nameof(stagesInOrder));
            }

            var stage = Distinct(collection.Faces, seen).ToArray();
            if (stage.Length > 0)
            {
                stages.Add(stage);
                seen.AddRange(stage);
            }
        }

        return stages.ToArray();
    }

    /// <summary>
    ///     Gets the faces of collections as one list without repeated faces.
    /// </summary>
    /// <param name="collections">The collections.</param>
    /// <returns>The faces, in the order in which they were given.</returns>
    private static List<FontFace> Flatten(IEnumerable<FontCollection> collections)
    {
        ArgumentNullException.ThrowIfNull(collections);
        var all = new List<FontFace>();
        foreach (var collection in collections)
        {
            if (collection is null)
            {
                throw new ArgumentException("The collections must not contain a null collection.", nameof(collections));
            }

            all.AddRange(Distinct(collection.Faces, all));
        }

        return all;
    }

    /// <summary>
    ///     Removes the faces that are repeated or already known.
    /// </summary>
    /// <param name="faces">The faces to check; a <see langword="null"/> face is refused.</param>
    /// <param name="known">The faces that are already in the chain.</param>
    /// <returns>The faces that are new, once each, in order.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="faces"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="faces"/> contains a <see langword="null"/> face.</exception>
    private static List<FontFace> Distinct(IEnumerable<FontFace> faces, IEnumerable<FontFace> known)
    {
        ArgumentNullException.ThrowIfNull(faces);
        var result = new List<FontFace>();
        var knownFaces = known.ToList();
        foreach (var face in faces)
        {
            if (face is null)
            {
                throw new ArgumentException("The faces must not contain a null face.", nameof(faces));
            }

            if (!knownFaces.Exists(existing => existing.IsSameData(face)))
            {
                knownFaces.Add(face);
                result.Add(face);
            }
        }

        return result;
    }

    /// <summary>
    ///     Groups faces into stages by family, ignoring case.
    /// </summary>
    /// <param name="faces">The faces.</param>
    /// <returns>One stage for each family, in the order in which the families first appear.</returns>
    private static List<FontFace[]> GroupByFamily(IEnumerable<FontFace> faces)
    {
        var groups = new List<(string Family, List<FontFace> Faces)>();
        foreach (var face in faces)
        {
            var index = groups.FindIndex(group => SameFamily(group.Family, face.Family));
            if (index < 0)
            {
                groups.Add((face.Family, new List<FontFace> { face }));
            }
            else
            {
                groups[index].Faces.Add(face);
            }
        }

        return groups.Select(group => group.Faces.ToArray()).ToList();
    }

    /// <summary>
    ///     The design of a face, as far as a fallback chain distinguishes it.
    /// </summary>
    internal enum FaceDesign
    {
        /// <summary>A proportional face without serifs, or one that does not say.</summary>
        Sans,

        /// <summary>A proportional face with serifs.</summary>
        Serif,

        /// <summary>A fixed-pitch face.</summary>
        Mono,
    }
}
