## SbomMark

### Purpose

SbomMark is an SBOM generator that produces CycloneDX and SPDX software bills of materials from each package of
the Fonts repository and embeds them in the NuGet package. It is chosen because it describes the package
files and the dependencies of the restore graph in one model, writes both industry formats deterministically
during `dotnet pack`, and can verify and check the result, so the SBOMs of a package are generated and
validated by one tool.

### Features Used

- **SBOM generation during pack**: reads the restore graph (`project.assets.json`) and the files of the package
  to build the component list of the library, with the package id, version, and supplier taken from the nuspec.
- **Two formats**: embeds a CycloneDX 1.6 SBOM (`_manifest/cyclonedx_1.6/manifest.cdx.json`) and an SPDX 2.3
  SBOM (`_manifest/spdx_2.3/manifest.spdx.json`) in the package.
- **Conformance evaluation while packing**: `SbomMarkConformance=ntia-2021` evaluates the NTIA 2021 minimum
  elements on the generated SBOM, so the pack reports a gap in the same terms as the build workflow check.
- **Package verification** (`sbommark verify`): confirms that the embedded SBOMs still describe the files of
  the final package.
- **Conformance check** (`sbommark check --profile ntia-2021`): evaluates the embedded SBOM against the NTIA
  2021 minimum elements and fails on any finding.

### Integration Pattern

SbomMark is integrated through the `DemaConsulting.SbomMark.MSBuild` NuGet package reference in
`src/Directory.Build.props`, shared by every package of the repository, a private build-time asset that adds no
dependency to the package. It runs during `dotnet pack` after the package is assembled and embeds the SBOMs in
it; the package id, version, and supplier come from the nuspec, so the projects set no SBOM identity property; the
shared props set the conformance profile, `SbomMarkPublishedProjects` (the ids of all packages of the repository,
so that a font package keeps the identity and version of the core library that it references), and
`SbomMarkDecorationFile`, which names the `sbom-decoration.yaml` of each project. The decoration file of the core
library credits Simon Cropp as the supplier and manufacturer of the source-only Polyfill package, whose nuspec names
only the package as its author. The decoration file of each font package records the embedded fonts as data
components (supplier, source, copyright, and the license `OFL-1.1-RFN` or `OFL-1.1-no-RFN`), because the restore graph
cannot show files
that are compiled into the assembly, and concludes the license of the package. Because the projects build
with `TreatWarningsAsErrors`, a generation or packaging warning fails the
pack, and a failed pack deletes its package so that no package without SBOMs can be published. The third-party
packages that a project ships carry reviewed concluded licenses (`SbomMarkConclude` items, which only cover
Polyfill in the core library). A stale
review (`SBM3046`, `SBM3049`) is a warning that does not fail the pack.

The same version is pinned as the `sbommark` command in the local tool manifest
(`demaconsulting.sbommark.tool`). The `.github/workflows/build.yaml` workflow runs `dotnet sbommark verify`
and `dotnet sbommark check --profile ntia-2021` on each `.nupkg` of each package right after `dotnet pack`, and
records the version with VersionMark. FileAssert then validates each resulting `.nupkg` archive to confirm that both
`_manifest/` SBOM files are present.
