# Fonts Liberation System Design

This document provides the system-level design for Fonts Liberation, the Liberation font package of the DEMA Consulting
font packages (NuGet package `DemaConsulting.Fonts.Liberation`).

![Fonts Liberation Structure](FontsLiberationView.svg)

## Architecture

The package embeds the twelve Liberation fonts (Liberation Sans, Liberation Serif, and Liberation Mono, each in Regular,
Bold, Italic, and Bold Italic) as manifest resources of its own assembly, together with the license text and a
provenance document, and exposes them through the core library's types. The system consists of one unit and one runtime
OTS item:

- **LiberationFonts Unit**: the static entry point with a property for each face and the `Collection` that holds all
  twelve with the license text and the provenance
- **Liberation Fonts (runtime OTS item)**: the font files, the license text, the author list, and the provenance
  document that the package embeds and ships; see *Liberation Fonts OTS Integration Design*

There are no subsystems. The system depends on the Fonts system (`FontFace` and `FontCollection`) as a package
dependency of the same version.

## External Interfaces

The system exposes the following public API, in the namespace `DemaConsulting.Fonts.Liberation`:

- **LiberationFonts.SansRegular, SansBold, SansItalic, SansBoldItalic, SerifRegular, SerifBold, SerifItalic,
  SerifBoldItalic, MonoRegular, MonoBold, MonoItalic, MonoBoldItalic**: The twelve faces as `FontFace` properties
- **LiberationFonts.SansFamily, SerifFamily, MonoFamily**: The family names ("Liberation Sans", "Liberation Serif",
  "Liberation Mono") as constants for `Find`
- **LiberationFonts.Collection**: A `FontCollection` of all twelve faces, with `Find`, `LicenseText`, and `Provenance`

The package also contains the plain files `licenses/thirdparty/PROVENANCE.md`,
`licenses/thirdparty/liberation-fonts-2.1.5/LICENSE`, and `licenses/thirdparty/liberation-fonts-2.1.5/AUTHORS`.

| Interface | Direction | Format | Constraints |
| --- | --- | --- | --- |
| `LiberationFonts.<Face>` | Outbound | `FontFace` | Static; never null |
| `LiberationFonts.Collection` | Outbound | `FontCollection` | Static; never null; 12 faces |
| `LiberationFonts.<Family>` constants | Outbound | `string` | Compile-time constants |
| Embedded resources | Internal | TrueType files, UTF-8 text | Names `DemaConsulting.Fonts.Liberation.*` |
| `licenses/` files in the package | Outbound | Text files | License, authors, provenance |

## Dependencies

The system depends on the Fonts system (`FontFace` and `FontCollection`, package `DemaConsulting.Fonts` of the same
version; see *System Design*) and on one runtime OTS item, the Liberation Fonts (see *Liberation Fonts OTS Integration
Design* in `docs/design/ots/liberation-fonts.md`, summarized in *OTS Integration Design*). It has no Shared Packages and
no other runtime dependencies. Its package references (analyzers, SourceLink, SbomMark, and ApiMark) are private
build-time assets that do not flow to consumers. The OTS tools that build, test, and document the package never ship.

## Risk Control Measures

N/A - the package is passive data with no safety-critical functionality requiring risk control measures
(IEC 62304 §5.3.3).

## Data Flow

**Initialization path (once per process, by the runtime's type initializer, which is thread-safe):**

1. **Input**: The first access to any static member of `LiberationFonts`
2. **Processing**: Twelve `FontFace` instances are created for the embedded resources (metadata only), then the
   `FontCollection` is created from them with the license and provenance resource names
3. **Output**: The immutable faces and collection, shared by all callers

**Data path:**

1. **Input**: A request on a face (`Open`, `ReadAllBytes`, `Length`, `Sha256`) or on the collection (`LicenseText`,
   `Provenance`)
2. **Processing**: The core library reads the embedded resource of this assembly (see *FontFace Design*)
3. **Output**: The unmodified font bytes, the checksum that equals the provenance document, or the text

## Design Constraints

- **Unmodified fonts**: the embedded files are byte-identical to the upstream release; their SHA-256 checksums are in
  the provenance document and are verified by tests
- **License compliance**: the SIL Open Font License 1.1 requires the license text to accompany redistributed fonts; the
  collection returns it and the package ships it under `licenses/`. SPDX identifier `OFL-1.1-RFN`, because the license
  reserves font names: the fonts state the Reserved Font Names Liberation, Arimo, Tinos, and Cousine, which do not
  restrict unmodified redistribution
- **Single embedding**: the package targets `netstandard2.0` only, so that the 4.4 MB of fonts are embedded once and not
  once per target framework (three target frameworks would multiply the package from about 2.5 MB to about 7.5 MB); it
  runs on every runtime that supports .NET Standard 2.0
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
