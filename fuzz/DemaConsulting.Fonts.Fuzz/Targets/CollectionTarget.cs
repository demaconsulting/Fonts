namespace DemaConsulting.Fonts.Fuzz.Targets;

/// <summary>
///     Fuzz target for font collections: the <c>ttcf</c> header, the member offsets, and the selection of a member.
/// </summary>
/// <remarks>
///     <para>
///         The first byte of the input selects the face index (its low three bits, 0 to 7); the rest is the font file.
///         The file is read with <see cref="FontFace.FromBytes(byte[], string, int)"/> at that index and with
///         <see cref="FontFace.ReadFaces(byte[], string)"/>. A face that <c>FromBytes</c> accepts is read in full, must
///         have the requested <see cref="FontFace.FaceIndex"/>, and must equal the member that <c>ReadFaces</c> returns
///         for that index. Every member that <c>ReadFaces</c> returns is read in full, the indexes ascend, the count
///         stays within the documented cap of 1,024, and the first few members must equal the faces that
///         <c>FromBytes</c> makes for their indexes.
///     </para>
///     <para>
///         Handled by design: <see cref="InvalidDataException"/> from a factory, which the API documents for malformed
///         font data and for an index at or beyond the face count. Everything else is a defect.
///     </para>
/// </remarks>
internal static class CollectionTarget
{
    /// <summary>The name that is given to the data.</summary>
    private const string Name = "fuzz.ttc";

    /// <summary>The mask that turns the selector byte into a face index (0 to 7).</summary>
    private const int IndexMask = 7;

    /// <summary>
    ///     Reads one font file at the face index that the first byte selects.
    /// </summary>
    /// <param name="data">The selector byte, followed by the bytes of the font file.</param>
    internal static void Run(byte[] data)
    {
        var faceIndex = data.Length > 0 ? data[0] & IndexMask : 0;
        var font = data.Length > 0 ? data.Skip(1).ToArray() : data;

        var members = ReadMembers(font);
        if (members is not null)
        {
            CheckMembers(font, members);
        }

        var face = TryFromBytes(font, faceIndex);
        if (face is null)
        {
            return;
        }

        FaceProbe.Inspect(face);
        if (face.FaceIndex != faceIndex)
        {
            throw new InvalidOperationException($"FromBytes made face {face.FaceIndex} for the index {faceIndex}.");
        }

        // A member that the single-face reader accepts must be among those that the collection reader returns
        var member = members?.FirstOrDefault(candidate => candidate.FaceIndex == faceIndex);
        if (member is null)
        {
            throw new InvalidOperationException($"FromBytes accepted face {faceIndex}, but ReadFaces did not return it.");
        }

        FaceProbe.AssertSame(face, member, $"FromBytes and ReadFaces, face {faceIndex}");
    }

    /// <summary>
    ///     Checks the faces that the collection reader returned.
    /// </summary>
    /// <param name="font">The bytes of the font file.</param>
    /// <param name="members">The faces that <c>ReadFaces</c> returned.</param>
    private static void CheckMembers(byte[] font, IReadOnlyList<FontFace> members)
    {
        if (members.Count == 0 || members.Count > 1024)
        {
            throw new InvalidOperationException($"ReadFaces returned {members.Count} faces; it returns 1 to 1,024.");
        }

        var previous = -1;
        foreach (var index in members.Select(member => member.FaceIndex))
        {
            if (index <= previous)
            {
                throw new InvalidOperationException($"ReadFaces returned face {index} after face {previous}.");
            }

            previous = index;
        }

        foreach (var member in members.Take(FaceProbe.MaxComparedMembers))
        {
            FaceProbe.Inspect(member);
            FaceProbe.AssertMemberMatchesFactory(font, Name, member);
        }
    }

    /// <summary>
    ///     Reads the faces of a font file.
    /// </summary>
    /// <param name="font">The bytes of the font file.</param>
    /// <returns>The faces; null when the data is malformed.</returns>
    private static IReadOnlyList<FontFace>? ReadMembers(byte[] font)
    {
        try
        {
            return FontFace.ReadFaces(font, Name);
        }
        catch (InvalidDataException)
        {
            // Malformed font data, or a collection of which no face can be read: the documented outcome
            return null;
        }
    }

    /// <summary>
    ///     Makes the face at an index.
    /// </summary>
    /// <param name="font">The bytes of the font file.</param>
    /// <param name="faceIndex">The face index.</param>
    /// <returns>The face; null when the data is malformed or has no such face.</returns>
    private static FontFace? TryFromBytes(byte[] font, int faceIndex)
    {
        try
        {
            return FontFace.FromBytes(font, Name, faceIndex);
        }
        catch (InvalidDataException)
        {
            // Malformed font data, or an index at or beyond the face count: the documented outcome
            return null;
        }
    }
}
