## ApiMark Verification

This document provides the verification evidence for the ApiMark OTS software item. Requirements
for this OTS item are defined in the ApiMark OTS Software Requirements document.

### Required Functionality

ApiMark shall generate Markdown API documentation from each package assembly and its XML
documentation file, and the documentation shall be packed into the `api/` folder of the NuGet
package.

### Verification Approach

ApiMark is verified through artifact content validation using FileAssert. After the NuGet packages are built, FileAssert
asserts for each package that the `.nupkg` zip archive contains `api/api.md` (which names the package and carries the
library description: the `dotnet add package` install line and the "Where to start" guidance), the namespace page
(`api/DemaConsulting.Fonts.md` and `api/DemaConsulting.Fonts.Liberation.md`, which link the type pages), the type pages
(`api/DemaConsulting.Fonts/FontFace.md` and `FontCollection.md`, and
`api/DemaConsulting.Fonts.Liberation/LiberationFonts.md`, which declare the classes), and at least five documentation
files under `api/**/*.md`. Passing this assertion proves ApiMark executed correctly and produced meaningful output that
was bundled into each package. The test is named in the OTS requirements and tracked by ReqStream.

### Test Environment

The standard CI pipeline environment after the Release build produces the library assemblies, XML
documentation files, and NuGet packages. No network access or external services are required.

### Acceptance Criteria

- The FileAssert NuGet package assertion passes without error.
- Each `.nupkg` archive contains `api/api.md` (exactly one match) that mentions the package id, its
  `dotnet add package` install line, and the `Where to start:` guidance.
- The `DemaConsulting.Fonts` archive contains `api/DemaConsulting.Fonts.md` that links the `FontCollection` and
  `FontFace` type pages, and the type pages that declare `public sealed class FontFace` and
  `public sealed class FontCollection`.
- The `DemaConsulting.Fonts.Liberation` archive contains `api/DemaConsulting.Fonts.Liberation.md` that links the
  `LiberationFonts` type page, and the type page that declares `public static class LiberationFonts`.
- Each `.nupkg` archive contains at least five files matching `api/**/*.md`.
- The requirement `Fonts-OTS-ApiMark` is linked to the named test identifier in the
  ReqStream trace matrix.

### Test Scenarios

#### ApiMark_NuGetPackageContainsDocs

**Scenario**: The NuGet packages are built in Release configuration and FileAssert inspects the
resulting `.nupkg` archives for the generated API documentation.

**Expected**: Each archive contains exactly one `api/api.md` naming its package and carrying the install line and the
"Where to start" guidance, exactly one namespace page linking its type pages, the type pages declaring their classes,
and at least five `api/**/*.md` files.

**Requirement coverage**: `Fonts-OTS-ApiMark`.

### Requirements Coverage

- **`Fonts-OTS-ApiMark`**: ApiMark_NuGetPackageContainsDocs
