### GenericFontFamilies

![FontSelection Structure](FontSelectionView.svg)

The `GenericFontFamilies` static class classifies a family name as one of the generic designs and splits a CSS
`font-family` list into family names. It is a software unit of the FontSelection subsystem and is public.

#### Purpose

`GenericFontFamilies` answers "what does this name in a CSS font list mean, and where does one name end". It is the one
place that knows the rules of CSS for a family list (quotes, commas, backslash escapes) and the one table of the generic
keywords and common aliases. It is a unit of its own because the list is untrusted text and the rules are subtle, so the
parser is small, stateless, and fuzzed.

#### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `SansKeywords`, `SerifKeywords`, `MonospaceKeywords` | `HashSet<string>` | CSS generic keywords of each design |
| `SansAliases`, `SerifAliases`, `MonospaceAliases` | `HashSet<string>` | Common aliases of each design |

Invariants: the sets are never changed after the type is initialized; nothing else is stored.

#### Key Methods

##### TryClassify(string? familyName, bool includeCommonAliases, out bool serif, out bool fixedPitch)

A null or empty name is not recognized. Otherwise the name is looked up, ignoring case and with nothing trimmed or
folded, in the sans-serif keywords (and aliases when asked), then the serif ones, then the monospace ones. A recognized
name sets the outputs (both false for sans-serif); any other name is not recognized. The keywords are `sans-serif`,
`system-ui`, `ui-sans-serif`, `cursive`, `fantasy` (sans-serif); `serif`, `ui-serif`; `monospace`, `ui-monospace`.

##### SplitFamilyList(string? cssFontFamily)

Reads the text from left to right. A comma ends a name unless it is inside a quote; a quote starts and ends a string and
is dropped; a backslash escape is decoded wherever it appears (a literal character, one to six hexadecimal digits with
one optional CSS white space that become a code point, a value that is zero, a surrogate, or beyond Unicode becomes
U+FFFD, and a trailing lone backslash is dropped); a backslash before a CSS newline continues a quoted string and
contributes nothing, and outside a quoted string makes the whole list invalid (an empty result); each name is trimmed
and empty names are dropped. A null or white-space text gives an empty list.

#### Error Handling

No input throws: the splitter and the classifier have no failure mode (the parser has no recursion and does one pass, so
the work is linear in the length of the text). Invalid input has a defined result (an empty list, or U+FFFD).

#### Dependencies

The .NET base class library (`StringBuilder`, `HashSet<T>`, `char.ConvertFromUtf32`). Nothing else.

#### Callers

`FontResolver` (the family list of every request); applications that read family lists themselves; the `families` fuzz
target of the harness.

#### Origin and Intentional Differences

The unit is a port of the generic font family code of CanvasNet, and the tables, the rules, and the results are
unchanged. The differences are:

- The namespace is `DemaConsulting.Fonts`; the class documentation no longer refers to CanvasNet types.
- The class documentation states that no input throws, which the fuzz target (`families`) and the tests check.
- One test is added: a sweep of every text of up to four characters from the characters that change the parser state
  never throws.
- The alias table has additions, recorded as intentional differences: `Noto Serif`, `DejaVu Serif`, `Constantia`,
  `Baskerville`, `Charter`, `Source Serif Pro`, `Droid Serif`, `Hoefler Text`, `Didot`, `Century Schoolbook`, and
  `Bookman Old Style` (serif), and `Noto Sans Mono`, `Noto Mono`, `Source Code Pro`, `Fira Code`, `Fira Mono`,
  `Cascadia Code`, `Cascadia Mono`, `JetBrains Mono`, `Roboto Mono`, `Ubuntu Mono`, `SF Mono`, `Andale Mono`, and
  `Lucida Sans Typewriter` (monospace). In CanvasNet these names are not aliases, so they fall through to the default
  sans-serif face without any report, which is silently the wrong design; PrintMark's own SVG list maps the first Noto
  and DejaVu names to the serif and monospace faces already. `Noto Sans` is deliberately **not** an alias (PrintMark
  maps it to Liberation Sans): the Noto Sans package provides the real font, which a resolver finds by name, so a
  consumer that wants the real font gets it and a consumer that wants the old mapping pre-maps the name. `sans` (an
  informal name in PrintMark's list that is not CSS) is not added either. Every other name keeps the design that
  CanvasNet gives it.
