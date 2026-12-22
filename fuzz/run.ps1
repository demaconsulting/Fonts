#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Builds, instruments, and runs ONE DemaConsulting.Fonts fuzz target (SharpFuzz + libFuzzer), or replays the corpora.

.DESCRIPTION
    Run 'pwsh ./fuzz/run.ps1 -Help' for the usage. The workflow, the targets, the guardrails, and the triage of a
    finding are described in fuzz/README.md. The script works from any directory.

    Fuzz mode steps: (1) restore the pinned 'sharpfuzz' tool; (2) publish the harness to fuzz/bin/plain with
    -p:TargetFrameworks=net10.0 (mandatory: the core library multi-targets netstandard2.0 and net8.0 to net11.0, and a
    machine without the .NET 11 SDK cannot restore it otherwise); (3) copy it to fuzz/bin/instrumented and instrument
    every library except the harness itself, SharpFuzz, dnlib and the System.* assemblies (the assembly with the
    libFuzzer loop must never be instrumented); (4) download the pinned libfuzzer-dotnet release into fuzz/.tools and
    verify its SHA-256; (5) run libFuzzer on the target with a working corpus under fuzz/work/corpus/<target> that
    starts from the committed seeds in fuzz/corpus/<target>, under the guardrails below; (6) report every crash
    artifact with the command that replays it.

    GUARDRAILS (strict, because the machine that runs this is often shared by many agents and builds):
      - ONE target per run. Fuzz mode refuses 'All'. Run targets one after the other, never side by side.
      - libFuzzer runs with -jobs=1 -workers=1 (one fuzzing process, one worker), -rss_limit_mb=2048, -timeout=10
        seconds per input, and -max_total_time (default 180 seconds).
      - Windows: the process is set to Idle priority with ProcessorAffinity = 1 (one core) before the driver starts,
        so the driver and the target process it starts inherit both. Linux and WSL: the driver runs under
        'nice -n 19 taskset -c 0'.
      - The managed heap of the target is capped (DOTNET_GCHeapHardLimit, 1.5 GiB), so a runaway allocation is an
        exception (a crash artifact) instead of a stalled machine.
      - Never run it while a build or a test run is in progress. The script builds first and fuzzes afterwards, in
        sequence; it only warns when it sees another build.
    -Unthrottled lifts the priority and the one-core limit. It exists for the scheduled workflow, which owns its
    runner; never use it on a shared machine.

    SelfTest mode (-Mode SelfTest) is the evidence that the tool chain works end to end; it fuzzes nothing of value.
    It builds and instruments the harness, then (a) runs libFuzzer for a few seconds on the 'face' target and asserts
    exit code 0 and nonzero coverage features ('cov:' and 'ft:' in the driver log), with an uninstrumented run as a
    negative control; (b) runs the deliberate-crash probe 'selftest-crash' (armed by FONTS_FUZZ_SELFTEST=1, inert
    otherwise) and asserts that the driver exits nonzero and saves a crash-* file, then replays that file with the
    plain harness and asserts that the failure reproduces (and that the same file is harmless when the probe is not
    armed); (c) runs the deliberate-hang probe 'selftest-timeout' and asserts a timeout-* file; (d) runs the
    deliberate-out-of-memory probe 'selftest-oom' (an allocation that the input sizes beyond the .NET heap limit of the
    guardrails) and asserts a nonzero exit, an oom-* or crash-* file, an OutOfMemoryException in the driver log, and a
    replay of the file under the same heap limit that fails the same way when armed and passes when not. Every check is
    printed
    as PASS or FAIL, the summary is written to <WorkDir>/selftest/summary.md and to the step summary, and the exit code
    is 1 when any check fails. The probes are not targets: they are not listed, have no corpus, and are not part of the
    replay tests.
#>
[CmdletBinding()]
param(
    [string]$Target,
    [Alias('Duration')]
    [int]$MaxTotalTime = 180,
    [ValidateSet('Fuzz', 'Replay', 'Build', 'List', 'SelfTest')]
    [string]$Mode = 'Fuzz',
    [int]$MaxLen = 0,
    [string]$WorkDir,
    [string]$LibFuzzerPath,
    [string[]]$Instrument,
    [switch]$NoBuild,
    [switch]$Unthrottled,
    [switch]$Help
)

$ErrorActionPreference = 'Stop'

