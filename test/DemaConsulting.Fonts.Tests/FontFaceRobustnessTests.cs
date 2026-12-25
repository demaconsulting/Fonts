using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Property-style robustness tests of the public <see cref="FontFace"/> API: real fonts are damaged in seeded,
///     deterministic ways, and <see cref="FontFace.FromBytes"/> and <see cref="FontFace.ReadFaces(byte[], string)"/> must
///     either accept the result or fail with <see cref="InvalidDataException"/> and nothing else, and
///     <see cref="FontFace.Covers"/> and the header members of an accepted face must never throw.
/// </summary>
/// <remarks>
///     <para>
///     The tests are deterministic and bounded: each uses a fixed seed (documented where it is declared) with the shared
///     hand-written generator, so the same inputs are produced on every runtime, and a fixed number of mutations of each
///     font, so the work is bounded by construction and no wall-clock assertion is needed. The xUnit timeout is only a
///     watchdog for a defect that would make a reader loop. A failure names the font, the mutation, and the seed.
///     </para>
///     <para>
///     The SfntReading robustness tests damage the readers themselves in more ways; these tests prove that the exception
///     contract of the public API holds through the whole path from a byte array to a face, including a damaged
///     <c>cmap</c> table, which is not validated when a face is created and so is met by <see cref="FontFace.Covers"/>.
///     </para>
/// </remarks>
public class FontFaceRobustnessTests
{
    /// <summary>
    ///     The seed of the truncation test.
    /// </summary>
    private const ulong TruncationSeed = 0x46464143;

    /// <summary>
    ///     The seed of the bit flip test.
    /// </summary>
    private const ulong BitFlipSeed = 0x464C4950;

    /// <summary>
    ///     The seed of the character map corruption test.
    /// </summary>
    private const ulong CmapSeed = 0x636D6170;

    /// <summary>
    ///     The number of truncation lengths per font.
    /// </summary>
    private const int TruncationsPerFont = 40;

    /// <summary>
    ///     The number of bit flip mutations per font.
    /// </summary>
    private const int BitFlipsPerFont = 200;

    /// <summary>
    ///     The number of character map corruptions per font.
    /// </summary>
    private const int CmapCorruptionsPerFont = 40;

    /// <summary>
    ///     The number of code points that are asked of each accepted face, besides the fixed ones.
    /// </summary>
    private const int RandomProbesPerFace = 24;

    /// <summary>
    ///     The most failures that are listed in an assertion message.
    /// </summary>
    private const int MaxListedFailures = 10;

    /// <summary>
    ///     The fixed code points that are asked of every accepted face: ASCII samples, ranges of the bundled fonts, and
    ///     values that are not Unicode scalar values.
    /// </summary>
    private static readonly int[] FixedProbes =
    {
        0, 0x20, 0x41, 0x7A, 0xA0, 0x2011, 0x2211, 0x221D, 0x2713, 0x2717, 0x274C, 0x4E2D, 0xD7FF, 0xD800, 0xDFFF, 0xF041,
        0xFFFD, 0xFFFF, 0x10000, 0x1F600, 0x10FFFF, 0x110000, -1, int.MinValue, int.MaxValue,
    };

    /// <summary>
    ///     The bundled fonts (name and bytes) that the tests damage, read once.
    /// </summary>
    private static readonly Lazy<IReadOnlyList<(string Name, byte[] Data)>> Fonts = new(BundledFontData.ReadAll);

    /// <summary>
    ///     Validates that fonts that are cut short are rejected as invalid data or accepted, and nothing else.
    /// </summary>
    [Fact(Timeout = 180_000)]
    public void FontFace_Robustness_TruncatedBundledFonts_FailOnlyWithInvalidData()
    {
        // Arrange / Act: every bundled font cut at structural boundaries and at seeded random lengths
        var failures = new List<string>();
        var tally = new Tally();
        var fontIndex = 0;
        var cancellationToken = TestContext.Current.CancellationToken;
        foreach (var (name, data) in Fonts.Value)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var random = new SfntReadingRobustnessTests.SeededRandom(TruncationSeed + (ulong)fontIndex++);
            var directoryEnd = 12 + (SfntContainer.ReadUInt16(data, 4) * 16);
            var lengths = new List<int> { 0, 1, 4, 11, 12, 16, directoryEnd - 1, directoryEnd, directoryEnd + 1, data.Length - 1 };
            while (lengths.Count < TruncationsPerFont)
            {
                lengths.Add(random.Next(data.Length));
            }

            foreach (var length in lengths)
            {
                var problem = Check(data.Take(length).ToArray(), random, tally);
                if (problem is not null)
                {
                    failures.Add($"{name} truncated to {length}: {problem}");
                }
            }
        }

