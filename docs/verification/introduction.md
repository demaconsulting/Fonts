# Introduction

This document provides the verification design for Fonts, DEMA Consulting's single source of bundled fonts for .NET
libraries: one repository that builds a core library and six font packages, released together with one shared version.

## Purpose

The purpose of this document is to serve as the verification design entry point and document how requirements will be
tested across all software items of Fonts. This documentation enables formal review by mapping every requirement to
named test scenarios, supports compliance auditing by providing clear traceability from requirements through
verification design to tests, and ensures test completeness can be assessed without reading implementation code.

This document is intended for:

- Software developers implementing and maintaining tests
- Code reviewers validating test completeness against requirements
- Compliance auditors tracing requirements through verification design to tests
- Quality assurance teams validating test coverage and scenario adequacy

## Scope

This document covers the verification design for the software systems of Fonts and their constituent software items,
specifically:

- **Fonts (System)** — The core library (package `DemaConsulting.Fonts`)
  - **FontFace (Unit)** — One embedded font face with read-only access to its font file
  - **FontCollection (Unit)** — A set of faces with exact lookup, the license text, and the provenance
- **FontsLiberation (System)** — The Liberation font package (package `DemaConsulting.Fonts.Liberation`)
  - **LiberationFonts (Unit)** — The static entry point exposing the 12 faces and their collection
- **FontsMontserrat (System)** — The Montserrat font package (package `DemaConsulting.Fonts.Montserrat`)
  - **MontserratFonts (Unit)** — The static entry point exposing the 6 faces and their collection
- **FontsNotoEmoji (System)** — The Noto Emoji font package (package `DemaConsulting.Fonts.NotoEmoji`)
  - **NotoEmojiFonts (Unit)** — The static entry point exposing the face and its collection
- **FontsNotoMath (System)** — The Noto Math font package (package `DemaConsulting.Fonts.NotoMath`)
  - **NotoMathFonts (Unit)** — The static entry point exposing the face and its collection
- **FontsNotoSans (System)** — The Noto Sans font package (package `DemaConsulting.Fonts.NotoSans`)
  - **NotoSansFonts (Unit)** — The static entry point exposing the face and its collection
- **FontsNotoSymbols (System)** — The Noto Symbols font package (package `DemaConsulting.Fonts.NotoSymbols`)
  - **NotoSymbolsFonts (Unit)** — The static entry point exposing the 2 faces and their collection

The following runtime OTS items are also covered. They are the third-party font files that the packages embed and ship:

- **Liberation Fonts** — Liberation Sans, Serif, and Mono, version 2.1.5
- **Montserrat** — Montserrat, version 7.222 (Light, Regular, Bold, ExtraBold, Italic, and Bold Italic; the static files
  of the upstream tag)
- **Noto Emoji** — Noto Emoji, version 3.006 (the monochrome font)
- **Noto Sans Math** — Noto Sans Math, version 3.000
- **Noto Sans** — Noto Sans, version 2.015 (Regular, Bold, Italic, and Bold Italic; the static files of the upstream
  release)
- **Noto Sans Symbols** — Noto Sans Symbols 2.003 and Noto Sans Symbols 2 2.008

The following OTS tools build, test, and document the packages but never ship with them:

- **ApiMark** — Markdown API reference generation tool
- **BuildMark** — build-notes documentation tool
- **CanvasNet** — diagram and picture rendering tool
- **FileAssert** — document and package assertion tool
- **LintMark** — Markdown lint and auto-fix tool
- **PrintMark** — Markdown-to-PDF document compilation tool
- **ReqStream** — requirements traceability tool
- **ReviewMark** — file review enforcement tool
- **SarifMark** — SARIF report conversion tool
- **SbomMark** — SBOM generation, verification, and conformance-check tool
- **SonarMark** — SonarCloud quality report tool
- **SonarScanner** — SonarCloud analysis submission tool
- **SysML2Tools** — architecture model lint and diagram rendering tool
- **TextLint** — spell-checking tool
- **VersionMark** — tool-version documentation tool
- **xUnit** — unit-testing framework
- **YamlLint** — YAML lint and auto-fix tool

This verification documentation covers the same software items as the design documentation.

Version applicability: This verification design applies to all versions of Fonts.

The following topics are explicitly excluded from this verification documentation:

- Build pipeline and CI/CD process testing
- Infrastructure and hosting environment testing

## Companion Artifact Structure

Each software item covered by this document has corresponding artifacts in parallel directory
trees. In-house items have artifacts in these parallel locations:

- Requirements: `docs/reqstream/{system}/.../{item}.yaml` (kebab-case)
- Design docs: `docs/design/{system}/.../{item}.md` (kebab-case)
- Verification design: `docs/verification/{system}/.../{item}.md` (kebab-case)
- Source code: `src/DemaConsulting.{System}/.../{Item}.cs` (PascalCase for C#)
- Tests: `test/DemaConsulting.{System}.Tests/.../{Item}Tests.cs` (PascalCase for C#)

Runtime OTS items (the fonts) have parallel artifacts in:

- Requirements: `docs/reqstream/ots/{ots-name}.yaml` (kebab-case)
- Verification: `docs/verification/ots/{ots-name}.md` (kebab-case)
- Tests: `test/OtsSoftwareTests/{OtsName}Tests.cs` (PascalCase for C#)
- SysML2 model: `docs/sysml2/model/ots.sysml` (one `part` for each item)

OTS tools have parallel artifacts in:

- Requirements: `docs/reqstream/ots/tools/{tool-name}.yaml` (kebab-case)
- Verification: `docs/verification/ots/tools/{tool-name}.md` (kebab-case)
- SysML2 model: `docs/sysml2/model/tools.sysml` (one `part` of the `Toolchain` per tool)

Review-sets: defined in `.reviewmark.yaml`

## References

- SIL Open Font License 1.1 — the license of the fonts (<https://openfontlicense.org>).
- OpenType Specification — the font file format that the minimal TrueType reader of the tests implements
  (<https://learn.microsoft.com/typography/opentype/spec/>).
