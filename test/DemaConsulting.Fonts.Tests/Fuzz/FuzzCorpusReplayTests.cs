using DemaConsulting.Fonts.Fuzz.Targets;

namespace DemaConsulting.Fonts.Tests.Fuzz;

/// <summary>
///     Replays the committed seed corpora of the <c>face</c>, <c>collection</c>, <c>file</c>, and <c>families</c> fuzz
///     targets on every test run.
/// </summary>
/// <remarks>
///     <para>
///         The fuzz harness (<c>fuzz/DemaConsulting.Fonts.Fuzz</c>) drives the font readers with inputs that SharpFuzz
///         instruments and libFuzzer mutates. This class compiles the same target source files into the test assembly and
///         runs every committed input once, so a defect that the fuzzer once found (kept as a <c>regression-*.seed</c>
///         file) cannot return unnoticed, and the targets cannot silently rot. Nothing here depends on SharpFuzz,
///         libFuzzer, the network, or the clock.
///     </para>
///     <para>
///         The tests run on every target framework of the project, so the corpora are replayed on .NET Framework and on
///         every supported .NET runtime.
///     </para>
/// </remarks>
public class FuzzCorpusReplayTests
{
    /// <summary>
    ///     Verifies that every input of the face corpus is handled by the face target.
    /// </summary>
    [Fact]
    public void FuzzCorpus_Replay_Face_EveryInputIsHandled()
    {
        AssertEveryInputIsHandled("face", FaceTarget.Run);
    }

    /// <summary>
    ///     Verifies that every input of the collection corpus is handled by the collection target.
    /// </summary>
    [Fact]
    public void FuzzCorpus_Replay_Collection_EveryInputIsHandled()
    {
        AssertEveryInputIsHandled("collection", CollectionTarget.Run);
    }

    /// <summary>
    ///     Verifies that every input of the file corpus is handled by the file target.
    /// </summary>
    [Fact]
    public void FuzzCorpus_Replay_File_EveryInputIsHandled()
    {
        AssertEveryInputIsHandled("file", FileTarget.Run);
    }

    /// <summary>
    ///     Verifies that every input of the families corpus is handled by the families target.
    /// </summary>
    [Fact]
    public void FuzzCorpus_Replay_Families_EveryInputIsHandled()
    {
        AssertEveryInputIsHandled("families", FamiliesTarget.Run);
    }

    /// <summary>
    ///     Verifies that every registered target has a corpus folder with seeds, and that no corpus folder is left
    ///     without a target, so that a target cannot be added without seeds or renamed without its corpus.
    /// </summary>
    [Fact]
    public void FuzzCorpus_Targets_EveryTargetHasSeeds()
    {
        // Arrange - the corpus folders that were copied next to the test assembly
        var corpusRoot = Path.Combine(AppContext.BaseDirectory, "Fuzz", "Corpus");
        var folders = Directory.GetDirectories(corpusRoot).Select(path => new DirectoryInfo(path).Name).OrderBy(name => name, StringComparer.Ordinal).ToList();

        // Assert - the folders are exactly the targets, and each holds seeds
        Assert.Equal(FuzzTargets.Names, folders);
        foreach (var name in FuzzTargets.Names)
        {
            Assert.NotEmpty(CorpusReplay.Seeds(CorpusReplay.TestFolder(name)));
        }
    }

    /// <summary>
    ///     Verifies that the face corpus starts from every bundled font (a stripped copy that the library accepts) and
    ///     from malformed data, so that the fuzzer mutates both accepted and rejected inputs.
    /// </summary>
    [Fact]
    public void FuzzCorpus_Seeds_Face_IncludeEveryBundledFont()
    {
        // Arrange - the faces that the library accepts among the seeds
        var accepted = new List<FontFace>();
        var rejected = 0;
        foreach (var seed in CorpusReplay.Seeds(CorpusReplay.TestFolder("face")))
        {
            try
            {
                accepted.Add(FontFace.FromBytes(File.ReadAllBytes(seed), "seed.ttf"));
            }
            catch (InvalidDataException)
            {
                rejected++;
            }
        }

        // Assert - every bundled face has a seed with the same identity, and there are malformed seeds too
        foreach (var bundled in BundledFontData.Faces)
        {
            Assert.Contains(accepted, seed =>
                seed.Family == bundled.Family && seed.SubfamilyName == bundled.SubfamilyName && seed.WeightClass == bundled.WeightClass);
        }

        Assert.True(rejected > 0, "The face corpus holds no malformed seed.");
    }