# The libFuzzer driver release that is downloaded; the assets are verified against these SHA-256 hashes
$LibFuzzerTag = 'v2025.05.02.0904'
$LibFuzzerAssets = @{
    Linux   = @{ Name = 'libfuzzer-dotnet-ubuntu'; Sha256 = 'C2C2A90D94C409A4AF339A0D4F244E0442C5A5D249BE0F1252BA07871F285958' }
    Windows = @{ Name = 'libfuzzer-dotnet-windows.exe'; Sha256 = '17AF5B3F6FF4D2C57B44B9A35C13051B570EB66F0557D00015DF3832709050BF' }
}

# The libFuzzer limits (the guardrails): one process, one worker, an input is a hang after 10 seconds, the driver stops
# at 2 GiB, and the .NET heap of the target is capped so a runaway allocation is an exception instead of a stalled machine
$HangTimeoutSeconds = 10
$RssLimitMb = 2048
$HeapHardLimit = '0x60000000'

# The assemblies of the publish folder that may fail to instrument because they hold no instrumentable IL (for example a
# resource-only or ready-to-run image); every other assembly that is not under test must instrument too. Empty today.
$NotInstrumentable = @()

# The longest input per target, in bytes: 128 KiB for the three font readers (the largest seed is about 85 KB) and 4 KiB
# for the text parser of the family lists (the longest seed is a few hundred bytes)
$MaxLenByTarget = @{ face = 131072; collection = 131072; file = 131072; families = 4096 }

# The dictionary that every target of the font readers shares, used when a target has no dictionary of its own
$DefaultDictionary = 'sfnt.dict'

function Show-Usage {
    @'
run.ps1 - build, instrument, and run ONE DemaConsulting.Fonts fuzz target (SharpFuzz + libFuzzer).

  -Target <name>        The fuzz target: face collection file families (-Mode List prints them). Required for Fuzz mode,
                        which runs ONE target per call; Replay mode also accepts All.
  -Mode <mode>          Fuzz (default): fuzz with libFuzzer, then report crash artifacts.
                        Replay: run the committed seeds and any saved crashes once, with no fuzzer (any OS).
                        Build: only build and instrument the harness.   List: print the target names.
                        SelfTest: prove that instrumentation, driver, and crash/hang/out-of-memory artifacts work (about
                        3 minutes;
                        no -Target; see the SelfTest section of fuzz/README.md).
  -MaxTotalTime <sec>   Fuzzing time (libFuzzer -max_total_time), default 180. Alias: -Duration.
  -MaxLen <bytes>       Override the longest input (default 128 KiB for the font readers, 4 KiB for families).
  -WorkDir <folder>     Working corpus, crash artifacts, and log (default fuzz/work).
  -LibFuzzerPath <exe>  Use this libfuzzer-dotnet instead of downloading the pinned release.
  -Instrument <dlls>    File names to instrument instead of every library (for example DemaConsulting.Fonts.dll).
  -NoBuild              Reuse the existing fuzz/bin/plain and fuzz/bin/instrumented.
  -Unthrottled          CI only: do not lower the priority or limit the run to one core. Never on a shared machine.
  -Help                 Print this text and exit 0.

GUARDRAILS (always on; this machine is shared): one target per run; libFuzzer -jobs=1 -workers=1 -rss_limit_mb=2048
-timeout=10; Idle priority and ProcessorAffinity=1 on Windows, 'nice -n 19 taskset -c 0' on Linux and WSL; the .NET heap
of the target capped at 1.5 GiB. Never run it at the same time as a build or a test run.

Exit code 0: no crash; 1: a crash, hang, or out-of-memory artifact was saved or the run failed.
Examples:
  pwsh ./fuzz/run.ps1 -Mode Replay -Target All
  pwsh ./fuzz/run.ps1 -Target face -MaxTotalTime 30
  pwsh ./fuzz/run.ps1 -Mode Build
  pwsh ./fuzz/run.ps1 -Mode SelfTest
See fuzz/README.md for the approach, the triage of a finding, and the manual commands.
'@ | Write-Host
}

if ($Help) {
    Show-Usage
    exit 0
}

$FuzzRoot = $PSScriptRoot
$RepoRoot = Split-Path $FuzzRoot -Parent
$Project = Join-Path $FuzzRoot 'DemaConsulting.Fonts.Fuzz/DemaConsulting.Fonts.Fuzz.csproj'
$AssemblyFile = 'DemaConsulting.Fonts.Fuzz.dll'
$OutPlain = Join-Path $FuzzRoot 'bin/plain'
$OutInstrumented = Join-Path $FuzzRoot 'bin/instrumented'
$ToolsDir = Join-Path $FuzzRoot '.tools'
$CorpusDir = Join-Path $FuzzRoot 'corpus'
$DictDir = Join-Path $FuzzRoot 'dict'
if (-not $WorkDir) { $WorkDir = Join-Path $FuzzRoot 'work' }
$WorkDir = [System.IO.Path]::GetFullPath($WorkDir)

