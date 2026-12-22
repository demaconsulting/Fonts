## xUnit Verification

This document provides the verification evidence for the xUnit OTS software item. Requirements
for this OTS item are defined in the xUnit OTS Software Requirements document.

### Required Functionality

xUnit v3 (xunit.v3 and xunit.runner.visualstudio) is the unit-testing framework used by the
project. It discovers and runs all test methods and writes TRX result files that feed into coverage
reporting and requirements traceability. Passing tests confirm the framework is functioning
correctly.

### Verification Approach

xUnit is verified by self-validation evidence from the CI pipeline. Each scenario names a specific
test method that xUnit must discover, execute, and record in a TRX result file. A passing pipeline
run for all scenarios constitutes evidence that both requirements are satisfied.

### Test Scenarios

#### FontFace_Constructor_ValidArguments_SetsProperties

**Scenario**: xUnit discovers and runs this test; the test verifies that the FontFace constructor
stores the family, style flags, file name, and license that it is given.

**Expected**: xUnit executes the test, the test passes, and the result appears in the TRX output.

**Requirement coverage**: `Fonts-OTS-xUnit-Execute`, `Fonts-OTS-xUnit-Report`.

#### FontFace_Open_ValidResource_ReturnsReadOnlySeekableStream

**Scenario**: xUnit discovers and runs this test; the test verifies that Open returns a read-only,
seekable stream with the embedded content.

**Expected**: xUnit executes the test, the test passes, and the result appears in the TRX output.

**Requirement coverage**: `Fonts-OTS-xUnit-Execute`, `Fonts-OTS-xUnit-Report`.

#### FontFace_Sha256_ValidResource_ReturnsLowercaseHexDigest

**Scenario**: xUnit discovers and runs this test; the test verifies that Sha256 returns the known
lowercase hexadecimal checksum of the sample data.

**Expected**: xUnit executes the test, the test passes, and the result appears in the TRX output.

**Requirement coverage**: `Fonts-OTS-xUnit-Execute`, `Fonts-OTS-xUnit-Report`.

#### FontCollection_Find_ExactMatch_ReturnsFace

**Scenario**: xUnit discovers and runs this test; the test verifies that Find returns the face with
the exact family and style.

**Expected**: xUnit executes the test, the test passes, and the result appears in the TRX output.

**Requirement coverage**: `Fonts-OTS-xUnit-Execute`, `Fonts-OTS-xUnit-Report`.

#### FontCollection_Constructor_NullArguments_ThrowsArgumentNullException

**Scenario**: xUnit discovers and runs this test; the test verifies that the FontCollection
constructor rejects null arguments with ArgumentNullException.

**Expected**: xUnit executes the test, the test passes, and the result appears in the TRX output.

**Requirement coverage**: `Fonts-OTS-xUnit-Execute`, `Fonts-OTS-xUnit-Report`.

#### Fonts_SystemIntegration_SampleCollection_ExposesFacesAndMetadata

**Scenario**: xUnit discovers and runs this system-level test; the test verifies that a collection
built over embedded resources exposes its faces with their metadata.

**Expected**: xUnit executes the test, the test passes, and the result appears in the TRX output.

**Requirement coverage**: `Fonts-OTS-xUnit-Execute`, `Fonts-OTS-xUnit-Report`.

### Requirements Coverage

- **`Fonts-OTS-xUnit-Execute`**: FontFace_Constructor_ValidArguments_SetsProperties,
  FontFace_Open_ValidResource_ReturnsReadOnlySeekableStream,
  FontFace_Sha256_ValidResource_ReturnsLowercaseHexDigest,
  FontCollection_Find_ExactMatch_ReturnsFace,
  FontCollection_Constructor_NullArguments_ThrowsArgumentNullException,
  Fonts_SystemIntegration_SampleCollection_ExposesFacesAndMetadata
- **`Fonts-OTS-xUnit-Report`**: FontFace_Constructor_ValidArguments_SetsProperties,
  FontFace_Open_ValidResource_ReturnsReadOnlySeekableStream,
  FontFace_Sha256_ValidResource_ReturnsLowercaseHexDigest,
  FontCollection_Find_ExactMatch_ReturnsFace,
  FontCollection_Constructor_NullArguments_ThrowsArgumentNullException,
  Fonts_SystemIntegration_SampleCollection_ExposesFacesAndMetadata
