# Fonts Fuzz Testing

This folder holds the fuzz testing of the untrusted-input parsers of `DemaConsulting.Fonts` (the font readers and the
CSS font-family list parser): a harness with four targets, the seed corpora, two libFuzzer dictionaries, and `run.ps1`,
which builds, instruments, and runs one target. The harness is deliberately outside `Fonts.slnx` and outside the project
roots of `build.ps1`, so the normal build and test runs never build it. What the normal build does run is the replay of
every committed seed (`test/DemaConsulting.Fonts.Tests/Fuzz/FuzzCorpusReplayTests.cs`, on every test framework including
.NET Framework).

## Approach

`FontFace.FromBytes`, `FontFace.FromFile`, and `FontFace.ReadFaces` read font files that the library does not control:
the offset table, the table directory, the TrueType Collection header, and the `head`, `maxp`, `hhea`, `name`, `OS/2`,
`post`, and `cmap` tables. A *target* is one real code path of the library driven by one input, an array of bytes:

- A target returns normally when the input was handled, which means that the library accepted the font, or rejected it
  with `InvalidDataException`, the only exception that the API documents for malformed font data (and for a face index
  at or beyond the face count).
- A target throws when the library threw anything else, or when two paths that must agree do not. An
  `IndexOutOfRangeException`, `OverflowException`, `NullReferenceException`, `EndOfStreamException`, `ArgumentException`
  from an internal call, and any other exception is a defect, and libFuzzer saves the input. There is no catch-all.
- A hang, an out-of-memory condition, and a stack overflow cannot be caught. They are found by the limits of the driver
  (`-timeout=10` seconds, `-rss_limit_mb=2048`, and the .NET heap limit, all set by `run.ps1`).

**SharpFuzz** instruments the assembly under test (`DemaConsulting.Fonts.dll`), so that **libFuzzer**
(`libfuzzer-dotnet`) can mutate inputs toward new branches. The assembly that holds the loop
(`DemaConsulting.Fonts.Fuzz`) must never be instrumented: that crashes the process at start-up. The target code is
therefore in the harness and the code under test is in the instrumented library. The harness references only the core
library; the font packages are not instrumented, because they hold data, not code.

## Targets

Every target is a separate libFuzzer entry point over bytes. The three font targets share the checks of
`Targets/FaceProbe.cs`: a
face that the library accepted is used the way a consumer uses it, and it must never throw from any member.

- `face`: `FontFace.FromBytes` of the whole input as face 0. A face that is accepted has every header member read
  (`Family`, `SubfamilyName`, `WeightClass`, `IsBold`, `IsItalic`, `IsFixedPitch`, `IsSerif`, `FsType`, `IsEmbeddable`,
  `FileName`, `FilePath`, `License`), `Length` and `Sha256` computed, `Open()` and `ReadAllBytes()` read, and
  `Covers` probed over about 1,500 code points (ASCII and Latin-1, a stride through the Basic Multilingual Plane, the
  private use area at which symbol fonts map, the surrogates and their edges, the supplementary planes, `0x10FFFF`,
  `0x110000`, `int.MaxValue`, `-1`, and `int.MinValue`). Oracles: `Covers` is never true for a value that is not a
  Unicode scalar value; `Length` equals the number of bytes; `ReadFaces` of the same data must accept it and return the
  same first face; and the first four faces that `ReadFaces` returns must equal the faces that `FromBytes` makes for
  their indexes. The target also checks the selection API on the accepted face (`InspectSelection` of
  `Targets/FaceProbe.cs`): `IsEmbeddable` against an independent statement of the OpenType rule for `fsType` (the least
  restrictive usage permission applies; bitmap-only always forbids); `WithFamily` and `WithStyle` (family, original
  family, style, same checksum, length, and coverage, the same face for the same name or style, and the same result in
  either order); `Equals` and `GetHashCode` (a face equals itself and a face that is made again from a copy of the same
  bytes, with the same hash code, and an alias of the same name made again; a face under another family or style is
  equal only when the family ignoring case and the style are the same); and `GlyphFallback.SplitRuns` with the face as
  the primary face over a chain that holds the face, on a text of every probe code point plus marks, joiners, variation
  selectors, a pair, and lone surrogates (runs contiguous and non-empty, none starting inside a pair, lengths adding up
  to the length of the text, the face of every run equal to the face, the flag of every run equal to the resolution of
  its first character, and an empty text giving no run). The same strict outcome rule holds: only
  `InvalidDataException` of a factory is handled.
