## SbomMark Verification

This document provides the verification evidence for the SbomMark OTS software item. Requirements for this OTS
item are defined in the SbomMark OTS Software Requirements document.

### Required Functionality

SbomMark shall generate a CycloneDX and an SPDX SBOM of each package during `dotnet pack` and embed both in the
`_manifest/` folder of the NuGet package.

### Verification Approach

SbomMark is verified by two complementary layers of evidence. First, after the NuGet packages are built, the CI pipeline
runs `dotnet sbommark verify` on each of them, which confirms that the embedded SBOMs still describe the files of the
package, and `dotnet sbommark check --profile ntia-2021`, which confirms that the embedded SBOM carries the NTIA 2021
minimum elements. Either command exits non-zero on a finding and fails the build.

Second, FileAssert asserts for each package that the `.nupkg` zip archive contains exactly one
`_manifest/cyclonedx_1.6/manifest.cdx.json` (a CycloneDX document that identifies the package as
`pkg:nuget/<package id>@...`, and for a font package also names the embedded fonts and their license) and exactly one
`_manifest/spdx_2.3/manifest.spdx.json` (an SPDX 2.3 document that names the package). Passing this assertion proves
SbomMark executed correctly and produced meaningful output that was embedded in each package. The test is named in the
OTS requirements and tracked by ReqStream.

### Test Environment

The standard CI pipeline environment after the Release build produces the library assemblies and the NuGet
packages. No network access or external services are required.

### Acceptance Criteria

- `dotnet sbommark verify` passes on every NuGet package.
- `dotnet sbommark check --profile ntia-2021` passes on every NuGet package without findings.
- The FileAssert NuGet package assertion passes without error.
- Each `.nupkg` archive contains `_manifest/cyclonedx_1.6/manifest.cdx.json` (exactly one match) that is a CycloneDX
  document with the package URL `pkg:nuget/DemaConsulting.Fonts@` (core library) or
  `pkg:nuget/DemaConsulting.Fonts.Liberation@` (Liberation package, whose document also names `Liberation Fonts` and
  the license `OFL-1.1-RFN`).
- Each `.nupkg` archive contains `_manifest/spdx_2.3/manifest.spdx.json` (exactly one match) that is an `SPDX-2.3`
  document naming the package.
- The requirement `Fonts-OTS-SbomMark` is linked to the named test identifier in the ReqStream trace matrix.

### Test Scenarios

#### SbomMark_NuGetPackageContainsSbom

**Scenario**: The NuGet packages are built in Release configuration, `dotnet sbommark verify` and
`dotnet sbommark check --profile ntia-2021` pass on them, and FileAssert inspects the resulting `.nupkg` archives
for the embedded SBOMs.

**Expected**: Each archive contains exactly one `_manifest/cyclonedx_1.6/manifest.cdx.json` identifying the
package by its `pkg:nuget` package URL and exactly one `_manifest/spdx_2.3/manifest.spdx.json` of version
`SPDX-2.3` naming the package.

**Requirement coverage**: `Fonts-OTS-SbomMark`.

### Requirements Coverage

- **`Fonts-OTS-SbomMark`**: SbomMark_NuGetPackageContainsSbom
