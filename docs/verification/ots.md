# OTS Verification Evidence

This document describes the overall Off-The-Shelf (OTS) verification strategy for the Fonts repository.

## Overview

Every OTS item used in this repository is verified in the way that fits its kind:

- **Runtime OTS items** are the third-party font files that the font packages embed and ship. They are verified by
  integration tests in `test/OtsSoftwareTests/` (one test file per item), which read the embedded font files, license
  text, and provenance document of the packages and prove the properties that the packages promise. Vendor evidence is
  not used. Each item's verification document (`docs/verification/ots/{ots-name}.md`) records the approach and the named
  test scenarios.
- **OTS tools** build and verify this repository and never ship. They are verified through a combination of
  self-validation CLI flags (where the tool provides a `--validate` or equivalent self-test mode) and
  pipeline-evidence-based verification (where a passing CI pipeline run, having produced and validated the expected
  output at each stage, constitutes proof that the tool executed correctly). Each tool's individual verification
  document (`docs/verification/ots/tools/{tool-name}.md`) records the detailed approach and named test scenarios.

## Runtime OTS Items

The runtime OTS items are verified as follows:

- **Liberation Fonts**: integration tests parse every face as TrueType (identity, style, embedding permission), assert
  the character coverage that the package promises, and compare the SHA-256 of every embedded file with the provenance
  document; FileAssert assertions cover the packed license and provenance
- **Montserrat**: integration tests parse the six faces as static TrueType fonts (identity, weight and style, embedding
  permission), assert that they cover the printable ASCII characters and the Latin, Vietnamese, and Cyrillic characters
  that the package promises, compare the SHA-256 of every embedded file with the provenance document, and check that the
  provenance document discloses the unmodified upstream files (the project, the tag, the commit, and the source of every
  file); FileAssert assertions cover the packed license and provenance
- **Noto Emoji**: integration tests parse the face as TrueType (identity, style, embedding permission), assert from the
  table directory that it has outlines and no color tables, assert that it covers the cross mark, the check mark button,
  and the common emoji, and compare the SHA-256 of the embedded file with the provenance document; FileAssert assertions
  cover the packed license and provenance
- **Noto Sans Math**: integration tests parse the face as TrueType with a `MATH` table (identity, style, embedding
  permission), assert that it covers the summation sign, the integral, and the comparisons, and compare the SHA-256 of
  the embedded file with the provenance document; FileAssert assertions cover the packed license and provenance
- **Noto Sans**: integration tests parse the four faces as static TrueType fonts (identity, weight and style, embedding
  permission), assert that they cover the printable ASCII characters, compare the SHA-256 of every embedded file with
  the provenance document, and check that the provenance document discloses the unmodified upstream files (the release
  archive, its checksum, and the path of every file); FileAssert assertions cover the packed license and provenance
- **Noto Sans Symbols**: integration tests parse both faces as TrueType (identity, style, embedding permission), assert
  that the collection covers the check marks, the warning sign, and the ballot boxes, and compare the SHA-256 of every
  embedded file with the provenance document; FileAssert assertions cover the packed license and provenance

## OTS Tools

| OTS Tool | Verification Approach |
| --- | --- |
| ApiMark | FileAssert assertion on the API reference packed into each NuGet package |
| BuildMark | Self-validation CLI suite plus pipeline evidence via build-notes document |
| CanvasNet | Self-validation CLI suite (SVG rendering to PNG and image comparison) |
| FileAssert | Self-validation CLI suite plus transitive evidence from document assertions |
| LibFuzzer | Replay of the committed fuzz corpora through every fuzz target in the unit tests |
| LintMark | Self-validation CLI suite plus pipeline evidence via `lint.ps1 -All` |
| PrintMark | Pipeline evidence: FileAssert assertions on each generated PDF document |
| ReqStream | Self-validation CLI suite plus pipeline evidence via --enforce traceability |
| ReviewMark | Self-validation CLI suite plus pipeline evidence via review plan/report |
| SarifMark | Self-validation CLI suite plus pipeline evidence via SARIF markdown report |
| SbomMark | `sbommark verify` and `check` on each package plus a FileAssert assertion on the SBOMs embedded in it |
| SharpFuzz | Replay of the committed fuzz corpora through every fuzz target in the unit tests |
| SonarMark | Self-validation CLI suite plus pipeline evidence via SonarCloud report |
| SonarScanner | FileAssert assertion on the `report-task.txt` of the submitted analysis |
| SysML2Tools | Self-validation CLI suite plus pipeline evidence via lint and rendered SVGs |
| TextLint | Self-validation CLI suite plus pipeline evidence via `lint.ps1 -All` |
| VersionMark | Self-validation CLI suite plus pipeline evidence via version data |
| xUnit | Self-validation via discovery, execution, and TRX reporting of tests |
| YamlLint | Self-validation CLI suite plus pipeline evidence via `lint.ps1 -All` |
