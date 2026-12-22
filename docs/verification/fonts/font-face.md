## FontFace Unit Verification Design

This document describes the unit-level verification strategy for the `FontFace` class.

### Verification Approach

The `FontFace` unit is verified through unit tests that exercise each public member in isolation. `FontFace` has no
dependencies beyond the .NET base class library, so no mocking or stubbing is required: the tests use three tiny
embedded sample files in the test assembly (`TestData/Sample-*.bin`, created through the `SampleFonts` helper) with a
known content, length, and SHA-256 checksum, and a face that names a resource that does not exist.

Unit tests reside in `FontFaceTests.cs` within the `DemaConsulting.Fonts.Tests` project.

### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline
- **Mocking**: None required; `FontFace` has no injectable dependencies
- **Isolation**: Each test method constructs its own faces; no shared state between tests

### Unit-Level Test Scenarios

#### Fonts-FontFace-Properties: Constructor Sets Properties

**Test**: `FontFace_Constructor_ValidArguments_SetsProperties`

Creates a bold italic face and asserts that family, bold flag, italic flag, file name, and license identifier equal the
constructor arguments.

#### Fonts-FontFace-Validation: Constructor Rejects Null Arguments

**Test**: `FontFace_Constructor_NullArguments_ThrowsArgumentNullException`

Passes null for each reference argument in turn and asserts `ArgumentNullException`.

#### Fonts-FontFace-Validation: Constructor Rejects Empty Strings

**Test**: `FontFace_Constructor_EmptyStrings_ThrowsArgumentException`

Passes an empty string for the resource name, family, file name, and license in turn and asserts `ArgumentException`.

#### Fonts-FontFace-Open: Open Returns Read-Only Seekable Stream

**Test**: `FontFace_Open_ValidResource_ReturnsReadOnlySeekableStream`

Opens the Regular sample face and asserts that the stream can read and seek but not write, and that its content equals
the embedded text.

#### Fonts-FontFace-Open: Open Returns Independent Streams

**Test**: `FontFace_Open_CalledTwice_ReturnsIndependentStreams`

Opens two streams, reads one byte from the first, and asserts that the streams are different objects and that only the
first has advanced.

#### Fonts-FontFace-MissingResource: Missing Resource

**Test**: `FontFace_Open_MissingResource_ThrowsInvalidOperationException`

Creates a face that names a missing resource and asserts that `Open`, `Length`, `Sha256`, and `ReadAllBytes` throw
`InvalidOperationException` and that the message names the resource.

#### Fonts-FontFace-Length: Length Reports Resource Length

**Test**: `FontFace_Length_ValidResource_ReturnsResourceLength`

Asserts that `Length` is 15, the size of the Regular sample file, and stays 15 on a second read of the cached value.

#### Fonts-FontFace-Digest: Sha256 Is Lowercase Hexadecimal

**Test**: `FontFace_Sha256_ValidResource_ReturnsLowercaseHexDigest`

Asserts that `Sha256` equals the known checksum of the Regular sample file, has 64 characters, and equals its own
lowercase form.

#### Fonts-FontFace-ReadAllBytes: Fresh Copy

**Test**: `FontFace_ReadAllBytes_ValidResource_ReturnsFreshCopyOfResourceBytes`

Reads the bytes twice, corrupts the first array, and asserts that the second equals the embedded content.

#### Fonts-FontFace-ReadAllBytes: Matches Open, Length, And Digest

**Test**: `FontFace_ReadAllBytes_ValidResource_MatchesOpenLengthAndSha256`

Reads the bytes and the content of an `Open` stream and asserts that they are equal, that the array length equals
`Length`, that the SHA-256 of the array equals `Sha256`, and that a second call returns a different array object.

#### Fonts-FontFace-ThreadSafe: Concurrent Access

**Test**: `FontFace_Sha256_ConcurrentAccess_ReturnsSameValueOnEveryThread`

Requests the checksum and length of a new face from sixteen tasks at once and asserts that every task sees the known
values (the complete, correct values rather than a partial result). Whether the values are computed once is a design
decision (see *FontFace Design*), not something that a test relies on.

### Acceptance Criteria

A unit test run passes when all eleven scenarios above pass without error or unexpected exception; any unexpected
exception type or wrong return value constitutes a failure.
