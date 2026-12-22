## SharpFuzz Verification

This document provides the verification evidence for the `SharpFuzz` OTS software item. Requirements for this OTS item
are defined in the SharpFuzz OTS Software Requirements document.

### Required Functionality

SharpFuzz instruments the `DemaConsulting.Fonts` assembly so that a coverage-guided fuzzer can see which branches an
input reaches, and its library connects the fuzz targets of the harness to the fuzzing driver.

### Verification Approach

SharpFuzz has no self-validation. Its evidence has three parts, of different strength, and this document says which is
which; the OTS item does not own test files (the replay tests belong to the fuzz harness, they are listed below because
the requirement links to them).

1. **Replay (every build, ReqStream test results).** The fuzz targets are the code that SharpFuzz instruments and
   drives, and the corpus replay tests compile the same target source files into the core test project and run every
   committed seed through its target, on every build and on every supported platform and runtime (.NET Framework 4.8.1
   and .NET 10 and 11). A seed that exposes a defect, a target that was renamed or removed, or a target without a seed
   fails the build. This evidence is indirect: the replay does not run `dotnet sharpfuzz`, does not load the
   instrumented assembly, and does not call `SharpFuzz.Fuzzer.LibFuzzer.Run`. Alone it cannot establish that the
   assembly is instrumented and can be driven by a coverage-guided fuzzer, and it is not claimed to.
2. **Self-test (procedure `fuzz/run.ps1 -Mode SelfTest`, CI job `Fuzz self-test`).** The self-test instruments the exact
   harness that `fuzz/run.ps1` publishes (`DemaConsulting.Fonts.dll` with the pinned `sharpfuzz` tool), starts the
   libFuzzer driver on the `face` target, and asserts that the driver exits 0, saves no artifact, and reports nonzero
   coverage (`cov:` and `ft:` in its log), and, as a negative control, that the same target **without** instrumentation
   reports fewer features (plain `ft: 2`, instrumented `ft: 2753` in the recorded run). That is the handshake between
   the instrumented assembly, `SharpFuzz.Fuzzer.LibFuzzer.Run`, and the driver. The job runs in the scheduled and
   on-demand workflow `.github/workflows/fuzz.yaml` and uploads its summary and logs as the `fuzz-selftest` artifact,
   with the tool versions (`fuzz-selftest-versions`); the workflow, `fuzz/run.ps1`, and this document are in the review
   set of this OTS item. The recorded local run is in `fuzz/README.md` (section *Self-test*).
3. **Campaign (supplementary).** The smoke run and the scheduled campaign recorded in `fuzz/README.md` show the
   executions of each target with libFuzzer, the log (executions per second, the coverage features that grew), and any
   crash artifacts. A campaign in which the coverage features of a target do not grow shows that the instrumentation is
   not effective, which is investigated before the campaign result is accepted.

A hang and memory exhaustion are found by the limits of the libFuzzer driver (`-timeout=10`, `-rss_limit_mb=2048`) and
the .NET heap limit that `fuzz/run.ps1` sets for the target process (`DOTNET_GCHeapHardLimit`, 1.5 GiB), because
libFuzzer runs the .NET target as a child process and its `-rss_limit_mb` option measures only the native driver. The
heap limit is demonstrated by the self-test probe `selftest-oom` (an allocation of 1.75 GiB: the driver exits nonzero,
saves a `crash-*` file, and logs the `System.OutOfMemoryException`; the plain harness replayed under the same limit
aborts with `Out of memory.`; see *LibFuzzer Verification*). The
replay enforces no time limit, because tests never depend on the clock.

**Limitation**: the self-test and the campaign run in a workflow that does not run in a pull request, so their result is
**CI evidence, not a ReqStream test result**: ReqStream links the requirement to the replay tests (part 1) only, and the
trace matrix cannot show a self-test pass. If the workflow were disabled, the build would still replay the corpora and
pass; a reviewer must therefore check that the workflow, including the `Fuzz self-test` job, has run recently (and
passed) when this item is reviewed, or run `pwsh ./fuzz/run.ps1 -Mode SelfTest` on Linux or Windows. The requirement is
deliberately not weakened and not linked to a test that does not exist.

### Test Scenarios

#### FuzzCorpus_Replay_Face_EveryInputIsHandled

**Scenario**: Every seed of `fuzz/corpus/face` is run through the face target (`FontFace.FromBytes`, every member of an
accepted face, `Covers` probes, the comparison with `ReadFaces`, and the checks of the selection API: the embedding
rule, `WithFamily` and `WithStyle`, equality and the hash code, and `GlyphFallback.SplitRuns`).

**Expected**: Every seed is handled: the font is accepted, or rejected with `InvalidDataException`; no other exception
escapes and no two paths disagree.

**Requirement coverage**: `Fonts-OTS-SharpFuzz-Instrumentation`.

#### FuzzCorpus_Replay_Collection_EveryInputIsHandled

**Scenario**: Every seed of `fuzz/corpus/collection` (a selector byte and a font file) is run through the collection
target (`FontFace.FromBytes` at the selected index and `ReadFaces`).

