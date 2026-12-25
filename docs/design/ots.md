# OTS Integration Design

This document describes the overall Off-The-Shelf (OTS) integration strategy for the Fonts repository.

## Overview

OTS items fall into two categories:

- **Runtime OTS items** are linked into the packages and ship with them. They are the third-party font files that the
  font packages embed as resources of their assemblies, unmodified, together with their license text and a provenance
  document. The core library has none: it is implemented exclusively against the .NET Base Class Library, and its
  package references (analyzers, SourceLink, SbomMark, Polyfill, and ApiMark) are all private build-time assets that do
  not flow to consumers.
- **OTS tools** build, test, document, and check the packages but never ship. Each one provides a stage of the
  documentation, requirements-traceability, testing, linting, and quality-reporting pipeline invoked by `build.ps1`,
  `lint.ps1`, `fix.ps1`, and the `.github/workflows/build.yaml` CI workflow. They are the parts of the `Toolchain` in
  `docs/sysml2/model/tools.sysml`:

![OTS Tools](ToolchainView.svg)

## Runtime OTS Items

The runtime OTS items are listed below; each is a set of third-party font files:

- **Liberation Fonts**, used by the Fonts Liberation system (`LiberationFonts` unit): the 12 Liberation Sans, Serif, and
  Mono faces (version 2.1.5, SIL Open Font License 1.1), embedded unmodified; see *Liberation Fonts OTS Integration
  Design*
- **Montserrat**, used by the Fonts Montserrat system (`MontserratFonts` unit): the Montserrat Light, Regular, Bold,
  ExtraBold, Italic, and Bold Italic faces (version 7.222, SIL Open Font License 1.1), embedded unmodified as the static
  files of the upstream tag; see *Montserrat OTS Integration Design*
- **Noto Emoji**, used by the Fonts Noto Emoji system (`NotoEmojiFonts` unit): the monochrome Noto Emoji Regular face
  (version 3.006, SIL Open Font License 1.1), embedded unmodified; see *Noto Emoji OTS Integration Design*
- **Noto Sans Math**, used by the Fonts Noto Math system (`NotoMathFonts` unit): the Noto Sans Math Regular face
  (version 3.000, SIL Open Font License 1.1), embedded unmodified; see *Noto Sans Math OTS Integration Design*
- **Noto Sans**, used by the Fonts Noto Sans system (`NotoSansFonts` unit): the Noto Sans Regular, Bold, Italic, and
  Bold Italic faces (version 2.015, SIL Open Font License 1.1), embedded unmodified as the static files of the upstream
  release; see *Noto Sans OTS Integration Design*
- **Noto Sans Symbols**, used by the Fonts Noto Symbols system (`NotoSymbolsFonts` unit): the Noto Sans Symbols (version
  2.003) and Noto Sans Symbols 2 (version 2.008) Regular faces (SIL Open Font License 1.1), embedded unmodified; see
  *Noto Sans Symbols OTS Integration Design*

All runtime OTS items are third-party fonts: they are vendored under `thirdparty/` in the project folder of the package
that embeds them, with the license text and a `PROVENANCE.md` that records the upstream source, the version, and the
SHA-256 checksum of every file. Tests in `test/OtsSoftwareTests/` read the embedded files and prove that they are valid
TrueType fonts of the promised family and style, cover the promised characters, and match the recorded checksums.

## OTS Tools

| OTS Tool | Purpose |
| --- | --- |
| ApiMark | Generates the Markdown API reference packed into each NuGet package |
| BuildMark | Generates build-notes documentation from GitHub Actions metadata |
| CanvasNet | Renders the SVG drawings of the repository, such as the README banner, to PNG images and compares images |
| FileAssert | Validates generated PDF documents and the contents of every NuGet package against acceptance criteria |
| LibFuzzer | Drives the instrumented fuzz targets (`libfuzzer-dotnet`); saves inputs that crash or hang |
| LintMark | Lints and auto-fixes Markdown files |
| PrintMark | Compiles Markdown documentation directly to PDF |
| ReqStream | Enforces requirements-to-test traceability |
| ReviewMark | Enforces file review coverage and currency |
| SarifMark | Converts CodeQL SARIF results into a markdown report |
| SbomMark | Generates the CycloneDX and SPDX SBOMs embedded in each NuGet package, then verifies and checks them |
| SharpFuzz | Instruments the `DemaConsulting.Fonts` assembly so that the fuzzer sees coverage |
| SonarMark | Generates a SonarCloud quality report |
| SonarScanner | Submits the static analysis and coverage of the build to SonarCloud |
| SysML2Tools | Validates the SysML2 architecture model and renders its views to SVG |
| TextLint | Spell-checks documentation, configuration, and source files |
| VersionMark | Captures and publishes tool-version information |
| xUnit | Discovers and executes unit and integration tests |
| YamlLint | Lints and auto-fixes YAML files |
