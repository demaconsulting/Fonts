using DemaConsulting.Fonts.Fuzz.Targets;

namespace DemaConsulting.Fonts.Fuzz.SelfTest;

/// <summary>
///     The deliberate-failure probes that <c>fuzz/run.ps1 -Mode SelfTest</c> uses to prove that the fuzzing tool chain
///     really detects a crash, a hang, and memory exhaustion and saves the input that caused it.
/// </summary>
/// <remarks>
///     <para>
///         The probes are not fuzz targets of the library: they exercise no library code, have no corpus folder, are not
///         listed by the <c>list</c> command, and are not compiled into the replay tests (this folder is outside
///         <c>Targets</c>, whose source files the test project links). A probe does nothing at all unless the
///         <see cref="EnableVariable"/> environment variable is <c>1</c>, so no normal fuzz run, replay, or test can reach
///         the failure.
///     </para>
///     <para>
///         The crash probe throws an exception that nothing catches, which ends the process the way a defect in the
///         library would, so libFuzzer saves a <c>crash-*</c> file; the hang probe sleeps longer than the libFuzzer time
///         limit, so libFuzzer saves a <c>timeout-*</c> file; the out-of-memory probe allocates, for any input that is not
///         empty, an array that is larger than the .NET heap limit that <c>fuzz/run.ps1</c> sets, so the runtime throws an
///         <see cref="OutOfMemoryException"/> that ends the process and libFuzzer saves the input. The saved crash file is
///         then replayed with the plain harness, which must fail the same way.
///     </para>
/// </remarks>
internal static class SelfTestTargets
{
    /// <summary>The environment variable that arms the probes; any other value leaves them inert.</summary>
    internal const string EnableVariable = "FONTS_FUZZ_SELFTEST";

    /// <summary>The name of the probe that throws an unhandled exception.</summary>
    internal const string CrashName = "selftest-crash";

    /// <summary>The name of the probe that does not return in time.</summary>
    internal const string TimeoutName = "selftest-timeout";

    /// <summary>The name of the probe that allocates more memory than the guardrails allow.</summary>
    internal const string OutOfMemoryName = "selftest-oom";

    /// <summary>The size of one block of the out-of-memory probe: 256 MiB.</summary>
    private const int BlockSize = 256 * 1024 * 1024;

    /// <summary>
    ///     The size, in blocks, of the array of the out-of-memory probe: 7 blocks are 1.75 GiB, which is above the 1.5 GiB
    ///     heap limit that <c>fuzz/run.ps1</c> sets and below the largest array of .NET.
    /// </summary>
    private const int FailingBlocks = 7;

    /// <summary>How long the hang probe blocks, which must exceed the time limit of the libFuzzer driver.</summary>
    private static readonly TimeSpan HangDuration = TimeSpan.FromSeconds(120);

    /// <summary>
    ///     Determines whether a probe is registered under a name.
    /// </summary>
    /// <param name="name">The name of the probe.</param>
    /// <returns>True when a probe is registered under <paramref name="name"/>.</returns>
    internal static bool IsRegistered(string name) => name is CrashName or TimeoutName or OutOfMemoryName;

    /// <summary>
    ///     Gets the probe registered under a name.
    /// </summary>
    /// <param name="name">The name of the probe.</param>
    /// <returns>The probe.</returns>
    /// <exception cref="ArgumentException">Thrown when no probe is registered under <paramref name="name"/>.</exception>
    internal static FuzzTargetAction Get(string name)
    {
        return name switch
        {
            CrashName => Crash,
            TimeoutName => Hang,
            OutOfMemoryName => Exhaust,
            _ => throw new ArgumentException($"Unknown self-test probe '{name}'.", nameof(name))
        };
    }

    /// <summary>
    ///     Determines whether the probes are armed.
    /// </summary>
    /// <returns>True when <see cref="EnableVariable"/> is <c>1</c>.</returns>
    private static bool Armed() => Environment.GetEnvironmentVariable(EnableVariable) == "1";

    /// <summary>
    ///     Throws an unhandled exception, when armed.
    /// </summary>
    /// <param name="data">The input.</param>
    private static void Crash(byte[] data)
    {
        if (Armed())
        {
            throw new InvalidOperationException($"{CrashName}: deliberate failure of the fuzzing self-test ({data.Length} byte input).");
        }
    }

    /// <summary>
    ///     Blocks for longer than the time limit of the driver, when armed.
    /// </summary>
    /// <param name="data">The input.</param>
    private static void Hang(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (Armed())
        {
            Thread.Sleep(HangDuration);
        }
    }

    /// <summary>
    ///     Allocates one array that is larger than the heap limit of the guardrails, when armed and the input is not empty
    ///     (the driver always tries the empty input first, so that first run is clean). The allocation of 1.75 GiB is
    ///     refused by the limit, so the runtime throws <see cref="OutOfMemoryException"/>. Whether an input fails depends
    ///     on the input alone, not on the garbage of earlier inputs, so the saved file reproduces the failure in a
    ///     fresh process.
    /// </summary>
    /// <param name="data">The input.</param>
    private static void Exhaust(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (Armed() && data.Length > 0)
        {
            var block = new byte[FailingBlocks * BlockSize];
            block[^1] = 1;
            GC.KeepAlive(block);
        }
    }
}
