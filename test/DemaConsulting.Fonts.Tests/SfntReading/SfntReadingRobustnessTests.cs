using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Property-style robustness tests of the SfntReading subsystem: real fonts and synthetic collections are damaged in
///     many deterministic ways, and every reader must either accept the result or fail with
///     <see cref="InvalidDataException"/> and nothing else, and the stream reader and the in-memory readers must agree.
/// </summary>
/// <remarks>
///     <para>
///     The tests are deterministic and bounded: each uses a fixed seed (documented where it is declared) with a hand-written
///     generator, so the same inputs are produced on every runtime, and a fixed number of mutations of each font, so the work
///     is bounded by construction and no wall-clock assertion is needed. The xUnit timeout is only a watchdog for a defect
///     that would make a reader loop; it is not part of what is asserted. A failure names the font, the mutation, and the
///     seed, so that it can be reproduced and turned into a named regression test.
///     </para>
///     <para>
///     The oracle is the exception contract of the subsystem: the stream reader (<see cref="SfntHeaderReader"/>) and the
///     in-memory readers (<see cref="SfntContainer"/> with <see cref="NameTable"/>, <see cref="StyleTable"/>, and
///     <see cref="CmapTable"/>) throw only <see cref="InvalidDataException"/> for damaged data; the table readers do not throw
///     at all for a range that the directory validated; whenever the stream reader accepts a face, the in-memory readers
///     accept it too and give the same names, style, and coverage.
///     </para>
/// </remarks>
public class SfntReadingRobustnessTests
{
    /// <summary>
    ///     The seed of the truncation test (the magic number of the head table).
    /// </summary>
    private const ulong TruncationSeed = 0x5F0F3CF5;

    /// <summary>
    ///     The seed of the bit flip test.
    /// </summary>
    private const ulong BitFlipSeed = 0x00010000;

    /// <summary>
    ///     The seed of the directory rewrite test.
    /// </summary>
    private const ulong DirectorySeed = 0x74746366;

    /// <summary>
    ///     The seed of the table corruption test.
    /// </summary>
    private const ulong TableCorruptionSeed = 0x636D6170;

    /// <summary>
    ///     The seed of the synthetic collection test.
    /// </summary>
    private const ulong CollectionSeed = 0x4F54544F;

    /// <summary>
    ///     The number of truncation lengths per font (twelve at structural boundaries and the rest seeded).
    /// </summary>
    private const int TruncationsPerFont = 60;

    /// <summary>
    ///     The number of bit flip mutations per font.
    /// </summary>
    private const int BitFlipsPerFont = 400;

    /// <summary>
    ///     The number of directory rewrite mutations per font.
    /// </summary>
    private const int DirectoryRewritesPerFont = 150;

    /// <summary>
    ///     The number of table corruption mutations per font and table.
    /// </summary>
    private const int TableCorruptionsPerFontAndTable = 40;

    /// <summary>
    ///     The number of mutations of each synthetic collection.
    /// </summary>
    private const int CollectionMutations = 1500;

    /// <summary>
    ///     The most failures that are listed in an assertion message.
    /// </summary>
    private const int MaxListedFailures = 10;

    /// <summary>
    ///     The bundled fonts (name and bytes) that the tests damage, read once.
    /// </summary>
    private static readonly Lazy<IReadOnlyList<(string Name, byte[] Data)>> BundledFonts = new(LoadBundledFonts);

