# Fonts Noto Sans System Design

This document provides the system-level design for Fonts Noto Sans, the Noto Sans font package of the DEMA Consulting
font packages (NuGet package `DemaConsulting.Fonts.NotoSans`).

![Fonts Noto Sans Structure](FontsNotoSansView.svg)

## Architecture

The package embeds the four Noto Sans fonts (Regular, Bold, Italic, and Bold Italic) as manifest resources of its own
assembly, together with the license text and a provenance document, and exposes them through the core library's types.
The system consists of one unit and one runtime OTS item:

- **NotoSansFonts Unit**: the static entry point with a property for each face and the `Collection` that holds them
  with the license text and the provenance
- **Noto Sans (runtime OTS item)**: the font files, the license text, and the provenance document that the package
  embeds and ships; see *Noto Sans OTS Integration Design*

There are no subsystems. The system depends on the Fonts system (`FontFace` and `FontCollection`) as a package
dependency of the same version.

## External Interfaces

The system exposes the following public API, in the namespace `DemaConsulting.Fonts.NotoSans`:

- **NotoSansFonts.Regular, Bold, Italic, BoldItalic**: The faces as `FontFace` properties (weights 400, 700, 400, and
  700; the last two are italic)
- **NotoSansFonts.Family**: The family name ("Noto Sans") as a constant for `Find`
- **NotoSansFonts.Collection**: A `FontCollection` of the four faces, with `Find` (by weight and style, or by the bold
  and italic flags), `LicenseText`, and `Provenance`

The package also contains the plain files `licenses/thirdparty/PROVENANCE.md` and `licenses/thirdparty/OFL.txt`.

| Interface | Direction | Format | Constraints |
| --- | --- | --- | --- |
| `NotoSansFonts.Regular`, `Bold`, `Italic`, `BoldItalic` | Outbound | `FontFace` | Static; never null |
| `NotoSansFonts.Collection` | Outbound | `FontCollection` | Static; never null; 4 faces |
| `NotoSansFonts.Family` | Outbound | `string` | Compile-time constant |
| Embedded resources | Internal | TrueType files, UTF-8 text | Names `DemaConsulting.Fonts.NotoSans.*` |
| `licenses/` files in the package | Outbound | Text files | License and provenance |

## Dependencies

The system depends on the Fonts system (`FontFace` and `FontCollection`, package `DemaConsulting.Fonts` of the same
version; see *System Design*) and on one runtime OTS item, the Noto Sans fonts (see *Noto Sans OTS Integration Design*
in `docs/design/ots/noto-sans.md`, summarized in *OTS Integration Design*). It has no Shared Packages and no other
runtime dependencies. Its package references (analyzers, SourceLink, SbomMark, and ApiMark) are private build-time
assets that do not flow to consumers. The OTS tools that build, test, and document the package never ship.

## Risk Control Measures

N/A - the package is passive data with no safety-critical functionality requiring risk control measures
(IEC 62304 §5.3.3).

## Data Flow

**Initialization path (once per process, by the runtime's type initializer, which is thread-safe):**

1. **Input**: The first access to any static member of `NotoSansFonts`
2. **Processing**: Four `FontFace` instances are created for the embedded resources (metadata only), then the
   `FontCollection` is created from them with the license and provenance resource names
3. **Output**: The immutable faces and collection, shared by all callers

**Data path:**

1. **Input**: A request on a face (`Open`, `ReadAllBytes`, `Length`, `Sha256`) or on the collection (`LicenseText`,
   `Provenance`)
2. **Processing**: The core library reads the embedded resource of this assembly (see *FontFace Design*)
3. **Output**: The font bytes, the checksum that equals the provenance document, or the text

## Design Constraints

- **Unmodified upstream files**: the four embedded files are the static `full/ttf` files of the upstream release
  `NotoSans-v2.015`, byte for byte. The provenance document records the release, the checksum of the release archive,
  the path of every file in the archive, and the SHA-256 checksum of every file, so that everyone can reproduce the
  files by downloading the archive; the checksums are the contract and are verified by tests. The `full` build is the
  one that keeps all 3,094 characters of the Noto Sans Regular that earlier versions of the package shipped (the other
  two builds of the release lack Devanagari). Earlier versions of this package shipped a Regular instance that was cut
  from the variable font; it was replaced by the upstream file, so that all four faces come from the same build
- **License compliance**: the SIL Open Font License 1.1 requires the license text to accompany redistributed fonts; the
  collection returns it and the package ships it under `licenses/`. SPDX identifier `OFL-1.1-no-RFN`; the fonts state
  no Reserved Font Name
- **Single embedding**: the package targets `netstandard2.0` only, so that the 3.4 MB of fonts (3,362,356 bytes; the
  compressed package is about 1.7 MB) are embedded once and not once per target framework (three target frameworks
  would embed 10.1 MB); it runs on every runtime that supports .NET Standard 2.0
- **No loose fonts**: the fonts exist only inside the assembly; the package contains no `.ttf` file
- **Compliance**: All functionality must be traceable to requirements
- **Quality**: Zero warnings, full test coverage, complete documentation

### Platform Support

| Target Framework | Runtime / Environment |
| --- | --- |
| `netstandard2.0` | .NET Standard 2.0 (implemented by .NET FX 4.8.1+ and by .NET 10 and 11) |

The package is supported on Windows, Linux, and macOS: it reads only its own embedded resources and uses no
platform-specific API.

### Integration Patterns

- **NuGet Packaging**: Released with the other packages of the repository under one shared version; depends on
  `DemaConsulting.Fonts` of the same version
- **SBOM**: `sbom-decoration.yaml` records the font as a data component with its license in the embedded SBOM
- **Requirements Traceability**: All features linked to passing tests
- **Review Management**: Systematic file review using ReviewMark patterns