function Invoke-Checked {
    # Runs a native command and stops the script when it fails
    param([string]$What, [scriptblock]$Command)
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "$What failed with exit code $LASTEXITCODE" }
}

function Build-Harness {
    # Publishes the harness, and for fuzzing also an instrumented copy; the property is needed on an SDK-10-only machine
    param([bool]$WithInstrumentation)

    Write-Host "Building the fuzz harness (net10.0)..."
    Remove-Item $OutPlain -Recurse -Force -ErrorAction SilentlyContinue
    Invoke-Checked 'dotnet publish' { dotnet publish $Project -c Release -p:TargetFrameworks=net10.0 -o $OutPlain --nologo -v quiet }
    if (-not $WithInstrumentation) { return }

    Write-Host "Instrumenting the libraries under test..."
    Push-Location $RepoRoot
    try {
        Invoke-Checked 'dotnet tool restore' { dotnet tool restore | Out-Null }
        Remove-Item $OutInstrumented -Recurse -Force -ErrorAction SilentlyContinue
        Copy-Item $OutPlain $OutInstrumented -Recurse

        # Never instrument the entry assembly (it holds the libFuzzer loop: instrumenting it crashes the process at
        # start-up), SharpFuzz itself, dnlib, or the framework
        $excluded = @($AssemblyFile, 'dnlib.dll', 'SharpFuzz.CommandLine.dll', 'SharpFuzz.Common.dll', 'SharpFuzz.dll')
        $candidates = Get-ChildItem $OutInstrumented -File -Filter '*.dll' |
            Where-Object { $_.Name -notin $excluded -and $_.Name -notlike 'System.*' -and $_.Name -notlike 'Microsoft.*' }
        if ($Instrument) { $candidates = $candidates | Where-Object { $_.Name -in $Instrument } }

        $names = $candidates | ForEach-Object { $_.Name }
        if ($names -notcontains 'DemaConsulting.Fonts.dll') { throw 'DemaConsulting.Fonts.dll is not among the libraries to instrument' }
        $results = $candidates | ForEach-Object {
            dotnet sharpfuzz $_.FullName *> $null
            [pscustomobject]@{ Name = $_.Name; Exit = $LASTEXITCODE }
        }
        $failed = @($results | Where-Object { $_.Exit -ne 0 } | ForEach-Object { $_.Name })
        Write-Host "Instrumented $(@($results).Count - $failed.Count) assemblies."

        # A fuzz run over code that reports no coverage is blind, so a failure to instrument an assembly under test stops
        # the run. Only an assembly that is expected to have no instrumentable IL may fail; the allow-list is explicit.
        $required = $failed | Where-Object { $_ -like 'DemaConsulting.Fonts*.dll' }
        if ($required) { throw "These assemblies under test could not be instrumented: $($required -join ', ')" }
        $unexpected = $failed | Where-Object { $_ -notin $NotInstrumentable }
        if ($unexpected) { throw "These assemblies could not be instrumented and are not on the allow-list (`$NotInstrumentable in fuzz/run.ps1): $($unexpected -join ', ')" }
        if ($failed) { Write-Host "Not instrumentable (allow-listed, no IL to cover): $($failed -join ', ')" }
    }
    finally {
        Pop-Location
    }
}

function Get-TargetNames {
    # Asks the built harness for its target names
    $names = & dotnet (Join-Path $OutPlain $AssemblyFile) list
    if ($LASTEXITCODE -ne 0) { throw 'The harness could not list its targets' }
    return @($names)
}

function Get-LibFuzzer {
    # Returns the path of libfuzzer-dotnet: the given one, or the pinned release downloaded and verified
    if ($LibFuzzerPath) { return $LibFuzzerPath }

    $asset = if ($IsWindows) { $LibFuzzerAssets.Windows } elseif ($IsLinux) { $LibFuzzerAssets.Linux } else { throw 'Fuzz mode runs on Linux and Windows only; use -Mode Replay on this platform' }
    $path = Join-Path $ToolsDir $asset.Name
    $valid = (Test-Path $path) -and ((Get-FileHash $path -Algorithm SHA256).Hash -eq $asset.Sha256)
    if (-not $valid) {
        Write-Host "Downloading $($asset.Name) $LibFuzzerTag..."
        New-Item -ItemType Directory -Force $ToolsDir | Out-Null
        Invoke-WebRequest "https://github.com/Metalnem/libfuzzer-dotnet/releases/download/$LibFuzzerTag/$($asset.Name)" -OutFile $path
        $actual = (Get-FileHash $path -Algorithm SHA256).Hash
        if ($actual -ne $asset.Sha256) {
            Remove-Item $path -Force
            throw "The downloaded $($asset.Name) has SHA-256 $actual, expected $($asset.Sha256)"
        }
    }

    if ($IsLinux) { chmod +x $path }
    return $path
}

