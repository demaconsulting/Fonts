### FontResolver

![FontSelection Structure](FontSelectionView.svg)

The `FontResolver` sealed class resolves a CSS `font-family` list and a weight (or the bold flag) and the italic flag to
a face; `FontResolverOptions` configures it, `ResolvedFont` is the result, and `FontSource` says where the face came
from. It is a software unit of the FontSelection subsystem and is public.

#### Purpose

`FontResolver` answers "which face does this font-family list mean". Its single responsibility is the order of the
sources and the style choice within a family; reading the list, the order of the chain, and the scan of directories
belong to other units. It is a unit of its own because the order is what makes the result predictable, and because it is
the place where the opt-ins (system fonts, embeddable faces only) take effect.

#### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `_chain` | `FontFallbackChain` | The bundled faces: keywords and the last resort |
| `_additionalFaces` | `FontFace[]` | A private copy of the named faces, validated; never part of the chain |
| `_directories` | `string[]` | A private copy of the additional directories |
| `_useSystemFonts`, `_mapAliases`, `_embeddableOnly` | `bool` | The options |
| `_limits` | `FontScanLimits` | The bounds of the scan of the directories |
| `_systemFaces` | `Func<IReadOnlyList<FontFace>>` | The installed faces; read only when enabled and needed |
| `_cache` | `RequestCache?` | The bounded LRU cache of results by list, weight, and italic flag; null when disabled |
| `_directoryFaces` | `IReadOnlyList<FontFace>?` | The scan of the directories; null until needed |

`ResolvedFont` is a record of a face, its family, its `FontSource` (`Bundled`, `AdditionalDirectory`, `System`,
`AdditionalFace`), and its bold and italic flags (the style of the face), with the computed property `Weight`
(`Face.Weight`: the weight that was chosen, which can differ from the weight that was requested). `Weight` is not a
positional member, so the constructor, `Deconstruct`, and the equality of the record are unchanged.
`FontResolverOptions` is an immutable record: `AdditionalFaces` (empty), `AdditionalDirectories`, `UseSystemFonts`
(false), `MapCommonAliasesToBundled` (false), `ScanLimits` (the defaults), `EmbeddableOnly` (false), `MaxCachedRequests`
(1,024).

#### Key Methods

##### Resolve(string? cssFamilyList, bool bold, bool italic, out string? failure) and Resolve(string? cssFamilyList, int weight, bool italic, out string? failure)

The flag overload delegates with the weight 700 for `bold` and 400 otherwise, so the two share the cache entry of a
request (the key is the list text, the weight, and the italic flag). The weight overload validates the weight
(`ArgumentOutOfRangeException` outside 1 to 1000, before anything is resolved or cached). Every private path carries the
weight: the generic keywords and the aliases ask the chain (`FindDefault` with the weight), and every named lookup
uses `SystemFontCatalog.FindInFamilyCore`, which filters the family (and the embeddable-only option) and hands the faces
to the weight matching. The face that is chosen decides `ResolvedFont.Weight`, `Bold`, and `Italic`.

The result of a request is computed and, when the cache allows it, cached (see *Request cache*). For each family of the
list, in order:

1. If `GenericFontFamilies.TryClassify` recognizes it as a CSS generic keyword (never as an alias in this step), the
   chain's default face of that design in the requested weight and italic flag.
2. Otherwise the face of the additional faces with that family (exact name, ignoring case; the nearest weight and the
   italic state as the faces state it, including a `WithStyle` override; the first of equals, so the first of two faces
   of one family, weight, and italic flag), source `AdditionalFace`. `EmbeddableOnly` does not apply.
3. Otherwise, only when `MapCommonAliasesToBundled` and `TryClassify` recognizes the name as a common alias: the face of
   the chain with exactly that family name (all stages, the nearest weight), source `Bundled`, when the chain holds one
   (an appended theme font named like the alias); else the chain's default face of the design of the alias.
