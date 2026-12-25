# Introduction

This document provides the detailed design for Fonts, DEMA Consulting's single source of bundled fonts for .NET
libraries: one repository that builds a core library and six font packages, released together with one shared version.

## Purpose

The purpose of this document is to serve as the design entry point and provide detailed design specifications for the
systems of Fonts. This documentation enables formal code review by providing implementation specifications, supports
compliance auditing by maintaining clear traceability from requirements through design to code, aids maintenance by
documenting system structure and interactions, and ensures quality assurance through detailed technical specifications.
It also records where each third-party font comes from and how it is integrated, because the fonts are the runtime OTS
items of the packages.

This document is intended for:

- Software developers implementing and maintaining the systems
- Code reviewers validating implementation against design
- Compliance auditors tracing requirements through design to implementation
- Quality assurance teams validating system behavior

## Scope

This document covers the detailed design of the software systems of Fonts and their constituent software items. Each
system is delivered as one NuGet package:

- **Fonts (System, package `DemaConsulting.Fonts`)** — The core library: font face and font collection types; contains
  no font data
  - **FontFace (Unit)** — One font face (embedded, from a file, or from bytes) with its header metadata, character
    coverage, and read-only access to its font file, length, and SHA-256 checksum
  - **FontCollection (Unit)** — A set of faces with exact family and style lookup, the license text, and the provenance
  - **SfntReading (Subsystem)** — The internal reader of font files (TrueType and OpenType, with collections)
    - **SfntContainer (Unit)** — The table directory, the TrueType Collection header, and the big-endian primitive
      readers
    - **NameTable (Unit)** — The family, subfamily, full, and PostScript names of a face
    - **StyleTable (Unit)** — Bold, italic, fixed pitch, weight class, embedding permission, and serif class of a face
    - **CmapTable (Unit)** — The mapping of Unicode code points to glyphs, and so the character coverage of a face
    - **SfntHeaderReader (Unit)** — The face count, names, style, and `cmap` of a face, read from a stream by reading
      only header data
  - **FontDiscovery (Subsystem)** — The discovery of fonts in directories and, opt-in, on the operating system
    - **FontDirectoryScanner (Unit)** — The bounded, deterministic, link-safe scan of directory trees for fonts, with
      the scan bounds
    - **SystemFontCatalog (Unit)** — The opt-in discovery of the fonts installed on the operating system and the
      matching of a family name and style against discovered faces
  - **FontSelection (Subsystem)** — The choice of fonts: CSS family lists, the fallback chain, glyph fallback, and the
    resolution of a family list to a face
    - **GenericFontFamilies (Unit)** — The reading of a CSS font-family list and the classification of the generic
      keywords and common aliases
    - **FontFallbackChain (Unit)** — The ordered stages of faces for a character that a face lacks: the standard chain
      from the font collections, a chain of the caller's order, and faces that the caller adds
    - **GlyphFallback (Unit)** — Which characters need a glyph, the face that draws a character, the characters that
      no face covers, and the runs of a text that each have one face
    - **FontResolver (Unit)** — The resolution of a family list and the bold and italic flags to a face, with the
      options for system fonts and embeddable faces
- **FontsLiberation (System, package `DemaConsulting.Fonts.Liberation`)** — The 12 Liberation faces
  - **LiberationFonts (Unit)** — The static entry point exposing the faces and their collection
- **FontsMontserrat (System, package `DemaConsulting.Fonts.Montserrat`)** — The Montserrat Light, Regular, Bold,
  ExtraBold, Italic, and Bold Italic faces
  - **MontserratFonts (Unit)** — The static entry point exposing the faces and their collection
- **FontsNotoEmoji (System, package `DemaConsulting.Fonts.NotoEmoji`)** — The monochrome Noto Emoji Regular face
  - **NotoEmojiFonts (Unit)** — The static entry point exposing the face and its collection
- **FontsNotoMath (System, package `DemaConsulting.Fonts.NotoMath`)** — The Noto Sans Math Regular face
  - **NotoMathFonts (Unit)** — The static entry point exposing the face and its collection
- **FontsNotoSans (System, package `DemaConsulting.Fonts.NotoSans`)** — The Noto Sans Regular, Bold, Italic, and Bold
  Italic faces
  - **NotoSansFonts (Unit)** — The static entry point exposing the faces and their collection
- **FontsNotoSymbols (System, package `DemaConsulting.Fonts.NotoSymbols`)** — The Noto Sans Symbols and Noto Sans
  Symbols 2 Regular faces
  - **NotoSymbolsFonts (Unit)** — The static entry point exposing the faces and their collection

The following runtime OTS items are also covered. They are the third-party font files that the packages embed and ship,
as the unmodified upstream files, with their license
text and provenance:

