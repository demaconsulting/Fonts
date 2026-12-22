### FontResolver

![FontSelection Structure](FontSelectionView.svg)

The `FontResolver` sealed class resolves a CSS `font-family` list and the bold and italic flags to a face;
`FontResolverOptions` configures it, `ResolvedFont` is the result, and `FontSource` says where the face came from. It is
a software unit of the FontSelection subsystem and is public.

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
| `_resolved` | `ConcurrentDictionary` | The results by family list, bold flag, and italic flag |
| `_directoryFaces` | `IReadOnlyList<FontFace>?` | The scan of the directories; null until needed |

`ResolvedFont` is a record of a face, its family, its `FontSource` (`Bundled`, `AdditionalDirectory`, `System`,
`AdditionalFace`), and its bold and italic flags (the style of the face). `FontResolverOptions` is an immutable record:
`AdditionalFaces` (empty), `AdditionalDirectories`, `UseSystemFonts` (false), `MapCommonAliasesToBundled` (false),
`ScanLimits` (the defaults), `EmbeddableOnly` (false).

#### Key Methods

##### Resolve(string? cssFamilyList, bool bold, bool italic, out string? failure)

The result of a request is computed once and cached. For each family of the list, in order:

1. If `GenericFontFamilies.TryClassify` recognizes it as a CSS generic keyword (never as an alias in this step), the
   chain's default face of that design in the requested style.
2. Otherwise the face of the additional faces with that family (exact name, ignoring case; the closest style as the
   faces state it, including a `WithStyle` override; the first of equals, so the first of two faces of one family and
   style), source `AdditionalFace`. `EmbeddableOnly` does not apply.
3. Otherwise, only when `MapCommonAliasesToBundled` and `TryClassify` recognizes the name as a common alias: the face of
   the chain with exactly that family name (all stages, the closest style), source `Bundled`, when the chain holds one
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

##### Directory scan

The additional directories are scanned on the first lookup that reaches step 4, with `FontDirectoryScanner.Scan` and the
bounds of the options, not trusting linked files, under a lock; a canceled token throws `OperationCanceledException`
before the result is stored, so a later call scans again.

#### Error Handling

The constructor throws `ArgumentNullException` for a null chain or a null list or limit in the options (including
`AdditionalFaces`), and `ArgumentException` for a chain that has no face (there would be no last resort) and for
additional faces that contain a null face. `Resolve` never fails for any text;
`OperationCanceledException` is the only exception, and only during the scan. A face is not opened by the resolver, so a
font file that has vanished after the scan is reported by the consumer that reads the face.

#### Dependencies

`GenericFontFamilies` (the list), `FontFallbackChain` (the default faces and the family names of the bundled fonts),
`FontDirectoryScanner` (the directories), `SystemFontCatalog` (the installed faces and the family matching), `FontFace`.

#### Callers

Renderers and applications through the public API.

#### Origin and Intentional Differences

The unit is a port of the font resolver of CanvasNet; the order of the sources, the style rule, the failure report, the
caching per request, the cancellation, and the copy of the options are unchanged. The differences are:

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
- The installed faces come from `SystemFontCatalog.Faces` (CanvasNet: `SystemFontCatalog.Fonts`); an internal
  constructor takes the installed faces as an argument so that the step is tested without depending on the machine.
