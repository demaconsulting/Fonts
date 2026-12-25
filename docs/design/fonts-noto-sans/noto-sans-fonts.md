## NotoSansFonts

![Fonts Noto Sans Structure](FontsNotoSansView.svg)

The `NotoSansFonts` class is the static entry point of the Noto Sans font package. It is the software unit of the Fonts
Noto Sans system.

### Purpose

`NotoSansFonts` exposes the four embedded Noto Sans faces as static `FontFace` properties and as one `FontCollection`.
Its single responsibility is the table that maps each embedded font file to its family, weight, and style, so that
consumers never need to know resource names.

### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `Regular` | `FontFace` (static) | Noto Sans Regular (weight 400) |
| `Bold` | `FontFace` (static) | Noto Sans Bold (weight 700) |
| `Italic` | `FontFace` (static) | Noto Sans Italic (weight 400, italic) |
| `BoldItalic` | `FontFace` (static) | Noto Sans Bold Italic (weight 700, italic) |
| `Collection` | `FontCollection` (static) | The four faces in this order; named "Noto Sans Fonts" |
| `Family` | `const string` | The family name |
| `FontResourcePrefix` | `const string` (private) | `DemaConsulting.Fonts.NotoSans.Fonts.` |
| `LicenseId` | `const string` (private) | `OFL-1.1-no-RFN` |
| `RegularWeight`, `BoldWeight` | `const int` (private) | 400 and 700 |

Resource names: each font is `DemaConsulting.Fonts.NotoSans.Fonts.<file name>`; the license text is
`DemaConsulting.Fonts.NotoSans.License.txt` and the provenance document is
`DemaConsulting.Fonts.NotoSans.Provenance.md`. Invariants: the properties are initialized once, in textual order, by the
type initializer, so the collection is created from the already created faces; all members are immutable.

### Key Methods

#### Create(string, int, bool, string) (private, static)

Creates a `FontFace` for this assembly with the resource name `FontResourcePrefix + fileName`, the family, the weight,
the italic flag, the file name, and the license identifier, through the embedded constructor with a weight. The bold
flag of the face follows from the weight (700 is bold). It reads no data.

#### Static initialization

Each face property calls `Create`; `Collection` constructs the `FontCollection` with the display name, the four faces,
this assembly, and the license and provenance resource names. The runtime runs the type initializer exactly once, also
when several threads touch the class at the same time, so no explicit locking is needed.

### Error Handling

`NotoSansFonts` validates nothing itself: its arguments are compile-time constants. Argument validation in the core
library cannot fail for them. A missing embedded resource (a broken package) is reported by `FontFace` and
`FontCollection` as `InvalidOperationException` when the data is requested, not at initialization.

### Dependencies

`NotoSansFonts` uses the `FontFace` and `FontCollection` units of the Fonts system (package `DemaConsulting.Fonts`) and
the Noto Sans runtime OTS item (the embedded font file, the license text, and the provenance document); see *Noto Sans
OTS Integration Design*.

### Callers

`NotoSansFonts` is a public API entry point: it is called by consumers of the Fonts Noto Sans package (for example
PrintMark and CanvasNet), not by any other unit of this system.
