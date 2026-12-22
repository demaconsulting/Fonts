## NotoMathFonts

![Fonts Noto Math Structure](FontsNotoMathView.svg)

The `NotoMathFonts` class is the static entry point of the Noto Math font package. It is the software unit of the Fonts
Noto Math system.

### Purpose

`NotoMathFonts` exposes the embedded Noto Sans Math face as a static `FontFace` property and as one `FontCollection`.
Its single responsibility is the table that maps the embedded font file to its family and style, so that consumers never
need to know resource names.

### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `Math` | `FontFace` (static) | Noto Sans Math Regular |
| `Collection` | `FontCollection` (static) | The face; named "Noto Math Fonts" |
| `MathFamily` | `const string` | The family name |
| `FontResourcePrefix` | `const string` (private) | `DemaConsulting.Fonts.NotoMath.Fonts.` |
| `LicenseId` | `const string` (private) | `OFL-1.1-no-RFN` |

Resource names: the font is `DemaConsulting.Fonts.NotoMath.Fonts.<file name>`; the license text is
`DemaConsulting.Fonts.NotoMath.License.txt` and the provenance document is
`DemaConsulting.Fonts.NotoMath.Provenance.md`. Invariants: the properties are initialized once, in textual order, by the
type initializer, so the collection is created from the already created face; all members are immutable.

### Key Methods

#### Create(string, string) (private, static)

Creates a Regular `FontFace` for this assembly with the resource name `FontResourcePrefix + fileName`, the family, the
file name, and the license identifier. It reads no data.

#### Static initialization

The face property calls `Create`; `Collection` constructs the `FontCollection` with the display name, the face, this
assembly, and the license and provenance resource names. The runtime runs the type initializer exactly once, also when
several threads touch the class at the same time, so no explicit locking is needed.

### Error Handling

`NotoMathFonts` validates nothing itself: its arguments are compile-time constants. Argument validation in the core
library cannot fail for them. A missing embedded resource (a broken package) is reported by `FontFace` and
`FontCollection` as `InvalidOperationException` when the data is requested, not at initialization.

### Dependencies

`NotoMathFonts` uses the `FontFace` and `FontCollection` units of the Fonts system (package `DemaConsulting.Fonts`) and
the Noto Sans Math runtime OTS item (the embedded font file, the license text, and the provenance document); see
*Noto Sans Math OTS Integration Design*.

### Callers

`NotoMathFonts` is a public API entry point: it is called by consumers of the Fonts Noto Math package (for example
PrintMark and CanvasNet), not by any other unit of this system.