function Test-OtherBuildRunning {
    # Best effort: another build or test run on this machine competes with the fuzzer for the one core it is given
    try {
        $busy = Get-Process -Name 'MSBuild', 'msbuild', 'csc', 'cl' -ErrorAction SilentlyContinue
        if ($busy) { Write-Warning "MSBuild or a compiler process exists ($(($busy | Select-Object -ExpandProperty Name -Unique) -join ', ')); if a build is really running, stop the fuzzer: fuzzing and building should not overlap." }
    }
    catch {
        Write-Verbose "The build check was skipped: $($_.Exception.Message)"
    }
}

function Set-Guardrails {
    # Windows: Idle priority and one core for this process; the driver and the target process it starts inherit both.
    # Linux: nothing to do here, the driver is started under nice and taskset (see Invoke-Fuzz).
    if ($Unthrottled) {
        Write-Host 'Guardrails: -Unthrottled (priority and affinity are not limited; CI runners only).'
        return
    }

    if ($IsWindows) {
        $self = [System.Diagnostics.Process]::GetCurrentProcess()
        $self.PriorityClass = [System.Diagnostics.ProcessPriorityClass]::Idle
        $self.ProcessorAffinity = [IntPtr]1
        Write-Host "Guardrails: Idle priority, ProcessorAffinity=$($self.ProcessorAffinity) (one core), inherited by the driver and the target."
    }
    else {
        Write-Host "Guardrails: 'nice -n 19 taskset -c 0'."
    }
}

function Get-CrashArtifacts {
    # The files libFuzzer saved during this run for a crash, a leak, an out-of-memory input, and a hang; the files of an
    # earlier run stay in the folder and are not a result of this one
    param([string]$Folder, [datetime]$Since)
    if (-not (Test-Path $Folder)) { return @() }
    return @(Get-ChildItem $Folder -File | Where-Object { $_.Name -match '^(crash|leak|oom|timeout)-' -and $_.LastWriteTime -ge $Since })
}

function Invoke-Replay {
    # Replays the committed seeds and any saved crashes of a target with the plain harness; returns the exit code
    param([string]$Name)
    # The committed seeds (including the regression seeds of fixed findings), the committed open findings
    # (fuzz/crashes/<target>, which still fail until they are fixed), and the crashes of the last fuzz run
    $inputs = @((Join-Path $CorpusDir $Name))
    foreach ($folder in @((Join-Path $FuzzRoot "crashes/$Name"), (Join-Path $WorkDir "crashes/$Name"))) {
        if (Test-Path $folder) { $inputs += $folder }
    }
    & dotnet (Join-Path $OutPlain $AssemblyFile) replay $Name @inputs | Out-Host
    return $LASTEXITCODE
}

