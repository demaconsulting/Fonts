## FontFace

![Fonts Structure](FontsView.svg)

The `FontFace` class describes one embedded font face and gives read-only access to the font file. It is a software unit
of the Fonts system (the core library).

### Purpose

`FontFace` is the description of one font file that a font package embeds as a manifest resource of its own assembly:
the family, the bold and italic flags, the original file name, and the SPDX license identifier, plus the way to get at
the bytes. Its single responsibility is to turn "an embedded resource with a description" into a safe, uniform handle
that consumers can select by style, open, measure, and verify, without ever changing the font data.

### Data Model

| Member | Type | Description |
| --- | --- | --- |
| `_assembly` | `Assembly` | The assembly that holds the embedded font file |
| `_resourceName` | `string` | The manifest resource name of the font file |
| `_length` | `Lazy<long>` | The length of the font file, computed once on first use |
| `_sha256` | `Lazy<string>` | The lowercase hexadecimal SHA-256 checksum, computed once on first use |
| `Family` | `string` | The font family name, for example "Liberation Sans" |
| `IsBold` | `bool` | Whether the face is a bold face |
| `IsItalic` | `bool` | Whether the face is an italic (or oblique) face |
| `FileName` | `string` | The original file name of the font |
| `License` | `string` | The SPDX license identifier of the font |

Invariants: the assembly, the resource name, the family, the file name, and the license are never null, and the strings
are never empty; every property is fixed at construction. The resource is looked up only when data is requested.

### Key Methods

#### FontFace(Assembly, string, string, bool, bool, string, string)

Validates the arguments (`ArgumentNullException.ThrowIfNull` for the assembly, `ArgumentException.ThrowIfNullOrEmpty`
for the strings), stores them, and creates the two `Lazy<T>` values. No resource is read.

#### Open()

Opens the manifest resource with `Assembly.GetManifestResourceStream` and returns the stream. The stream that the
runtime returns for an embedded resource is seekable and read-only. A new stream is returned on every call, so readers
are independent. Throws `InvalidOperationException` when the resource does not exist.

#### ReadAllBytes()

Opens the resource, copies it into a `MemoryStream`, and returns a new array, so that a caller can change the array
without affecting later callers. The array has exactly the bytes of `Open()`, so its length equals `Length` and its
SHA-256 equals `Sha256`. It exists because PDF embedding and font parsers need the font as a byte array.

#### Length

Opens the resource once and reports the length of the stream; the value is cached by `Lazy<long>`.

#### Sha256

Hashes the resource stream with SHA-256 and renders each byte as two lowercase hexadecimal digits (the format of the
provenance documents); the value is cached by `Lazy<string>`.

#### OpenResource(Assembly, string) (internal, static)

Shared by `FontCollection` for its text resources. Returns the resource stream, or throws `InvalidOperationException`
whose message names the resource and the assembly.

### Error Handling

Argument errors are detected at construction and propagate to the caller uncaught (`ArgumentNullException` for null,
`ArgumentException` for an empty string); no field is assigned before validation completes. A missing resource is a
packaging defect, not a caller error: it is reported as `InvalidOperationException` naming the resource and the
assembly. `Lazy<T>` caches the exception, so every later request for the same value fails the same way. Nothing is
handled locally and nothing is retried.

### Dependencies

N/A - `FontFace` has no dependencies beyond the .NET base class library (`System.Reflection`,
`System.Security.Cryptography`, `System.IO`).

### Callers

The font packages create one `FontFace` per embedded font (for example `LiberationFonts` in the Fonts Liberation
system), and applications call its members. Within the core library, `FontCollection` holds faces and calls the internal
`OpenResource` method.
