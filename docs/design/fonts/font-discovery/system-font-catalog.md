### SystemFontCatalog

![FontDiscovery Structure](FontDiscoveryView.svg)

The `SystemFontCatalog` static class provides the opt-in discovery of the fonts that are installed on the operating
system and the matching of a family name and style against discovered faces. It is a software unit of the FontDiscovery
subsystem and is public.

#### Purpose

`SystemFontCatalog` answers "which fonts does this machine have, and which of them is closest to what the document asks
for". Its single responsibility is the policy around the scan of the machine: which directories, when (only when asked),
how often (once per process), and how a family and a style are matched. The traversal itself is the scanner's. It is a
unit of its own because system fonts are an explicit choice: keeping them in one class that nothing else touches is what
guarantees that the rest of the library never depends on the machine.

#### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `Faces` | `IReadOnlyList<FontFace>` | Every face found in the platform's font directories; built on first use |
| `LazyFaces` | `Lazy<IReadOnlyList<FontFace>>` | The once-per-process backing of `Faces` (`ExecutionAndPublication`) |
| `CatalogScanLimits` | `FontScanLimits` | 100,000 directories, 2,000,000 entries, 50,000 files, 200,000 faces |
| `GenericSansFamilies` | `string[]` | Arial, Helvetica, Liberation Sans, DejaVu Sans, Nimbus Sans, Segoe UI |
| `GenericSerifFamilies` | `string[]` | Times New Roman, Times, Liberation Serif, DejaVu Serif, Nimbus Roman |
| `GenericMonospaceFamilies` | `string[]` | Courier New, Courier, Liberation Mono, DejaVu Sans Mono, Consolas |

Invariants: the arrays are never changed; `Faces` is built once and the list never changes; the faces are immutable.

#### Key Methods

##### Faces

Reading the property is the opt-in: the first read, from any thread, runs the scan of the well-known roots with the
catalog bounds and `trustLinkedFiles: true`; concurrent first readers wait for the single scan, and every reader
afterwards sees the same published list. The roots, per `RuntimeInformation.IsOSPlatform`:

- **Windows**: the `Fonts` special folder (normally `C:\Windows\Fonts`), and `%LOCALAPPDATA%\Microsoft\Windows\Fonts`
  (skipped when `LOCALAPPDATA` is not set)
- **macOS**: `/System/Library/Fonts`, `/Library/Fonts`, and `~/Library/Fonts`
- **Other (Linux)**: `/usr/share/fonts`, `/usr/local/share/fonts`, `~/.local/share/fonts`, and `~/.fonts`

`~` is the user profile folder (`Environment.SpecialFolder.UserProfile`); a root that does not exist is skipped, every
root is scanned with all of its subdirectories, and system roots come before per-user roots. No other location is
consulted (not the directories that a font configuration file, `XDG_DATA_HOME`, or `XDG_DATA_DIRS` add). The XML
documentation of the class states this list, and it must be kept identical to `GetScanRoots`. The size bound of a font
file is the default of `FontScanLimits` (256 MiB), which the catalog does not change. A font installed or removed while
the process runs is not detected.

##### FindBestMatch(string? familyNameHint, bool bold, bool italic, bool serif, bool fixedPitch, bool embeddableOnly) and FindBestMatch(string? familyNameHint, int weight, bool italic, bool serif, bool fixedPitch, bool embeddableOnly)

The flag overload delegates with the weight 700 for `bold` and 400 otherwise; the weight overload validates the weight
(`ArgumentOutOfRangeException` outside 1 to 1000) and calls the internal core method over `Faces`.

1. Tier one: `FindInFamily` over `Faces` with the hint (a null hint finds nothing).
2. Tier two, only when tier one found nothing: the first present family of the generic list for the design (fixed pitch
   wins over serif; otherwise serif or sans-serif), each searched with `FindInFamily`.
3. No face when neither tier finds one, including an empty `Faces`.

The matching is implemented by an internal method that takes the candidate list as an argument, so that it is tested
over synthetic candidates and does not depend on what is installed.

##### FindInFamily(IReadOnlyList\<FontFace\> faces, string family, bool bold, bool italic, bool embeddableOnly) and FindInFamily(IReadOnlyList\<FontFace\> faces, string family, int weight, bool italic, bool embeddableOnly)

The flag overload delegates with the weight 700 for `bold` and 400 otherwise; the weight overload validates the weight
and calls `FindInFamilyCore`, which keeps the faces whose `Family` equals the name ignoring case (and, when
`embeddableOnly` is true, whose `IsEmbeddable` is true: a face that forbids embedding is skipped) and hands them to
`SelectNearest`. No other family is ever substituted. Null arguments throw `ArgumentNullException`. This is the single
place that filters a family out of a list of faces; the resolver sources use `FindInFamilyCore` directly.

##### SelectNearest(IEnumerable\<FontFace\> candidates, int weight, bool italic) (internal)

The one implementation of the weight matching; the collection, the chain, and the resolver reach it through
`FindInFamilyCore` or directly. It implements the font matching of CSS Fonts Level 4 (section 5.2) for the faces of one
family:

