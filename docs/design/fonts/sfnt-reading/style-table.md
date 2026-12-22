### StyleTable

![SfntReading Structure](SfntReadingView.svg)

The `StyleTable` class derives the style of a face from the `head`, `OS/2`, and `post` tables: bold, italic, fixed
pitch, weight class, embedding permission, and serif class. It is a software unit of the SfntReading subsystem and is
`internal`.

#### Purpose

`StyleTable` answers "what kind of face is this" from the places where a font states it, combining sources that real
fonts fill in inconsistently. Its single responsibility is that derivation. The weight class, the embedding permission,
and the serif class are the properties that selecting a face (not only listing it) needs, so they are derived here with
the same tolerance as the original flags.

#### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `IsBold` | `bool` | Bold from head.macStyle, the OS/2 bold selection bit, or a weight class of 600 or more |
| `IsItalic` | `bool` | Italic from head.macStyle, the OS/2 italic selection bit, or a non-zero italic angle of post |
| `IsFixedPitch` | `bool` | A non-zero `isFixedPitch` of the post table |
| `WeightClass` | `int` | The OS/2 weight class if 1 to 1000, else 400, or 700 for a bold face |
| `FsType` | `ushort` | The raw OS/2 embedding permission bits, 0 without a usable OS/2 table |
| `IsEmbeddable` | `bool` | Whether `FsType` permits embedding (see `AllowsEmbedding`) |
| `IsSerif` | `bool?` | Serif, sans serif, or null (unknown) |

Invariants: instances are immutable; `WeightClass` is always between 1 and 1000; `IsSerif` is null unless the family
class or the PANOSE classification decides.

#### Key Methods

##### Parse(byte[] data, int macStyle, (int, int)? os2, (int, int)? post)

Validates the arguments (a null array or a range outside the data is a programming error), then reads each source
independently and combines them. Every field has its own minimum table length, so a short table gives up only the fields
it cannot hold.

| Source | Field read (offset) | Used for |
| --- | --- | --- |
| head (given) | `macStyle` | Bold bit 0, italic bit 1 |
| OS/2 | `fsSelection` (62) | Bold bit `0x20`, italic bit `0x01` |
| OS/2 | `usWeightClass` (4) | Bold from 600, and the weight class if 1 to 1000 |
| OS/2 | `fsType` (8) | The embedding permission |
| OS/2 | `sFamilyClass` (30), PANOSE (32, 33) | The serif class |
| post | `italicAngle` (4), `isFixedPitch` (12) | Italic, and fixed pitch |

The serif class is decided by the high byte of `sFamilyClass` first (1 to 5 and 7 serif; 8 sans serif), and for the
other values (0 none, decorative, scripts, symbolic) by PANOSE: family type 2 (Latin text) with serif style 2 to 10
(serif) or 11 to 15 (sans serif). A value that nothing decides stays null, so a symbol or emoji font is not reported as
sans serif. The weight class defaults to 700 for a bold face and 400 otherwise when the OS/2 value is absent or outside
the valid range.

##### AllowsEmbedding(int fsType)

The OpenType rule for the usage permissions (bits 1 to 3: restricted license `0x0002`, preview and print `0x0004`,
editable `0x0008`): the least restrictive of those that are set applies, so the font is **not** embeddable when the
restricted-license bit is set and neither of the other two is, or when the bitmap-only bit (`0x0200`) is set; it is
embeddable otherwise. The reserved bit 0, the no-subsetting bit (`0x0100`), and the reserved high bits do not change the
result. The specification says that table versions 3 and later must set at most one usage bit and that versions 0 to 2
use the least restrictive one when several are set; fonts such as Engravers MT (`fsType` 14) set several, and PdfKit
accepts them, so the rule is applied to every table version (the earlier rule blocked a font whenever bit 1 was set).
Static so that every reader of `fsType` applies the same rule; `IsEmbeddable` uses it. The unit tests cover
`fsType` 0, 1, 2, 3, 4, 6, 8, 10, 12, 14, the no-subsetting combinations, the bitmap-only combinations, and `0xFFFF`.

#### Error Handling

Optional tables and their fields are optional information: a missing table or a table too short for a field contributes
nothing and is not an error. A null array and a range outside the data are programming errors and throw
`ArgumentNullException` and `ArgumentOutOfRangeException`; the callers pass ranges that the table directory validated.
No other exception can occur, because each read is guarded by the minimum length of its field.

#### Dependencies

`SfntContainer` (the big-endian readers and the range check). Nothing else.

#### Callers

The stream reader of the SfntReading subsystem, and `FontFace` of the Fonts system through it.

#### Origin and Intentional Differences

The unit is a port of the style table reader of the CanvasNet font code. The bold, italic, and fixed-pitch derivation is
unchanged. The differences are:

- `WeightClass`, `FsType`, `IsEmbeddable`, `AllowsEmbedding`, and `IsSerif` are new: the renderer only needed the three
  flags, whereas selecting a face needs the weight, the embedding permission, and the serif class.
- A null array throws `ArgumentNullException` and a range outside the data throws `ArgumentOutOfRangeException`.
