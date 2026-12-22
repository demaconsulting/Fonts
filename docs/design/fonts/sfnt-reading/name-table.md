### NameTable

![SfntReading Structure](SfntReadingView.svg)

The `NameTable` class reads the `name` table of a font and resolves the family, subfamily, full, and PostScript names of
a face. It is a software unit of the SfntReading subsystem and is `internal`.

#### Purpose

`NameTable` turns the many records of a `name` table (one for each name, language, and platform) into the four names
that the library needs, by one deterministic rule. Its single responsibility is the choice and the decoding of those
strings. It is separate from the table directory because the name table is optional, its content is untrusted, and its
rules (typographic over standard names, Windows over Macintosh, English first) are a unit of their own.

#### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `FamilyName` | `string?` | The typographic family (ID 16), else the family (ID 1), else null |
| `SubfamilyName` | `string?` | The typographic subfamily (ID 17), else the subfamily (ID 2), else null |
| `FullName` | `string?` | The full name (ID 4), else null |
| `PostScriptName` | `string?` | The PostScript name (ID 6), else null |
| `Empty` | `NameTable` | The shared instance with every name null (no usable table) |
| `MacRomanHighBytes` | `char[]` | The characters of the Mac OS Roman bytes `0x80` to `0xFF` |

Invariants: instances are immutable; a name is either a decoded string (possibly empty) or null. While parsing, the unit
keeps one small `Slot` per name identifier and platform (6 identifiers, 2 platforms) with the first string and the first
string in the preferred language; nothing else is kept.

#### Key Methods

##### Parse(byte[] data, int tableOffset, int tableLength)

1. Validates the arguments with the shared range check (a null array or a range outside the data is a programming
   error).
2. Returns `Empty` for a table shorter than the 6-byte header, or whose declared record count cannot fit the table.
3. Reads each 12-byte record. A record is used only when its name identifier is one of the six that are resolved, its
   platform and encoding are Windows with Unicode BMP or full repertoire (decoded as big-endian UTF-16) or Macintosh
   Roman (decoded through the Mac OS Roman table), and its string lies inside the table. Any other record is skipped
   alone.
4. For a record that is used, decodes the string only when it can become the first record of its slot or the first
   record in the preferred language (English: `0x0409` for Windows, `0` for Macintosh). The result of a slot is the
   preferred string, otherwise the first.
5. Resolves each name: Windows before Macintosh, typographic before standard for the family and the subfamily.

The streaming resolution gives the same result as collecting all candidates and then choosing, but the decoding work is
at most two strings for each of the twelve slots, however many records the table holds.

#### Error Handling

A damaged table content costs only the affected name: a short table or an impossible record count gives `Empty`, a
record whose string is outside the table is skipped, and every other record still counts. These conditions are expected
for an optional, untrusted table, so they are not exceptions. A null array and a range outside the data are programming
errors and throw `ArgumentNullException` and `ArgumentOutOfRangeException`; the callers pass ranges that the table
directory validated. No other exception can occur: every offset is checked in `long` arithmetic against the table before
it is used.

#### Dependencies

`SfntContainer` (the big-endian readers and the range check). The .NET base class library (`System.Text.Encoding` for
the UTF-16 decoding).

#### Callers

The stream reader of the SfntReading subsystem, and `FontFace` of the Fonts system through it.

#### Origin and Intentional Differences

The unit is a port of the name table reader of the CanvasNet font code; the resolved names are unchanged. The
differences are:

- The resolution keeps one slot per identifier and platform and decodes lazily, instead of collecting every candidate
  record in lists. The result is the same; the work no longer grows with the number of records (a table of tens of
  thousands of long records for one identifier decoded gigabytes of text).
- A null array throws `ArgumentNullException` and a range outside the data throws `ArgumentOutOfRangeException` (the
  source assumed a valid range), so a wrong call is reported instead of reading out of bounds.
- The Mac Roman decoding uses a character array because `string.Create` does not exist on .NET Standard 2.0.