- **Liberation Fonts** — Liberation Sans, Serif, and Mono, version 2.1.5, SIL Open Font License 1.1
- **Montserrat** — Montserrat 7.222 (Light, Regular, Bold, ExtraBold, Italic, and Bold Italic), the static files of the
  upstream tag, SIL Open Font License 1.1
- **Noto Emoji** — Noto Emoji 3.006, the monochrome emoji font, SIL Open Font License 1.1
- **Noto Sans Math** — Noto Sans Math 3.000, SIL Open Font License 1.1
- **Noto Sans** — Noto Sans 2.015 (Regular, Bold, Italic, and Bold Italic), the static files of the upstream release,
  SIL Open Font License 1.1
- **Noto Sans Symbols** — Noto Sans Symbols 2.003 and Noto Sans Symbols 2 2.008, SIL Open Font License 1.1

The following OTS items are OTS tools that build, test, and document the packages but never ship with them:

- **ApiMark** — Markdown API reference generation tool
- **BuildMark** — build-notes documentation tool
- **CanvasNet** — diagram and picture rendering tool
- **FileAssert** — document and package assertion tool
- **LibFuzzer** — fuzzing driver (`libfuzzer-dotnet`) that generates the inputs of the fuzz campaign
- **LintMark** — Markdown lint and auto-fix tool
- **PrintMark** — Markdown-to-PDF document compilation tool
- **ReqStream** — requirements traceability tool
- **ReviewMark** — file review enforcement tool
- **SarifMark** — SARIF report conversion tool
- **SbomMark** — SBOM generation, verification, and conformance-check tool
- **SharpFuzz** — .NET assembly instrumentation for fuzzing
- **SonarMark** — SonarCloud quality report tool
- **SonarScanner** — SonarCloud analysis submission tool
- **SysML2Tools** — architecture model lint and diagram rendering tool
- **TextLint** — spell-checking tool
- **VersionMark** — tool-version documentation tool
- **xUnit** — unit-testing framework
- **YamlLint** — YAML lint and auto-fix tool

Version applicability: This design applies to all versions of Fonts; all packages share one version.

The following topics are explicitly excluded from this design documentation:

- External font internals (the glyph outlines and tables of the font files) beyond the properties that the verification
  tests assert
- Build pipeline configuration and CI/CD processes
- Deployment, packaging, and distribution mechanisms
- Infrastructure and hosting environment details
- Test projects and test infrastructure

## Software Structure

The software structure is modeled in SysML2 under `docs/sysml2/` and rendered to the diagram below by SysML2Tools as
part of the build pipeline. AI agents should query the SysML2 model directly (see the `sysml2tools-query` skill) rather
than parsing this diagram or the prose below. The model captures the shipped runtime composition: each system with its
units and its runtime OTS items. The OTS tools listed in Scope never ship, so they are the parts of the `Toolchain` in
`docs/sysml2/model/tools.sysml`, drawn in *OTS Integration Design*.

![Software Structure](SoftwareStructureView.svg)

Only the core system has subsystems: `SfntReading`, the internal reader of font files, `FontDiscovery`, the
discovery of fonts in directories and (opt-in) on the operating system, and `FontSelection`, the choice of fonts (family
lists, the fallback chain, glyph fallback, and the resolver); all live inside the Fonts system and are
reached through the public API (`SfntReading` only through `FontFace`). Every other system has no subsystems; its units
sit directly under the system level. The font systems depend on the core system: every font package references
`DemaConsulting.Fonts` of the same version and uses its `FontFace` and `FontCollection` types to describe the embedded
fonts.

The diagram below complements the structure view by showing the packages in their run-time context: how a consuming
application uses the core types and the font packages, and where the font files, the license text, and the provenance
document live.

![Fonts architecture: an application uses the core library and the font packages, which embed the font files, the license text, and the provenance document](architecture.svg)

## Target Frameworks

The core package `DemaConsulting.Fonts` targets `netstandard2.0`, `net10.0`, and `net11.0`. The five
font packages target `netstandard2.0` only. The reason is size: a font is embedded as a resource in the assembly of
every target framework, so a font package with three target frameworks would contain each font three times (the
Liberation package would grow from about 2.5 MB to about 7.5 MB). Every framework that the repository supports (.NET
Framework 4.8.1, .NET 10, and .NET 11) can use a `netstandard2.0` assembly, so embedding once serves all consumers.

## Bundled License Files

The license files under `thirdparty/` (`LICENSE`, `AUTHORS`, and `OFL.txt`) are the exact upstream bytes, including the
line endings that the upstream projects use. `.gitattributes` marks them `-text` so that Git never normalizes them, and
the provenance documents record their SHA-256 checksums. The package licenses are the SPDX expressions `OFL-1.1-RFN` for
Liberation (its license reserves the font names Liberation, Arimo, Tinos, and Cousine) and `OFL-1.1-no-RFN` for the four
Noto packages (their license texts reserve no font name).