4. Otherwise the face of the additional directories with that family (the same matching), when directories were given.
5. Otherwise, only when `UseSystemFonts`, the same search among the installed faces.
6. Otherwise the face of the chain with that family name (all stages), the closest style.

A face from step 4 or 5 is skipped when `EmbeddableOnly` and it forbids embedding (the additional faces, the aliases,
and the faces of the chain are not filtered). A family that no step finds is
skipped and its reason (`no such font family was found`) is remembered; the first family that resolves ends the search,
and the remembered reason is dropped. An empty list, or a list that is exhausted, resolves to the sans-serif default of
the chain, with the reason when a family was named. The additional faces are not in the chain, so no step but step 2
can return one: they are never the default and never the face of a keyword (step 1 is first, and reads the chain only).

##### Additional faces

The constructor copies `AdditionalFaces` and checks them: a null list is `ArgumentNullException`; a null face is
`ArgumentException`. Two faces with the same family (ignoring case) and the same style are allowed and the first one
wins (the matching keeps the first of equals; this differs from `FontCollection`, which refuses a duplicate, because a
theme that lists a font twice should not fail a render). The same face under two family names is allowed. The face that
`Resolve` returns is the object that the caller registered, so it is the `primary` of the glyph fallback and is tried
first; the resolver never adds it to the chain (see *FontSelection Design*, *Named faces that are not defaults*, for the
alternatives).

##### Request cache

The cache is a performance feature only: the answer to a request is a pure function of the request (the list text, the
weight, and the italic flag: `bold: true` and the weight 700 are one request) and the options (the
scan of the directories is deterministic and happens once), so the cache may hold an answer, have dropped it, or not
exist without any change to a result, and the tests prove that the results are the same for cache sizes 0, 1, 2, and the
default. It is **bounded**, because a resolver that is kept for the life of a process (a viewer of SVG files, a server)
resolves family lists that an attacker chooses: a cache that never evicts would let each distinct list pin memory
(the key text, the result, a reference to the face) until the process ends.

- **Capacity.** `FontResolverOptions.MaxCachedRequests`, 1,024 by default, which holds the lists of any realistic
  document many times over. `0` disables the cache; a negative value is refused by the constructor with
  `ArgumentOutOfRangeException` (it is validated there, with the other arguments, because the options record is plain
  data).
- **Key length.** A family list longer than 4,096 characters (`MaxCachedListLength`) is resolved on every request and
  never stored, so a single huge string cannot be pinned, and the memory bound is explicit: at most 1,024 keys of at
  most 4,096 characters, about 8 MB for the keys of the default cache.
- **Eviction: least recently used.** A dictionary maps a request to a node of a linked list that keeps the order of use;
  a hit moves the node to the front, and when the cache is full a store removes the node at the back and reuses it for
  the new entry, so a full cache never allocates a node and never grows. This was chosen over the alternatives: a cache
  that never evicts (the unbounded growth above); *clear when full* with a `ConcurrentDictionary`, which is the simplest
  to write but drops every hot entry at once, so a flood of distinct lists (the attack that the bound exists for) would
  also throw away the entries of the legitimate requests and cost a lookup for each of them after every clear; and a
  random or approximate eviction, which would make the behavior depend on chance. LRU is deterministic, and the code is
  one small private nested class.
- **Thread safety.** One `object` lock guards the dictionary and the list. The critical sections are a few pointer
  updates and never contain a lookup: a miss releases the lock, resolves the request (which may scan the directories,
  under its own lock, and may be canceled), and stores the answer afterwards under the lock. Two threads that miss on
  one request both resolve it, they agree because resolution is deterministic, and the first store wins and is what both
  return. A request that throws (the canceled scan) stores nothing. The lock is cheap next to the work that a hit saves,
  and it is a plain `lock` because a reader-writer lock cannot help when every hit reorders the list.
- **Observability.** The count of entries is the internal `CachedRequestCount`, visible to the test assembly, so the
  tests can show that the bound holds after many distinct requests; the public API reports nothing about the cache.

