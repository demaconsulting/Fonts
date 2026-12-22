### FontDirectoryScanner

![FontDiscovery Structure](FontDiscoveryView.svg)

The `FontDirectoryScanner` static class (with the `FontScanLimits` record) scans directory trees for font files and
describes every well-formed face that they hold as a `FontFace`. It is a software unit of the FontDiscovery subsystem
and is public.

#### Purpose

`FontDirectoryScanner` turns "these folders" into "these faces": for each root the caller names, in a deterministic
order, it finds the `.ttf`, `.otf`, `.ttc`, and `.otc` files (in any case) and reads the headers of every face. Its
single responsibility is the traversal and the policy around it (order, bounds, links, tolerance); the reading of a font
is the SfntReading subsystem's, and the description of a face is `FontFace`'s. It is a unit of its own, and not part of
`FontFace`, because a scan is the one place where the library walks an untrusted file system, with failure modes (links,
huge trees, vanishing files) that a single face never has.

#### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `FontScanLimits.MaxDirectories` | `int` | Directories listed in one scan (default 10,000) |
| `FontScanLimits.MaxEntries` | `int` | Directory entries examined in one scan (default 200,000) |
| `FontScanLimits.MaxFontFiles` | `int` | Font files accepted in one scan (default 5,000) |
| `FontScanLimits.MaxFaces` | `int` | Faces examined in one scan (default 20,000) |
| `PathOrder` | `Comparer<string>` | Ordinal ignoring case, then case-sensitive ordinal |
| `ScanBudget` | private class | The counters of one scan and the two "stopped" flags |

Invariants: `FontScanLimits` is immutable and every bound is at least one (the `init` accessors reject less, with
`ArgumentOutOfRangeException`). `ScanBudget` lives for one scan and is never shared. The result list is a read-only
list of faces in traversal order.

#### Key Methods

##### Scan(IEnumerable\<string\> directories, FontScanLimits? limits, bool trustLinkedFiles, CancellationToken token)

1. Rejects a null list with `ArgumentNullException`; creates the budget from the limits (the defaults for null).
2. For each root, in the order given: checks the token, then collects the root's font files (below), then reads every
   face of each collected file, in order, into the result.
3. A bound that is reached ends the scan after the current root: what was found stays and the remaining roots are not
   even enumerated.

**Collecting the files of a root.** A root that is empty, missing, a link (unless links are trusted), or cannot be
examined contributes nothing. Otherwise a stack of pending directories starts with the root's absolute path; each
directory popped is counted against `MaxDirectories` and listed.

**Listing a directory.** The entries are enumerated once. Each is counted against `MaxEntries`: when the entries exceed
what is left of the budget the directory is not used at all and the collection stops, so that what is kept is always
made of complete directories whatever order the file system lists in; the entries of a listing that fails half way are
charged. A directory entry that is not a link goes to the subdirectories; a link is never followed. A file with a font
extension (and not a link, unless links are trusted) goes to the fonts. The fonts are sorted by `PathOrder`, each new
one (one already accepted through an earlier root is skipped without being counted) is counted against `MaxFontFiles`,
and the subdirectories are pushed in reverse order, so that the first in path order is visited first: a directory's own
files precede those of its subdirectories.

**Reading a file.** One `FileFontSource` per file; one stream opened from it and closed at the end. The face count comes
from `SfntHeaderReader.GetFaceCount`, and for each face index `MaxFaces` is checked, then the face's header is read with
`SfntHeaderReader.ReadFace`; a face that does not parse is skipped and the others are still read. A readable face
becomes a `FontFace` through the internal `FontFace.Create` with the file name and the absolute path. The face that
reaches `MaxFaces` is still read, and nothing after it.

#### Error Handling

A scan never fails for a reason in the file system or in a font: a missing, empty, null, or malformed root, a directory
that cannot be listed, a file that cannot be opened (or vanished or is locked meanwhile), a font whose headers are
malformed, and a collection member whose own tables are malformed are all skipped. The exceptions that count as such a
failure are those of the file system (`IOException`, `UnauthorizedAccessException`, `ArgumentException`,
`NotSupportedException`, `SecurityException`) and, for a font, `InvalidDataException` and `OverflowException`. Reaching
a bound is not an error. The two exceptions that a scan does throw are `ArgumentNullException` for a null list and
`OperationCanceledException` when the token is canceled; the token is checked per root, per directory, per entry, per
file, and per face.

Any other exception type from a reader would be a defect in the reader and is not caught.

#### Dependencies

`FontFace` (the faces, through its internal factory), `SfntHeaderReader` (the face count and the header of a face),
`FileFontSource` (the stream of a file). The .NET base class library (`System.IO`, `System.Threading`).

#### Callers

`SystemFontCatalog` (for the system roots), and applications (for their own folders).

#### Origin and Intentional Differences

The unit is a port of the directory scanner and the scan limits of the CanvasNet font code. The traversal order, the
bound counting, the link handling, the failure tolerance, and the extension rules are unchanged, and the ported tests
pass with the same expectations. The differences are:

- The result is `IReadOnlyList<FontFace>`; the source returned a record struct with the identity, name, style, and path
  of a face (`SystemFontInfo`). A face carries the same information as properties and can also be asked for coverage and
  data; its `License` is `NOASSERTION`.
- The family of a face whose name table has no usable family is the file name without its extension; the source did the
  same for a missing name, and `FontFace` also does it for a family that is only white space.
- The stream of a file is opened through the font data source (`FileFontSource`), with the same sharing and access
  options as before (read sharing for readers, writers, and delete; random access).
- Whether a link is detected uses the reparse-point attribute on every target framework (it was already the way in the
  source, and it exists on .NET Standard 2.0).
- The faces of one file are not capped at the 1,024 faces of `FontFace.ReadFaces`; the scan's own `MaxFaces` bound
  limits them, as in the source.
- The result list is read only, and a face is created for every readable face; the source's `OverflowException` guard
  against a damaged font is kept in the scanner only.
