## FontCollection Unit Verification Design

This document describes the unit-level verification strategy for the `FontCollection` class.

### Verification Approach

The `FontCollection` unit is verified through unit tests that exercise each public member in isolation. Its one
collaborator, `FontFace`, is a plain value-like class that needs no mocking: the tests use real sample faces over
embedded sample files (the `SampleFonts` helper) and a license text and provenance document embedded in the test
assembly.

Unit tests reside in `FontCollectionTests.cs` within the `DemaConsulting.Fonts.Tests` project.

### Test Environment

- **Framework**: xUnit v3 running under the .NET SDK
- **Execution**: `dotnet test` invoked by `build.ps1` and the CI pipeline
- **Mocking**: None required; real sample faces are used
- **Isolation**: Each test method constructs its own collection; no shared state between tests

### Unit-Level Test Scenarios

#### Fonts-FontCollection-Faces: Constructor Sets Name and Faces

**Test**: `FontCollection_Constructor_ValidArguments_SetsNameAndFaces`

Creates a collection of two faces and asserts the name, the count, and that the faces are the supplied instances in the
supplied order.

#### Fonts-FontCollection-Faces: Face List Is Copied

**Test**: `FontCollection_Constructor_FacesList_IsCopied`

Adds a face to the caller's list after construction and asserts that the collection still holds one face.

#### Fonts-FontCollection-Validation: Null Arguments

**Test**: `FontCollection_Constructor_NullArguments_ThrowsArgumentNullException`

Passes null for each reference argument in turn and asserts `ArgumentNullException`.

#### Fonts-FontCollection-Validation: Invalid Faces and Strings

**Test**: `FontCollection_Constructor_InvalidFaces_ThrowsArgumentException`

Passes an empty string for the name and each resource name, an empty face list, and a list with a null face, and asserts
`ArgumentException` for each.

#### Fonts-FontCollection-Validation: Duplicate Style

**Test**: `FontCollection_Constructor_DuplicateStyle_ThrowsArgumentException`

Passes two regular faces whose family names differ only in case and asserts `ArgumentException`.

#### Fonts-FontCollection-Find: Exact Match

**Test**: `FontCollection_Find_ExactMatch_ReturnsFace`

Finds the Regular, Bold, and Bold Italic faces of the sample family and asserts that each is the matching instance.

#### Fonts-FontCollection-Find: Family Case

**Test**: `FontCollection_Find_FamilyDifferentCase_ReturnsFace`

Finds a face with the family name in mixed case and asserts that the face is returned.

#### Fonts-FontCollection-Find: Style Not Available

**Test**: `FontCollection_Find_StyleNotAvailable_ReturnsNull`

Asks for an italic, non-bold face that the sample collection lacks and asserts `null`.

#### Fonts-FontCollection-Find: Unknown Family

**Test**: `FontCollection_Find_UnknownFamily_ReturnsNull`

Asks for a family that is not in the collection and asserts `null`.

#### Fonts-FontCollection-Validation: Find Argument

**Test**: `FontCollection_Find_NullOrEmptyFamily_Throws`

Asserts `ArgumentNullException` for a null family and `ArgumentException` for an empty family.

#### Fonts-FontCollection-LicenseText: License Text

**Test**: `FontCollection_LicenseText_ValidResource_ReturnsEmbeddedText`

Asserts that the license text starts with the embedded sample text and that a second read returns the same text.

#### Fonts-FontCollection-Provenance: Provenance

**Test**: `FontCollection_Provenance_ValidResource_ReturnsEmbeddedText`

Asserts that the provenance starts with the embedded sample text.

#### Fonts-FontCollection-MissingResource: Missing Resources

**Test**: `FontCollection_LicenseText_MissingResource_ThrowsInvalidOperationException`

Creates a collection that names missing text resources and asserts `InvalidOperationException` for the license text and
the provenance, and that each message contains the name of the missing resource.

#### Fonts-FontCollection-ThreadSafe: Concurrent Access

**Test**: `FontCollection_LicenseText_ConcurrentAccess_ReturnsSameTextOnEveryThread`

Reads the license text and the provenance of a new collection from sixteen tasks at once and asserts that every task
gets the complete embedded text, equal to the text that every other task got. The scenario verifies the text that a
caller observes; whether the text is cached or read again is a design decision (see *FontCollection Design*), not
something that a test relies on.

### Acceptance Criteria

A unit test run passes when all fourteen scenarios above pass without error or unexpected exception; any unexpected
exception type or wrong return value constitutes a failure.
