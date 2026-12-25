# Fonts Montserrat System Design

This document provides the system-level design for Fonts Montserrat, the Montserrat font package of the DEMA Consulting
font packages (NuGet package `DemaConsulting.Fonts.Montserrat`).

![Fonts Montserrat Structure](FontsMontserratView.svg)

## Architecture

The package embeds the six Montserrat fonts (Light, Regular, Bold, ExtraBold, Italic, and Bold Italic) as manifest
resources of its own assembly, together with the license text and a provenance document, and exposes them through the
core library's types. The system consists of one unit and one runtime OTS item:

- **MontserratFonts Unit**: the static entry point with a property for each face and the `Collection` that holds them
  with the license text and the provenance
- **Montserrat (runtime OTS item)**: the font files, the license text, and the provenance document that the package
  embeds and ships; see *Montserrat OTS Integration Design*

There are no subsystems. The system depends on the Fonts system (`FontFace` and `FontCollection`) as a package
dependency of the same version. It is the first package whose faces differ in weight beyond Regular and Bold: Light
(300) and Regular (400) both have the bold flag off, and Bold (700) and ExtraBold (800) both have it on, so the faces
are created with the weight constructor of `FontFace` and are selected by weight (see *FontFace Design* and
*SystemFontCatalog Design*).

## External Interfaces

The system exposes the following public API, in the namespace `DemaConsulting.Fonts.Montserrat`:

- **MontserratFonts.Light, Regular, Bold, ExtraBold, Italic, BoldItalic**: The faces as `FontFace` properties (weights
  300, 400, 700, 800, 400, and 700; the last two are italic)
- **MontserratFonts.Family**: The family name ("Montserrat") as a constant for `Find`
- **MontserratFonts.Collection**: A `FontCollection` of the six faces, with `Find` (by weight and style, or by the bold
  and italic flags, which give Bold and Regular), `LicenseText`, and `Provenance`

The package also contains the plain files `licenses/thirdparty/PROVENANCE.md` and `licenses/thirdparty/OFL.txt`.

| Interface | Direction | Format | Constraints |
| --- | --- | --- | --- |
| `MontserratFonts.Light` to `BoldItalic` (six properties) | Outbound | `FontFace` | Static; never null |
| `MontserratFonts.Collection` | Outbound | `FontCollection` | Static; never null; 6 faces |
| `MontserratFonts.Family` | Outbound | `string` | Compile-time constant |
| Embedded resources | Internal | TrueType files, UTF-8 text | Names `DemaConsulting.Fonts.Montserrat.*` |
| `licenses/` files in the package | Outbound | Text files | License and provenance |

## Dependencies

The system depends on the Fonts system (`FontFace` and `FontCollection`, package `DemaConsulting.Fonts` of the same
version; see *System Design*) and on one runtime OTS item, the Montserrat fonts (see *Montserrat OTS Integration
Design* in `docs/design/ots/montserrat.md`, summarized in *OTS Integration Design*). It has no Shared Packages and no
other runtime dependencies. Its package references (analyzers, SourceLink, SbomMark, and ApiMark) are private
build-time assets that do not flow to consumers. The OTS tools that build, test, and document the package never ship.

## Risk Control Measures

N/A - the package is passive data with no safety-critical functionality requiring risk control measures
(IEC 62304 §5.3.3).

## Data Flow

**Initialization path (once per process, by the runtime's type initializer, which is thread-safe):**

1. **Input**: The first access to any static member of `MontserratFonts`
2. **Processing**: Six `FontFace` instances are created for the embedded resources (metadata only), then the
   `FontCollection` is created from them with the license and provenance resource names
3. **Output**: The immutable faces and collection, shared by all callers

**Data path:**

1. **Input**: A request on a face (`Open`, `ReadAllBytes`, `Length`, `Sha256`) or on the collection (`LicenseText`,
   `Provenance`)
2. **Processing**: The core library reads the embedded resource of this assembly (see *FontFace Design*)
3. **Output**: The font bytes, the checksum that equals the provenance document, or the text

## Design Constraints

- **Unmodified upstream files**: the six embedded files are the static files of the folder `fonts/ttf` of the upstream
  tag `v7.222`, byte for byte. The provenance document records the project, the tag, the commit, the source and the git
  blob id of every file, and the SHA-256 checksum of every file, so that everyone can compare the files with the
  upstream repository; the checksums are the contract and are verified by tests. Only six of the 36 static files of the
  tag are shipped; the other faces can be added later with the same weight constructor
- **Weight-based selection**: Bold and ExtraBold are both bold and Light and Regular are both not bold, so the faces
  have the weights 300, 400, 700, 800, 400, and 700 and the bold flag follows from the weight (600 or more). Consumers
  select the faces with `Find(family, weight, italic)` or, for any other weight, the nearest-weight selection of the
  core library
- **License compliance**: the SIL Open Font License 1.1 requires the license text to accompany redistributed fonts; the
  collection returns it and the package ships it under `licenses/`. SPDX identifier `OFL-1.1-no-RFN`; the license text
  states no Reserved Font Name
- **Single embedding**: the package targets `netstandard2.0` only, so that the 1.7 MB of fonts (1,697,752 bytes; the
  compressed package is about 0.8 MB) are embedded once and not once per target framework (three target frameworks
  would embed 5.1 MB); it runs on every runtime that supports .NET Standard 2.0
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