- `collection`: the first byte selects the face index (its low three bits, 0 to 7), the rest is the font file. The file
  is read with `FromBytes` at that index and with `ReadFaces`. Oracles: an accepted face has the requested `FaceIndex`
  and equals the member that `ReadFaces` returns for it (a face that `FromBytes` accepts must be among them); the
  members that `ReadFaces` returns ascend by `FaceIndex`, number 1 to 1,024, and equal what `FromBytes` makes. The
  `ttcf` header, the member offsets, and the cap on the member count are what this target exercises.
- `file`: the input is written to a file in a folder of its own in the temporary folder, and read with `FromFile` and
  `ReadFaces(path)`, which use the stream reader over a real file stream (the other two targets read from memory
  through the same reader). Oracle: both paths agree with the paths over the same bytes in memory: both accept or both
  reject, and an accepted face has the same header, length, checksum, and coverage. An `IOException` is a defect here:
  the file is the harness's own, so a failure to read it means that the library mishandled the stream.

- `families`: the input is text, decoded twice, as UTF-8 and as UTF-16 (little endian), and given to
  `GenericFontFamilies.SplitFamilyList` and `GenericFontFamilies.TryClassify`. A family list is untrusted text where a
  program reads a style sheet or an SVG file, and its parser handles quotes, commas, and CSS backslash escapes, so no
  input may make it throw. Oracles: every returned name is not empty and has no surrounding white space; splitting the
  same text twice gives the same list; and a keyword that the classifier recognizes is recognized with the common
  aliases too, as the same design. The target is cheap, so its executions per second are high.
  It has its own dictionary, `fuzz/dict/families.dict`, and a shorter longest input (4 KiB).

## Running one target, with the guardrails

```text
pwsh ./fuzz/run.ps1 -Help
pwsh ./fuzz/run.ps1 -Mode Replay -Target All          # the committed seeds and saved crashes, no fuzzer, any OS
pwsh ./fuzz/run.ps1 -Target face                      # one target for the default 180 seconds
pwsh ./fuzz/run.ps1 -Target collection -MaxTotalTime 30   # one target for 30 seconds
pwsh ./fuzz/run.ps1 -Mode Build                       # only publish and instrument the harness
pwsh ./fuzz/run.ps1 -Mode SelfTest                    # prove that instrumentation, crash, and hang detection work
```

The machine that runs the fuzzer is usually shared with other people, agents, and builds, so the script enforces these
guardrails; they cannot be switched off for a local run:

- **One target per run.** Fuzz mode refuses `All`; run the targets one after the other, never side by side.
- **One job, one worker:** libFuzzer runs with `-jobs=1 -workers=1`.
- **Limits:** `-rss_limit_mb=2048`, `-timeout=10` seconds per input, `-max_len=131072`, and `-max_total_time` (the
  `-MaxTotalTime` parameter, default 180 seconds). The managed heap of the target is capped at 1.5 GiB
  (`DOTNET_GCHeapHardLimit`), so a runaway allocation is an exception (a crash artifact) instead of a stalled machine.
  `-rss_limit_mb` measures the native driver only, because `libfuzzer-dotnet` runs the target as a child process, and is
  a backstop.
- **One core, lowest priority.** On Windows the script sets its own process to Idle priority with
  `ProcessorAffinity = 1` before it starts the driver, and the driver and the target process inherit both. On Linux and
  WSL the driver runs under `nice -n 19 taskset -c 0`.
- **Never run it at the same time as a build or a test run.** The script builds first and fuzzes afterwards, in
  sequence, and warns when it sees an MSBuild process.

`-Unthrottled` lifts the priority and the one-core limit. It exists only for the scheduled workflow, whose runner
belongs to the job; do not use it on a shared machine.

The script publishes the harness to `fuzz/bin/plain` with `-p:TargetFrameworks=net10.0` (mandatory: the core library
multi-targets `netstandard2.0`, `net10.0`, and `net11.0`, and a machine without the .NET 11 SDK cannot restore it
otherwise; the property is harmless on a machine that has it, and the fuzzed code is the same shared source),
instruments a copy in `fuzz/bin/instrumented` with the `sharpfuzz` tool pinned in `.config/dotnet-tools.json`,
downloads the pinned `libfuzzer-dotnet` release into `fuzz/.tools` (the tag and the SHA-256 are in the script; a
mismatch stops it), and fuzzes the target with a working corpus under `fuzz/work/corpus/{target}` that starts from the
committed seeds. Crash artifacts are saved under `fuzz/work/crashes/{target}`, the log under `fuzz/work/{target}.log`.
The exit code is 1 when an artifact was saved, and the script prints the exact `replay` command for each.

