## FontDiscovery

![FontDiscovery Structure](FontDiscoveryView.svg)

The FontDiscovery subsystem finds fonts that are not part of a font package: the font files in directory trees that the
caller names, and, only when the caller asks for them, the fonts that are installed on the operating system. It is a
software subsystem of the Fonts system (the core library), and its types are public.

### Overview

An application that uses the bundled fonts gets the same result on every machine. Sometimes it needs more: a brand font
folder, a theme, the fonts that the user keeps in a folder, or the fonts of the machine itself. This subsystem finds
those fonts and describes every one of them as a `FontFace`, the type that the font packages use, so that the consumer
treats every font alike (choose it, ask it for a character, read its bytes).

It contains these units:

- **FontDirectoryScanner Unit** (with `FontScanLimits`): scans directory trees for font files, in a deterministic order,
  within bounds, tolerant of every failure and safe against links, and describes every well-formed face by reading only
  the headers
- **SystemFontCatalog Unit**: the **opt-in** discovery of the system fonts (the scan of the well-known font directories
  of the platform, once per process, when a member is first used) and the matching of a family name and style against
  discovered faces, optionally only among faces that may be embedded

**System fonts are opt-in by design.** Nothing in the library reads the fonts of the machine on its own: a document that
is meant to look the same everywhere is not affected by what is installed, and a program that never touches
`SystemFontCatalog` never pays for the scan. The caller opts in by reading `SystemFontCatalog.Faces` or calling
`SystemFontCatalog.FindBestMatch`; a caller that embeds fonts also passes `embeddableOnly: true`.

The subsystem is separate from `FontFace` because discovery is a different responsibility from describing one face: it
deals with the file system (untrusted trees, links, permissions, size), with bounds and ordering, and with policy
(opt-in, embedding). `FontFace` stays a small description of one face.

### Interfaces

The subsystem exposes public types in the namespace `DemaConsulting.Fonts` (the folder `FontDiscovery/` is not a
namespace). It consumes the `FontFace` unit and the SfntReading subsystem, and the file system.

| Interface | Direction | Constraints |
| --- | --- | --- |
| `FontDirectoryScanner.Scan(...)` | In and out | Roots in order; returns faces |
| `FontScanLimits` | In | Four count bounds and the size of one file, each at least one |
| `SystemFontCatalog.Faces` | Out | Scans on first use; once per process |
| `SystemFontCatalog.FindBestMatch(...)` | In and out | A family hint, style and design flags |
| `SystemFontCatalog.FindInFamily(...)` | In and out | Exact family, closest style |

The signatures are listed in *System Design*.

The only exception that a scan or a catalog member throws for a well-formed call is `OperationCanceledException` from
`Scan`; a null argument is `ArgumentNullException`. Everything that can go wrong in the file system or in a font is
skipped (see *Error Handling* of each unit).

### Design

`SystemFontCatalog` is a thin policy layer over `FontDirectoryScanner`: it chooses the roots of the platform, passes the
bounds that suit a real installation, and trusts links (a system font directory commonly uses them), then keeps the
result for the life of the process. The scanner holds all the traversal logic, which is the same for the roots of the
caller and the roots of the platform.

**Determinism is a design property.** The scanner visits roots in the order given and, in a root, a directory's own
font files before its subdirectories, each in path order, whatever order the file system lists the entries in, and the
bounds are applied in that order and counted in a way that does not depend on the listing order (the entries of a
directory count as a whole). The same tree therefore yields the same faces in the same order, on every platform, and the
same part of an oversized tree is read. This is what makes "the first of two equally good faces wins" a rule that
callers can rely on.

**Robustness is a design property too.** A scan must not fail, hang, or exhaust memory on a hostile tree. A subdirectory
that is a link is never followed (the reparse-point attribute is used, because it also covers kinds of links that other
properties do not report); a root and a font file that are links are skipped unless the caller trusts them; the bounds
stop the scan deterministically; the size of one font file is bounded (a larger file is skipped, and `ReadAllBytes` of a
face never allocates for more than the bound); a count that a font declares never decides an allocation (the stream
reader checks it against the file); and every failure of a file or of a font skips that file, directory, or face only.
The checks cannot make the scan safe against a hostile writer of the scanned directory (links can be swapped in after a
check; see *Security acceptance criteria* of the FontDirectoryScanner design): the scan is not a security boundary.
Two weaknesses are **accepted residual risks**, with this rationale: discovery is opt-in, read-only (it never writes,
executes, or follows font data to code), size-capped (`MaxFileBytes` and the count bounds), and fuzz-hardened, so a link
race can at worst make a scan read another font file that the process can read, and a hard link or a bind mount that
reaches one file by two paths only offers the same font twice, within the same scan bounds.

**Faces are cheap and honest.** The scan reads only the headers, through one stream per file that is closed afterwards,
and each face keeps just the path; `Open` and `ReadAllBytes` read the file again on every call, while `Covers` (the
character map), `Length`, and `Sha256` are read on the first successful use and then cached (a use that fails is not
cached), and fail with the file system's exception when the file is gone. The
embedding permission is reported but not applied by the scan: whether a font may be used is the caller's decision, made
with `FontFace.IsEmbeddable` or the `embeddableOnly` option of the matching.

**Threading:** the scanner keeps all state in local variables and is safe to call from any number of threads; the
catalog builds its list once under `Lazy<T>` with `ExecutionAndPublication`, so concurrent first calls scan once and
every caller sees the same published, immutable list.
