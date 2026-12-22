## LibFuzzer Verification

This document provides the verification evidence for the `LibFuzzer` OTS software item. Requirements for this OTS item
are defined in the LibFuzzer OTS Software Requirements document.

### Required Functionality

LibFuzzer, as `libfuzzer-dotnet`, drives the instrumented fuzz targets with generated inputs, and saves every input that
makes a target crash, hang, or exhaust its memory, as a file that reproduces the defect.

### Verification Approach

LibFuzzer has no self-validation and runs only when a developer runs `fuzz/run.ps1` and in the scheduled fuzz workflow,
which is not part of the build and has no pass or fail result that a requirement can name. The evidence that the build
records is that seeds of exactly the form that LibFuzzer saves (a file of bytes that one fuzz target reads) are replayed
through every fuzz target, including the `regression-*.seed` files that are the inputs of earlier findings, so that a
finding that LibFuzzer made once cannot return unnoticed. The smoke run recorded in `fuzz/README.md` (150 seconds per
target in WSL: 533,381, 464,752, and 407,813 executions, growing coverage features, no crash) and the scheduled campaign
add supplementary evidence that is not part of the trace matrix: the crash artifacts and the log of each run, which show
that the driver, the instrumentation, and the target work together end to end.

**Limitation**: as for SharpFuzz, the scheduled workflow does not run in a pull request and is not linked to a
requirement; a reviewer must check that it has run recently when this item is reviewed.

### Test Scenarios

#### FuzzCorpus_Replay_Face_EveryInputIsHandled

**Scenario**: Every seed of `fuzz/corpus/face`, including the regression seeds, is run through the face target.

**Expected**: Every seed is handled; no seed exposes a defect.

**Requirement coverage**: `Fonts-OTS-LibFuzzer-CrashDetection`.

#### FuzzCorpus_Replay_Collection_EveryInputIsHandled

**Scenario**: Every seed of `fuzz/corpus/collection`, including the regression seeds, is run through the collection
target.

**Expected**: As for the face target.

**Requirement coverage**: `Fonts-OTS-LibFuzzer-CrashDetection`.

#### FuzzCorpus_Replay_File_EveryInputIsHandled

**Scenario**: Every seed of `fuzz/corpus/file`, including the regression seeds, is run through the file target.

**Expected**: As for the face target.

**Requirement coverage**: `Fonts-OTS-LibFuzzer-CrashDetection`.

#### FuzzCorpus_Replay_Families_EveryInputIsHandled

**Scenario**: Every seed of `fuzz/corpus/families`, including the regression seeds, is run through the families target.

**Expected**: As for the face target.

**Requirement coverage**: `Fonts-OTS-LibFuzzer-CrashDetection`.

### Requirements Coverage

- **`Fonts-OTS-LibFuzzer-CrashDetection`**: FuzzCorpus_Replay_Face_EveryInputIsHandled,
  FuzzCorpus_Replay_Collection_EveryInputIsHandled, FuzzCorpus_Replay_File_EveryInputIsHandled,
  FuzzCorpus_Replay_Families_EveryInputIsHandled