function Invoke-Fuzz {
    # Fuzzes one target with libFuzzer; returns an object with the exit code, the log path, and the crash artifacts
    param([string]$Name, [string]$LibFuzzer)

    $workCorpus = Join-Path $WorkDir "corpus/$Name"
    $crashes = Join-Path $WorkDir "crashes/$Name"
    $log = Join-Path $WorkDir "$Name.log"
    New-Item -ItemType Directory -Force $workCorpus, $crashes | Out-Null
    Copy-Item (Join-Path $CorpusDir $Name '*') $workCorpus -Force

    $length = if ($MaxLen -gt 0) { $MaxLen } else { $MaxLenByTarget[$Name] }
    $arguments = @(
        '-jobs=1', '-workers=1',
        "-max_total_time=$MaxTotalTime", "-timeout=$HangTimeoutSeconds", "-rss_limit_mb=$RssLimitMb", "-max_len=$length",
        "-artifact_prefix=$crashes$([System.IO.Path]::DirectorySeparatorChar)")
    $dictionary = Join-Path $DictDir "$Name.dict"
    if (-not (Test-Path $dictionary)) { $dictionary = Join-Path $DictDir $DefaultDictionary }
    if (Test-Path $dictionary) { $arguments += "-dict=$dictionary" }
    $arguments += @('--target_path=dotnet', "--target_arg=$(Join-Path $OutInstrumented $AssemblyFile)", $workCorpus, (Join-Path $CorpusDir $Name))

    # On Linux the limits are the command prefix; on Windows they were set on this process by Set-Guardrails
    $command = @($LibFuzzer)
    if ($IsLinux -and -not $Unthrottled) { $command = @('nice', '-n', '19', 'taskset', '-c', '0', $LibFuzzer) }

    Write-Host "Fuzzing target '$Name' for $MaxTotalTime s (max input $length bytes; one job, one worker; timeout $HangTimeoutSeconds s; rss limit $RssLimitMb MB)..."
    $started = (Get-Date).AddSeconds(-1)
    $env:FONTS_FUZZ_TARGET = $Name
    $env:DOTNET_GCHeapHardLimit = $HeapHardLimit
    $env:DOTNET_gcConcurrent = '0'

    # libFuzzer in jobs mode writes its job log (fuzz-0.log) to the current folder, so work in the work folder
    Push-Location $WorkDir
    $invocation = @($command | Select-Object -Skip 1) + $arguments
    try {
        & $command[0] @invocation 2>&1 | Tee-Object -FilePath $log | ForEach-Object { if ($_ -match 'pulse|DONE|ERROR|crash|timeout|oom|Test unit written') { Write-Host $_ } }
        $exit = $LASTEXITCODE
    }
    finally {
        Pop-Location
        Remove-Item Env:FONTS_FUZZ_TARGET, Env:DOTNET_GCHeapHardLimit, Env:DOTNET_gcConcurrent -ErrorAction SilentlyContinue
    }

    return [pscustomobject]@{ Name = $Name; Exit = $exit; Log = $log; Crashes = Get-CrashArtifacts $crashes $started }
}

function Write-Summary {
    # Writes the outcome of the fuzz run to the console and, in GitHub Actions, to the step summary
    param($Result)
    $lines = @('| Target | Executions | Coverage | Crashes |', '| :--- | ---: | :--- | ---: |')
    $last = Get-Content $Result.Log | Where-Object { $_ -match '^#\d+' } | Select-Object -Last 1
    $executions = if ($last -match '^#(\d+)') { $Matches[1] } else { 'n/a' }
    $coverage = if ($last -match '(cov: \d+ ft: \d+)') { $Matches[1] } else { 'n/a' }
    $lines += "| $($Result.Name) | $executions | $coverage | $(@($Result.Crashes).Count) |"
    $lines | ForEach-Object { Write-Host $_ }
    if ($env:GITHUB_STEP_SUMMARY) { $lines | Add-Content $env:GITHUB_STEP_SUMMARY }
}

function Invoke-LibFuzzerProbe {
    # Runs the driver once, under the guardrails, with an explicit assembly, corpus folders, and extra environment, and
    # returns the exit code, the log, the crash artifacts, and the last coverage the driver reported. Used by the
    # self-test; Invoke-Fuzz is the normal fuzz run.
    param(
        [string]$Label,
        [string]$Name,
        [string]$LibFuzzer,
        [string]$Assembly,
        [int]$Seconds,
        [string[]]$SeedFolders = @(),
        [hashtable]$ExtraEnvironment = @{}
    )

    $folder = Join-Path $WorkDir "selftest/$Label"
    Remove-Item $folder -Recurse -Force -ErrorAction SilentlyContinue
    $workCorpus = Join-Path $folder 'corpus'
    $crashes = Join-Path $folder 'crashes'
    $log = Join-Path $folder 'run.log'
    New-Item -ItemType Directory -Force $workCorpus, $crashes | Out-Null
    foreach ($seeds in $SeedFolders) { Copy-Item (Join-Path $seeds '*') $workCorpus -Force }

    $length = if ($MaxLenByTarget.ContainsKey($Name)) { $MaxLenByTarget[$Name] } else { 4096 }
    $arguments = @(
        '-jobs=1', '-workers=1',
        "-max_total_time=$Seconds", "-timeout=$HangTimeoutSeconds", "-rss_limit_mb=$RssLimitMb", "-max_len=$length",
        "-artifact_prefix=$crashes$([System.IO.Path]::DirectorySeparatorChar)")
    $dictionary = Join-Path $DictDir "$Name.dict"
    if (-not (Test-Path $dictionary)) { $dictionary = Join-Path $DictDir $DefaultDictionary }
    if ($MaxLenByTarget.ContainsKey($Name) -and (Test-Path $dictionary)) { $arguments += "-dict=$dictionary" }
    $arguments += @('--target_path=dotnet', "--target_arg=$Assembly", $workCorpus)

    $command = @($LibFuzzer)
    if ($IsLinux -and -not $Unthrottled) { $command = @('nice', '-n', '19', 'taskset', '-c', '0', $LibFuzzer) }

    $started = (Get-Date).AddSeconds(-1)
    $names = @('FONTS_FUZZ_TARGET', 'DOTNET_GCHeapHardLimit', 'DOTNET_gcConcurrent') + @($ExtraEnvironment.Keys)
    $env:FONTS_FUZZ_TARGET = $Name
    $env:DOTNET_GCHeapHardLimit = $HeapHardLimit
    $env:DOTNET_gcConcurrent = '0'
    foreach ($key in $ExtraEnvironment.Keys) { Set-Item "Env:$key" $ExtraEnvironment[$key] }

    Push-Location $folder
    $invocation = @($command | Select-Object -Skip 1) + $arguments
    try {
        & $command[0] @invocation 2>&1 | Tee-Object -FilePath $log | ForEach-Object { if ($_ -match 'INITED|DONE|ERROR|timeout|crash|Test unit written') { Write-Host "  $_" } }
        $exit = $LASTEXITCODE
    }
    finally {
        Pop-Location
        foreach ($key in $names) { Remove-Item "Env:$key" -ErrorAction SilentlyContinue }
    }

    $last = Get-Content $log | Where-Object { $_ -match 'cov: (\d+) ft: (\d+)' } | Select-Object -Last 1
    $coverage = if ($last -match 'cov: (\d+) ft: (\d+)') { [pscustomobject]@{ Cov = [int]$Matches[1]; Ft = [int]$Matches[2] } } else { [pscustomobject]@{ Cov = 0; Ft = 0 } }
    return [pscustomobject]@{ Exit = $exit; Log = $log; Coverage = $coverage; Crashes = Get-CrashArtifacts $crashes $started }
}