Where to run it: **Windows** (the script uses the Windows release of the driver) and **Linux or WSL** (clone the
repository on the WSL file system, not under `/mnt/c`); both need the .NET 10 SDK or later. **GitHub Actions**: the
scheduled workflow `.github/workflows/fuzz.yaml` runs weekly (Sunday, 03:00 UTC) and on demand, one runner per target,
20 minutes each by default, plus one self-test job (`-Mode SelfTest`, see below). It does not run on pull requests.
**macOS**: only `-Mode Replay` and `-Mode Build`; the driver has no macOS release.

### WSL, step by step (the commands that were used for the smoke run)

A committed branch is cloned into the WSL file system (a clone contains only committed work, so commit first), built
there, and fuzzed one target at a time. From a Windows PowerShell prompt (the backslashes keep `wsl.exe` from expanding
the variables on the Windows side):

```text
wsl -d Ubuntu -- bash -lc 'git -c safe.directory="*" clone --branch fix-c /mnt/c/work/DemaConsulting/Libraries/Fonts ~/fonts-fuzz-c'
wsl -d Ubuntu -- bash -lc 'cd ~/fonts-fuzz-c && pwsh ./fuzz/run.ps1 -Mode Build'
wsl -d Ubuntu -- bash -lc 'cd ~/fonts-fuzz-c && for t in face collection file families; do pwsh ./fuzz/run.ps1 -Target \$t -MaxTotalTime 150 -NoBuild; done'
wsl -d Ubuntu -- bash -lc 'cd ~/fonts-fuzz-c && pwsh ./fuzz/run.ps1 -Mode SelfTest -NoBuild'
wsl -d Ubuntu -- bash -lc 'cd ~/fonts-fuzz-c && pwsh ./fuzz/run.ps1 -Mode Replay -Target All -NoBuild'
```

The Ubuntu distribution needs `git`, `pwsh`, and the .NET 10 SDK (a .NET 11 SDK is not needed, see above). The first
fuzz call downloads the driver into `fuzz/.tools`. Without outbound network access, copy the driver into
`fuzz/.tools/libfuzzer-dotnet-ubuntu` (the script verifies its SHA-256), and restore from the local package cache with
`export RestoreSources=$HOME/.nuget/packages NuGetAudit=false` before the first build.

## Seeds and crash inputs

- `fuzz/corpus/{target}/*.seed` are the starting seeds. Nothing is downloaded and nothing is random: regenerate them
  with `dotnet fuzz/bin/plain/DemaConsulting.Fonts.Fuzz.dll seed . fuzz/corpus` from the repository root (the seeds
  named `regression-*` are kept, and regenerating changes no file). They are:
  - the 17 bundled fonts, *stripped*: the tables that the library reads (`head`, `maxp`, `hhea`, `name`, `OS/2`,
    `post`, `cmap`) byte for byte, and `hmtx`, `loca`, and `glyf` reduced to four-byte stubs, so that a font of 1 MB
    becomes about 6 to 84 KB and is still accepted by the library (the generator checks that);
  - synthetic fonts made by the test support `SyntheticFontBuilder`: format 4 and 12 character maps, a symbol map, a
    Macintosh map and names, many name records, every size of the `OS/2` table, `OTTO` with a stub `CFF `, `true`, and
    broken variants (an empty file, a truncated directory, a table count of 65,535, a table offset beyond the data, a
    cut-short `cmap`, `name`, and `OS/2`);
  - collections: two and three synthetic faces, three stripped faces, a damaged member, and headers that declare 65,535
    faces, no face, a version 2 header, and an offset beyond the data;
  - damaged variants of four stripped fonts (truncated at the header, at the end of the directory, in the middle, and by
    one byte; and with changed bytes in the directory and anywhere);
  - family lists (the `families` corpus): ordinary lists, quoted names, escapes of every kind, line continuations,
    unterminated quotes, controls, surrogates, and long lists, each as UTF-8 and a few as UTF-16 (little endian).

  The `collection` seeds start with their selector byte. The seeds are binary: `.gitattributes` marks them `binary`, and
  they must stay small and free of secrets.