    /// <summary>
    ///     Validates that a font that is cut short at any length is rejected as invalid data or accepted, and nothing else.
    /// </summary>
    [Fact(Timeout = 180_000)]
    public void SfntReading_Robustness_TruncatedBundledFonts_FailOnlyWithInvalidData()
    {
        // Arrange: every bundled font cut at structural boundaries (the offset table, the directory, the end) and at
        // seeded random lengths
        var failures = new List<string>();
        var probes = BuildProbes(TruncationSeed);
        var tally = new Tally();
        var fontIndex = 0;
        foreach (var (name, data) in BundledFonts.Value)
        {
            var random = new SeededRandom(TruncationSeed + (ulong)fontIndex++);
            var directoryEnd = 12 + (SfntContainer.ReadUInt16(data, 4) * 16);
            var lengths = new List<int> { 0, 1, 4, 11, 12, 15, 16, 28, directoryEnd - 1, directoryEnd, directoryEnd + 1, data.Length - 1 };
            while (lengths.Count < TruncationsPerFont)
            {
                lengths.Add(random.Next(data.Length));
            }

            // Act: read every truncated copy with every reader
            foreach (var length in lengths)
            {
                var problem = CheckReaders(data.Take(length).ToArray(), 0, probes, TestContext.Current.CancellationToken, tally);
                if (problem is not null)
                {
                    failures.Add($"{name} truncated to {length}: {problem}");
                }
            }
        }

        // Assert: no reader failed in any way other than InvalidDataException, the readers agreed, and the cuts did damage
        Assert.True(failures.Count == 0, Describe(failures));
        Assert.True(tally.Rejected > tally.Accepted, $"rejected {tally.Rejected}, accepted {tally.Accepted}");
    }

    /// <summary>
    ///     Validates that a font with flipped bits is rejected as invalid data or accepted, and nothing else.
    /// </summary>
    [Fact(Timeout = 180_000)]
    public void SfntReading_Robustness_BitFlippedBundledFonts_FailOnlyWithInvalidData()
    {
        // Arrange: every bundled font with one to three flipped bits, mostly in the first 4 KB (the offset table, the
        // directory, and the head of the first tables) and otherwise anywhere
        var failures = new List<string>();
        var probes = BuildProbes(BitFlipSeed);
        var tally = new Tally();
        var fontIndex = 0;
        foreach (var (name, data) in BundledFonts.Value)
        {
            var random = new SeededRandom(BitFlipSeed + (ulong)fontIndex++);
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

                // Act: read the damaged copy with every reader
                var problem = CheckReaders(copy, 0, probes, TestContext.Current.CancellationToken, tally);
                if (problem is not null)
                {
                    failures.Add($"{name} bit flips [{string.Join(", ", description)}] (seed {BitFlipSeed + (ulong)(fontIndex - 1):X}, mutation {mutation}): {problem}");
                }
            }
        }

