## SfntReading

![SfntReading Structure](SfntReadingView.svg)

The SfntReading subsystem is the internal reader of font files of the Fonts system (the core library). It finds the
tables of a TrueType or OpenType font file and of every face of a TrueType Collection, and, as the subsystem grows, it
reads the descriptive metadata and the character coverage of a face from those tables. It is a software subsystem of
the Fonts system.

### Overview

SfntReading is the only part of the library that knows the binary layout of a font file. Everything else in the library
(the public face description, the discovery of system fonts, the selection of a face for a character) works with the
results that this subsystem produces: names, style flags, weight, embedding permission, serif class, and the set of
characters that a face covers. The subsystem is `internal`; the public API reaches it only through `FontFace`.

It contains these units:

- **SfntContainer Unit**: the offset table, the table directory, the TrueType Collection header, and the big-endian
  primitive readers that every other unit uses

The subsystem exists as a separate item (and not as part of `FontFace`) because the reading of untrusted binary data is
a distinct responsibility with its own failure modes, its own robustness requirements, and its own tests; keeping it
apart lets `FontFace` stay a small description of a face.

### Interfaces

The subsystem exposes internal types in the namespace `DemaConsulting.Fonts` (the folder `SfntReading/` is not a
namespace). It consumes only the .NET base class library.

| Interface | Direction | Constraints |
| --- | --- | --- |
| `SfntContainer.Parse(byte[], int)` | In and out | The whole font file is in memory |
| `SfntContainer.TryReadTtcHeader(...)` | In and out | False for data that is not a collection |
| `SfntContainer.TryGetTable(...)` | Out | Ranges lie inside the font data |
| `SfntContainer.ReadUInt16` and the other readers | Out | The caller guarantees that the bytes exist |

Every malformed input is reported as `InvalidDataException`; no other exception type is part of the contract for font
data (see *Error Handling* of each unit).

### Design

The subsystem is a set of small, stateless parsers around one shared primitive layer. `SfntContainer` validates the
structure of the file once (every table range lies inside the data, checked in `long` arithmetic) and hands out ranges;
the table readers that join the subsystem later receive a byte array and a range and trust nothing beyond it. The
readers never keep a reference to more of the file than they need, so a parsed result can outlive the font data.

**Robustness is a design property of the subsystem.** Each unit validates every offset and every count against the data
length before it sizes an allocation or a loop from it, never uses unchecked 32-bit arithmetic on file values, and
reports malformed data as `InvalidDataException`. The subsystem tests (see *SfntReading Verification Design*) exercise
this with malformed variants of synthetic fonts.

**Threading:** all units are immutable or stateless, so they are safe to use from several threads at once.