function Invoke-SelfTest {
    # Proves, with a few short libFuzzer runs, that the instrumentation reports coverage to the driver and that the driver
    # detects, saves, and reproduces a crash, a hang, and an out-of-memory failure. Returns 0 when every check passes, 1 otherwise.
    param([string]$LibFuzzer)

    $checks = [System.Collections.Generic.List[object]]::new()
    function Add-Check {
        param([string]$Name, [bool]$Passed, [string]$Detail)
        $checks.Add([pscustomobject]@{ Name = $Name; Passed = $Passed; Detail = $Detail })
        Write-Host "$(if ($Passed) { 'PASS' } else { 'FAIL' }) $Name - $Detail"
    }

    $instrumented = Join-Path $OutInstrumented $AssemblyFile
    $plain = Join-Path $OutPlain $AssemblyFile
    $seconds = [Math]::Min($MaxTotalTime, 15)
    $faceSeeds = Join-Path $CorpusDir 'face'

    # (a) the instrumentation reports coverage to the driver: nonzero features and a clean exit on a real target
    Write-Host "SelfTest (a): the instrumented 'face' target for $seconds s..."
    $fuzz = Invoke-LibFuzzerProbe -Label 'instrumented-face' -Name 'face' -LibFuzzer $LibFuzzer -Assembly $instrumented -Seconds $seconds -SeedFolders $faceSeeds
    Add-Check 'instrumented run exits 0' ($fuzz.Exit -eq 0) "libFuzzer exit code $($fuzz.Exit)"
    Add-Check 'instrumented run saves no artifact' (@($fuzz.Crashes).Count -eq 0) "$(@($fuzz.Crashes).Count) artifact(s)"
    Add-Check 'instrumented run reports coverage' ($fuzz.Coverage.Cov -gt 0 -and $fuzz.Coverage.Ft -gt 0) "cov: $($fuzz.Coverage.Cov) ft: $($fuzz.Coverage.Ft)"

    # negative control: the same target without instrumentation must report less, so that the check above can fail
    Write-Host "SelfTest (a, control): the plain 'face' target for 5 s..."
    $control = Invoke-LibFuzzerProbe -Label 'plain-face' -Name 'face' -LibFuzzer $LibFuzzer -Assembly $plain -Seconds 5 -SeedFolders $faceSeeds
    Add-Check 'uninstrumented control reports less coverage' ($control.Coverage.Ft -lt $fuzz.Coverage.Ft) "plain ft: $($control.Coverage.Ft), instrumented ft: $($fuzz.Coverage.Ft)"

    # (b) a crash: the driver exits nonzero and saves crash-*, and the plain harness reproduces it from that file
    Write-Host "SelfTest (b): the deliberate crash probe..."
    $arm = @{ FONTS_FUZZ_SELFTEST = '1' }
    $crash = Invoke-LibFuzzerProbe -Label 'crash' -Name 'selftest-crash' -LibFuzzer $LibFuzzer -Assembly $instrumented -Seconds 20 -ExtraEnvironment $arm
    $crashFile = @($crash.Crashes | Where-Object { $_.Name -like 'crash-*' })[0]
    Add-Check 'crash probe exits nonzero' ($crash.Exit -ne 0) "libFuzzer exit code $($crash.Exit)"
    Add-Check 'crash probe saves a crash-* file' ($null -ne $crashFile) "$(if ($crashFile) { $crashFile.Name } else { 'none' })"
    if ($crashFile) {
        $env:FONTS_FUZZ_SELFTEST = '1'
        $armed = (& dotnet $plain replay selftest-crash $crashFile.FullName 2>&1 | Out-String)
        $armedExit = $LASTEXITCODE
        Remove-Item Env:FONTS_FUZZ_SELFTEST
        Add-Check 'replay of the crash file reproduces the failure' ($armedExit -ne 0 -and $armed -match 'deliberate failure') "plain harness exit code $armedExit"
        $inert = (& dotnet $plain replay selftest-crash $crashFile.FullName 2>&1 | Out-String)
        Add-Check 'the probe is inert unless armed' ($LASTEXITCODE -eq 0) "plain harness exit code $LASTEXITCODE without FONTS_FUZZ_SELFTEST"
    }

    # (c) a hang: the driver stops the input after the time limit and saves timeout-*
    Write-Host "SelfTest (c): the deliberate hang probe (libFuzzer time limit $HangTimeoutSeconds s)..."
    $hang = Invoke-LibFuzzerProbe -Label 'timeout' -Name 'selftest-timeout' -LibFuzzer $LibFuzzer -Assembly $instrumented -Seconds 60 -ExtraEnvironment $arm
    $hangFile = @($hang.Crashes | Where-Object { $_.Name -like 'timeout-*' })[0]
    Add-Check 'hang probe exits nonzero' ($hang.Exit -ne 0) "libFuzzer exit code $($hang.Exit)"
    Add-Check 'hang probe saves a timeout-* file' ($null -ne $hangFile) "$(if ($hangFile) { $hangFile.Name } else { 'none' })"

    # (d) memory exhaustion: an allocation that the input drives past the .NET heap limit of the guardrails is an
    # OutOfMemoryException that ends the target process; the driver exits nonzero and saves the input (oom-* when the
    # driver itself exceeded -rss_limit_mb, else crash-*), and the log names the out-of-memory failure of the target
    Write-Host "SelfTest (d): the deliberate out-of-memory probe (heap limit $HeapHardLimit, driver rss limit $RssLimitMb MB)..."
    $oom = Invoke-LibFuzzerProbe -Label 'oom' -Name 'selftest-oom' -LibFuzzer $LibFuzzer -Assembly $instrumented -Seconds 60 -ExtraEnvironment $arm
    $oomFile = @($oom.Crashes | Where-Object { $_.Name -like 'oom-*' -or $_.Name -like 'crash-*' })[0]
    $oomLog = (Get-Content $oom.Log | Out-String)
    Add-Check 'oom probe exits nonzero' ($oom.Exit -ne 0) "libFuzzer exit code $($oom.Exit)"
    Add-Check 'oom probe saves an oom-* or crash-* file' ($null -ne $oomFile) "$(if ($oomFile) { $oomFile.Name } else { 'none' })"
    Add-Check 'oom probe log names the out-of-memory failure' ($oomLog -match 'OutOfMemoryException|out-of-memory|out of memory') "$(if ($oomLog -match 'System\.OutOfMemoryException') { 'System.OutOfMemoryException' } elseif ($oomLog -match 'out-of-memory|out of memory') { 'out-of-memory marker' } else { 'no marker' })"
    if ($oomFile) {
        # The replay runs under the same heap limit as the fuzz run (the limit is part of the guardrails, and the plain
        # harness does not set it), so the same allocation fails the same way
        $env:FONTS_FUZZ_SELFTEST = '1'
        $env:DOTNET_GCHeapHardLimit = $HeapHardLimit
        $armedOom = (& dotnet $plain replay selftest-oom $oomFile.FullName 2>&1 | Out-String)
        $armedOomExit = $LASTEXITCODE
        Remove-Item Env:FONTS_FUZZ_SELFTEST, Env:DOTNET_GCHeapHardLimit
        Add-Check 'replay of the oom file reproduces the failure' ($armedOomExit -ne 0 -and $armedOom -match 'OutOfMemoryException|Out of memory') "plain harness exit code $armedOomExit ($(($armedOom -split '\r?\n' | Where-Object { $_.Trim() } | Select-Object -First 1)))"
        $env:DOTNET_GCHeapHardLimit = $HeapHardLimit
        $inertOom = (& dotnet $plain replay selftest-oom $oomFile.FullName 2>&1 | Out-String)
        $inertOomExit = $LASTEXITCODE
        Remove-Item Env:DOTNET_GCHeapHardLimit
        Add-Check 'the oom probe is inert unless armed' ($inertOomExit -eq 0) "plain harness exit code $inertOomExit without FONTS_FUZZ_SELFTEST"
    }

    $lines = @('| Check | Result | Detail |', '| :--- | :--- | :--- |')
    $lines += $checks | ForEach-Object { "| $($_.Name) | $(if ($_.Passed) { 'PASS' } else { 'FAIL' }) | $($_.Detail) |" }
    $summary = Join-Path $WorkDir 'selftest/summary.md'
    $lines | Set-Content $summary
    if ($env:GITHUB_STEP_SUMMARY) { @('### Fuzz self-test') + $lines | Add-Content $env:GITHUB_STEP_SUMMARY }
    Write-Host "Summary: $summary"
    return $(if ($checks | Where-Object { -not $_.Passed }) { 1 } else { 0 })
}