        // Assert: no reader failed in any way other than InvalidDataException, the readers agreed, and the flips both
        // spared and broke fonts
        Assert.True(failures.Count == 0, Describe(failures));
        Assert.True(tally.Accepted > 0 && tally.Rejected > 0, $"rejected {tally.Rejected}, accepted {tally.Accepted}");
    }

    /// <summary>
    ///     Validates that a font whose offset table or table directory is rewritten is rejected as invalid data or accepted,
    ///     and nothing else.
    /// </summary>
    [Fact(Timeout = 180_000)]
    public void SfntReading_Robustness_RewrittenDirectoryOfBundledFonts_FailOnlyWithInvalidData()
    {
        // Arrange: every bundled font with the version, the table count, or the offset or length of one table entry
        // replaced by a value that tends to break the bounds arithmetic
        var failures = new List<string>();
        var probes = BuildProbes(DirectorySeed);
        var tally = new Tally();
        var fontIndex = 0;
        foreach (var (name, data) in BundledFonts.Value)
        {
            var random = new SeededRandom(DirectorySeed + (ulong)fontIndex++);
            var tableCount = SfntContainer.ReadUInt16(data, 4);
            for (var mutation = 0; mutation < DirectoryRewritesPerFont; mutation++)
            {
                var copy = (byte[])data.Clone();
                var description = RewriteDirectory(copy, tableCount, random);

                // Act: read the rewritten copy with every reader
                var problem = CheckReaders(copy, 0, probes, TestContext.Current.CancellationToken, tally);
                if (problem is not null)
                {
                    failures.Add($"{name} {description} (mutation {mutation}): {problem}");
                }
            }
        }

        // Assert: no reader failed in any way other than InvalidDataException, the readers agreed, and the rewrites both
        // spared and broke fonts
        Assert.True(failures.Count == 0, Describe(failures));
        Assert.True(tally.Accepted > 0 && tally.Rejected > 0, $"rejected {tally.Rejected}, accepted {tally.Accepted}");
    }

    /// <summary>
    ///     Validates that a font whose name, cmap, OS/2, post, head, or maxp table is corrupted inside is rejected as invalid
    ///     data or accepted, and nothing else, and that the table readers do not throw at all.
    /// </summary>
    [Fact(Timeout = 180_000)]
    public void SfntReading_Robustness_CorruptedTablesOfBundledFonts_FailOnlyWithInvalidData()
    {
        // Arrange: every bundled font with the bytes inside one header table overwritten with random bytes or with
        // extreme values; the tables are the ones that the readers parse
        var failures = new List<string>();
        var probes = BuildProbes(TableCorruptionSeed);
        var tally = new Tally();
        var tags = new[] { "name", "cmap", "OS/2", "post", "head", "maxp" };
        var fontIndex = 0;
        foreach (var (name, data) in BundledFonts.Value)
        {
            var random = new SeededRandom(TableCorruptionSeed + (ulong)fontIndex++);
            var container = SfntContainer.Parse(data);
            foreach (var tag in tags)
            {
                if (!container.TryGetTable(tag, out var range) || range.Length == 0)
                {
                    continue;
                }

                for (var mutation = 0; mutation < TableCorruptionsPerFontAndTable; mutation++)
                {
                    var copy = (byte[])data.Clone();
                    var description = CorruptTable(copy, range, random);

                    // Act: read the corrupted copy with every reader
                    var problem = CheckReaders(copy, 0, probes, TestContext.Current.CancellationToken, tally);
                    if (problem is not null)
                    {
                        failures.Add($"{name} table {tag} {description} (mutation {mutation}): {problem}");
                    }
                }
            }
        }

        // Assert: no reader failed in any way other than InvalidDataException, the readers agreed, and the corruptions
        // both spared and broke fonts
        Assert.True(failures.Count == 0, Describe(failures));
        Assert.True(tally.Accepted > 0 && tally.Rejected > 0, $"rejected {tally.Rejected}, accepted {tally.Accepted}");
    }

    /// <summary>
    ///     Validates that damaged TrueType Collections are rejected as invalid data or accepted, and nothing else, for every
    ///     face, and that the readers agree.
    /// </summary>
    [Fact(Timeout = 180_000)]
    public void SfntReading_Robustness_DamagedCollections_FailOnlyWithInvalidData()
    {
        // Arrange: a synthetic collection of three faces (with names, a style, and a cmap), damaged by truncating it, by
        // flipping bits, and by overwriting bytes of its header and of the three offset tables
        var faces = new[]
        {
            SyntheticFontBuilder.BuildFace("Collection One", "Regular", 400, 0, false, new[] { 0x41, 0x42, 0x2713 }),
            SyntheticFontBuilder.BuildFace("Collection Two", "Bold", 700, 0x20, false, new[] { 0x43 }),
            SyntheticFontBuilder.BuildFace("Collection Three", "Italic", 400, 0x01, true, new[] { 0x44, 0x1F600 }),
        };
        var collection = SyntheticFontBuilder.Ttc(faces);
        var failures = new List<string>();
        var probes = BuildProbes(CollectionSeed);
        var tally = new Tally();
        var random = new SeededRandom(CollectionSeed);

        // Act: read every face of the undamaged collection and of every damaged copy
        for (var mutation = 0; mutation < CollectionMutations; mutation++)
        {
            var copy = (byte[])collection.Clone();
            string description;
            switch (mutation % 3)
            {
                case 0:
                    copy = copy.Take(random.Next(copy.Length)).ToArray();
                    description = $"truncated to {copy.Length}";
                    break;
                case 1:
                    var position = random.Next(Math.Min(copy.Length, 256));
                    copy[position] ^= (byte)(1 << random.Next(8));
                    description = $"bit flipped at {position}";
                    break;
                default:
                    var start = random.Next(Math.Min(copy.Length, 64));
                    var burst = 1 + random.Next(6);
                    for (var index = 0; index < burst && start + index < copy.Length; index++)
                    {
                        copy[start + index] = (byte)random.Next(256);
                    }

                    description = $"{burst} bytes overwritten at {start}";
                    break;
            }

            for (var faceIndex = 0; faceIndex < 4; faceIndex++)
            {
                var problem = CheckReaders(copy, faceIndex, probes, TestContext.Current.CancellationToken, tally);
                if (problem is not null)
                {
                    failures.Add($"collection {description}, face {faceIndex} (mutation {mutation}): {problem}");
                }
            }
        }

        foreach (var faceIndex in new[] { 0, 1, 2 })
        {
            var problem = CheckReaders(collection, faceIndex, probes, TestContext.Current.CancellationToken, new Tally());
            if (problem is not null)
            {
                failures.Add($"undamaged collection, face {faceIndex}: {problem}");
            }
        }

        // Assert: no reader failed in any way other than InvalidDataException, the readers agreed, and the damage both
        // spared and broke faces
        Assert.True(failures.Count == 0, Describe(failures));
        Assert.True(tally.Accepted > 0 && tally.Rejected > 0, $"rejected {tally.Rejected}, accepted {tally.Accepted}");
    }

    /// <summary>
    ///     Validates that the undamaged bundled fonts are accepted by every reader and that the readers agree on them, so
    ///     that the damaged variants start from valid data.
    /// </summary>
    [Fact(Timeout = 180_000)]
    public void SfntReading_Robustness_UndamagedBundledFonts_AreAcceptedAndReadersAgree()
    {
        // Arrange: the 20 bundled fonts
        var fonts = BundledFonts.Value;
        var probes = BuildProbes(TruncationSeed);

        // Act: read each font with the stream reader and with the in-memory readers
        var results = fonts.Select(font =>
        {
            using var stream = new MemoryStream(font.Data);
            var info = SfntHeaderReader.ReadFace(stream, 0);
            var problem = CheckReaders(font.Data, 0, probes, TestContext.Current.CancellationToken, new Tally());
            return (font.Name, info, problem);
        }).ToList();

        // Assert: there are 20 fonts, each has a family name, and the readers agree on every one
        Assert.Equal(20, results.Count);
        Assert.All(results, result => Assert.False(string.IsNullOrEmpty(result.info.FamilyName), result.Name));
        Assert.All(results, result => Assert.True(result.problem is null, result.Name + ": " + result.problem));
    }

    /// <summary>
    ///     Reads face <paramref name="faceIndex"/> of the data with the stream reader and with the in-memory readers, and
    ///     checks the exception contract and the agreement of the two paths.
    /// </summary>
    /// <param name="data">The (possibly damaged) font data.</param>
    /// <param name="faceIndex">The face to read.</param>
    /// <param name="probes">The code points whose coverage is compared.</param>
    /// <param name="cancellationToken">The token that stops a run that exceeds the test timeout.</param>
    /// <param name="tally">Counts the faces that the stream reader accepted and rejected.</param>
    /// <returns><see langword="null"/> when the contract holds; otherwise a description of what went wrong.</returns>
    private static string? CheckReaders(
        byte[] data, int faceIndex, IReadOnlyList<int> probes, CancellationToken cancellationToken, Tally tally)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // The stream path: only InvalidDataException may be thrown
        var streamFailure = Attempt(
            () =>
            {
                using var stream = new MemoryStream(data);
                _ = SfntHeaderReader.GetFaceCount(stream);
                var info = SfntHeaderReader.ReadFace(stream, faceIndex);
                var cmap = SfntHeaderReader.ReadCmapTable(stream, faceIndex);
                return (Info: info, Cmap: cmap);
            },
            out var streamRead);
        if (streamFailure is not null and not InvalidDataException)
        {
            return "the stream reader threw " + streamFailure.GetType().Name + ": " + streamFailure.Message;
        }

        SfntFaceInfo? streamInfo = streamFailure is null ? streamRead.Info : null;
        var streamCmap = streamRead.Cmap;

        // The in-memory path: locate the face, then parse its tables; the container may only throw InvalidDataException
        var containerFailure = Attempt(() => ParseInMemory(data, faceIndex), out var container);
        if (containerFailure is not null and not InvalidDataException)
        {
            return "the container reader threw " + containerFailure.GetType().Name + ": " + containerFailure.Message;
        }

        // The stream reader is stricter than the container, never more lenient
        if (streamInfo is null)
        {
            tally.Rejected++;
            return null;
        }

        if (container is null)
        {
            return "the stream reader accepted a face that the container reader rejected";
        }

        // The table readers must not throw at all for ranges that the directory validated, and must agree with the stream
        var compareFailure = Attempt(
            () => CompareWithInMemoryTables(data, container, streamInfo.Value, streamCmap, probes),
            out var problem);
        if (compareFailure is not null)
        {
            return "an in-memory table reader threw " + compareFailure.GetType().Name + ": " + compareFailure.Message;
        }

        if (problem is null)
        {
            tally.Accepted++;
        }

        return problem;
    }

    /// <summary>
    ///     Runs an action and returns the exception it threw, if any, so that the caller can check it against the
    ///     documented contract: an exception of any other type is reported together with the failing input (the font,
    ///     the mutation and the seed that the caller adds) instead of ending the test at once.
    /// </summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="action">The action.</param>
    /// <param name="result">Receives the result of the action, or the default value when it threw.</param>
    /// <returns>The exception the action threw, or <see langword="null"/> when it completed.</returns>
    internal static Exception? Attempt<T>(Func<T> action, out T? result)
    {
        T? value = default;
        var exception = Record.Exception(() => value = action());
        result = value;
        return exception;
    }

    /// <summary>
    ///     Counts how many faces the stream reader accepted and rejected, so that a test can see that its mutations are
    ///     neither all harmless nor all fatal.
    /// </summary>
    private sealed class Tally
    {
        /// <summary>
        ///     Gets or sets the number of faces that were accepted and agreed.
        /// </summary>
        public int Accepted { get; set; }

        /// <summary>
        ///     Gets or sets the number of faces that were rejected as invalid data.
        /// </summary>
        public int Rejected { get; set; }
    }

    /// <summary>
    ///     Locates a face in memory: the container at the start of the file, or the face of a collection by its offset.
    /// </summary>
    /// <param name="data">The font data.</param>
    /// <param name="faceIndex">The face index.</param>
    /// <returns>The container of the face.</returns>
    /// <exception cref="InvalidDataException">Thrown when the data or the face index is not valid.</exception>
    private static SfntContainer ParseInMemory(byte[] data, int faceIndex)
    {
        if (SfntContainer.TryReadTtcHeader(data, out var faceOffsets))
        {
            if ((uint)faceIndex >= (uint)faceOffsets.Count)
            {
                throw new InvalidDataException("Face index is outside the collection.");
            }

            return SfntContainer.Parse(data, faceOffsets[faceIndex]);
        }

        if (faceIndex != 0)
        {
            throw new InvalidDataException("Face index must be 0 for a non-collection font file.");
        }

        return SfntContainer.Parse(data);
    }

    /// <summary>
    ///     Reads names, style, and coverage of a face with the in-memory table readers and compares them with the result of
    ///     the stream reader.
    /// </summary>
    /// <param name="data">The font data.</param>
    /// <param name="container">The container of the face.</param>
    /// <param name="streamInfo">The metadata that the stream reader returned.</param>
    /// <param name="streamCmap">The cmap table that the stream reader returned.</param>
    /// <param name="probes">The code points whose coverage is compared.</param>
    /// <returns><see langword="null"/> when they agree; otherwise a description of the difference.</returns>
    private static string? CompareWithInMemoryTables(
        byte[] data, SfntContainer container, SfntFaceInfo streamInfo, CmapTable streamCmap, IReadOnlyList<int> probes)
    {
        var name = container.TryGetTable("name", out var nameRange)
            ? NameTable.Parse(data, nameRange.Offset, nameRange.Length)
            : NameTable.Empty;
        container.TryGetTable("head", out var head);
        var macStyle = SfntContainer.ReadUInt16(data, head.Offset + 44);
        (int Offset, int Length)? os2 = container.TryGetTable("OS/2", out var os2Range) ? os2Range : null;
        (int Offset, int Length)? post = container.TryGetTable("post", out var postRange) ? postRange : null;
        var style = StyleTable.Parse(data, macStyle, os2, post);
        var cmap = container.TryGetTable("cmap", out var cmapRange) && cmapRange.Length <= SfntHeaderReader.MaxCmapTableBytes
            ? CmapTable.Parse(data, cmapRange.Offset, cmapRange.Length)
            : CmapTable.Empty;

        // The stream reader reads the OS/2 table up to 64 bytes and post up to 16 bytes, which is all that StyleTable uses,
        // so the style must be identical
        var memoryInfo = new SfntFaceInfo(
            name.FamilyName, name.SubfamilyName, style.IsBold, style.IsItalic, style.IsFixedPitch, style.WeightClass, style.FsType, style.IsSerif);
        if (memoryInfo != streamInfo)
        {
            return $"the metadata differs: stream {streamInfo}, in-memory {memoryInfo}";
        }

        foreach (var probe in probes)
        {
            if (streamCmap.Covers(probe) != cmap.Covers(probe) || streamCmap.GetGlyphIndex(probe) != cmap.GetGlyphIndex(probe))
            {
                return $"the coverage of U+{probe:X} differs between the stream reader and the in-memory reader";
            }
        }

        return null;
    }

    /// <summary>
    ///     Overwrites one value of the offset table or of a table directory entry.
    /// </summary>
    /// <param name="data">The font data to change in place.</param>
    /// <param name="tableCount">The number of tables of the unchanged font.</param>
    /// <param name="random">The generator.</param>
    /// <returns>A description of the change.</returns>
    private static string RewriteDirectory(byte[] data, int tableCount, SeededRandom random)
    {
        var interesting = new uint[] { 0, 1, 2, 3, 0x7FFFFFFF, 0x80000000, 0xFFFFFFFF, 0xFFFFFFFE, 0xFFFF0000, (uint)data.Length, (uint)data.Length - 1, (uint)data.Length + 1 };
        var value = random.Next(4) == 0 ? (uint)random.NextUInt64() : interesting[random.Next(interesting.Length)];
        switch (random.Next(4))
        {
            case 0:
                WriteUInt32(data, 0, value);
                return $"version = {value:X8}";
            case 1:
                var count = random.Next(2) == 0 ? (ushort)value : (ushort)(tableCount + random.Next(3) - 1);
                data[4] = (byte)(count >> 8);
                data[5] = (byte)count;
                return $"numTables = {count}";
            default:
                var entry = random.Next(Math.Max(1, tableCount));
                var field = random.Next(2) == 0 ? 8 : 12;
                WriteUInt32(data, 12 + (entry * 16) + field, value);
                return $"entry {entry} {(field == 8 ? "offset" : "length")} = {value:X8}";
        }
    }

    /// <summary>
    ///     Overwrites some bytes inside a table.
    /// </summary>
    /// <param name="data">The font data to change in place.</param>
    /// <param name="table">The offset and length of the table.</param>
    /// <param name="random">The generator.</param>
    /// <returns>A description of the change.</returns>
    private static string CorruptTable(byte[] data, (int Offset, int Length) table, SeededRandom random)
    {
        var count = 1 + random.Next(16);
        var extreme = random.Next(3) == 0;
        var first = table.Offset + random.Next(Math.Min(table.Length, 128));
        for (var index = 0; index < count && first + index < table.Offset + table.Length; index++)
        {
            byte value = (byte)random.Next(256);
            if (extreme)
            {
                value = random.Next(2) == 0 ? (byte)0xFF : (byte)0x00;
            }

            data[first + index] = value;
        }

        return $"{count} {(extreme ? "extreme" : "random")} bytes at {first}";
    }

    /// <summary>
    ///     Writes a big-endian 32-bit value into the data.
    /// </summary>
    /// <param name="data">The data.</param>
    /// <param name="offset">The offset of the first byte; must leave four bytes.</param>
    /// <param name="value">The value.</param>
    private static void WriteUInt32(byte[] data, int offset, uint value)
    {
        if (offset + 4 > data.Length)
        {
            return;
        }

        data[offset] = (byte)(value >> 24);
        data[offset + 1] = (byte)(value >> 16);
        data[offset + 2] = (byte)(value >> 8);
        data[offset + 3] = (byte)value;
    }

    /// <summary>
    ///     Builds the code points whose coverage is compared: ASCII, samples of every range, invalid values, and seeded
    ///     random code points.
    /// </summary>
    /// <param name="seed">The seed of the random code points.</param>
    /// <returns>The code points.</returns>
    private static IReadOnlyList<int> BuildProbes(ulong seed)
    {
        var probes = new List<int>();
        probes.AddRange(Enumerable.Range(0, 128));
        probes.AddRange(new[]
        {
            0xA0, 0xFF, 0x100, 0x2011, 0x2211, 0x221D, 0x2603, 0x2713, 0x2717, 0x274C, 0x4E2D, 0xD7FF, 0xD800, 0xDFFF, 0xE000,
            0xF041, 0xF0E0, 0xFFFD, 0xFFFF, 0x10000, 0x1F600, 0x1F64F, 0x10FFFF, 0x110000, -1, int.MinValue, int.MaxValue,
        });
        var random = new SeededRandom(seed);
        for (var index = 0; index < 64; index++)
        {
            probes.Add(random.Next(0x110000));
        }

        return probes;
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
    ///     Reads the 20 bundled fonts of the font packages.
    /// </summary>
    /// <returns>The name and bytes of each font.</returns>
    private static IReadOnlyList<(string Name, byte[] Data)> LoadBundledFonts() => BundledFontData.ReadAll();

    /// <summary>
    ///     A small deterministic pseudo-random generator (SplitMix64), so that the same mutations are produced on every
    ///     runtime and target framework. Shared with the robustness tests of <see cref="FontFace"/>.
    /// </summary>
    internal sealed class SeededRandom
    {
        /// <summary>
        ///     The state of the generator.
        /// </summary>
        private ulong _state;

        /// <summary>
        ///     Initializes a new instance of the <see cref="SeededRandom"/> class.
        /// </summary>
        /// <param name="seed">The seed.</param>
        public SeededRandom(ulong seed)
        {
            _state = seed;
        }

        /// <summary>
        ///     Gets the next 64 random bits.
        /// </summary>
        /// <returns>The value.</returns>
        public ulong NextUInt64()
        {
            _state += 0x9E3779B97F4A7C15;
            var value = _state;
            value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9;
            value = (value ^ (value >> 27)) * 0x94D049BB133111EB;
            return value ^ (value >> 31);
        }

        /// <summary>
        ///     Gets the next value below a bound.
        /// </summary>
        /// <param name="maxExclusive">The exclusive upper bound; at least 1.</param>
        /// <returns>The value from 0 up to the bound.</returns>
        public int Next(int maxExclusive) => (int)(NextUInt64() % (ulong)maxExclusive);
    }
}
