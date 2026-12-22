## FontCollection

![Fonts Structure](FontsView.svg)

The `FontCollection` class groups the faces of one font package and finds a face by family and style. It is a software
unit of the Fonts system (the core library).

### Purpose

`FontCollection` is the named, immutable set of `FontFace` instances that belong together (for example the twelve
Liberation faces), with the license text and the provenance document that came with the fonts. Its single responsibility
is exact lookup and bookkeeping: it answers "which face is this family in this style", and it carries the legally and
audit-relevant text of the fonts.

### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `Name` | `string` | The display name of the collection, for example "Liberation Fonts" |
| `Faces` | `IReadOnlyList<FontFace>` | The faces in the order in which they were supplied (a read-only copy) |
| `_assembly` | `Assembly` | The assembly that holds the license and provenance resources |
| `_licenseText` | `Lazy<string>` | The license text, read once on first use |
| `_provenance` | `Lazy<string>` | The provenance document, read once on first use |

Invariants: the collection holds at least one face; no face is null; no two faces have the same family (compared
ignoring case), bold flag, and italic flag, so `Find` has at most one match; the face list is a copy that the caller
cannot change.

### Key Methods

#### FontCollection(string, IEnumerable\<FontFace\>, Assembly, string, string)

Validates the name and the resource names (`ArgumentException.ThrowIfNullOrEmpty`) and the face list and the assembly
(`ArgumentNullException.ThrowIfNull`), copies the faces one by one, and rejects a null face and a face whose family and
style an earlier face already has, then rejects an empty list. Creates the two `Lazy<string>` values. No resource is
read.

#### Find(string family, bool bold, bool italic)

Validates the family (null: `ArgumentNullException`; empty: `ArgumentException`) and returns the first face whose
bold and italic flags equal the arguments and whose family equals the argument ignoring case
(`StringComparison.OrdinalIgnoreCase`), or `null`. Never synthesizes or substitutes a face.

#### LicenseText and Provenance

Read the manifest resource through `FontFace.OpenResource`, decode it as UTF-8 (honoring a byte order mark), and cache
the text in `Lazy<string>`; every later access returns the same string instance.

### Error Handling

Argument errors are detected at construction and in `Find` and propagate uncaught (`ArgumentNullException` for null,
`ArgumentException` for empty strings, an empty or null-containing face list, and duplicate styles). A missing license
or provenance resource is reported as `InvalidOperationException` naming the resource (the exception is cached by
`Lazy<T>`). Nothing is handled locally.

### Dependencies

`FontCollection` uses the `FontFace` unit: it holds faces, reads their family and style flags, and calls the internal
`FontFace.OpenResource` method for its text resources. Beyond that it uses only the .NET base class library.

### Callers

The font packages create one collection each (for example `LiberationFonts.Collection`), and applications call `Find`,
`Faces`, `LicenseText`, and `Provenance`. No other unit of the core library calls it.
