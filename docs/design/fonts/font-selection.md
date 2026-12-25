## FontSelection

![FontSelection Structure](FontSelectionView.svg)

The FontSelection subsystem chooses fonts: it reads a CSS font-family list, assembles the fonts that a program ships
into one deterministic fallback chain, resolves a family list and a weight (or the bold flag) and the italic flag to a
face, and finds the face that draws a character that the chosen face lacks. It is a software subsystem of the Fonts
system (the core library), and its types are public.

### Overview

A renderer such as PrintMark or CanvasNet has to answer two questions for every piece of text: which font does the
author's `font-family` list mean, and which font draws each character that this font does not have. This subsystem
answers both, and answers them the same way on every machine, so that a document looks the same wherever it is made. It
only **selects**: the answer is a `FontFace`, and what to do with the face (embed its bytes in a PDF, build a font
object from it, shape text with it) is the consumer's job. Shaping and glyph outlines stay in the consuming libraries.

It contains these units:

- **GenericFontFamilies Unit**: reads a CSS font-family list (quotes, commas, backslash escapes) and classifies a family
  name as the sans-serif, serif, or monospace design that a CSS generic keyword, or optionally a common alias such as
  `Arial`, stands for
- **FontFallbackChain Unit**: the ordered stages of faces that are consulted for a character that a face lacks; the
  standard chain built from the font collections of the font packages in the documented order, a chain in an order of
  the caller's, and faces that the caller adds before or after
- **GlyphFallback Unit** (with `GlyphResolution` and `GlyphRun`): says which characters need a glyph, resolves a
  character to the first face of a chain that covers it, lists the characters that no face covers, and splits a text
  into runs of one face
- **FontResolver Unit** (with `FontResolverOptions`, `ResolvedFont`, and `FontSource`): resolves a family list and the
  bold and italic flags to a face, deterministically and without failing; the caller's named faces (a theme font) are
  found by name and are never the default

**The order of the chain is the contract.** The standard chain is Liberation (Sans, Serif, and Mono, matched to the
design of the chosen face), Noto Sans, Noto Sans Math, Noto Sans Symbols, Noto Sans Symbols 2, and Noto Emoji. Where two
stages cover a character, the earlier stage draws it. The core library cannot reference the font packages (they
reference it), so the caller passes the collections of the packages it ships, in any order, and the library puts them in
the standard order; a package that is not shipped is absent from the chain. See *Chain Assembly Decision* in the system
design for the alternatives that were weighed.

**System fonts are opt-in here too.** The standard chain contains only bundled fonts. The fonts of the machine join the
selection only when the caller sets `FontResolverOptions.UseSystemFonts`, or adds faces of `SystemFontCatalog` to a
chain itself.

### Interfaces

The subsystem exposes public types in the namespace `DemaConsulting.Fonts`. It consumes the `FontFace` and
`FontCollection` units and the FontDiscovery subsystem.

| Interface | Direction | Constraints |
| --- | --- | --- |
| `GenericFontFamilies.SplitFamilyList`, `TryClassify` | In and out | Any text; never throws |
| `FontFallbackChain.CreateStandard`, constructor | In and out | Any order; missing ones skipped |
| `FontFallbackChain.Append`, `Prepend` | In and out | New chain; the original is kept |
| `FontFallbackChain.FindDefault`, `GetCandidates` (by face, by flags, or by weight) | In and out | Design, then style |
| `GlyphFallback.Resolve`, `FindMissing`, `SplitRuns`, `NeedsGlyph` | In and out | The chain is passed in |
| `FontResolver`, `Resolve` (bold flag or weight) | In and out | Never fails; the chain has a face; weight 1 to 1000 |
| `FontResolverOptions` | In | Immutable; system fonts off; `AdditionalFaces` checked at construction |

The signatures are listed in *System Design*.

Exceptions: a null argument is `ArgumentNullException`; a chain without a face given to `FontResolver`, and
`AdditionalFaces` that hold a null face, are `ArgumentException`; a weight outside 1 to 1000 is
`ArgumentOutOfRangeException`; the only
exception that a lookup throws for a valid call is `OperationCanceledException` from `FontResolver.Resolve` when its
token is canceled during the scan of the additional directories. A face of a chain whose embedded font is damaged would
report `InvalidDataException` from the header it is asked for; the packages guarantee that they are not.

### Design

**Selection is separated from the sources.** `FontResolver` does not know the bundled fonts: it asks the
`FontFallbackChain` for the default face of a design and for faces by family name, so it works with any chain (the
standard one, a chain of one font, a chain with a theme font in front). `GlyphFallback` is stateless and static; it
receives the chain with every call, so two renderers with different chains do not influence each other and nothing is
global.