## Folder Layout

The source code folder structure mirrors the software structure organization, with file paths and descriptions as
follows:

```text
src/Directory.Build.props                       — Settings shared by every package (metadata, quality, SBOM, ApiMark)
src/DemaConsulting.Fonts/
├── FontFace.cs                                 — One font face (embedded, file, or bytes): metadata, coverage, font data
├── FontDataSource.cs                           — Where the font bytes come from: resource, file, or private copy (internal)
├── FontCollection.cs                           — A set of faces with exact lookup, license text, and provenance
├── SfntReading/                                — The internal reader of font files (subsystem)
│   ├── SfntContainer.cs                        — Table directory, TrueType Collection header, big-endian readers
│   ├── NameTable.cs                            — Family, subfamily, full, and PostScript names
│   ├── StyleTable.cs                           — Bold, italic, fixed pitch, weight, embedding, serif class
│   ├── CmapTable.cs                            — Unicode code point to glyph mapping and character coverage
│   └── SfntHeaderReader.cs                     — Face count, names, style, and cmap read from a stream
├── FontDiscovery/                              — Discovery of fonts in directories and on the system (subsystem)
│   ├── FontScanLimits.cs                       — The bounds of one directory scan
│   ├── FontDirectoryScanner.cs                 — Bounded, deterministic, link-safe scan of directory trees for fonts
│   └── SystemFontCatalog.cs                    — Opt-in discovery of the installed fonts and family and style matching
├── FontSelection/                              — The choice of fonts (subsystem)
│   ├── GenericFontFamilies.cs                  — CSS font-family list splitter and generic family classifier
│   ├── FontFallbackChain.cs                    — The ordered stages of faces: standard chain, caller order, added faces
│   ├── GlyphResolution.cs                      — The face for a character and whether it covers it
│   ├── GlyphRun.cs                             — A run of a text with one face (face, start, length, coverage)
│   ├── GlyphFallback.cs                        — Which characters need a glyph; the face for a character; the missing ones; the runs of a text
│   ├── FontSource.cs                           — Where a resolved font came from
│   ├── ResolvedFont.cs                         — The face that a request resolved to
│   ├── FontResolverOptions.cs                  — Directories, system fonts (opt-in), aliases, scan bounds, embeddable only
│   └── FontResolver.cs                         — A family list and the bold and italic flags resolved to a face
├── NamespaceDoc.cs                             — Namespace documentation that ApiMark turns into the API reference landing page
├── README.md                                   — Package README
└── sbom-decoration.yaml                        — SBOM credits for the source-only Polyfill package
src/DemaConsulting.Fonts.Liberation/
├── LiberationFonts.cs                          — Static entry point: the 12 faces and their collection
├── NamespaceDoc.cs                             — Namespace documentation (ApiMark)
├── README.md                                   — Package README
├── sbom-decoration.yaml                        — SBOM data components for the fonts
└── thirdparty/
    ├── PROVENANCE.md                           — Source, version, and SHA-256 of every font file
    └── liberation-fonts-2.1.5/                 — The 12 unmodified TrueType fonts, LICENSE, and AUTHORS
src/DemaConsulting.Fonts.Montserrat/
├── MontserratFonts.cs                          — Static entry point: the 6 faces and their collection
├── NamespaceDoc.cs                             — Namespace documentation (ApiMark)
├── README.md                                   — Package README
├── sbom-decoration.yaml                        — SBOM data component for the fonts
└── thirdparty/
    ├── PROVENANCE.md                           — Source (tag, commit), git blob ids, and SHA-256 of the font files
    ├── OFL.txt                                 — The SIL Open Font License 1.1 with the copyright notice
    └── Montserrat-{Light,Regular,Bold,ExtraBold,Italic,BoldItalic}.ttf — The unmodified upstream TrueType fonts
src/DemaConsulting.Fonts.NotoEmoji/
├── NotoEmojiFonts.cs                           — Static entry point: the face and its collection
├── NamespaceDoc.cs                             — Namespace documentation (ApiMark)
├── README.md                                   — Package README
├── sbom-decoration.yaml                        — SBOM data component for the font
└── thirdparty/
    ├── PROVENANCE.md                           — Source, version, and SHA-256 of the font file
    ├── OFL.txt                                 — The SIL Open Font License 1.1 with the copyright notice
    └── NotoEmoji-Regular.ttf                   — The unmodified monochrome TrueType font
src/DemaConsulting.Fonts.NotoMath/
├── NotoMathFonts.cs                            — Static entry point: the face and its collection
├── NamespaceDoc.cs                             — Namespace documentation (ApiMark)
├── README.md                                   — Package README
├── sbom-decoration.yaml                        — SBOM data component for the font
└── thirdparty/
    ├── PROVENANCE.md                           — Source, version, and SHA-256 of the font file
    ├── OFL.txt                                 — The SIL Open Font License 1.1 with the copyright notice
    └── NotoSansMath-Regular.ttf                — The unmodified TrueType font
src/DemaConsulting.Fonts.NotoSans/
├── NotoSansFonts.cs                            — Static entry point: the 4 faces and their collection
├── NamespaceDoc.cs                             — Namespace documentation (ApiMark)
├── README.md                                   — Package README
├── sbom-decoration.yaml                        — SBOM data component for the fonts
└── thirdparty/
    ├── PROVENANCE.md                           — Source (release archive), checksums, and SHA-256 of the font files
    ├── OFL.txt                                 — The SIL Open Font License 1.1 with the copyright notice
    └── NotoSans-{Regular,Bold,Italic,BoldItalic}.ttf — The unmodified upstream TrueType fonts
src/DemaConsulting.Fonts.NotoSymbols/
├── NotoSymbolsFonts.cs                         — Static entry point: the 2 faces and their collection
├── NamespaceDoc.cs                             — Namespace documentation (ApiMark)
├── README.md                                   — Package README
├── sbom-decoration.yaml                        — SBOM data components for the fonts
└── thirdparty/
    ├── PROVENANCE.md                           — Source, version, and SHA-256 of every font file
    ├── OFL.txt                                 — The SIL Open Font License 1.1 with the copyright notice
    └── *.ttf                                   — The 2 unmodified TrueType fonts
```