- `fuzz/crashes/{target}/` holds the **open findings**: the input that libFuzzer saved for a defect that is not fixed
  yet, committed as `open-{description}.crash`. The folder exists for every target. `-Mode Replay` replays it (an open
  finding fails until it is fixed); the unit tests do not, because they must pass.
- A **fixed** finding is kept as a regression test: `git mv` the (preferably minimized) input to
  `fuzz/corpus/{target}/regression-{description}.seed`, and add a named unit test for the fix. The replay tests of the
  normal build run every seed of the corpus, including the regression seeds, through the same target code that the
  fuzzer drives (the test project compiles the target source files). An empty or missing corpus fails the test.
- `fuzz/dict/sfnt.dict` is the libFuzzer dictionary that the three font targets share: the `sfntVersion` values, `ttcf`,
  the table tags, and the values of the fields that decide what is read (cmap formats and platform ids, `name` ids,
  `OS/2` versions, and large counts and offsets). `fuzz/dict/families.dict` belongs to the `families` target: the
  quotes, the comma, the backslash escapes, the newlines, and the generic family keywords.

## Without the script

The equivalent commands, for a machine where PowerShell is not available (Linux shown):

```text
dotnet tool restore
dotnet publish fuzz/DemaConsulting.Fonts.Fuzz -c Release -p:TargetFrameworks=net10.0 -o fuzz/bin/plain
cp -r fuzz/bin/plain fuzz/bin/instrumented
dotnet sharpfuzz fuzz/bin/instrumented/DemaConsulting.Fonts.dll
mkdir -p fuzz/work/corpus/face fuzz/work/crashes/face && cp fuzz/corpus/face/* fuzz/work/corpus/face/
FONTS_FUZZ_TARGET=face DOTNET_GCHeapHardLimit=0x60000000 nice -n 19 taskset -c 0 ./fuzz/.tools/libfuzzer-dotnet-ubuntu \
  -jobs=1 -workers=1 -max_total_time=30 -timeout=10 -rss_limit_mb=2048 -max_len=131072 -dict=fuzz/dict/sfnt.dict \
  -artifact_prefix=fuzz/work/crashes/face/ --target_path=dotnet \
  --target_arg=$PWD/fuzz/bin/instrumented/DemaConsulting.Fonts.Fuzz.dll fuzz/work/corpus/face fuzz/corpus/face
dotnet fuzz/bin/plain/DemaConsulting.Fonts.Fuzz.dll replay face fuzz/work/crashes/face
```

## Triage of a finding

1. Reproduce it: `dotnet fuzz/bin/plain/DemaConsulting.Fonts.Fuzz.dll replay {target} {artifact}` (the script prints
   the command). The stack trace names the defect.
2. Keep the input as an open finding in `fuzz/crashes/{target}/open-{description}.crash`, and record it below.
3. Minimize it (libFuzzer with `-minimize_crash=1`, under the same guardrails, or by hand) and fix the defect at its
   root cause, in the library (not by a catch-all).
4. Move it to `fuzz/corpus/{target}/regression-{description}.seed`, add the named unit test, and update the log below.

## Findings

There is no open finding: `fuzz/crashes/{target}/` is empty, and the campaign below found no defect. The seeded
property tests of `FontFaceRobustnessTests` and `SfntReadingRobustnessTests` found none either. Every future finding,
with its regression seed and unit test, is recorded here.

## Campaign

The campaign ran in WSL (Ubuntu on WSL2, .NET SDK 10.0.116, SharpFuzz, libFuzzer driver `v2025.05.02.0904`), with the
four targets in parallel (one process each, `nice -n 19`, `-Unthrottled`, `-timeout=10`, `-rss_limit_mb=2048`).
WSL had no outbound network that day, so the driver was copied from Windows (SHA-256 verified by the script) and NuGet
restored from the local package cache.

Round 1 ran the four targets for 1,200 s each (80 minutes of fuzz time) on commit `a62c365` and found no crash,
timeout, or out-of-memory artifact. The four processes shared one working folder, and so one driver log; the
per-target execution counts of that round are therefore not reliable and are not reported.

Round 2 rebuilt from commit `8c6fe05` and gave each target its own copy of the tree, 900 s each (60 minutes of fuzz
time), and found no crash, timeout, or out-of-memory artifact:

| Target | Executions | Features at the end | Working corpus | Crashes |
| :----- | ---------: | ------------------: | -------------: | ------: |
| `face` | 876,931 | 3,577 | 599 files | 0 |
| `collection` | 1,889,489 | 3,631 | 795 files | 0 |
| `file` | 1,000,369 | 3,184 | 555 files | 0 |
| `families` | 8,696,224 | 754 | 343 files | 0 |

