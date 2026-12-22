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
| `FontScanLimits.MaxFileBytes` | `long` | Size of one file (default 256 MiB); larger is skipped |
| `PathOrder` | `Comparer<string>` | Ordinal ignoring case, then case-sensitive ordinal |
| `PathIdentity` | `StringComparer` | `FontPathIdentity.Comparer`: ignores case on Windows and macOS, else ordinal |
| `ScanBudget` | private class | The counters of one scan and the two "stopped" flags |

Invariants: `FontScanLimits` is immutable and every bound is at least one (the `init` accessors reject less, with
`ArgumentOutOfRangeException`). `ScanBudget` lives for one scan and is never shared. The result list is a read-only
list of faces in traversal order.

The four count bounds stop the scan; the size bound does not. `MaxFileBytes` is a property of one file, not a budget
that is used up: a file above it is skipped, does not count against `MaxFontFiles`, and the scan goes on with the next
file (there is nothing to stop, because skipping one file saves all of the work that the file would have caused). Its
default is 256 MiB because the largest real collections (CJK fonts) are in the tens to low hundreds of megabytes and an
ordinary font is under a few megabytes, so the default rejects only what no font is while bounding what a scan of an
untrusted tree can be made to read; the bound is applied to the length of a whole collection file.

#### Key Methods

##### Scan(IEnumerable\<string\> directories, FontScanLimits? limits, bool trustLinkedFiles, CancellationToken token)

1. Rejects a null list with `ArgumentNullException`; creates the budget from the limits (the defaults for null).
2. For each root, in the order given: checks the token, then collects the root's font files (below), then reads every
   face of each collected file, in order, into the result.
3. A bound that is reached ends the scan after the current root: what was found stays and the remaining roots are not
   even enumerated.

**Collecting the files of a root.** A root that is empty, missing, a link (unless links are trusted), or cannot be
examined contributes nothing. Otherwise a stack of pending directories starts with the root's absolute path
(`Path.GetFullPath`, which removes trailing separators and `.` and `..` segments); each directory popped is checked to
be still not a link (a root only when links are not trusted; the check of the enumeration is repeated, see *Security
acceptance criteria*), counted against `MaxDirectories`, and listed.

**Listing a directory.** The entries are enumerated once. Each is counted against `MaxEntries`: when the entries exceed
what is left of the budget the directory is not used at all and the collection stops, so that what is kept is always
made of complete directories whatever order the file system lists in; the entries of a listing that fails half way are
charged. A directory entry that is not a link goes to the subdirectories; a link is never followed. A file with a font
extension (and not a link, unless links are trusted, and not longer than `MaxFileBytes`) goes to the fonts. The fonts
are sorted by `PathOrder`, each new one (one already accepted through an earlier root is skipped without being counted)
is counted against `MaxFontFiles`, and the subdirectories are pushed in reverse order, so that the first in path order
is visited first: a directory's own files precede those of its subdirectories.

**Reading a file.** Before the open, the link check is repeated for a file when links are not trusted. One
`FileFontSource` per file (carrying `MaxFileBytes` as the largest array that `ReadAllBytes` of its faces may allocate);
one stream opened from it and closed at the end; the length of that stream (the length of the file that is really read,
whatever the listing saw) must be within `MaxFileBytes`. The face count comes from `SfntHeaderReader.GetFaceCount`, and
for each face index `MaxFaces` is checked, then the face's header is read with `SfntHeaderReader.ReadFace`; a face that
does not parse is skipped and the others are still read. A readable face becomes a `FontFace` through the internal
`FontFace.Create` with the file name and the absolute path. The face that reaches `MaxFaces` is still read, and nothing
after it.

