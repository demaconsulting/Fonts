# Fonts Noto Math System Design

This document provides the system-level design for Fonts Noto Math, the Noto Math font package of the DEMA Consulting
font packages (NuGet package `DemaConsulting.Fonts.NotoMath`).

![Fonts Noto Math Structure](FontsNotoMathView.svg)

## Architecture

The package embeds the Noto Sans Math Regular font as a manifest resource of its own assembly, together with the
license text and a provenance document, and exposes it through the core library's types. The system consists of one
unit and one runtime OTS item:

- **NotoMathFonts Unit**: the static entry point with a property for the face and the `Collection` that holds it with
  the license text and the provenance
- **Noto Sans Math (runtime OTS item)**: the font file, the license text, and the provenance document that the package
  embeds and ships; see *Noto Sans Math OTS Integration Design*

There are no subsystems. The system depends on the Fonts system (`FontFace` and `FontCollection`) as a package
dependency of the same version.

## External Interfaces

The system exposes the following public API, in the namespace `DemaConsulting.Fonts.NotoMath`:

- **NotoMathFonts.Math**: The face as a `FontFace` property
- **NotoMathFonts.MathFamily**: The family name ("Noto Sans Math") as a constant for `Find`
- **NotoMathFonts.Collection**: A `FontCollection` of the face, with `Find`, `LicenseText`, and `Provenance`

The package also contains the plain files `licenses/thirdparty/PROVENANCE.md` and `licenses/thirdparty/OFL.txt`.

| Interface | Direction | Format | Constraints |
| --- | --- | --- | --- |
| `NotoMathFonts.Math` | Outbound | `FontFace` | Static; never null |
| `NotoMathFonts.Collection` | Outbound | `FontCollection` | Static; never null; 1 face |
| `NotoMathFonts.MathFamily` | Outbound | `string` | Compile-time constant |
| Embedded resources | Internal | TrueType file, UTF-8 text | Names `DemaConsulting.Fonts.NotoMath.*` |
| `licenses/` files in the package | Outbound | Text files | License and provenance |

## Dependencies

The system depends on the Fonts system (`FontFace` and `FontCollection`, package `DemaConsulting.Fonts` of the same
version; see *System Design*) and on one runtime OTS item, the Noto Sans Math font (see *Noto Sans Math OTS Integration
Design* in `docs/design/ots/noto-sans-math.md`, summarized in *OTS Integration Design*). It has no Shared Packages and
no other runtime dependencies. Its package references (analyzers, SourceLink, SbomMark, and ApiMark) are private
build-time assets that do not flow to consumers. The OTS tools that build, test, and document the package never ship.

## Risk Control Measures

N/A - the package is passive data with no safety-critical functionality requiring risk control measures
(IEC 62304 §5.3.3).

## Data Flow

**Initialization path (once per process, by the runtime's type initializer, which is thread-safe):**

1. **Input**: The first access to any static member of `NotoMathFonts`
2. **Processing**: One `FontFace` instance is created for the embedded resource (metadata only), then the
   `FontCollection` is created from it with the license and provenance resource names
3. **Output**: The immutable face and collection, shared by all callers

**Data path:**

1. **Input**: A request on the face (`Open`, `ReadAllBytes`, `Length`, `Sha256`) or on the collection (`LicenseText`,
   `Provenance`)
2. **Processing**: The core library reads the embedded resource of this assembly (see *FontFace Design*)
3. **Output**: The unmodified font bytes, the checksum that equals the provenance document, or the text

## Design Constraints

- **Unmodified font**: the embedded file is byte-identical to the upstream file published in Google Fonts; its SHA-256
  checksum is in the provenance document and is verified by tests
- **License compliance**: the SIL Open Font License 1.1 requires the license text to accompany redistributed fonts; the
  collection returns it and the package ships it under `licenses/`. SPDX identifier `OFL-1.1-no-RFN`; the font states
  no
  Reserved Font Name
- **Single embedding**: the package targets `netstandard2.0` only, so that the 1 MB font is embedded once and not once
  per target framework; it runs on every runtime that supports .NET Standard 2.0
- **No loose fonts**: the font exists only inside the assembly; the package contains no `.ttf` file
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
