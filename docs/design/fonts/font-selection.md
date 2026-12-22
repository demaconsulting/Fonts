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
  bold and italic flags to a face, deterministically and without failing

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
| `FontResolverOptions` | In | Immutable; system fonts off |

The signatures are listed in *System Design*.

Exceptions: a null argument is `ArgumentNullException`; a chain without a face given to `FontResolver` is
`ArgumentException`; the only exception that a lookup throws for a valid call is `OperationCanceledException` from
`FontResolver.Resolve` when its token is canceled during the scan of the additional directories. A face of a chain whose
embedded font is damaged would report `InvalidDataException` from the header it is asked for; the packages guarantee
that they are not.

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

**Identity, not references.** A face of a font file that is read twice is two objects. The chain recognizes the face
that the caller chose by its source (the same embedded resource, the same path, the same byte array) and its face index,
so the caller's face is never asked again for a character it just lacked.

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
  glyph index in that font. A renderer therefore keeps a cache of its font objects keyed by the face: the instances that
  a chain hands out are stable (the same stage face is the same object on every call), so the key can be the reference
  of the `FontFace`; two instances that were read separately from the same file are two keys, so a consumer reads a file
  once and reuses the face. `FontFace.Sha256` identifies the content when a key that survives a reload is needed.
- **`EmbeddableOnly` has a narrow scope.** The option filters only the candidates that the resolver finds in the
  additional directories and in the system fonts. It does not filter the bundled faces of the chain (they are
  redistributable under the license of their package) and it does not filter faces that the consumer appended to or
  prepended to the chain: a consumer that embeds fonts and adds faces itself checks `FontFace.IsEmbeddable` for each
  face that it adds, or filters the list before `Append`, and checks the face of every `GlyphResolution` that it is
  about to embed.
- **The flag is coverage, not drawing.** `GlyphResolution.IsCovered` says that the returned face maps the character;
  whether an invisible character is drawn at all is the question of `GlyphFallback.NeedsGlyph`.
