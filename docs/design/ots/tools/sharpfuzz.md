## SharpFuzz OTS Design

SharpFuzz is a pair of OTS items that let .NET code be fuzzed: the `SharpFuzz.CommandLine` dotnet tool (command
`sharpfuzz`), which instruments assemblies, and the `SharpFuzz` library, which runs a fuzz target inside the process
that the fuzzing driver starts.

### Purpose

The `FontFace` factories read font files of any origin with the library's own code (the table directory, the collection
header, and the `head`, `maxp`, `hhea`, `name`, `OS/2`, `post`, and `cmap` tables). SharpFuzz lets a coverage-guided
fuzzer (see LibFuzzer) see which branches of that code an input reaches, so that the fuzzer can steer toward inputs that
crash, hang, or exhaust the memory of a reader.

### Features Used

- **Assembly instrumentation** (`dotnet sharpfuzz <assembly>`): rewrites an assembly in place so that it reports the
  branches it executes. It is applied to `DemaConsulting.Fonts.dll`.
- **LibFuzzer entry point** (`SharpFuzz.Fuzzer.LibFuzzer.Run`): called once by the fuzz harness; it reads each generated
  input from the driver and passes it to the fuzz target as a span of bytes. An exception that escapes the target ends
  the process, which is how the driver recognizes a crash.

### Integration Pattern

The fuzz harness (`fuzz/DemaConsulting.Fonts.Fuzz`) is an executable outside the solution and outside the project roots
of `build.ps1`, so the build and the test runs never see it. It references the `SharpFuzz` package, at a plain (minimum)
version, and the core library project. The package reference is the only place where SharpFuzz appears in code: the fuzz
targets (`fuzz/.../Targets`) are plain functions of an array of bytes that use only the public API of the library, so
the core test project also compiles them and replays the committed seeds there without SharpFuzz, on every test
framework.

The `sharpfuzz` tool (`sharpfuzz.commandline`) is kept at the same version in `.config/dotnet-tools.json`; the single
NuGet Dependabot entry covers the repository root and the harness, and its one group bumps both together.
`fuzz/run.ps1` publishes the harness,
copies the published folder, and instruments the copy:

1. Every library is instrumented except the harness assembly itself, `SharpFuzz*.dll`, `dnlib.dll`, and the `System.*`
   and `Microsoft.*` assemblies. **The assembly that holds the `LibFuzzer.Run` call must never be instrumented**: doing
   so crashes the process at start-up. The code under test is therefore in a separate assembly, and the targets in the
   harness only call it. A failure to instrument `DemaConsulting.Fonts.dll` stops the run, because a fuzz run over code
   that reports no coverage is blind.
2. The un-instrumented copy is kept for the replay mode, which needs no fuzzer.

The libFuzzer driver runs the instrumented harness as a child process (`--target_path=dotnet`), so its memory is not the
memory that the driver's `-rss_limit_mb` measures. `fuzz/run.ps1` therefore caps the managed memory of the target with
`DOTNET_GCHeapHardLimit` (1.5 GiB): a runaway allocation becomes an `OutOfMemoryException` that escapes the target and
is the crash signal. Native memory of the target is not capped. The self-test demonstrates this chain (probe
`selftest-oom`; see *LibFuzzer Verification*). The script also runs one target per call, on one core
and at the lowest priority, because the machine is usually shared (see *Running one target, with the guardrails* in
`fuzz/README.md`).

The replay mode (`replay {target} {path}...`) runs each input once, with no fuzzer, through `Targets/CorpusReplay.cs`,
which the replay tests of the core test project also compile, so one implementation is under test. It enforces no time
limit, because tests never depend on the clock; the `-timeout` of the driver finds a hang.

The instrumentation is proven, not assumed, by `fuzz/run.ps1 -Mode SelfTest` (CI job `Fuzz self-test` of the scheduled
workflow): the driver runs the instrumented `face` target and must report nonzero coverage features, and the same target
without instrumentation must report fewer (the negative control); see *SharpFuzz Verification*.

The project is built with `-p:TargetFrameworks=net10.0` because the core library multi-targets `netstandard2.0`,
`net10.0`, and `net11.0`, and a machine without the .NET 11 SDK cannot restore it otherwise. SharpFuzz is a build-time
and test-time tool of the repository only; it is never part of a package.