**Design and style matching** is defined once, in `SystemFontCatalog` (see its design), and the units of this subsystem
use it: the design of a face is monospace when the font
says it is fixed pitch, serif when its classification says serif, and sans-serif otherwise (including when the font does
not say, as Noto Sans Math and Noto Sans Symbols 2 do not); a stage offers a face of the requested design (any face
when the stage has none), chosen by the italic state first and then the weight in the order of CSS Fonts Level 4, the
first of equals winning; the bold flag stands for the weight 700 and no flag for 400. The weight and the italic flag are
those of the face, so a style override (`FontFace.WithStyle`) is what the choice sees. The same rule gives the default
face of the first stage and the candidates for a character. `GetCandidates(bool serif, bool fixedPitch, bool bold, bool
italic)` (and its weight overload)
runs the same choice for a font that is only described by its traits (a consumer that parsed the font itself): the
design is monospace when `fixedPitch`, otherwise serif when `serif`, otherwise sans-serif, exactly as for a face of
those traits, and nothing is excluded because there is no primary face; the two overloads share one cached
selection by design, weight, and italic flag. The resolver chooses within a family by the same matching, and reports
the weight of the face that it chose as `ResolvedFont.Weight`; a request with a bold flag and the same request with the
weight 700 or 400 are one request, including in its cache.

**Same data, not references.** A face of a font file that is read twice is two objects, and a font that is handed over
as two copies of the same bytes is two arrays. `FontFace` is a value (see the FontFace design): equal faces have the
same index, family, style, and font data. The chain, however, wants to know whether a face is the same *font*, whatever
the name or style that a caller gave it: it recognizes the face that the caller chose by the font data alone (the
internal `FontFace.IsSameData`), so the caller's face and its `WithFamily` or `WithStyle` copies are never asked again
for a character they just lacked, and the same font is not added to a chain twice, also when it is another object,
another copy of the bytes, or a face under another name.

**Named faces that are not defaults.** A theme or brand font has to be found by the name that the document uses (a
`font-family` list that says `Brand, serif`) without changing what `serif`, `sans-serif`, and `monospace` mean and
without becoming a fallback for characters that nobody asked it for. `FontResolverOptions.AdditionalFaces` is the list
of such faces. The resolver searches it by family name (ignoring case, with the same style matching as the other
sources, so the style of a face is what it states or what `WithStyle` gave it) after the generic keywords and before a
common alias, the additional directories, the installed fonts, and the chain; a face that it returns has the source
`FontSource.AdditionalFace`. The first of two faces of one family and style wins, as in every other source: it is not an
error and the list is not checked for duplicates. These faces are not in the chain, so they are never the default face,
never the face of a keyword or alias, and never offered as a candidate by `GetCandidates`; the face that `Resolve`
returns is what the caller passes as the `primary` of `GlyphFallback.Resolve`, so a requested named face is tried first
for every character, and a named face that was not requested takes part in the glyph fallback only if the caller also
adds it to the chain with `Append`. `EmbeddableOnly` does **not** apply to these faces: the caller supplied them and
reports a theme font whose license forbids embedding (a caller that wants a silent skip filters the list with
`IsEmbeddable` before it builds the options). The list is validated when the resolver is created: a null list is an
`ArgumentNullException` and a null face an `ArgumentException`; the list is copied; one font under two family names
(`WithFamily`) is allowed.

**Alias precedence.** With `MapCommonAliasesToBundled`, a common alias (`Segoe UI`, `Arial`) resolves to the default
face of its design before the directories and the installed fonts, which is what makes the names give the same result on
every machine. A face that the caller supplied under exactly that name is more specific than the alias and wins: the
additional faces are searched before the alias map, and, for a name that is an alias, the faces of the chain are
searched by that family name before the default face of the design is taken (so `chain.Append(segoeUi)` followed by
`Resolve("Segoe UI")` returns the appended face, not Liberation Sans). A generic keyword (`serif`) is reserved by CSS
and still wins over everything, including a face of that name. For a name that is not an alias the chain is searched
last, as before. Directories and installed fonts stay below the alias map: they are not explicit supplies of the caller
for that name and the determinism of the map is their purpose.

The alternatives that were weighed for registering a named face:

| Alternative | Searched by name | Never default | Fallback | `EmbeddableOnly` |
| --- | --- | --- | --- | --- |
| `AdditionalFaces` (chosen) | First, before the alias map and system fonts | Yes | Only if appended | Not applied |
| `FontFallbackChain.Append` | Last, after system fonts (before an alias of its name) | Yes | Always | Not applied |
| `FontFallbackChain.Prepend` | Through the chain | No | Always | Not applied |
| A chain variant (`AppendNamed`) | Through the chain | Yes | Only if appended | Not applied |
| A theme folder in `AdditionalDirectories` | After the faces and the alias map | Yes | Never | Applies |

- **`AdditionalFaces` (chosen).** One option and one place in the order; the chain is untouched; the result says where
  it came from (`FontSource.AdditionalFace`).
