## FontCollection

![Fonts Structure](FontsView.svg)

The `FontCollection` class groups the faces of one font package and finds a face by family and style. It is a software
unit of the Fonts system (the core library).

### Purpose

`FontCollection` is the named, immutable set of `FontFace` instances that belong together (for example the twelve
Liberation faces), with the license text and the provenance document that came with the fonts. Its single responsibility
is exact lookup and bookkeeping: it answers "which face is this family in this style or weight", and it carries the
legally and audit-relevant text of the fonts.

### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `Name` | `string` | The display name of the collection, for example "Liberation Fonts" |
| `Faces` | `IReadOnlyList<FontFace>` | The faces in the order in which they were supplied (a read-only copy) |
| `_assembly` | `Assembly` | The assembly that holds the license and provenance resources |
| `_licenseText` | `Lazy<string>` | The license text, read once on first use |
| `_provenance` | `Lazy<string>` | The provenance document, read once on first use |

Invariants: the collection holds at least one face; no face is null; no two faces have the same family (compared
ignoring case), `Weight`, and italic flag, so `Find` by weight has at most one match (a family may hold Light 300 and
Regular 400, or Bold 700 and ExtraBold 800, which have the same bold flag as their neighbors); the face list is a copy
that the caller cannot change.

### Key Methods

#### FontCollection(string, IEnumerable\<FontFace\>, Assembly, string, string)

Validates the name and the resource names (`ArgumentException.ThrowIfNullOrEmpty`) and the face list and the assembly
(`ArgumentNullException.ThrowIfNull`), copies the faces one by one, and rejects a null face and a face whose family,
weight, and italic flag an earlier face already has, then rejects an empty list. Creates the two `Lazy<string>` values.
No resource is read.

#### Find(string family, int weight, bool italic)

Validates the family (null: `ArgumentNullException`; empty: `ArgumentException`) and the weight
(`ArgumentOutOfRangeException` outside 1 to 1000) and returns the first face whose `Weight` and `IsItalic` equal the
arguments and whose family equals the argument ignoring case (`StringComparison.OrdinalIgnoreCase`), or `null`. It is
the exact lookup: it never synthesizes or substitutes a face, and it never takes a nearer weight (the nearest-weight
matching belongs to `SystemFontCatalog`, which works on any list of faces).

#### Find(string family, bool bold, bool italic)

Validates the family as above. The candidates are the faces of the family (ignoring case) whose `IsBold` and `IsItalic`
equal the arguments; the result is the candidate that `SystemFontCatalog.SelectNearest` chooses for the weight 700
(`bold`) or 400 (not `bold`), or `null` when there is none. For a collection with one face of each flag combination
(every collection that a font package had before weights existed) the one candidate is the result, exactly as before.
For a family with several weights of one flag combination (Light and Regular, Bold and ExtraBold) the result is the face
that comes first in the matching order of CSS Fonts Level 4 for 400 or 700 among the candidates, so a caller that asks
by flags gets the regular and the bold face of the family. The flags still have to match exactly: a family with only a
Light face gives that face for `bold: false` and `null` for `bold: true`.

#### LicenseText and Provenance

Read the manifest resource through `FontFace.OpenResource`, decode it as UTF-8 (honoring a byte order mark), and cache
the text in `Lazy<string>`; every later access returns the same string instance.

### Error Handling

Argument errors are detected at construction and in `Find` and propagate uncaught (`ArgumentNullException` for null,
`ArgumentException` for empty strings, an empty or null-containing face list, and duplicates of family, weight, and
italic flag; `ArgumentOutOfRangeException` for a weight outside 1 to 1000 in `Find`). A missing license
or provenance resource is reported as `InvalidOperationException` naming the resource (the exception is cached by
`Lazy<T>`). Nothing is handled locally.

### Dependencies

`FontCollection` uses the `FontFace` unit: it holds faces, reads their family, weight, and style flags, and calls the
internal `FontFace.OpenResource` and `FontFace.RequireWeight` methods. `Find` with flags uses the internal
`SystemFontCatalog.SelectNearest` (the one implementation of the weight matching, see the *SystemFontCatalog Design*).
Beyond that it uses only the .NET base class library.

### Callers

The font packages create one collection each (for example `LiberationFonts.Collection`), and applications call `Find`,
`Faces`, `LicenseText`, and `Provenance`. No other unit of the core library calls it.
