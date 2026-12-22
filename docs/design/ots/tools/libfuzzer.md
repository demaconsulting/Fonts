## LibFuzzer OTS Design

LibFuzzer, as `libfuzzer-dotnet`, is the driver of the fuzz campaign of the font readers: an executable that embeds the
libFuzzer engine and runs a .NET fuzz target as a child process.

### Purpose

LibFuzzer generates and mutates inputs for the fuzz targets, keeps the inputs that reach new code (using the coverage
that SharpFuzz instrumentation reports), and saves every input that makes a target crash, run too long, or use too much
memory, so that the defect can be reproduced, fixed, and kept as a regression test.

### Features Used

- **Coverage-guided mutation** with a starting corpus (the committed seeds) and an optional dictionary of tokens
  (`fuzz/dict/sfnt.dict`).
- **Crash artifacts**: when the child process dies, the input is saved as `crash-{hash}`; an input that runs longer than
  the time limit is saved as `timeout-{hash}`, and one that exceeds the memory limit as `oom-{hash}`, in the folder
  named by `-artifact_prefix`.
- **Limits**: `-jobs=1 -workers=1` (one fuzzing process), `-timeout` (a hang), `-rss_limit_mb`, `-max_len` (the longest
  input), and `-max_total_time`.
- **Child process protocol**: `--target_path=dotnet --target_arg=<harness dll>`, with the target selected by the
  `FONTS_FUZZ_TARGET` environment variable that the child inherits.

### Integration Pattern

The driver is not a dotnet tool. It is a prebuilt release binary of the libfuzzer-dotnet project, which `fuzz/run.ps1`
downloads into `fuzz/.tools` for the platform it runs on (Linux or Windows), after checking its SHA-256 against a hash
that is pinned in the script together with the release tag. A mismatch deletes the download and stops the script. The
script never executes an unverified binary. An existing binary can be given with `-LibFuzzerPath`.

`fuzz/run.ps1` runs it with strict local guardrails, for one target per call: one job and one worker,
`-rss_limit_mb=2048`, `-timeout=10`, a `-max_total_time` that defaults to 180 seconds, Idle priority and one core on
Windows (the driver and its child process inherit both), and `nice -n 19 taskset -c 0` on Linux.

The scheduled fuzz workflow (`.github/workflows/fuzz.yaml`) runs the script weekly on Linux, for each target on a runner
of its own and with longer runs. It uploads the crash artifacts, the log, and the captured tool versions as workflow
artifacts, and fails the job when an artifact exists. It does not run on pull requests. A saved input is reproduced with
the replay mode of the harness (`replay {target} {file}`), which needs no driver and runs on any platform, and is then
minimized and committed as `fuzz/corpus/{target}/regression-{id}.seed`, which the unit tests replay on every build.

The same workflow also runs the self-test (`fuzz/run.ps1 -Mode SelfTest`, job `Fuzz self-test`): three
deliberate-failure probes of the harness, armed only by the environment variable `FONTS_FUZZ_SELFTEST=1`, make the
driver save a `crash-*` file, a `timeout-*` file, and (for an allocation past the .NET heap limit) a `crash-*` file with
an `OutOfMemoryException` in the log; the crash and the memory files are replayed with the plain harness, and an
instrumented and an uninstrumented run of the `face` target are compared for coverage. It is the evidence that the
driver detects, saves, and reproduces a failure; see *LibFuzzer Verification*. The `oom-*` artifact of the driver is not
what a .NET target produces: the `-rss_limit_mb` of the driver measures the native driver and not its child process, so
memory exhaustion of a target reaches the driver as the death of the child process, through the heap limit of the
guardrails.

LibFuzzer is a tool of the repository only; it is never part of a package.
