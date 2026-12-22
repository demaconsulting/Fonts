### CmapTable

![SfntReading Structure](SfntReadingView.svg)

The `CmapTable` class reads the `cmap` table of a font and maps Unicode code points to glyph indices, from which the
character coverage of a face follows. It is a software unit of the SfntReading subsystem and is `internal`.

#### Purpose

`CmapTable` is how the library knows which characters a face can draw. Its single responsibility is to select the best
usable Unicode subtable of the `cmap` table, validate it against the rules of its format, and answer lookups: the glyph
index of a code point (`GetGlyphIndex`) and whether a face covers a code point (`Covers`). The table is untrusted input,
so the unit rejects any subtable that breaks the rules of its format and bounds the work it does whatever the table
declares.

#### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `_lookup` | `Func<int, int>?` | The lookup of the selected subtable, or null when no subtable is usable |
| `Empty` | `CmapTable` | The shared instance with no subtable: every code point maps to glyph 0 |
| `MaxFormat12Groups` | `int` constant | 65536: the largest group count of a format 12 subtable that is accepted |
| `MaxSubtablesTried` | `int` constant | 32: the largest number of distinct subtables whose parsing is attempted |
| `Format4Segments` | private record struct | The validated arrays and positions of a format 4 subtable |

Invariants: instances are immutable; a lookup exists only for a subtable that passed validation. The lookup keeps a
reference to the array that the table was parsed from (a format 4 lookup reads the glyph id array from it), so the
caller passes an array that holds the table and not more than it wants to keep alive.

#### Key Methods

##### Parse(byte[] data, int tableOffset, int tableLength)

1. Validates the arguments with the shared range check; returns `Empty` for a table shorter than its 4-byte header or
   whose encoding records (plus the four bytes of a subtable header) do not fit.
2. Reads the encoding records and keeps those whose subtable offset (relative to the table) leaves at least the two
   bytes of the format inside the table, and whose platform, encoding, and format are supported. The priority is: (3,10)
   format 12; (0,4) or (0,6) format 12; (3,1) format 4; (0,3) format 4; any other (0,x) format 4; (3,0) format 4
   (symbol).
3. Sorts by priority and then by record order (so that equal priorities are tried in table order, deterministically).
4. For each distinct subtable (a subtable named by several records is tried once; at most `MaxSubtablesTried` are tried)
   computes its end from its own declared length (bounded by the table end) and parses it: format 4 or format 12. The
   first subtable that parses wins. The symbol interpretation follows the encoding record that supplied the winning
   candidate and not the subtable offset: each candidate carries a flag that is set for the (3,0) record, and the lookup
   is wrapped (a plain 8-bit code with no direct mapping is looked up at `U+F000 | code`) only when the winner has the
   flag. A subtable that a Unicode record and a (3,0) record both reference is therefore a plain Unicode map whenever
   the Unicode record wins, which it always does because it has the better priority.
5. Returns `Empty` when no subtable parses.

##### Format 4 parsing and lookup

Parsing rejects an odd or zero `segCountX2`, computes the offsets of the five arrays in `long` arithmetic (an offset
near `int.MaxValue` cannot wrap past the bounds check), reads the arrays, and validates the ordering the lookup relies
on: every start is not above its end, segments are strictly increasing and do not overlap, and the last segment is
`0xFFFF`/`0xFFFF`. A lookup is a binary search for the first segment whose end code is not below the code point
(identical in result to the linear scan that the format specifies, but O(log n)); then, for a zero `idRangeOffset`, the
code point plus `idDelta` modulo 65536, and otherwise the glyph id read through the address
`idRangeOffsetOffset + 2 * segment + idRangeOffset + 2 * (code - start)`, which must lie inside the glyph id array and
the subtable (computed in `long` arithmetic in a separate helper), plus `idDelta`, with a glyph id of 0 staying 0.

##### Format 12 parsing and lookup

Parsing rejects a group count above `MaxFormat12Groups` before any bounds arithmetic or allocation, checks that the
groups fit the subtable, reads three parallel arrays, and validates that each group's start is not above its end, groups
are strictly increasing and do not overlap, and no group ends above U+10FFFF. A lookup is a binary search over the
groups; the glyph is the group's first glyph plus the offset of the code in the group, computed in `long` arithmetic,
and a result above `int.MaxValue` is rejected (0) instead of wrapped.

##### GetGlyphIndex(int codepoint) and Covers(int codepoint)

`GetGlyphIndex` returns the glyph index of the lookup, or 0. `Covers` is true when the glyph index is not 0, and false
for a value that is not a Unicode scalar value (negative, above U+10FFFF, or in the surrogate range) whatever the table
holds.

##### ComputeFormat4OffsetChain and ComputeFormat4GlyphIndexAddress (internal)

The pure arithmetic of the format 4 offset chain and of the indirect glyph address, kept in separate `internal static`
helpers so that the overflow guards can be tested directly with plain positions, without a backing array of two
gigabytes.

#### Error Handling

A damaged `cmap` table is expected input, not an exceptional condition: a short table, a subtable offset outside the
table, an unsupported subtable, or a subtable that breaks the rules of its format makes that subtable unusable, the next
one is tried, and with none left every code point maps to glyph 0. A null array and a range outside the data are
programming errors and throw `ArgumentNullException` and `ArgumentOutOfRangeException`; the callers pass ranges that the
table directory validated. No other exception can occur: every offset is checked in `long` arithmetic against the end of
the subtable before it is used, and the lookups only read inside the validated range.

#### Dependencies

`SfntContainer` (the big-endian readers and the range check). The .NET base class library.

#### Callers

The stream reader of the SfntReading subsystem (which reads the `cmap` table of a face on demand), and `FontFace` of the
Fonts system through it.

#### Origin and Intentional Differences

The unit is a port of the cmap reader of the CanvasNet font code; the selection rules and the validation are unchanged.
The differences are:

- `FromMap` (a table built from a dictionary, used for fonts without a cmap table) is not ported: nothing in this
  library needs it.
- `Covers` is new, and it is false for values that are not Unicode scalar values.
- Subtables of equal priority are tried in table order. The source sorted with an unstable sort, so the order among
  equal priorities was not defined.
- A subtable named by several records is tried once, and at most 32 distinct subtables are tried. A table of 65535
  records that all name a subtable that fails late in its validation made the source parse that subtable 65535 times.
- The format 4 lookup is a binary search (the source scanned linearly), with identical results. Probing every code point
  of a font with tens of thousands of segments is therefore not quadratic.
- The two arithmetic helpers are `internal` and tested directly; the source tested the same helpers with reflection on
  private methods.
