namespace DemaConsulting.Fonts.Fuzz.Targets;

/// <summary>
///     What the fuzz targets check about a <see cref="FontFace"/> that the library accepted: it reads every member, probes
///     the character coverage, and compares two faces that must be the same.
/// </summary>
/// <remarks>
///     <para>
///         Nothing here catches an exception. The factories are the only calls that may throw
///         <see cref="InvalidDataException"/> for a malformed font, and the targets handle it around the factory call
///         alone. Every member of an accepted face and <see cref="FontFace.Covers(int)"/> must never throw, so an
///         exception from this class is a defect. A disagreement between two paths that must agree (bytes and file,
///         <c>FromBytes</c> and <c>ReadFaces</c>) is a defect as well, and is reported as an
///         <see cref="InvalidOperationException"/>, which no target handles.
///     </para>
///     <para>
///         The class is compiled into the test assembly too, so it uses only what every test framework of the
///         repository (including .NET Framework) offers.
///     </para>
/// </remarks>
internal static class FaceProbe
{
    /// <summary>
    ///     The most members of a collection that a target compares one by one (a collection may declare up to 1,024).
    /// </summary>
    internal const int MaxComparedMembers = 4;

    /// <summary>
    ///     The code points that coverage is probed for: ASCII, samples of the Basic Multilingual Plane, the private use
    ///     area at which symbol fonts map, the surrogates, the supplementary planes, and values that are not code points.
    /// </summary>
    private static readonly int[] Probes = BuildProbes();

    /// <summary>
    ///     Reads every member of an accepted face and checks what must hold for any face.
    /// </summary>
    /// <param name="face">The face.</param>
    /// <exception cref="InvalidOperationException">Thrown when the face breaks one of its documented guarantees.</exception>
    internal static void Inspect(FontFace face)
    {
        // Every header member; none may throw for an accepted face
        _ = face.Family;
        _ = face.SubfamilyName;
        _ = face.WeightClass;
        _ = face.IsBold;
        _ = face.IsItalic;
        _ = face.IsFixedPitch;
        _ = face.IsSerif;
        _ = face.FsType;
        _ = face.IsEmbeddable;
        _ = face.FileName;
        _ = face.FilePath;
        _ = face.License;

        if (face.FaceIndex < 0)
        {
            throw new InvalidOperationException($"FaceIndex is negative: {face.FaceIndex}.");
        }

        // The data: the length, the checksum, the stream, and the bytes describe the same file
        var bytes = face.ReadAllBytes();
        if (face.Length != bytes.Length)
        {
            throw new InvalidOperationException($"Length {face.Length} differs from the {bytes.Length} bytes that ReadAllBytes returned.");
        }

        if (face.Sha256.Length != 64)
        {
            throw new InvalidOperationException($"Sha256 is not 64 characters long: '{face.Sha256}'.");
        }

        using (var stream = face.Open())
        {
            _ = stream.ReadByte();
        }

        // Coverage: never throws; a negative value, a surrogate, and a value beyond U+10FFFF are not characters and are
        // never covered
        foreach (var codePoint in Probes)
        {
            var covered = face.Covers(codePoint);
            if (covered && !IsScalarValue(codePoint))
            {
                throw new InvalidOperationException($"Covers(0x{codePoint:X}) is true for a value that is not a Unicode scalar value.");
            }
        }
    }

    /// <summary>
    ///     Checks that two faces, made from the same font data by two paths, describe the same face.
    /// </summary>
    /// <param name="expected">The face of the reference path.</param>
    /// <param name="actual">The face of the path under comparison.</param>
    /// <param name="path">What is compared, for the message.</param>
    /// <exception cref="InvalidOperationException">Thrown when the faces differ.</exception>
    internal static void AssertSame(FontFace expected, FontFace actual, string path)
    {
        Same(path, "FaceIndex", expected.FaceIndex, actual.FaceIndex);
        Same(path, "Family", expected.Family, actual.Family);
        Same(path, "SubfamilyName", expected.SubfamilyName, actual.SubfamilyName);
        Same(path, "WeightClass", expected.WeightClass, actual.WeightClass);
        Same(path, "IsBold", expected.IsBold, actual.IsBold);
        Same(path, "IsItalic", expected.IsItalic, actual.IsItalic);
        Same(path, "IsFixedPitch", expected.IsFixedPitch, actual.IsFixedPitch);
        Same(path, "IsSerif", expected.IsSerif, actual.IsSerif);
        Same(path, "FsType", expected.FsType, actual.FsType);
        Same(path, "IsEmbeddable", expected.IsEmbeddable, actual.IsEmbeddable);
        Same(path, "Length", expected.Length, actual.Length);
        Same(path, "Sha256", expected.Sha256, actual.Sha256);
        foreach (var codePoint in Probes)
        {
            Same(path, $"Covers(0x{codePoint:X})", expected.Covers(codePoint), actual.Covers(codePoint));
        }
    }