1. **Italic first.** When `italic` is true and some candidate is italic, only the italic candidates are considered;
   when it is false and some candidate is not italic, only those are; otherwise (the family lacks that state) all
   candidates are, so a request is always met by some face of the family.
2. **Then the weight, nearest first.** Each candidate has a rank, and the smallest rank wins; the first of two equal
   ranks wins (a later candidate must be strictly better), which keeps "the first in the list wins" for equal weights:

   | Requested weight `w` | Order in which weights are tried |
   | --- | --- |
   | `400 <= w <= 500` | `w` up to 500 ascending; below `w` descending; above 500 ascending |
   | `w < 400` | at or below `w` descending; then above `w` ascending |
   | `w > 500` | at or above `w` ascending; then below `w` descending |

   The rank is `tier * 2000 + position`, where the position is the face weight for an ascending tier and `1000 -
   weight` for a descending one.

The request `w = 400` therefore tries 400 up to 500 first (a family with Medium 500 and no Regular gives Medium), and
only then the lighter weights; the request 500 tries 500 only, then 400 and lighter. Faces of equal weight and equal
italic state are equal in the order: the first in the list wins.

###### The matching of the flag overloads, and the two behavior corners

A request with a bold flag is the request with the weight 700 (bold) or 400 (not bold). For every family that has at
most one face of each bold and italic combination, which is every family of the five font packages, this gives the face
that the earlier algorithm (the fewest differing flags, the first of equals) gave, with the exceptions below: a
family with the four styles gives the face of the flags, a family without a style gives the face that is one flag away,
and the unit tests compare the new overload with a model of the earlier algorithm for every subset of the four styles
and every request. Two corners differ, and both are intended:

1. **Several faces of one flag combination.** A system or directory family such as Segoe UI (Light, Semilight, Regular,
   Semibold, Bold, Black) has several faces with the same flags. The earlier algorithm gave the first of the equally
   scored faces in the scan order. The new one gives the face that comes first in the order of CSS Fonts Level 4 for the
   weight 400 or 700: the Regular face for `bold: false`, and the Bold face for `bold: true` (700 is tried before 600 or
   800, and then the heavier weights before the lighter ones), however the faces are ordered. A family that lacks the
   400 or 700 face gives the face that the order reaches first (a family of 300 and 600 gives 300 for 400, and 600 for
   700).
2. **Italic first.** The earlier algorithm scored the two flags alike. When the family lacks the exact style, a face
   that differs in the bold flag only and a face that differs in the italic flag only both had one point, and the first
   in the list won. The new algorithm matches the italic state first, so a request for bold italic in a family that has
   only an Italic and a Bold face gets the Italic face (and a request for italic non-bold from a family of Regular and
   Bold Italic gets the Bold Italic face), whatever their order. This follows the CSS algorithm, in which a style that
   the font does not have is a worse match than a weight that it does not have.

##### Weight validation

A weight outside 1 to 1000 is a programming error: `FontFace.RequireWeight` throws `ArgumentOutOfRangeException` from
every public member that takes a weight, before anything is searched.

#### Error Handling

Nothing here fails because of the machine: a missing directory, an unreadable one, a damaged font, and an empty machine
are handled by the scanner and give a shorter or empty `Faces`, and the lazy build cannot throw (so no failure is
cached). `FindBestMatch` never throws for a null hint (the parameter is `string?`); `FindInFamily` rejects a null list
or family with `ArgumentNullException`; the weight overloads reject a weight outside 1 to 1000 with
`ArgumentOutOfRangeException`.

#### Dependencies

`FontDirectoryScanner` and `FontScanLimits` (the scan), `FontFace` (the faces and their properties). The .NET base class
library (`RuntimeInformation`, `Environment`, `Lazy<T>`).

#### Callers

Applications, which opt into system fonts through it.

#### Origin and Intentional Differences

The unit is a port of the system font catalog of the CanvasNet font code. The roots, the bounds, the generic family
lists, the two-tier matching, the tie rule, and the lazy once-per-process build are unchanged. The differences are:

- `Fonts` is named `Faces` and returns `FontFace` objects instead of `SystemFontInfo`; `FindBestMatch` and
  `FindInFamily` return a `FontFace`.
- New: the `embeddableOnly` parameter of `FindBestMatch` and `FindInFamily` (default `false`, so the source behavior is
  the default): a face that forbids embedding behaves as not installed, in both tiers.
- Removed: the loading of the bundled Liberation fallback fonts (`LoadBundledFallback`), the cache of bundled fonts, and
  `Load` of a described face into a renderer's font object. The core library has no font data and no renderer; a face is
  read through `FontFace`, and the choice of a bundled fallback belongs to the caller (it passes the faces of the font
  packages itself).
- The shared lock for the bundled-font cache (`System.Threading.Lock`, which does not exist on .NET Standard 2.0) is
  gone with the cache; the lazy build keeps `Lazy<T>` with `ExecutionAndPublication`.
- The weight overloads of `FindBestMatch` and `FindInFamily`, and the CSS Fonts Level 4 matching behind all four
  (version 0.2.0 of this library), are new; they replace the "fewest differing flags" score of the source, with the two
  corners that *The matching of the flag overloads* describes.
- The class documentation states the opt-in explicitly, and the ApiMark page carries an example of opting in.