Total fuzz time of rounds 1 and 2: 140 minutes (2 h 20 min); round 2 alone executed 12,463,013 inputs (876,931 +
1,889,489 + 1,000,369 + 8,696,224). Run the four targets in separate copies of the tree when you run them in
parallel, as round 2 did.

After the review fixes, the identity, alias, style, run-splitting, and embedding-rule changes were added to the `face`
target, and two further rounds ran, again with one tree per target, 600 s each (40 minutes of fuzz time per round),
after a replay of all seeds (98, 86, 29, and 70 inputs, 0 failures). Round 3 ran on commit `b3e0bdc` (7,258,761
executions) and round 4 on the final API, commit `6485237` (white space rule of `SplitRuns` included). Both found no
crash, timeout, or out-of-memory artifact:

| Target | Round 3 executions | Round 4 executions | Round 4 features | Round 4 corpus | Crashes |
| :----- | -----------------: | -----------------: | ---------------: | -------------: | ------: |
| `face` | 973,519 | 783,146 | 4,198 | 694 files | 0 |
| `collection` | 1,303,644 | 981,416 | 3,445 | 677 files | 0 |
| `file` | 836,547 | 580,394 | 2,937 | 484 files | 0 |
| `families` | 4,145,051 | 3,482,548 | 744 | 282 files | 0 |

Round 4 executed 5,827,504 inputs. The total fuzz time of all four rounds is 220 minutes (3 h 40 min).

## Smoke run

The harness was verified end to end with one run of 150 seconds on each target, in WSL (Ubuntu on WSL2, .NET SDK
10.0.116,
the repository cloned to the ext4 file system, `-p:TargetFrameworks=net10.0`), under the guardrails above (one core,
`nice -n 19`). The runs were made in two sessions, and the rows say which: `face`, `collection`, and `file` in the first
session; `families`, which was missing from the first session, in a second one on the same setup (a clone of the
`fix-c` branch with the self-test of this folder; the code of the `families` target and of the library is the same).
The instrumentation worked (one assembly, `DemaConsulting.Fonts.dll`), and the coverage features kept growing, which
shows that the instrumentation is effective:

| Target | Executions | Features (first pulse, then end) | Corpus at the end | Crashes |
| :----- | ---------: | :------------------------------- | ----------------: | ------: |
| `face` | 533,381 | 2,494 (at 8,192 runs), 3,170 | 400 files | 0 |
| `collection` | 464,752 | 2,521 (at 16,384 runs), 3,322 | 404 files | 0 |
| `file` | 407,813 | 2,191 (at 4,096 runs), 2,742 | 312 files | 0 |
| `families` | 1,828,358 | 632 (at 16,384 runs), 749 | 244 files | 0 |

The `families` row is the output of `pwsh ./fuzz/run.ps1 -Target families -MaxTotalTime 150 -NoBuild` (the driver
reported `Done 1828358 runs in 151 second(s)`, exit code 0, no artifact). The replay of all committed seeds
(`-Mode Replay -Target All`) passed in WSL as well: no failure (98, 86, 29, and 70 inputs for `collection`, `face`,
`families`, and `file`). The smoke run is not the campaign: the campaign above ran longer, with all four targets.

## Self-test: proof that the tool chain works

The smoke run and the campaign show that fuzzing runs; they do not show that a crash or a hang would be found, saved,
and reproduced, or that the instrumentation is what drives the coverage. `pwsh ./fuzz/run.ps1 -Mode SelfTest` shows
exactly that, in about three minutes, under the same guardrails (the workflow runs it with `-Unthrottled`). It builds
and instruments the harness like a fuzz run and then makes fifteen checks on five short libFuzzer runs and three
replays:

| Step | What runs | Asserted |
| :--- | :-------- | :------- |
| (a) instrumentation | `face`, instrumented, 15 s | exit 0; no artifact; `cov:` and `ft:` above 0 |
| (a) control | `face`, **not** instrumented, 5 s | its `ft:` is lower than the instrumented one |
| (b) crash | `selftest-crash`, instrumented, armed | exit not 0; a `crash-*` file is saved |
| (b) replay | the saved file, plain harness | armed: it fails with the message; not armed: it passes |
| (c) hang | `selftest-timeout`, instrumented, armed | exit not 0; a `timeout-*` file (limit 10 s) |
| (d) out of memory | `selftest-oom`, instrumented, armed | exit not 0; `oom-*` or `crash-*`; log has the exception |
| (d) replay | the saved file, plain harness, heap limit | armed: `Out of memory.` abort; not armed: it passes |

