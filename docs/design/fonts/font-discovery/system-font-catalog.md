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

##### FindBestMatch(string? familyNameHint, bool bold, bool italic, bool serif, bool fixedPitch, bool embeddableOnly)

1. Tier one: `FindInFamily` over `Faces` with the hint (a null hint finds nothing).
2. Tier two, only when tier one found nothing: the first present family of the generic list for the design (fixed pitch
   wins over serif; otherwise serif or sans-serif), each searched with `FindInFamily`.
3. No face when neither tier finds one, including an empty `Faces`.

The matching is implemented by an internal method that takes the candidate list as an argument, so that it is tested
over synthetic candidates and does not depend on what is installed.

##### FindInFamily(IReadOnlyList\<FontFace\> faces, string family, bool bold, bool italic, bool embeddableOnly)

Returns the face whose `Family` equals the name ignoring case, with the fewest differing flags (one point for a
different bold flag, one for a different italic flag); the first of equal faces in the list wins. A face that forbids
embedding (`IsEmbeddable` false) is skipped when `embeddableOnly` is true. No other family is ever substituted. Null
arguments throw `ArgumentNullException`.

#### Error Handling

Nothing here fails because of the machine: a missing directory, an unreadable one, a damaged font, and an empty machine
are handled by the scanner and give a shorter or empty `Faces`, and the lazy build cannot throw (so no failure is
cached). `FindBestMatch` never throws for a null hint (the parameter is `string?`); `FindInFamily` rejects a null list
or family with `ArgumentNullException`.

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
- The class documentation states the opt-in explicitly, and the ApiMark page carries an example of opting in.