**Reporting the same file once.** The files accepted so far are kept in a set whose comparer is `PathIdentity`, which is
`FontPathIdentity.Comparer` (the rule is defined once, in `FontDataSource.cs`, and the equality of `FontFace` uses it
too): ordinal
ignoring case on Windows and macOS, whose file systems are case-insensitive by default, and case-sensitive ordinal
elsewhere (the platform is detected with `RuntimeInformation.IsOSPlatform`, which exists on .NET Standard 2.0). The
paths in the set are absolute and normalized, so an alternate spelling of a root (a trailing separator, a `.` or `..`
segment, a doubled separator, another case on Windows and macOS) names the same files; the path that is reported is the
one through which the traversal first reached the file. The decision is made from the platform and not from the
directory, because there is no portable way to ask a directory whether it is case-sensitive: a case-sensitive volume on
Windows or macOS merges two files that differ only in case (the later is not reported), and a case-insensitive volume on
Linux reports the case variants of one file twice. The library has no portable file identity (a Windows file index or a
Unix device and inode would need platform calls that .NET Standard 2.0 does not offer), so a file that is reached by two
different paths that are not spellings of each other is **not** recognized as one: a hard link, a bind mount, a trusted
link (a root or a file), and a Windows short (8.3) name each make the file appear once for every path, consuming the
bounds once for every path. This is accepted: it makes a scan report a duplicate, never miss a font, and every bound
still holds.

#### Security acceptance criteria

The scan walks a file system that it does not control, so what it guarantees, and what it does not, is stated here.

- **Guaranteed (and tested)**: a link that exists when the scan examines it is not followed (a subdirectory that is a
  link is never entered; a root or a font file that is a link is skipped unless `trustLinkedFiles` is true); a font file
  above `MaxFileBytes` is not opened for reading (it is skipped on the listing, and, because the listing does not see
  through a link and a file can grow, the length of the opened stream is checked again); `ReadAllBytes` of a face never
  allocates for a file above the bound of the scan, or above the size of a .NET array, whatever the file holds at the
  time; every count bound holds; every font is read as untrusted input by readers that report malformed data and never
  size a read from a value in the file.
- **Narrowed, not closed**: the link status of an entry is read when its directory is listed and read again right
  before the directory is listed (a subdirectory) or the file is opened (a font file, when links are not trusted). .NET
  has no portable way to open a path without following links, or to inspect the object that was opened (a file identity
  or an open-by-handle check would need platform calls that .NET Standard 2.0 does not have), so the check and the open
  cannot be made atomic. A process that can write to the scanned directory can replace a checked regular file or
  directory by a link in the instant between the check and the use, and the scan then follows the link. A replacement
  race is not covered by a test because it cannot be made deterministic, and a test that "usually" wins the race would
  be evidence of nothing.
- **Not guaranteed**: that the scan stays inside its roots against a local attacker with write access to the scanned
  directories; that a face found by the scan is the object that was listed when it is used later (a face keeps the path
  and opens the file by that path on every use, so a file that is replaced after the scan is read as it is then); that
  only the final component of a path is a link (the directories above a root are not checked, and only the last
  component of a root, a directory, or a file is).
- **Residual risk and mitigations**: the scan is not a security boundary. Scan directories that untrusted users cannot
  write to (the system font directories are normally writable only by administrators), or treat every face as untrusted
  input, as the font readers do; an application that must be safe against a hostile writer of a font directory should
  read the files itself from a directory that it owns.
- **Accepted residual risks (decision of the owner).** Two weaknesses are accepted, with the reasons recorded here so
  that a later review does not have to rediscover them:
  1. *The link race (check, then use).* A writer of a scanned directory can swap a checked file or directory for a link
     before the scan uses it. This is accepted because discovery is **opt-in** (the system fonts and the additional
     directories are consulted only when the caller asks for them), **read-only** (a scan only lists names, reads
     headers, and later reads font bytes; it never writes, deletes, executes, or loads anything as code, and it never
     follows font data to code), **size-capped** (`MaxFileBytes`, and the count bounds, hold whatever file is reached),
     and **fuzz-hardened** (every file is parsed as untrusted data by readers that the fuzz harness exercises). At worst
     a won race makes the scan read another font file that the process can read, and the result is a face that is then
     parsed as untrusted input like any other. Closing the race needs platform calls that .NET Standard 2.0 does not
     offer, which is a poor trade for this risk.
  2. *Hard links and bind mounts.* One file that is reachable by two paths that are not spellings of each other is
     reported once for each path (there is no portable file identity). This is accepted because the duplicate is
     harmless: the same font is offered twice, the first of two equal faces still wins, and the scan bounds
     (`FontScanLimits`) count every path, so the scan stays bounded however many links there are.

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
