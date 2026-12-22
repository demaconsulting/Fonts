## NotoEmojiFonts

![Fonts Noto Emoji Structure](FontsNotoEmojiView.svg)

The `NotoEmojiFonts` class is the static entry point of the Noto Emoji font package. It is the software unit of the
Fonts Noto Emoji system.

### Purpose

`NotoEmojiFonts` exposes the embedded Noto Emoji face as a static `FontFace` property and as one `FontCollection`. Its
single responsibility is the table that maps the embedded font file to its family and style, so that consumers never
need to know resource names.

### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `Regular` | `FontFace` (static) | Noto Emoji Regular (monochrome) |
| `Collection` | `FontCollection` (static) | The face; named "Noto Emoji Fonts" |
| `Family` | `const string` | The family name |
| `FontResourcePrefix` | `const string` (private) | `DemaConsulting.Fonts.NotoEmoji.Fonts.` |
| `LicenseId` | `const string` (private) | `OFL-1.1-no-RFN` |

Resource names: the font is `DemaConsulting.Fonts.NotoEmoji.Fonts.<file name>`; the license text is
`DemaConsulting.Fonts.NotoEmoji.License.txt` and the provenance document is
`DemaConsulting.Fonts.NotoEmoji.Provenance.md`. Invariants: the properties are initialized once, in textual order, by
the type initializer, so the collection is created from the already created face; all members are immutable.

### Key Methods

#### Create(string, string) (private, static)

Creates a Regular `FontFace` for this assembly with the resource name `FontResourcePrefix + fileName`, the family, the
file name, and the license identifier. It reads no data.

#### Static initialization

The face property calls `Create`; `Collection` constructs the `FontCollection` with the display name, the face, this
assembly, and the license and provenance resource names. The runtime runs the type initializer exactly once, also when
several threads touch the class at the same time, so no explicit locking is needed.

### Error Handling

`NotoEmojiFonts` validates nothing itself: its arguments are compile-time constants. Argument validation in the core
library cannot fail for them. A missing embedded resource (a broken package) is reported by `FontFace` and
`FontCollection` as `InvalidOperationException` when the data is requested, not at initialization.

### Dependencies

`NotoEmojiFonts` uses the `FontFace` and `FontCollection` units of the Fonts system (package `DemaConsulting.Fonts`) and
the Noto Emoji runtime OTS item (the embedded font file, the license text, and the provenance document); see
*Noto Emoji OTS Integration Design*.

### Callers

`NotoEmojiFonts` is a public API entry point: it is called by consumers of the Fonts Noto Emoji package (for example
PrintMark and CanvasNet), not by any other unit of this system.