**Expected**: Every seed is handled: no exception other than `InvalidDataException` escapes, and the members agree.

**Requirement coverage**: `Fonts-OTS-SharpFuzz-Instrumentation`.

#### FuzzCorpus_Replay_File_EveryInputIsHandled

**Scenario**: Every seed of `fuzz/corpus/file` is written to a file and run through the file target (`FontFace.FromFile`
and `ReadFaces(path)`, compared with the same bytes in memory).

**Expected**: Every seed is handled: both paths accept or both reject, and no exception other than
`InvalidDataException` escapes.

**Requirement coverage**: `Fonts-OTS-SharpFuzz-Instrumentation`.

#### FuzzCorpus_Replay_Families_EveryInputIsHandled

**Scenario**: Every seed of `fuzz/corpus/families` (text of CSS font-family lists, as UTF-8 and UTF-16) is run through
the families target (`GenericFontFamilies.SplitFamilyList` and `TryClassify`).

**Expected**: Every seed is handled: no exception escapes, every returned name is not empty and trimmed, splitting the
same text twice gives the same list, and the aliases never change the class of a keyword.

**Requirement coverage**: `Fonts-OTS-SharpFuzz-Instrumentation`.

#### FuzzCorpus_Targets_EveryTargetHasSeeds

**Scenario**: The corpus folders copied next to the test assembly are compared with the registered fuzz targets.

**Expected**: The folders are exactly the targets, and every folder holds at least one seed, so that no target is fuzzed
from an empty corpus and no corpus is left without a target.

**Requirement coverage**: `Fonts-OTS-SharpFuzz-Instrumentation`.

#### FuzzCorpus_Seeds_Face_IncludeEveryBundledFont

**Scenario**: Every seed of `fuzz/corpus/face` is read with `FontFace.FromBytes`.

**Expected**: Every one of the 17 bundled faces has an accepted seed with the same family, subfamily, and weight (a
stripped copy), and the corpus also holds seeds that are rejected, so that the fuzzer mutates valid and malformed fonts.

**Requirement coverage**: `Fonts-OTS-SharpFuzz-Instrumentation`.

#### FuzzCorpus_Seeds_Collection_IncludeReadableCollections

**Scenario**: Every seed of `fuzz/corpus/collection` is read with `FontFace.ReadFaces` (after its selector byte).

**Expected**: At least one seed is a collection of three or more readable faces, and the corpus also holds malformed
seeds.

**Requirement coverage**: `Fonts-OTS-SharpFuzz-Instrumentation`.

#### FuzzCorpus_Replay_TargetThrows_ReportsDefectNamingSeed

**Scenario**: The replay runs a seed through a target that handles it and through a target that throws an exception that
no API documents.

**Expected**: The first replay reports nothing; the second reports one defect that names the seed and the exception, so
that a seed that exposes a defect fails the replay tests.

**Requirement coverage**: `Fonts-OTS-SharpFuzz-Instrumentation`.

#### FuzzCorpus_Replay_NotAFont_IsHandled

**Scenario**: Each target is run with an empty input, a single byte, a collection selector with a few bytes, and a text.

**Expected**: No exception escapes: data with no font structure is the documented `InvalidDataException`, never a
different exception.

**Requirement coverage**: `Fonts-OTS-SharpFuzz-Instrumentation`.

### Procedure Scenario: Self-Test (CI Evidence, Not a ReqStream Test)

#### `fuzz/run.ps1 -Mode SelfTest`, step (a): instrumentation and driver handshake

**Scenario**: The harness is published and instrumented as for a fuzz run; the libFuzzer driver runs the instrumented
`face` target for 15 seconds, and the uninstrumented harness for 5 seconds as a negative control.

**Expected**: Exit code 0, no artifact, `cov:` and `ft:` of the driver log above 0 for the instrumented run, and fewer
features for the control (recorded: `cov: 3 ft: 2753` after 37,012 runs, against `ft: 2` for the control).

**Requirement coverage**: `Fonts-OTS-SharpFuzz-Instrumentation` (CI evidence; the job `Fuzz self-test` of
`.github/workflows/fuzz.yaml`, summary in the `fuzz-selftest` artifact).

### Requirements Coverage

The requirement is linked in ReqStream to the replay tests only; the self-test above is the documented procedure and CI
evidence that completes it.

- **`Fonts-OTS-SharpFuzz-Instrumentation`**: FuzzCorpus_Replay_Face_EveryInputIsHandled,
  FuzzCorpus_Replay_Collection_EveryInputIsHandled, FuzzCorpus_Replay_File_EveryInputIsHandled,
  FuzzCorpus_Replay_Families_EveryInputIsHandled,
  FuzzCorpus_Targets_EveryTargetHasSeeds, FuzzCorpus_Seeds_Face_IncludeEveryBundledFont,
  FuzzCorpus_Seeds_Collection_IncludeReadableCollections, FuzzCorpus_Replay_TargetThrows_ReportsDefectNamingSeed,
  FuzzCorpus_Replay_NotAFont_IsHandled
