## ApiMark

### Purpose

ApiMark is an API documentation generator that produces Markdown documentation from each package assembly of the Fonts
repository and its XML documentation file. It is chosen because it generates hierarchical per-type and
per-member Markdown files that can be bundled into the NuGet package, making all public types and members
discoverable by consumers and automated agents.

### Features Used

- **Assembly-based API documentation generation**: reads each compiled package assembly
  (for example `DemaConsulting.Fonts.dll`) and its companion XML documentation file to extract public
  type and member documentation comments.
- **Hierarchical Markdown output**: emits a top-level API index (`api.md`), the namespace page, type
  pages, and member pages using a folder structure that mirrors the namespace hierarchy.
- **Documentation enforcement**: `ApiMarkEnforceDocs=Public` with `ApiMarkEnforceDocsSeverity=Error`
  fails the build when a public API member lacks an XML documentation summary, so the shipped
  reference cannot develop gaps.
- **NuGet package inclusion**: the generated Markdown files are included in the `api/` folder of
  the NuGet package so package consumers can read API documentation without visiting an external
  site.

### Integration Pattern

ApiMark is integrated through the `DemaConsulting.ApiMark.MSBuild` NuGet package reference in
`src/Directory.Build.props`, shared by every package of the repository, a private build-time asset that adds no
dependency to the package. It runs during `dotnet build` once per build and project (for the first target framework,
because the public surface is identical across target frameworks) and writes Markdown output to the `api/` folder of
the project, which is excluded from source control by the `.gitignore` rule `src/**/api/`. The landing text
of `api.md` comes from `ApiMarkLibraryDescription` of each project, and the namespace page from the documentation
comments of the internal `NamespaceDoc` class of each project. During `dotnet pack`, ApiMark packs those files into the
package under `api/` when `ApiMarkPackDocs=true`. FileAssert validates each resulting `.nupkg` archive to
confirm that `api/api.md`, the namespace page, and the type pages (`FontFace` and `FontCollection` of the core
library, `LiberationFonts` of the Liberation package) are present.