# --- main ---

if ($MaxTotalTime -lt 1) { Write-Host 'Error: -MaxTotalTime must be at least 1 second.'; Show-Usage; exit 1 }
if ($Mode -eq 'Fuzz' -and -not $Target) { Write-Host 'Error: -Target is required: Fuzz mode runs one target per call.'; Show-Usage; exit 1 }
if ($Mode -eq 'Fuzz' -and $Target -eq 'All') { Write-Host "Error: Fuzz mode runs ONE target per call (this machine is shared); run the targets one after the other."; Show-Usage; exit 1 }
if ($IsLinux -and $FuzzRoot.StartsWith('/mnt/')) {
    Write-Warning 'The repository is on a Windows drive mounted into WSL; builds and fuzzing are very slow there. Clone it on the WSL file system.'
}

if (-not $NoBuild) { Build-Harness -WithInstrumentation ($Mode -in 'Fuzz', 'Build', 'SelfTest') }
if (-not (Test-Path (Join-Path $OutPlain $AssemblyFile))) { throw "The harness is not built: run without -NoBuild (expected $OutPlain)" }

$known = Get-TargetNames
if ($Mode -eq 'List') {
    $known | Write-Host
    exit 0
}

if ($Mode -eq 'Build') {
    Write-Host "Built: $OutPlain and $OutInstrumented"
    exit 0
}