    /// <summary>
    ///     Checks that a face that a collection reader returned is the face that the factory returns for the same index.
    /// </summary>
    /// <param name="data">The font data.</param>
    /// <param name="name">The name that is given to the data.</param>
    /// <param name="member">A face that <c>ReadFaces</c> returned.</param>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when <c>FromBytes</c> rejects a member that <c>ReadFaces</c> returned, or the two faces differ.
    /// </exception>
    internal static void AssertMemberMatchesFactory(byte[] data, string name, FontFace member)
    {
        // A member that ReadFaces accepted must be accepted by FromBytes too; an InvalidDataException escaping here is
        // not the handled outcome of the target but a disagreement, so it is reported as one
        FontFace face;
        try
        {
            face = FontFace.FromBytes(data, name, member.FaceIndex);
        }
        catch (InvalidDataException exception)
        {
            throw new InvalidOperationException($"ReadFaces returned face {member.FaceIndex}, but FromBytes rejected it: {exception.Message}", exception);
        }

        AssertSame(member, face, $"ReadFaces and FromBytes, face {member.FaceIndex}");
    }

    /// <summary>
    ///     Determines whether a value is a Unicode scalar value.
    /// </summary>
    /// <param name="codePoint">The value.</param>
    /// <returns>True when the value is in U+0000 to U+10FFFF and not a surrogate.</returns>
    private static bool IsScalarValue(int codePoint)
    {
        return codePoint >= 0 && codePoint <= 0x10FFFF && (codePoint < 0xD800 || codePoint > 0xDFFF);
    }

    /// <summary>
    ///     Compares one value of two faces.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="path">What is compared, for the message.</param>
    /// <param name="member">The name of the member, for the message.</param>
    /// <param name="expected">The value of the reference.</param>
    /// <param name="actual">The value under comparison.</param>
    private static void Same<T>(string path, string member, T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"{path}: {member} differs: {expected} versus {actual}.");
        }
    }

    /// <summary>
    ///     Builds the probe set.
    /// </summary>
    /// <returns>The code points, in ascending order of group.</returns>
    private static int[] BuildProbes()
    {
        var probes = new List<int>();
        AddLatin(probes);
        AddBasicMultilingualPlane(probes);
        AddPrivateUseAndSurrogates(probes);
        AddSupplementaryPlanes(probes);
        return probes.ToArray();
    }

    /// <summary>
    ///     Adds ASCII and Latin-1 in full.
    /// </summary>
    /// <param name="probes">The probe set to add to.</param>
    private static void AddLatin(List<int> probes)
    {
        for (var codePoint = 0; codePoint <= 0xFF; codePoint++)
        {
            probes.Add(codePoint);
        }
    }

    /// <summary>
    ///     Adds the Basic Multilingual Plane, sampled with a stride that visits every block.
    /// </summary>
    /// <param name="probes">The probe set to add to.</param>
    private static void AddBasicMultilingualPlane(List<int> probes)
    {
        for (var codePoint = 0x100; codePoint < 0xD800; codePoint += 61)
        {
            probes.Add(codePoint);
        }
    }

    /// <summary>
    ///     Adds the private use area, where symbol fonts map (U+F000 to U+F0FF), and the surrogates and their edges.
    /// </summary>
    /// <param name="probes">The probe set to add to.</param>
    private static void AddPrivateUseAndSurrogates(List<int> probes)
    {
        for (var codePoint = 0xF000; codePoint <= 0xF0FF; codePoint += 7)
        {
            probes.Add(codePoint);
        }

        probes.AddRange(new[] { 0xD7FF, 0xD800, 0xDBFF, 0xDC00, 0xDFFF, 0xE000, 0xFFFD, 0xFFFE, 0xFFFF });
    }

    /// <summary>
    ///     Adds the supplementary planes (emoji, math alphanumerics, symbols), and values that are not code points.
    /// </summary>
    /// <param name="probes">The probe set to add to.</param>
    private static void AddSupplementaryPlanes(List<int> probes)
    {
        for (var codePoint = 0x10000; codePoint < 0x30000; codePoint += 509)
        {
            probes.Add(codePoint);
        }

        probes.AddRange(new[] { 0x1D400, 0x1F600, 0x1F64F, 0xE0001, 0x10FFFF, 0x110000, int.MaxValue, -1, int.MinValue });
    }
}
