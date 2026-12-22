## LiberationFonts

![Fonts Liberation Structure](FontsLiberationView.svg)

The `LiberationFonts` class is the static entry point of the Liberation font package. It is the software unit of the
Fonts Liberation system.

### Purpose

`LiberationFonts` exposes the twelve embedded Liberation faces as static `FontFace` properties and as one
`FontCollection`. Its single responsibility is the table that maps each embedded font file to its family and style, so
that consumers never need to know resource names.

### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `SansRegular`, `SansBold`, `SansItalic`, `SansBoldItalic` | `FontFace` (static) | The Liberation Sans faces |
| `SerifRegular`, `SerifBold`, `SerifItalic`, `SerifBoldItalic` | `FontFace` (static) | The Liberation Serif faces |
| `MonoRegular`, `MonoBold`, `MonoItalic`, `MonoBoldItalic` | `FontFace` (static) | The Liberation Mono faces |
| `Collection` | `FontCollection` (static) | All 12 faces; named "Liberation Fonts" |
| `SansFamily`, `SerifFamily`, `MonoFamily` | `const string` | The three family names |
| `FontResourcePrefix` | `const string` (private) | `DemaConsulting.Fonts.Liberation.Fonts.` |
| `LicenseId` | `const string` (private) | `OFL-1.1-RFN` |

Resource names: each font is `DemaConsulting.Fonts.Liberation.Fonts.<file name>`; the license text is
`DemaConsulting.Fonts.Liberation.License.txt` and the provenance document is
`DemaConsulting.Fonts.Liberation.Provenance.md`. The collection lists the faces in the order Sans, Serif, Mono, each
Regular, Bold, Italic, Bold Italic. Invariants: the properties are initialized once, in textual order, by
the type initializer, so the collection is created from the already created faces; all members are immutable.

### Key Methods

#### Create(string, bool, bool, string) (private, static)

Creates a `FontFace` for this assembly with the resource name `FontResourcePrefix + fileName`, the family, the style
flags, the file name, and the license identifier. It reads no data.

#### Static initialization

The twelve face properties call `Create`; `Collection` constructs the `FontCollection` with the display name, the twelve
faces, this assembly, and the license and provenance resource names. The runtime runs the type initializer exactly once,
also when several threads touch the class at the same time, so no explicit locking is needed.

### Error Handling

`LiberationFonts` validates nothing itself: its arguments are compile-time constants. Argument validation in the core
library cannot fail for them. A missing embedded resource (a broken package) is reported by `FontFace` and
`FontCollection` as `InvalidOperationException` when the data is requested, not at initialization.

### Dependencies

`LiberationFonts` uses the `FontFace` and `FontCollection` units of the Fonts system (package `DemaConsulting.Fonts`)
and the Liberation Fonts runtime OTS item (the embedded font files, the license text, and the provenance document); see
*Liberation Fonts OTS Integration Design*.

### Callers

`LiberationFonts` is a public API entry point: it is called by consumers of the Fonts Liberation package (for example
PrintMark and CanvasNet), not by any other unit of this system.
