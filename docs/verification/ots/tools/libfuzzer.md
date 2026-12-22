## LibFuzzer Verification

This document provides the verification evidence for the `LibFuzzer` OTS software item. Requirements for this OTS item
are defined in the LibFuzzer OTS Software Requirements document.

### Required Functionality

LibFuzzer, as `libfuzzer-dotnet`, drives the instrumented fuzz targets with generated inputs, and saves every input that
makes a target crash, hang, or exhaust its memory, as a file that reproduces the defect.

### Verification Approach

LibFuzzer has no self-validation. Its evidence has three parts, of different strength:

1. **Replay (every build, ReqStream test results).** Seeds of exactly the form that LibFuzzer saves (a file of bytes
   that one fuzz target reads) are replayed through every fuzz target, including the `regression-*.seed` files that are
   the inputs of earlier findings, so that a finding that LibFuzzer made once cannot return unnoticed. This evidence is
   indirect: it expects inputs that pass and does not make the driver save a crash, a hang, or an out-of-memory input.
2. **Self-test (procedure `fuzz/run.ps1 -Mode SelfTest`, CI job `Fuzz self-test`).** Three deliberate-failure probes of
   the harness (`selftest-crash`, `selftest-timeout`, and `selftest-oom`, inert unless the environment variable
   `FONTS_FUZZ_SELFTEST` is `1`, not listed as targets, with no corpus, and not compiled into the replay tests) are
   driven by the pinned driver under the normal guardrails. The script asserts that (a) for the crash probe the driver
   exits nonzero and saves a `crash-*` file, (b) the plain harness replays that file and fails the same way (and passes
   it when the probe is not armed), (c) for the hang probe, with the time limit of 10 seconds that `run.ps1` sets, the
   driver exits nonzero and saves a `timeout-*` file, and (d) for the out-of-memory probe the driver exits nonzero,
   saves a file, and logs the `System.OutOfMemoryException` of the target, and the plain harness replays that file
   under the same heap limit and fails with the runtime's out-of-memory abort (and passes it when the probe is not
   armed). The recorded run is in `fuzz/README.md` (section *Self-test*): `ERROR: libFuzzer: deadly signal` with
   `crash-da39a3ee…`, `ERROR: libFuzzer: timeout after 12 seconds` with `timeout-da39a3ee…`, and `ERROR: libFuzzer:
   deadly signal` with `System.OutOfMemoryException` and `crash-adc83b19…`; fifteen of fifteen checks passed. The job
   runs in `.github/workflows/fuzz.yaml` and uploads the summary, the logs, and the saved artifacts as
   `fuzz-selftest`; the workflow and `fuzz/run.ps1` are in the review set of this OTS item.
3. **Campaign (supplementary).** The smoke run recorded in `fuzz/README.md` (150 seconds on each of the four targets in
   WSL, in two sessions: `face`, `collection`, and `file` 533,381, 464,752, and 407,813 executions; `families`
   1,828,358;
   growing coverage features, no crash) and the scheduled campaign show that the driver, the instrumentation, and the
   target work together end to end on the library.

**Out-of-memory**: demonstrated by step (d) of the self-test. What the driver reports for memory exhaustion of a .NET
target is not an `oom-*` file: the `-rss_limit_mb=2048` option of the driver measures the native driver only (the .NET
target is a child process), so it does not see the memory of the target. The memory of the target is limited by the
managed heap cap (`DOTNET_GCHeapHardLimit`, 1.5 GiB) that `run.ps1` sets; the probe allocates 1.75 GiB for any input
that is not empty, the runtime refuses it with an `OutOfMemoryException`, the exception ends the child process like the
exception of the crash probe, and the driver saves the input as a `crash-*` file (`ERROR: libFuzzer: deadly signal`),
with the exception in its log. The replay of that file needs the same heap limit (the plain harness does not set it; the
self-test sets it) and then aborts with `Out of memory.` (exit code 134 on Linux), because the replay deliberately does
not catch `OutOfMemoryException`. A `-rss_limit_mb` or `oom-*` artifact for the .NET heap was therefore not produced,
and none is claimed: the mechanism that works, and that this requirement relies on for memory exhaustion of a fuzz
target, is the heap limit that turns it into a crash artifact. Native memory of the target is not capped.

**Limitation**: the self-test and the campaign run in a workflow that does not run in a pull request, so their result is
**CI evidence, not a ReqStream test result**: ReqStream links the requirement to the replay tests (part 1) only. A
reviewer must check that the workflow, including the `Fuzz self-test` job, has run recently (and passed) when this item
is reviewed, or run `pwsh ./fuzz/run.ps1 -Mode SelfTest`. The requirement is deliberately not weakened and not linked to
a test that does not exist.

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

### Procedure Scenarios: Self-Test (CI Evidence, Not ReqStream Tests)

#### `fuzz/run.ps1 -Mode SelfTest`, step (b): crash detection and reproduction

**Scenario**: The driver runs the instrumented harness on the probe `selftest-crash`, armed, with an empty corpus; the
saved file is replayed with the plain harness, armed and not armed.

**Expected**: The driver exits nonzero and saves a `crash-*` file; the armed replay fails with the exception of the
probe; the unarmed replay passes.

**Requirement coverage**: `Fonts-OTS-LibFuzzer-CrashDetection` (CI evidence).

#### `fuzz/run.ps1 -Mode SelfTest`, step (c): hang detection

**Scenario**: The driver runs the instrumented harness on the probe `selftest-timeout`, armed, with the limit of 10
seconds per input.

**Requirement coverage**: `Fonts-OTS-LibFuzzer-CrashDetection` (CI evidence).

**Expected**: The driver exits nonzero and saves a `timeout-*` file.

**Requirement coverage**: `Fonts-OTS-LibFuzzer-CrashDetection` (CI evidence).

#### `fuzz/run.ps1 -Mode SelfTest`, step (d): memory exhaustion detection and reproduction

**Scenario**: The driver runs the instrumented harness on the probe `selftest-oom`, armed, with the .NET heap limit of
1.5 GiB that `run.ps1` sets; the saved file is replayed with the plain harness under the same heap limit, armed and not
armed.

**Expected**: The driver exits nonzero, saves a `crash-*` (or `oom-*`) file, and its log names the
`System.OutOfMemoryException`; the armed replay ends with the runtime's out-of-memory abort (a nonzero exit code); the
unarmed replay passes.

**Requirement coverage**: `Fonts-OTS-LibFuzzer-CrashDetection` (CI evidence).

### Requirements Coverage

The requirement is linked in ReqStream to the replay tests only; the self-test above is the documented procedure and CI
evidence that completes it.

- **`Fonts-OTS-LibFuzzer-CrashDetection`**: FuzzCorpus_Replay_Face_EveryInputIsHandled,
  FuzzCorpus_Replay_Collection_EveryInputIsHandled, FuzzCorpus_Replay_File_EveryInputIsHandled,
  FuzzCorpus_Replay_Families_EveryInputIsHandled
