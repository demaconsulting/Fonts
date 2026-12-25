## MontserratFonts

![Fonts Montserrat Structure](FontsMontserratView.svg)

The `MontserratFonts` class is the static entry point of the Montserrat font package. It is the software unit of the
Fonts Montserrat system.

### Purpose

`MontserratFonts` exposes the six embedded Montserrat faces as static `FontFace` properties and as one
`FontCollection`. Its single responsibility is the table that maps each embedded font file to its family, weight, and
style, so that consumers never need to know resource names.

### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `Light` | `FontFace` (static) | Montserrat Light (weight 300) |
| `Regular` | `FontFace` (static) | Montserrat Regular (weight 400) |
| `Bold` | `FontFace` (static) | Montserrat Bold (weight 700) |
| `ExtraBold` | `FontFace` (static) | Montserrat ExtraBold (weight 800) |
| `Italic` | `FontFace` (static) | Montserrat Italic (weight 400, italic) |
| `BoldItalic` | `FontFace` (static) | Montserrat Bold Italic (weight 700, italic) |
| `Collection` | `FontCollection` (static) | The six faces in this order; named "Montserrat Fonts" |
| `Family` | `const string` | The family name |
| `FontResourcePrefix` | `const string` (private) | `DemaConsulting.Fonts.Montserrat.Fonts.` |
| `LicenseId` | `const string` (private) | `OFL-1.1-no-RFN` |
| `LightWeight`, `RegularWeight`, `BoldWeight`, `ExtraBoldWeight` | `const int` (private) | 300, 400, 700, and 800 |

Resource names: each font is `DemaConsulting.Fonts.Montserrat.Fonts.<file name>`; the license text is
`DemaConsulting.Fonts.Montserrat.License.txt` and the provenance document is
`DemaConsulting.Fonts.Montserrat.Provenance.md`. Invariants: the properties are initialized once, in textual order, by
the type initializer, so the collection is created from the already created faces; all members are immutable.

### Key Methods

#### Create(string, int, bool, string) (private, static)

Creates a `FontFace` for this assembly with the resource name `FontResourcePrefix + fileName`, the family, the weight,
the italic flag, the file name, and the license identifier, through the embedded constructor with a weight. The bold
flag of the face follows from the weight (600 or more is bold, so Bold and ExtraBold are bold and Light is not). It
reads no data.

#### Static initialization

Each face property calls `Create`; `Collection` constructs the `FontCollection` with the display name, the six faces,
this assembly, and the license and provenance resource names. The runtime runs the type initializer exactly once, also
when several threads touch the class at the same time, so no explicit locking is needed. The collection accepts the six
faces because its uniqueness rule is the family, the weight, and the italic flag (Bold and ExtraBold have the same
flags and different weights).

### Error Handling

`MontserratFonts` validates nothing itself: its arguments are compile-time constants. Argument validation in the core
library cannot fail for them. A missing embedded resource (a broken package) is reported by `FontFace` and
`FontCollection` as `InvalidOperationException` when the data is requested, not at initialization.

### Dependencies

`MontserratFonts` uses the `FontFace` and `FontCollection` units of the Fonts system (package `DemaConsulting.Fonts`)
and the Montserrat runtime OTS item (the embedded font file, the license text, and the provenance document); see
*Montserrat OTS Integration Design*.

### Callers

`MontserratFonts` is a public API entry point: it is called by consumers of the Fonts Montserrat package (for example
PrintMark and CanvasNet), not by any other unit of this system.