if ($Mode -eq 'SelfTest') {
    $libFuzzer = Get-LibFuzzer
    if (-not (Test-Path (Join-Path $OutInstrumented $AssemblyFile))) {
        throw "The instrumented harness is not built: run without -NoBuild (expected $OutInstrumented)"
    }

    New-Item -ItemType Directory -Force $WorkDir | Out-Null
    Test-OtherBuildRunning
    Set-Guardrails
    exit (Invoke-SelfTest $libFuzzer)
}

$targets = @(if ($Target -eq 'All') { $known } else { $Target })
$unknown = $targets | Where-Object { $_ -notin $known }
if ($unknown) { Write-Host "Error: unknown target '$($unknown -join ', ')'. Known: $($known -join ', ')"; Show-Usage; exit 1 }

if ($Mode -eq 'Replay') {
    $codes = $targets | ForEach-Object { Invoke-Replay $_ }
    exit $(if ($codes | Where-Object { $_ -ne 0 }) { 1 } else { 0 })
}

$libFuzzer = Get-LibFuzzer
if (-not (Test-Path (Join-Path $OutInstrumented $AssemblyFile))) {
    throw "The instrumented harness is not built: run without -NoBuild (expected $OutInstrumented)"
}

New-Item -ItemType Directory -Force $WorkDir | Out-Null
Test-OtherBuildRunning
Set-Guardrails
$result = Invoke-Fuzz $targets[0] $libFuzzer
Write-Summary $result

$crashed = @($result.Crashes).Count -gt 0 -or $result.Exit -ne 0
if ($crashed) {
    Write-Host "Target '$($result.Name)' failed (libFuzzer exit code $($result.Exit)); log: $($result.Log)"
    $result.Crashes | ForEach-Object {
        Write-Host "  artifact: $($_.FullName)"
        Write-Host "  replay:   dotnet $(Join-Path $OutPlain $AssemblyFile) replay $($result.Name) $($_.FullName)"
    }
}
exit $(if ($crashed) { 1 } else { 0 })
