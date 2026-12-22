# Fonts Noto Symbols System Design

This document provides the system-level design for Fonts Noto Symbols, the Noto Symbols font package of the DEMA
Consulting font packages (NuGet package `DemaConsulting.Fonts.NotoSymbols`).

![Fonts Noto Symbols Structure](FontsNotoSymbolsView.svg)

## Architecture

The package embeds the Noto Sans Symbols and Noto Sans Symbols 2 Regular fonts as manifest resources of its own
assembly, together with the license text and a provenance document, and exposes them through the core library's types.
The system consists of one unit and one runtime OTS item:

- **NotoSymbolsFonts Unit**: the static entry point with a property for each face and the `Collection` that holds both
  with the license text and the provenance
- **Noto Sans Symbols (runtime OTS item)**: the two font files, the license text, and the provenance document that the
  package embeds and ships; see *Noto Sans Symbols OTS Integration Design*

There are no subsystems. The system depends on the Fonts system (`FontFace` and `FontCollection`) as a package
dependency of the same version.

## External Interfaces

The system exposes the following public API, in the namespace `DemaConsulting.Fonts.NotoSymbols`:

- **NotoSymbolsFonts.Symbols, Symbols2**: The two faces as `FontFace` properties
- **NotoSymbolsFonts.SymbolsFamily, Symbols2Family**: The family names ("Noto Sans Symbols", "Noto Sans Symbols 2") as
  constants for `Find`
- **NotoSymbolsFonts.Collection**: A `FontCollection` of both faces, with `Find`, `LicenseText`, and `Provenance`

The package also contains the plain files `licenses/thirdparty/PROVENANCE.md` and `licenses/thirdparty/OFL.txt`.

| Interface | Direction | Format | Constraints |
| --- | --- | --- | --- |
| `NotoSymbolsFonts.<Face>` | Outbound | `FontFace` | Static; never null |
| `NotoSymbolsFonts.Collection` | Outbound | `FontCollection` | Static; never null; 2 faces |
| `NotoSymbolsFonts.<Family>` constants | Outbound | `string` | Compile-time constants |
| Embedded resources | Internal | TrueType files, UTF-8 text | Names `DemaConsulting.Fonts.NotoSymbols.*` |
| `licenses/` files in the package | Outbound | Text files | License and provenance |

## Dependencies

The system depends on the Fonts system (`FontFace` and `FontCollection`, package `DemaConsulting.Fonts` of the same
version; see *System Design*) and on one runtime OTS item, the Noto Sans Symbols fonts (see *Noto Sans Symbols OTS
Integration Design* in `docs/design/ots/noto-sans-symbols.md`, summarized in *OTS Integration Design*). It has no Shared
Packages and no other runtime dependencies. Its package references (analyzers, SourceLink, SbomMark, and ApiMark) are
private build-time assets that do not flow to consumers. The OTS tools that build, test, and document the package never
ship.

## Risk Control Measures

N/A - the package is passive data with no safety-critical functionality requiring risk control measures
(IEC 62304 §5.3.3).

## Data Flow

**Initialization path (once per process, by the runtime's type initializer, which is thread-safe):**

1. **Input**: The first access to any static member of `NotoSymbolsFonts`
2. **Processing**: Two `FontFace` instances are created for the embedded resources (metadata only), then the
   `FontCollection` is created from them with the license and provenance resource names
3. **Output**: The immutable faces and collection, shared by all callers

**Data path:**

1. **Input**: A request on a face (`Open`, `ReadAllBytes`, `Length`, `Sha256`) or on the collection (`LicenseText`,
   `Provenance`)
2. **Processing**: The core library reads the embedded resource of this assembly (see *FontFace Design*)
3. **Output**: The unmodified font bytes, the checksum that equals the provenance document, or the text

## Design Constraints

- **Unmodified fonts**: the embedded files are byte-identical to the upstream releases; their SHA-256 checksums are in
  the provenance document and are verified by tests
- **Complementary coverage**: only Noto Sans Symbols 2 has the check marks, the warning sign, and the ballot boxes that
  the package promises; Noto Sans Symbols has none of them. The coverage promise is therefore made, and tested, for the
  collection as a whole and a consumer looks a character up across the faces
- **License compliance**: the SIL Open Font License 1.1 requires the license text to accompany redistributed fonts; the
  collection returns it and the package ships it under `licenses/`. SPDX identifier `OFL-1.1-no-RFN`; the fonts state
  no
  Reserved Font Name
- **Single embedding**: the package targets `netstandard2.0` only, so that the 1.4 MB of fonts are embedded once and not
  once per target framework; it runs on every runtime that supports .NET Standard 2.0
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
- **SBOM**: `sbom-decoration.yaml` records the fonts as data components with their license in the embedded SBOM
- **Requirements Traceability**: All features linked to passing tests
- **Review Management**: Systematic file review using ReviewMark patterns
