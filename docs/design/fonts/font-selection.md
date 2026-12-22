## FontSelection

![FontSelection Structure](FontSelectionView.svg)

The FontSelection subsystem chooses fonts: it reads a CSS font-family list, assembles the fonts that a program ships
into one deterministic fallback chain, resolves a family list and the bold and italic flags to a face, and finds the
face that
draws a character that the chosen face lacks. It is a software subsystem of the Fonts system (the core library), and its
types are public.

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
- **GlyphFallback Unit** (with `GlyphResolution`): says which characters need a glyph, resolves a character to the first
  face of a chain that covers it, and lists the characters that no face covers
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
| `FontFallbackChain.FindDefault`, `GetCandidates` | In and out | Design, then style |
| `GlyphFallback.Resolve`, `FindMissing`, `NeedsGlyph` | In and out | The chain is passed in |
| `FontResolver`, `Resolve` | In and out | Never fails; the chain has a face |
| `FontResolverOptions` | In | Immutable; system fonts off; `AdditionalFaces` validated at construction |

The signatures are listed in *System Design*.

Exceptions: a null argument is `ArgumentNullException`; a chain without a face given to `FontResolver`, and
`AdditionalFaces` that hold a null face or two faces of one family and style, are `ArgumentException`; the only
exception that a lookup throws for a valid call is `OperationCanceledException` from `FontResolver.Resolve` when its
token is canceled during the scan of the additional directories. A face of a chain whose embedded font is damaged would
report `InvalidDataException` from the header it is asked for; the packages guarantee that they are not.

### Design

**Selection is separated from the sources.** `FontResolver` does not know the bundled fonts: it asks the
`FontFallbackChain` for the default face of a design and for faces by family name, so it works with any chain (the
standard one, a chain of one font, a chain with a theme font in front). `GlyphFallback` is stateless and static; it
receives the chain with every call, so two renderers with different chains do not influence each other and nothing is
global.

**Design and style matching** is defined once, in `FontFallbackChain`: the design of a face is monospace when the font
says it is fixed pitch, serif when its classification says serif, and sans-serif otherwise (including when the font does
not say, as Noto Sans Math and Noto Sans Symbols 2 do not); a stage offers the face with the smallest design mismatch,
then the smallest difference of the bold and italic flags, the first of equals winning. The same rule gives the default
face of the first stage and the candidates for a character.

**Identity, not references.** A face of a font file that is read twice is two objects, and a font that is handed over as
two copies of the same bytes is two arrays. `FontFace` is a value: two faces are equal when they describe the same face
index of the same font data (the same embedded resource, the same file, or bytes with the same content; see the FontFace
design), whatever their family name. The chain recognizes the face that the caller chose by that equality, so the
caller's face is never asked again for a character it just lacked and a face is not added to a chain twice, also when it
is another object, another copy, or an alias.

**Named faces that are not defaults.** A theme or brand font has to be found by the name that the document uses (a
`font-family` list that says `Brand, serif`) without changing what `serif`, `sans-serif`, and `monospace` mean and
without becoming a fallback for characters that nobody asked it for. `FontResolverOptions.AdditionalFaces` is the list
of such faces. The resolver searches it by family name (ignoring case, with the same style matching as the other
sources) after the generic keywords and before the additional directories, the installed fonts, and the chain; a face
that it returns has the source `FontSource.AdditionalFace`. These faces are not in the chain, so they are never the
default face, never the face of a keyword or alias, and never offered as a candidate by `GetCandidates`; the face that
`Resolve` returns is what the caller passes as the `primary` of `GlyphFallback.Resolve`, so a requested named face is
tried first for every character, and a named face that was not requested takes part in the glyph fallback only if the
caller also adds it to the chain with `Append`. `EmbeddableOnly` applies to these faces: the option means that a face
that the resolver finds by name, other than a face of the chain, may be embedded, so a theme font whose license forbids
embedding behaves as not found and the list goes on (the safe behavior for a document that embeds its fonts; a caller
that wants the font regardless leaves the option off). The list is validated when the resolver is created: a null face,
or two faces of one family (ignoring case) and one style, are an `ArgumentException` (the rule of `FontCollection`: fail
early, where the mistake was made, and never decide silently which of two faces a name means); one font under two family
names (`WithFamily`) is allowed.

The alternatives that were weighed for registering a named face:

| Alternative | Searched by name | Never default | Fallback | `EmbeddableOnly` |
| --- | --- | --- | --- | --- |
| `AdditionalFaces` (chosen) | First, before system fonts | Yes | Only if appended | Applies |
| `FontFallbackChain.Append` | Last, after system fonts | Yes | Always | Not applied |
| `FontFallbackChain.Prepend` | Through the chain | No | Always | Not applied |
| A chain variant (`AppendNamed`) | Through the chain | Yes | Only if appended | Not applied |
| A theme folder in `AdditionalDirectories` | After the faces | Yes | Never | Applies |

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
on the first lookup that needs them, and a canceled scan is not kept. All results of a resolver are cached per request,
so repeated requests return the same object.

**Threading:** every type is immutable or guards its one-time work (the directory scan runs under a lock, the
per-request caches are `ConcurrentDictionary` instances); all members may be called from any number of threads.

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
  so the key can be the `FontFace` itself (a `Dictionary<FontFace, T>`) or its `DataKey` string; two objects that were
  read separately from the same file, two copies of the same bytes, and a face and its `WithFamily` alias are one key,
  so a consumer need not take care to read a file once. A file face and a bytes face of equal content are two keys.
- **Theme fonts.** A consumer that reads a theme through a sandbox (bytes, not paths) builds faces with
  `FontFace.FromBytes`, names them as the theme does with `WithFamily`, and registers them in
  `FontResolverOptions.AdditionalFaces`; the standard chain stays the fallback and the source of the generic families.
- **`EmbeddableOnly` has a narrow scope.** The option filters the faces that the resolver finds in the additional faces,
  in the additional directories, and in the system fonts. It does not filter the bundled faces of the chain (they are
  redistributable under the license of their package) and it does not filter faces that the consumer appended to or
  prepended to the chain: a consumer that embeds fonts and adds faces to the chain itself checks `FontFace.IsEmbeddable`
  for each face that it adds, or filters the list before `Append`, and checks the face of every `GlyphResolution` that
  it is about to embed.
- **The flag is coverage, not drawing.** `GlyphResolution.IsCovered` says that the returned face maps the character;
  whether an invisible character is drawn at all is the question of `GlyphFallback.NeedsGlyph`.
