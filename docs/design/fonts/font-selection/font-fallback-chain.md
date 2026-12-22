### FontFallbackChain

![FontSelection Structure](FontSelectionView.svg)

The `FontFallbackChain` sealed class is an immutable, ordered list of stages of faces that are consulted for a character
that the face a caller chose lacks. It is a software unit of the FontSelection subsystem and is public.

#### Purpose

`FontFallbackChain` answers "in which order are the fonts tried, and which face of each font". Its single responsibility
is the order and the choice within a stage. It is a unit of its own because the order is the contract that makes the
same text draw with the same fonts on every machine, and because both the glyph fallback and the resolver need the same
matching rule.

#### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `_stages` | `FontFace[][]` | The stages, in order; none is empty |
| `Faces` | `IReadOnlyList<FontFace>` | Every face, in stage order |
| `_best` | `ConcurrentDictionary` | Best face of each stage by design and style (12 entries at most) |
| `StandardStages` | `string[][]` | Families of each standard stage (the three Liberation families are one) |
| `StandardFamilyOrder` | `IReadOnlyList<string>` | The eight standard family names in order |
| `FaceDesign` | internal enum | `Sans`, `Serif`, `Mono` |

Invariants: a chain is never changed after construction; a face appears in at most one stage (a face whose font data
and face index the chain holds already is not added again, by `FontFace.IsSameData`: whatever the family name and the
style override, so an alias or a restyled copy of a face of the chain is not added); `Empty` has no stage.

#### Key Methods

##### CreateStandard(params FontCollection[] collections) and CreateStandard(IEnumerable\<FontCollection\>)

Gathers the faces of all collections (a face given twice is used once), then, for each standard stage in order, takes
the faces whose family equals one of the stage's families ignoring case, in the order given; a stage with no face is
left out. The faces of other families follow, one stage for each family in the order of first appearance. The order of
the collections therefore never changes the result, except among faces of one stage and among unknown families. No
collection gives `Empty`.

##### FontFallbackChain(IEnumerable\<FontCollection\> stagesInOrder)

One stage for each collection in the order given, holding the faces that no earlier collection holds; a collection with
nothing new adds no stage.

##### Append(IEnumerable\<FontFace\> faces) and Prepend(IEnumerable\<FontFace\> faces)

Drop the faces that the chain holds and repeated faces, group the rest into stages by family (ignoring case) in the
order of first appearance, and return a new chain with those stages after (`Append`) or before (`Prepend`) the stages;
when nothing is new, the same chain. Each family is a stage of its own, because a stage offers one face for a request
and faces of different families must not compete inside a stage. The first family that `Prepend` adds becomes the first
stage, and the first stage supplies `FindDefault`, so `Prepend` changes the default face and the face
of every generic keyword; a face that should only be found by name belongs in `FontResolverOptions.AdditionalFaces`
(see *FontSelection Design*, *Named faces that are not defaults*, for why a variant of the chain was not added).

##### FindDefault(bool serif, bool fixedPitch, bool bold, bool italic)

The best face of the first stage for the design (monospace wins over serif) and the style; null for `Empty`.

##### GetCandidates(FontFace primary)

The best face of each stage for the design and style of `primary`, in stage order, without the stage whose choice is
the same font data as `primary` (`IsSameData`: the same face index over the same data, whatever the family and style
override). The design of a face is monospace when `IsFixedPitch`, serif when `IsSerif` is true, and sans-serif
otherwise; the style is `IsBold` and `IsItalic` of the face, including an override. The best face of a stage has the
smallest score, where a design mismatch counts 4 and each differing style
flag 1, the first of equals winning. The result of the choice is cached by design and style; the exclusion is applied on
each call.

##### GetCandidates(bool serif, bool fixedPitch, bool bold, bool italic)

The same choice for a font that is described by its flags: the design is monospace when `fixedPitch` (it wins over
`serif`), serif when `serif`, and sans-serif otherwise, the style is the two flags, and the result is the cached best
face of each stage, in stage order, with nothing excluded (there is no primary face). For a primary face outside the
chain with the same design and style the two overloads return the same list (the tests check all sixteen
combinations); both read one cache entry, `_best[(design, bold, italic)]`. `FindDefault` uses the same design rule
(`DesignOf(serif, fixedPitch)`) for the first stage.

#### Error Handling

A null argument is `ArgumentNullException`; a null collection or face inside a list is `ArgumentException` that names
the argument. Nothing else is thrown by the chain itself; a face whose header cannot be read (an embedded font that is
damaged or whose resource is missing) reports `InvalidDataException` or `InvalidOperationException` from the first call
that needs its design.

#### Dependencies

`FontFace` (family, style, design metadata, identity), `FontCollection` (the faces to arrange). The .NET base class
library (`ConcurrentDictionary`, LINQ).

#### Callers

`GlyphFallback` (the candidates for a character), `FontResolver` (the default face and the faces by family name), and
applications that assemble a chain.

#### Origin and Intentional Differences

New in this library; it replaces the fixed list of three Noto fonts that CanvasNet's `GlyphFallback` kept as static
state and the `LoadBundledFallback` switch of its font catalog. The differences from that behavior are:

- The chain is a value that the caller passes, not static state, and is built from the font collections of the packages
  the program ships; the core library has no font data.
- The standard chain has six stages: Liberation (matched to the design and style of the chosen face; the CanvasNet chain
  had no Liberation stage because Liberation was always the primary face), Noto Sans, Noto Sans Math, Noto Sans Symbols,
  Noto Sans Symbols 2, and Noto Emoji (the CanvasNet chain had Noto Sans, Noto Sans Math, and Noto Sans Symbols 2). A
  fallback face is matched to the design and the style of the chosen face; CanvasNet used the regular style only.
- The "primary is not asked again" rule recognizes the same face by its font data and face index (the internal
  `FontFace.IsSameData`, whatever the family and the style override), not only by reference.
- `GetCandidates(bool serif, bool fixedPitch, bool bold, bool italic)` is new: it gives the candidates for a font that
  the caller has no `FontFace` for, because CanvasNet holds a parsed font of its own with those flags.