        // Assert: the contract held, and the cuts did damage
        Assert.True(failures.Count == 0, Describe(failures));
        Assert.True(tally.Rejected > tally.Accepted, $"rejected {tally.Rejected}, accepted {tally.Accepted}");
    }

    /// <summary>
    ///     Validates that fonts with flipped bits are rejected as invalid data or accepted, and nothing else.
    /// </summary>
    [Fact(Timeout = 180_000)]
    public void FontFace_Robustness_BitFlippedBundledFonts_FailOnlyWithInvalidData()
    {
        // Arrange / Act: every bundled font with one to three flipped bits, mostly in the first 4 KB (the offset table, the
        // directory, and the head of the first tables) and otherwise anywhere
        var failures = new List<string>();
        var tally = new Tally();
        var fontIndex = 0;
        var cancellationToken = TestContext.Current.CancellationToken;
        foreach (var (name, data) in Fonts.Value)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var random = new SfntReadingRobustnessTests.SeededRandom(BitFlipSeed + (ulong)fontIndex++);
            for (var mutation = 0; mutation < BitFlipsPerFont; mutation++)
            {
                var copy = (byte[])data.Clone();
                var flips = 1 + random.Next(3);
                var description = new List<string>();
                for (var flip = 0; flip < flips; flip++)
                {
                    var position = random.Next(10) < 6 ? random.Next(Math.Min(4096, copy.Length)) : random.Next(copy.Length);
                    var bit = random.Next(8);
                    copy[position] ^= (byte)(1 << bit);
                    description.Add($"{position}:{bit}");
                }

                var problem = Check(copy, random, tally);
                if (problem is not null)
                {
                    failures.Add($"{name} bit flips [{string.Join(", ", description)}] (mutation {mutation}): {problem}");
                }
            }
        }

        // Assert: the contract held, and the flips both spared and broke fonts
        Assert.True(failures.Count == 0, Describe(failures));
        Assert.True(tally.Accepted > 0 && tally.Rejected > 0, $"rejected {tally.Rejected}, accepted {tally.Accepted}");
    }

    /// <summary>
    ///     Validates that a damaged character map never makes a face fail to be created in any way but invalid data, and
    ///     never makes <see cref="FontFace.Covers"/> throw.
    /// </summary>
    [Fact(Timeout = 180_000)]
    public void FontFace_Robustness_CorruptedCharacterMaps_NeverBreakCovers()
    {
        // Arrange / Act: every bundled font with random bytes written over its cmap table (a face over such data is
        // created, because the table is only read when coverage is asked)
        var failures = new List<string>();
        var tally = new Tally();
        var fontIndex = 0;
        var cancellationToken = TestContext.Current.CancellationToken;
        foreach (var (name, data) in Fonts.Value)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var random = new SfntReadingRobustnessTests.SeededRandom(CmapSeed + (ulong)fontIndex++);
            Assert.True(SfntContainer.Parse(data).TryGetTable("cmap", out var cmap), name + " has a cmap table");
            for (var mutation = 0; mutation < CmapCorruptionsPerFont; mutation++)
            {
                var copy = (byte[])data.Clone();
                var writes = 1 + random.Next(8);
                for (var write = 0; write < writes; write++)
                {
                    // The header and the subtable directory are the most telling part, so most writes land there
                    var span = random.Next(10) < 7 ? Math.Min(64, cmap.Length) : cmap.Length;
                    copy[cmap.Offset + random.Next(span)] = (byte)random.Next(256);
                }

                var problem = Check(copy, random, tally);
                if (problem is not null)
                {
                    failures.Add($"{name} cmap corruption (mutation {mutation}): {problem}");
                }
            }
        }

        // Assert: the contract held, and most of the faces were created, so that Covers was exercised on damaged maps
        Assert.True(failures.Count == 0, Describe(failures));
        Assert.True(tally.Accepted > tally.Rejected, $"rejected {tally.Rejected}, accepted {tally.Accepted}");
    }

    /// <summary>
    ///     Validates that the undamaged bundled fonts are accepted by FromBytes and that Covers answers for them, so that
    ///     the damaged variants start from valid data.
    /// </summary>
    [Fact]
    public void FontFace_Robustness_UndamagedBundledFonts_AreAccepted()
    {
        // Arrange / Act: create a face over a copy of each bundled font
        var faces = Fonts.Value.Select(font => (font.Name, Face: FontFace.FromBytes(font.Data, font.Name))).ToList();

        // Assert: 20 faces, each with a family name and coverage of at least one letter
        Assert.Equal(20, faces.Count);
        Assert.All(faces, face => Assert.False(string.IsNullOrEmpty(face.Face.Family), face.Name));
        Assert.Contains(faces, face => face.Face.Covers(0x41));
    }

    /// <summary>
    ///     Creates faces from (possibly damaged) data and checks the exception contract.
    /// </summary>
    /// <param name="data">The font data.</param>
    /// <param name="random">The generator of the random probes.</param>
    /// <param name="tally">Counts the data that was accepted and rejected.</param>
    /// <returns><see langword="null"/> when the contract holds; otherwise a description of what went wrong.</returns>
    private static string? Check(byte[] data, SfntReadingRobustnessTests.SeededRandom random, Tally tally)
    {
        // FromBytes: a face, or InvalidDataException and nothing else
        // (InvalidDataException is the accepted outcome for damaged data)
        var fromBytes = SfntReadingRobustnessTests.Attempt(() => FontFace.FromBytes(data, "damaged.ttf"), out var face);
        if (fromBytes is not null and not InvalidDataException)
        {
            return "FromBytes threw " + fromBytes.GetType().Name + ": " + fromBytes.Message;
        }

        // ReadFaces: the same contract, and it accepts data when FromBytes accepted face 0
        // (InvalidDataException is only acceptable when both entry points reject the data)
        var readFaces = SfntReadingRobustnessTests.Attempt(() => FontFace.ReadFaces(data, "damaged.ttf"), out var faces);
        if (readFaces is not null && !(readFaces is InvalidDataException && face is null))
        {
            return "ReadFaces threw " + readFaces.GetType().Name + ": " + readFaces.Message;
        }

        if (readFaces is null && face is not null && (faces!.Count == 0 || faces[0].Family != face.Family))
        {
            return "ReadFaces disagreed with FromBytes";
        }

        if (face is null)
        {
            tally.Rejected++;
            return null;
        }

        tally.Accepted++;

        // An accepted face: the header members and Open never throw, and Covers never throws for any value
        var accepted = face;
        var probed = Record.Exception(() =>
        {
            _ = (accepted.SubfamilyName, accepted.WeightClass, accepted.IsFixedPitch, accepted.IsSerif, accepted.FsType, accepted.IsEmbeddable);
            _ = accepted.Length;
            foreach (var probe in FixedProbes)
            {
                _ = accepted.Covers(probe);
            }

            for (var index = 0; index < RandomProbesPerFace; index++)
            {
                _ = accepted.Covers(random.Next(0x110000));
            }
        });

        return probed is null ? null : "an accepted face threw " + probed.GetType().Name + ": " + probed.Message;
    }

    /// <summary>
    ///     Formats the failures of a test for an assertion message.
    /// </summary>
    /// <param name="failures">The failures.</param>
    /// <returns>The message.</returns>
    private static string Describe(IReadOnlyList<string> failures) =>
        failures.Count == 0
            ? "no failures"
            : $"{failures.Count} failure(s); first: " + string.Join(Environment.NewLine, failures.Take(MaxListedFailures));

    /// <summary>
    ///     Counts how many data sets were accepted and rejected, so that a test can see that its mutations are neither all
    ///     harmless nor all fatal.
    /// </summary>
    private sealed class Tally
    {
        /// <summary>
        ///     Gets or sets the number of data sets that were accepted.
        /// </summary>
        public int Accepted { get; set; }

        /// <summary>
        ///     Gets or sets the number of data sets that were rejected as invalid data.
        /// </summary>
        public int Rejected { get; set; }
    }
}