    /// <summary>
    ///     Verifies that the collection corpus holds a collection with several faces that the library reads, and malformed
    ///     data, so that the fuzzer mutates both.
    /// </summary>
    [Fact]
    public void FuzzCorpus_Seeds_Collection_IncludeReadableCollections()
    {
        // Arrange - the face count of every seed that the library reads (the first byte of a seed is the selector)
        var counts = new List<int>();
        var rejected = 0;
        foreach (var seed in CorpusReplay.Seeds(CorpusReplay.TestFolder("collection")))
        {
            var font = File.ReadAllBytes(seed).Skip(1).ToArray();
            try
            {
                counts.Add(FontFace.ReadFaces(font, "seed.ttc").Count);
            }
            catch (InvalidDataException)
            {
                rejected++;
            }
        }

        // Assert
        Assert.Contains(counts, count => count >= 3);
        Assert.True(rejected > 0, "The collection corpus holds no malformed seed.");
    }

    /// <summary>
    ///     Verifies that the corpus replay reports an input that makes the target throw, and names the input, so that a
    ///     seed that exposes a defect fails the replay tests.
    /// </summary>
    [Fact]
    public void FuzzCorpus_Replay_TargetThrows_ReportsDefectNamingSeed()
    {
        // Arrange - a seed file, a target that handles it, and a target that throws an exception that no API documents
        var seed = CorpusReplay.Seeds(CorpusReplay.TestFolder("face"))[0];
        FuzzTargetAction handling = _ => { };
        FuzzTargetAction throwing = _ => throw new InvalidOperationException("boom");

        // Act
        var handled = CorpusReplay.Run(handling, [seed]);
        var failed = CorpusReplay.Run(throwing, [seed]);

        // Assert - the handling target reports nothing; the throwing one names the seed and the exception
        Assert.Empty(handled);
        var failure = Assert.Single(failed);
        Assert.StartsWith(Path.GetFileName(seed), failure, StringComparison.Ordinal);
        Assert.Contains("InvalidOperationException: boom", failure, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Verifies that the targets handle data that is not a font at all, an empty input, and a single byte.
    /// </summary>
    [Fact]
    public void FuzzCorpus_Replay_NotAFont_IsHandled()
    {
        // Arrange - inputs that have no font structure
        var inputs = new[] { Array.Empty<byte>(), new byte[] { 0 }, new byte[] { 7, 0, 1, 0, 0 }, System.Text.Encoding.ASCII.GetBytes("not a font") };

        // Act - every target, every input
        var failures = new List<string>();
        foreach (var name in FuzzTargets.Names)
        {
            var target = FuzzTargets.Get(name);
            foreach (var input in inputs)
            {
                var exception = Record.Exception(() => target(input));
                if (exception is not null)
                {
                    failures.Add($"{name}: {exception.GetType().Name}: {exception.Message}");
                }
            }
        }

        // Assert - no exception escaped
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    /// <summary>
    ///     Replays every seed of a target and asserts that none exposes a defect.
    /// </summary>
    /// <param name="target">The name of the target (the name of its corpus folder).</param>
    /// <param name="action">The target.</param>
    private static void AssertEveryInputIsHandled(string target, FuzzTargetAction action)
    {
        // Arrange - an empty corpus would replay nothing and pass vacuously
        var seeds = CorpusReplay.Seeds(CorpusReplay.TestFolder(target));
        Assert.NotEmpty(seeds);

        // Act - every seed is replayed, so all defects are reported at once
        var failures = CorpusReplay.Run(action, seeds);

        // Assert
        Assert.True(failures.Count == 0, $"Seeds of target '{target}' that exposed a defect:{Environment.NewLine}{string.Join(Environment.NewLine, failures)}");
    }
}
