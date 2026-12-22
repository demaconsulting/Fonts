namespace DemaConsulting.Fonts.Fuzz.Targets;

/// <summary>
///     Fuzz target for the font readers behind <see cref="FontFace.FromFile(string, int)"/>: the same readers as the
///     <c>face</c> target, over a real file stream, which reads the font in small pieces instead of from memory.
/// </summary>
/// <remarks>
///     <para>
///         The input is written to a file in a folder that belongs to the process, and the file is read with
///         <see cref="FontFace.FromFile(string, int)"/> and <see cref="FontFace.ReadFaces(string)"/>. The result must be
///         the same as for the same bytes in memory: both paths accept the font or both reject it, and an accepted face
///         has the same header, the same length and checksum, and the same coverage. Every accepted face is read in full.
///     </para>
///     <para>
///         Handled by design: <see cref="InvalidDataException"/> from a factory, which the API documents for malformed
///         font data. Everything else is a defect. An <see cref="IOException"/> is a defect here too: the file is the
///         harness's own and exists, so a failure to read it means that the library mishandled the stream.
///     </para>
/// </remarks>
internal static class FileTarget
{
    /// <summary>The name that is given to the data in memory.</summary>
    private const string Name = "fuzz.ttf";

    /// <summary>Serializes the use of the file when the target runs on more than one thread (the replay tests may).</summary>
    private static readonly object Gate = new();

    /// <summary>The folder that holds the file of this process, created on first use and removed when the process exits.</summary>
    private static string? _folder;

    /// <summary>
    ///     Reads one font file from disk and from memory and compares the results.
    /// </summary>
    /// <param name="data">The bytes of the font file.</param>
    internal static void Run(byte[] data)
    {
        lock (Gate)
        {
            var path = Path.Combine(GetFolder(), Name);
            File.WriteAllBytes(path, data);
            CompareFace(data, path);
            CompareCollection(data, path);
        }
    }

    /// <summary>
    ///     Compares the single-face readers of the file and of the memory.
    /// </summary>
    /// <param name="data">The bytes of the font file.</param>
    /// <param name="path">The file that holds the same bytes.</param>
    private static void CompareFace(byte[] data, string path)
    {
        var fromBytes = Try(() => FontFace.FromBytes(data, Name));
        var fromFile = Try(() => FontFace.FromFile(path));
        if ((fromBytes is null) != (fromFile is null))
        {
            throw new InvalidOperationException(
                $"FromBytes and FromFile disagree: FromBytes {Describe(fromBytes)}, FromFile {Describe(fromFile)}.");
        }

        if (fromBytes is null || fromFile is null)
        {
            return;
        }

        FaceProbe.Inspect(fromFile);
        FaceProbe.AssertSame(fromBytes, fromFile, "FromBytes and FromFile");
    }

    /// <summary>
    ///     Compares the collection readers of the file and of the memory.
    /// </summary>
    /// <param name="data">The bytes of the font file.</param>
    /// <param name="path">The file that holds the same bytes.</param>
    private static void CompareCollection(byte[] data, string path)
    {
        var fromBytes = Try(() => FontFace.ReadFaces(data, Name));
        var fromFile = Try(() => FontFace.ReadFaces(path));
        if ((fromBytes is null) != (fromFile is null))
        {
            throw new InvalidOperationException(
                $"ReadFaces of the bytes and of the file disagree: bytes {Describe(fromBytes)}, file {Describe(fromFile)}.");
        }

        if (fromBytes is null || fromFile is null)
        {
            return;
        }

        if (fromBytes.Count != fromFile.Count)
        {
            throw new InvalidOperationException($"ReadFaces returned {fromBytes.Count} faces for the bytes and {fromFile.Count} for the file.");
        }

        for (var index = 0; index < fromFile.Count && index < FaceProbe.MaxComparedMembers; index++)
        {
            FaceProbe.Inspect(fromFile[index]);
            FaceProbe.AssertSame(fromBytes[index], fromFile[index], $"ReadFaces of the bytes and of the file, member {index}");
        }
    }

    /// <summary>
    ///     Runs a factory and handles the documented outcome for malformed data.
    /// </summary>
    /// <typeparam name="T">The type that the factory returns.</typeparam>
    /// <param name="factory">The factory call.</param>
    /// <returns>The result; null when the data is malformed.</returns>
    private static T? Try<T>(Func<T> factory)
        where T : class
    {
        try
        {
            return factory();
        }
        catch (InvalidDataException)
        {
            // Malformed font data: the documented outcome
            return null;
        }
    }

    /// <summary>
    ///     Describes the outcome of a factory for a message.
    /// </summary>
    /// <param name="result">The result, or null when the data was rejected.</param>
    /// <returns>The description.</returns>
    private static string Describe(object? result) => result is null ? "rejected the font" : "accepted the font";

    /// <summary>
    ///     Gets the folder of this process, creating it on first use.
    /// </summary>
    /// <returns>The folder.</returns>
    private static string GetFolder()
    {
        if (_folder is not null)
        {
            return _folder;
        }

        var folder = Path.Combine(Path.GetTempPath(), "fonts-fuzz-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => RemoveFolder(folder);
        _folder = folder;
        return folder;
    }

    /// <summary>
    ///     Removes the folder of the process; a leftover folder in the temporary folder is harmless, so a failure is ignored.
    /// </summary>
    /// <param name="folder">The folder.</param>
    private static void RemoveFolder(string folder)
    {
        try
        {
            Directory.Delete(folder, true);
        }
        catch (IOException)
        {
            // The folder is in the temporary folder of the machine; the operating system cleans it up
        }
        catch (UnauthorizedAccessException)
        {
            // As above
        }
    }
}