The test projects are `test/DemaConsulting.Fonts.Tests/`, `test/DemaConsulting.Fonts.Liberation.Tests/`,
`test/DemaConsulting.Fonts.Montserrat.Tests/`, `test/DemaConsulting.Fonts.NotoEmoji.Tests/`,
`test/DemaConsulting.Fonts.NotoMath.Tests/`, `test/DemaConsulting.Fonts.NotoSans.Tests/`, and
`test/DemaConsulting.Fonts.NotoSymbols.Tests/` (one per package), and `test/OtsSoftwareTests/` for the runtime OTS
items. Test projects are not part of this design.

The fuzz testing of the font readers is test code outside the solution and outside the project roots of `build.ps1`, so
the build never builds it; it is described here only so that its place is known, and it is verified through the OTS
items SharpFuzz and LibFuzzer (the replay tests of the committed corpora run in the build):

```text
fuzz/
├── README.md                                   — Approach, targets, guardrails, triage, findings, and the smoke run
├── run.ps1                                     — Builds, instruments, and runs ONE fuzz target (SharpFuzz + libFuzzer)
├── DemaConsulting.Fonts.Fuzz/                  — The harness: Program.cs, Targets/ (face, collection, file, families), Seeds/
├── corpus/{target}/*.seed                      — The committed starting seeds and the regression seeds of fixed findings
├── crashes/{target}/                           — Open findings (inputs that still fail)
└── dict/                                       — The libFuzzer dictionaries (sfnt.dict for the font readers, families.dict)
```

## Document Conventions

Throughout this document:

- Class names, method names, property names, and file names appear in `monospace` font.
- The word **shall** denotes a design constraint that the implementation must satisfy.
- Section headings within each unit chapter follow a consistent structure: purpose, data model, key methods, error
  handling, dependencies, and callers.
- Text tables are used in preference to diagrams, which may not render in all PDF viewers.

## Companion Artifact Structure

Each software item has corresponding artifacts in parallel directory trees:

- Requirements: `docs/reqstream/{system}/.../{item}.yaml` (kebab-case)
- Design docs: `docs/design/{system}/.../{item}.md` (kebab-case)
- Verification design: `docs/verification/{system}/.../{item}.md` (kebab-case)
- Source code: `src/DemaConsulting.{System}/.../{Item}.cs` (PascalCase for C#)
- Tests: `test/DemaConsulting.{System}.Tests/.../{Item}Tests.cs` (PascalCase for C#)
- SysML2 model: `docs/sysml2/model/{system}/.../{item}.sysml` (kebab-case)
- Review-sets: defined in `.reviewmark.yaml`

Runtime OTS items (the fonts) have artifacts in parallel locations:

- Requirements: `docs/reqstream/ots/{ots-name}.yaml`
- Design docs: `docs/design/ots/{ots-name}.md`
- Verification design: `docs/verification/ots/{ots-name}.md`
- Tests: `test/OtsSoftwareTests/{OtsName}Tests.cs`
- SysML2 model: `docs/sysml2/model/ots.sysml` (one `part` for each item)

OTS tools have artifacts in `docs/reqstream/ots/tools/`, `docs/design/ots/tools/`, and `docs/verification/ots/tools/`.

## References

- SIL Open Font License 1.1 — the license of the fonts (<https://openfontlicense.org>).
