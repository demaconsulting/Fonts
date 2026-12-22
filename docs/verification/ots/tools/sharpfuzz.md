## SharpFuzz Verification

This document provides the verification evidence for the `SharpFuzz` OTS software item. Requirements for this OTS item
are defined in the SharpFuzz OTS Software Requirements document.

### Required Functionality

SharpFuzz instruments the `DemaConsulting.Fonts` assembly so that a coverage-guided fuzzer can see which branches an
input reaches, and its library connects the fuzz targets of the harness to the fuzzing driver.

### Verification Approach

SharpFuzz has no self-validation, and the instrumentation and the fuzzing run only when a developer runs `fuzz/run.ps1`
and in the scheduled fuzz workflow, which is not part of the build and has no pass or fail result that a requirement can
name. The evidence that the build records is therefore indirect but complete in what it can claim: the fuzz targets are
the code that SharpFuzz instruments and drives, and the corpus replay tests compile the same target source files into
the core test project and run every committed seed through its target, on every build and on every supported platform
and runtime (.NET Framework 4.8.1 and .NET 8 to 11). A seed that exposes a defect, a target that was renamed or removed,
or a target without a seed fails the build. The replay enforces no time limit, because tests never depend on the clock;
a hang and memory exhaustion are found by the limits of the libFuzzer driver (`-timeout=10`, `-rss_limit_mb=2048`) and
the .NET heap limit that `fuzz/run.ps1` sets for the target process (`DOTNET_GCHeapHardLimit`, 1.5 GiB), because
libFuzzer runs the .NET target as a child process and its `-rss_limit_mb` option measures only the native driver.

The smoke run recorded in `fuzz/README.md` and the scheduled campaign add supplementary evidence that is not part of the
trace matrix: the instrumentation with the pinned `sharpfuzz` tool, the executions of each target with LibFuzzer, the
log (executions per second, the coverage features that grew), and any crash artifacts. A campaign in which the coverage
features of a target do not grow shows that the instrumentation is not effective, which is investigated before the
campaign result is accepted.

**Limitation**: the scheduled workflow does not run in a pull request and is not linked to a requirement. If it were
disabled, the build would still replay the corpora and pass; a reviewer must therefore check that the workflow has run
recently when this item is reviewed.

### Test Scenarios

#### FuzzCorpus_Replay_Face_EveryInputIsHandled

**Scenario**: Every seed of `fuzz/corpus/face` is run through the face target (`FontFace.FromBytes`, every member of an
accepted face, `Covers` probes, and the comparison with `ReadFaces`).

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

### Requirements Coverage

- **`Fonts-OTS-SharpFuzz-Instrumentation`**: FuzzCorpus_Replay_Face_EveryInputIsHandled,
  FuzzCorpus_Replay_Collection_EveryInputIsHandled, FuzzCorpus_Replay_File_EveryInputIsHandled,
  FuzzCorpus_Replay_Families_EveryInputIsHandled,
  FuzzCorpus_Targets_EveryTargetHasSeeds, FuzzCorpus_Seeds_Face_IncludeEveryBundledFont,
  FuzzCorpus_Seeds_Collection_IncludeReadableCollections, FuzzCorpus_Replay_TargetThrows_ReportsDefectNamingSeed,
  FuzzCorpus_Replay_NotAFont_IsHandled