The probes (`fuzz/DemaConsulting.Fonts.Fuzz/SelfTest/SelfTestTargets.cs`) are not fuzz targets of the library: they
exercise no library code, have no corpus folder, are not listed by `-Mode List`, and are outside `Targets/`, so the
replay tests do not compile them. A probe does nothing unless the environment variable `FONTS_FUZZ_SELFTEST` is `1`,
which only `-Mode SelfTest` sets, so no normal fuzz run, replay, or test can reach the failure. Each check prints `PASS`
or `FAIL`; the table is written to `fuzz/work/selftest/summary.md` and to the step summary; the exit code is 1 when a
check fails. The artifacts and logs are under `fuzz/work/selftest/{instrumented-face,plain-face,crash,timeout,oom}/`.

**How memory exhaustion is detected.** The libFuzzer driver is a native program and the .NET target is its child
process, so the 2 GiB `-rss_limit_mb` of the driver does not see the memory of the target and no `oom-*` artifact
appears for a .NET heap. What `run.ps1` sets is the .NET heap limit of the target (`DOTNET_GCHeapHardLimit`, 1.5 GiB).
The `selftest-oom` probe allocates one array of 1.75 GiB for any input that is not empty (the empty input that the
driver tries first is clean); the runtime refuses it with a `System.OutOfMemoryException`, which ends the child process,
the driver exits with `ERROR: libFuzzer: deadly signal`, and the input is saved as a `crash-*` file. The replay needs
the same limit (the plain harness does not set it, the self-test does) and then the process aborts with `Out of memory.`
(exit code 134 on Linux): the replay reporter deliberately does not catch `OutOfMemoryException`. Without the limit the
replay would simply allocate 1.75 GiB. Native memory of the target is not capped.

Result of the run that is recorded here (WSL, Ubuntu on WSL2, .NET SDK 10.0.116, driver `v2025.05.02.0904`, one core;
the output is a table of fifteen checks, all `PASS`, exit code 0):

| Check | Detail |
| :---- | :----- |
| instrumented run exits 0 | libFuzzer exit code 0 |
| instrumented run saves no artifact | 0 artifacts |
| instrumented run reports coverage | `cov: 2 ft: 3615` |
| uninstrumented control reports less coverage | plain `ft: 2`, instrumented `ft: 3615` |
| crash probe exits nonzero | libFuzzer exit code 1 (`ERROR: libFuzzer: deadly signal`) |
| crash probe saves a crash-* file | `crash-da39a3ee5e6b4b0d3255bfef95601890afd80709` (the empty input) |
| replay of the crash file reproduces the failure | plain harness exit code 1, with the exception text |
| the probe is inert unless armed | plain harness exit code 0 on the same file |
| hang probe exits nonzero | libFuzzer exit code 1 (`ERROR: libFuzzer: timeout after 12 seconds`) |
| hang probe saves a timeout-* file | `timeout-da39a3ee5e6b4b0d3255bfef95601890afd80709` |
| oom probe exits nonzero | libFuzzer exit code 1 (`ERROR: libFuzzer: deadly signal`) |
| oom probe saves an oom-* or crash-* file | `crash-adc83b19e793491b1c6ea0fd8b46cd9f32e592fc` (a one-byte input) |
| oom probe log names the out-of-memory failure | `System.OutOfMemoryException` at `SelfTestTargets.Exhaust` |
| replay of the oom file reproduces the failure | plain harness under the heap limit, exit code 134 (`Out of memory.`) |
| the oom probe is inert unless armed | plain harness exit code 0 on the same file |

The replay of all committed corpora with the plain harness (`-Mode Replay -Target All -NoBuild`) in the same session
passed: 98, 86, 29, and 70 inputs for `collection`, `face`, `families`, and `file`, no failure.

What the self-test does **not** show: a crash that only coverage-guided mutation can reach (the campaign covers that),
and an `oom-*` artifact of the driver itself (the heap limit above is the mechanism that works for a .NET target). The
scheduled workflow (`.github/workflows/fuzz.yaml`) runs the self-test as its own
job on every scheduled and on-demand run and uploads its logs and artifacts as `fuzz-selftest`; a result of the job is
CI evidence, not a ReqStream test result (see `docs/verification/ots/tools/sharpfuzz.md` and `libfuzzer.md`).
