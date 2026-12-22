## NotoSansFonts

![Fonts Noto Sans Structure](FontsNotoSansView.svg)

The `NotoSansFonts` class is the static entry point of the Noto Sans font package. It is the software unit of the Fonts
Noto Sans system.

### Purpose

`NotoSansFonts` exposes the embedded Noto Sans face as a static `FontFace` property and as one `FontCollection`. Its
single responsibility is the table that maps the embedded font file to its family and style, so that consumers never
need to know resource names.

### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `Regular` | `FontFace` (static) | Noto Sans Regular |
| `Collection` | `FontCollection` (static) | The face; named "Noto Sans Fonts" |
| `Family` | `const string` | The family name |
| `FontResourcePrefix` | `const string` (private) | `DemaConsulting.Fonts.NotoSans.Fonts.` |
| `LicenseId` | `const string` (private) | `OFL-1.1-no-RFN` |

Resource names: the font is `DemaConsulting.Fonts.NotoSans.Fonts.<file name>`; the license text is
`DemaConsulting.Fonts.NotoSans.License.txt` and the provenance document is
`DemaConsulting.Fonts.NotoSans.Provenance.md`. Invariants: the properties are initialized once, in textual order, by the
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
