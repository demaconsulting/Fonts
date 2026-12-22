## FileAssert Verification

This document provides the verification evidence for the FileAssert OTS software item. Requirements
for this OTS item are defined in the FileAssert OTS Software Requirements document.

### Required Functionality

DemaConsulting.FileAssert validates the PDF documents produced during the build, asserting
that each document exists and contains expected content. It provides OTS evidence for PrintMark
and independently confirms file assertion is functioning. Self-validation proves
the tool itself is operational before ReqStream consumes the results.

### Verification Approach

FileAssert is verified by two complementary layers of evidence. First, the CI pipeline runs
`fileassert --validate --results artifacts/fileassert-self-validation.trx` after all documents
have been generated, exercising FileAssert's built-in self-validation suite and recording
functional test results for ReqStream.

Second, FileAssert is used throughout the pipeline to validate every generated document before
ReqStream runs — Build Notes, Code Quality, Review Plan, Review Report, Design, Verification,
and User Guide. If FileAssert were non-functional, these validation steps would fail or produce
incorrect results, causing `reqstream --enforce` to report missing test coverage and fail the
build. A passing CI build therefore constitutes transitive evidence that FileAssert correctly
asserted document content at each stage of the pipeline.

### Test Scenarios

The scenarios are the self-validation tests that `fileassert --validate` reports (names as printed by the tool) and that
the requirement links.

#### FileAssert_Results

**Scenario**: FileAssert self-validation exercises the `--results` option, generating TRX test
results containing both passing and failing outcomes.

**Expected**: Writes a TRX results file with correctly classified pass and fail entries.

**Requirement coverage**: `Fonts-OTS-FileAssert`.

#### FileAssert_File

**Scenario**: FileAssert self-validation exercises test configurations that use a glob pattern to
assert the existence, the number, and the size of files.

**Expected**: Passes when the specified files are present in the expected number and size, and fails otherwise.

**Requirement coverage**: `Fonts-OTS-FileAssert`.

#### FileAssert_Text

**Scenario**: FileAssert self-validation exercises test configurations that use `contains` and the other text
assertions to verify file content.

**Expected**: Passes when the specified content is present (or absent, for the negative rules), and fails otherwise.

**Requirement coverage**: `Fonts-OTS-FileAssert`.

#### FileAssert_Html

**Scenario**: FileAssert self-validation exercises the `html` assertion, which counts the elements that an XPath query
selects in an HTML file.

**Expected**: Passes when the element count equals the expected count, and fails otherwise. The repository relies on the
same query mechanism for the XML and HTML documents that it validates.

**Requirement coverage**: `Fonts-OTS-FileAssert`.

#### FileAssert_Pdf

**Scenario**: FileAssert self-validation exercises the `pdf` assertion on a generated PDF: the metadata, the number of
pages, and the text of the pages.

**Expected**: Passes when the PDF has the expected metadata, page count, and text, and fails otherwise. This is the
assertion that the pipeline applies to every compiled document (Build Notes, Code Quality, Review Plan, Review Report,
Design, Verification, User Guide, and the requirements documents).

**Requirement coverage**: `Fonts-OTS-FileAssert`.

### Requirements Coverage

- **`Fonts-OTS-FileAssert`**: FileAssert_Results, FileAssert_File, FileAssert_Text, FileAssert_Html, FileAssert_Pdf
