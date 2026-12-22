## NotoSymbolsFonts

![Fonts Noto Symbols Structure](FontsNotoSymbolsView.svg)

The `NotoSymbolsFonts` class is the static entry point of the Noto Symbols font package. It is the software unit of the
Fonts Noto Symbols system.

### Purpose

`NotoSymbolsFonts` exposes the two embedded Noto symbol faces as static `FontFace` properties and as one
`FontCollection`. Its single responsibility is the table that maps each embedded font file to its family and style, so
that consumers never need to know resource names.

### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `Symbols` | `FontFace` (static) | Noto Sans Symbols Regular |
| `Symbols2` | `FontFace` (static) | Noto Sans Symbols 2 Regular |
| `Collection` | `FontCollection` (static) | Both faces; named "Noto Symbols Fonts" |
| `SymbolsFamily`, `Symbols2Family` | `const string` | The two family names |
| `FontResourcePrefix` | `const string` (private) | `DemaConsulting.Fonts.NotoSymbols.Fonts.` |
| `LicenseId` | `const string` (private) | `OFL-1.1-no-RFN` |

Resource names: each font is `DemaConsulting.Fonts.NotoSymbols.Fonts.<file name>`; the license text is
`DemaConsulting.Fonts.NotoSymbols.License.txt` and the provenance document is
`DemaConsulting.Fonts.NotoSymbols.Provenance.md`. The collection lists the faces in the order Symbols, Symbols 2.
Invariants: the properties are initialized once, in textual order, by the type initializer, so the collection is created
from the already created faces; all members are immutable.

### Key Methods

#### Create(string, string) (private, static)

Creates a Regular `FontFace` for this assembly with the resource name `FontResourcePrefix + fileName`, the family, the
file name, and the license identifier. It reads no data.

#### Static initialization

The two face properties call `Create`; `Collection` constructs the `FontCollection` with the display name, the two
faces, this assembly, and the license and provenance resource names. The runtime runs the type initializer exactly once,
also when several threads touch the class at the same time, so no explicit locking is needed.

### Error Handling

`NotoSymbolsFonts` validates nothing itself: its arguments are compile-time constants. Argument validation in the core
library cannot fail for them. A missing embedded resource (a broken package) is reported by `FontFace` and
`FontCollection` as `InvalidOperationException` when the data is requested, not at initialization.

### Dependencies

`NotoSymbolsFonts` uses the `FontFace` and `FontCollection` units of the Fonts system (package `DemaConsulting.Fonts`)
and the Noto Sans Symbols runtime OTS item (the embedded font files, the license text, and the provenance document); see
*Noto Sans Symbols OTS Integration Design*.

### Callers

`NotoSymbolsFonts` is a public API entry point: it is called by consumers of the Fonts Noto Symbols package (for example
PrintMark and CanvasNet), not by any other unit of this system.