##### Directory scan

The additional directories are scanned on the first lookup that reaches step 4, with `FontDirectoryScanner.Scan` and the
bounds of the options, not trusting linked files, under a lock; a canceled token throws `OperationCanceledException`
before the result is stored, so a later call scans again.

#### Error Handling

The constructor throws `ArgumentNullException` for a null chain or a null list or limit in the options (including
`AdditionalFaces`), `ArgumentOutOfRangeException` for a negative `MaxCachedRequests`, and `ArgumentException` for a
chain that has no face (there would be no last resort) and for additional faces that contain a null face. `Resolve`
never fails for any text; `OperationCanceledException` is the only exception, and only during the scan. A face is not
opened by the resolver, so a font file that has vanished after the scan is reported by the consumer that reads the face.

#### Dependencies

`GenericFontFamilies` (the list), `FontFallbackChain` (the default faces and the family names of the bundled fonts),
`FontDirectoryScanner` (the directories), `SystemFontCatalog` (the installed faces and the family matching), `FontFace`.

#### Callers

Renderers and applications through the public API.

#### Origin and Intentional Differences

The unit is a port of the font resolver of CanvasNet; the order of the sources, the style rule, the failure report, the
cancellation, and the copy of the options are unchanged. The differences are:

- The cache of results per request is bounded (`MaxCachedRequests`, least recently used, and no caching of a list longer
  than 4,096 characters); the source cached every distinct request for the life of the resolver, which a long-lived
  resolver of untrusted lists cannot afford.
- The bundled faces come from a `FontFallbackChain` that the caller passes (a new constructor argument); there is no
  built-in Liberation. The default face is the chain's default face, and the last resort is the sans-serif default of
  the chain. The lookup of a bundled family by name (step 4) covers every family of the chain, not only the three
  Liberation names.
- The result is a `ResolvedFont` that carries a `FontFace`; no font object of a renderer is built. `Bold` and `Italic`
  are the style of the face that was chosen (CanvasNet reported the requested style for a bundled face, which is the
  same for Liberation, whose four styles exist).
- New option `EmbeddableOnly`: a directory face or an installed face that forbids embedding behaves as not found (the
  additional faces and the faces of the chain are not filtered).
- New option `AdditionalFaces` and source `FontSource.AdditionalFace`: named faces of the caller, searched by name after
  the keywords and before the alias map, the directories, and the installed fonts, never the default (not in the
  chain). Added before the first release because
  a theme font that must be found by name could not otherwise be registered without becoming the default
  (`Prepend`) or a fallback after the system fonts (`Append`).
- Alias precedence: with `MapCommonAliasesToBundled`, a face of the chain that has exactly the name of an alias is found
  instead of the default face of the alias (CanvasNet applied the alias map first, so a real Segoe UI appended to the
  chain was never found).
- The alias table has more serif and monospace names than CanvasNet (see the GenericFontFamilies design).
- The case "a face is found but its file cannot be loaded" does not exist: a resolver selects and does not open files.
  The corresponding CanvasNet test is not ported; the consumer sees the file system's exception when it reads the face.
- The one-time scan uses an `object` lock; `System.Threading.Lock` does not exist on .NET Standard 2.0. Faces of the
  directories are the faces of one scan, so they are shared by the requests of a resolver and not between resolvers
  (CanvasNet cached loaded fonts by path).
- The constructor `FontResolver` is unchanged; the weight overload of `Resolve` and `ResolvedFont.Weight` (version
  0.2.0) are new, and the style choice within a family is the matching of `SystemFontCatalog` (see its design for the
  two corners that differ from the earlier "fewest differing flags" rule).
- The installed faces come from `SystemFontCatalog.Faces` (CanvasNet: `SystemFontCatalog.Fonts`); an internal
  constructor takes the installed faces as an argument so that the step is tested without depending on the machine.