- **`Append`.** Remains the right tool for a face that should also draw the characters that the standard fonts lack. It
  does not give a named face precedence over the installed fonts (an installed font of the same name wins), reports the
  face as bundled, and makes it a fallback candidate for every request.
- **`Prepend`.** Rejected: the first stage supplies `FindDefault`, so `serif` would resolve to a brand sans face, and
  every keyword changes meaning.
- **A chain variant.** Workable (stages that are searched by name but excluded from `FindDefault` and `GetCandidates`),
  but it puts a second kind of stage into the type that the glyph fallback also reads, the order against the directories
  and the installed fonts stays that of the chain, and it is more API on the larger of the two types.
- **A theme folder.** Needs a file system (not a sandbox or bytes), pays a scan, and names the face by what the font
  declares and not by the name that the document uses.

**No hidden machine dependence.** The resolver reads installed fonts only when asked; the directories are scanned once,
on the first lookup that needs them, and a canceled scan is not kept. The results of a resolver are cached per request
in a **bounded** least-recently-used cache (see *FontResolver*, *Request cache*), so repeated requests are answered
without a lookup and a long-lived resolver cannot grow without limit.

**Threading:** every type is immutable or guards its one-time work (the directory scan runs under a lock, the request
cache of the resolver under a lock of its own, and the best-face cache of the chain is a `ConcurrentDictionary` with one
entry for each design, weight, and italic flag that was asked for, at most 6,000); all members may be called from any
number of threads.

### Consumer Integration

The subsystem returns faces, not glyphs, and keeps its own scan to itself, so a consumer (a renderer such as PrintMark
or CanvasNet) has to combine the pieces in a particular way. This section records what the consumer is responsible for;
no consumer code is part of this library.

- **One chain, built by the consumer.** `FontResolver` scans `AdditionalDirectories` (and, with `UseSystemFonts`, the
  system catalog) privately and returns a directory or system face as `ResolvedFont.Face`; it does **not** add that face
  to the chain. `GlyphFallback.Resolve` and `FindMissing` consult only the faces of the chain that is passed to them, so
  a consumer that wants a directory or system font to supply characters that the chosen face lacks builds one chain that
  contains those faces: it scans the directories itself with `FontDirectoryScanner.Scan` (or reads
  `SystemFontCatalog.Faces`) and calls `Append` (after the standard stages) or `Prepend` (a theme font first). The same
  chain is then used for the resolver (the default face, bundled families) and for every glyph fallback of the document.
- **A face is not a renderer font.** A `GlyphResolution` names a `FontFace` and says whether it maps the character; the
  renderer must turn the face into its own font object (from `FontFace.Open()` or `ReadAllBytes()`, which return the
  whole font file, a collection file for a face of a collection, with `FaceIndex` selecting the member) and look up the
  glyph index in that font. A renderer therefore keeps a cache of its font objects keyed by the face: faces are values,
  so the key can be the `FontFace` itself (a `Dictionary<FontFace, T>`); two objects that were
  read separately from the same file, or two copies of the same bytes, are one key when they have the same family and
  style (make the faces the same way each time: the same `WithFamily` and `WithStyle`), so a consumer need not take care
  to read a file once. A file face and a bytes face of equal content are two keys.
- **Runs.** `GlyphFallback.SplitRuns(primary, text, chain)` gives the runs of a text that each have one face: white
  space goes to the primary face when it maps it (the space after a fallback glyph is not measured with the fallback
  font), and combining marks, joiners, variation selectors, emoji modifiers, tag characters, and the other default
  ignorable characters stay with the glyph before them, so a renderer need not rewrite that handling; it hands each run
  to its shaper with the font object of `run.Face`.
- **Theme fonts.** A consumer that reads a theme through a sandbox (bytes, not paths) builds faces with
  `FontFace.FromBytes`, names them as the theme does with `WithFamily` and gives them the style of the slot with
  `WithStyle`, and registers them in `FontResolverOptions.AdditionalFaces`; the standard chain stays the fallback and
  the source of the generic families.
- **`EmbeddableOnly` has a narrow scope.** The option filters the faces that the resolver finds in the additional
  directories and in the system fonts. It does not filter the bundled faces of the chain (they are
  redistributable under the license of their package), the additional faces, or faces that the consumer appended to or
  prepended to the chain: a consumer that embeds fonts and supplies faces itself checks `FontFace.IsEmbeddable`
  for each face that it supplies, and checks the face of every `GlyphResolution` that
  it is about to embed. `IsEmbeddable` applies the least restrictive of the `fsType` usage permissions (so a font with
  `fsType` 14 is embeddable), and a consumer that subsets a font also checks the no-subsetting bit (`FsType & 0x0100`).
- **The flag is coverage, not drawing.** `GlyphResolution.IsCovered` says that the returned face maps the character;
  whether an invisible character is drawn at all is the question of `GlyphFallback.NeedsGlyph`.
