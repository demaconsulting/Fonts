namespace DemaConsulting.Fonts.Fuzz.Targets;

/// <summary>
///     Fuzz target for the font readers behind <see cref="FontFace.FromBytes(byte[], string, int)"/>: the offset table,
///     the table directory, <c>head</c>, <c>maxp</c>, <c>hhea</c>, <c>name</c>, <c>OS/2</c>, <c>post</c>, and <c>cmap</c>.
/// </summary>
/// <remarks>
///     <para>
///         The input is the whole font file. It is read with <see cref="FontFace.FromBytes(byte[], string, int)"/> as face
///         0. A font that is accepted is used as a consumer uses it: every header member is read, the checksum and the
///         length are computed, the data is opened, and the coverage of a fixed set of code points is probed (ASCII,
///         samples of the Basic Multilingual Plane, the private use area of symbol fonts, surrogates, supplementary
///         planes, and values that are not code points). <see cref="FontFace.ReadFaces(byte[], string)"/> must then
///         accept the data too and return the same first face, and every face that it returns must equal the face that
///         <c>FromBytes</c> makes for the same index. The selection API is checked on the accepted face as well:
///         <c>IsEmbeddable</c> against the OpenType rule for <c>fsType</c>, <c>WithFamily</c> and <c>WithStyle</c> (in
///         either order), <c>Equals</c> and <c>GetHashCode</c> (a face equals itself and a face that is made again from
///         the same bytes, with the same hash code), and <c>GlyphFallback.SplitRuns</c> with the face as the primary face
///         over a chain that holds the face.
///     </para>
///     <para>
///         Handled by design: <see cref="InvalidDataException"/> from a factory, which the API documents for malformed
///         font data. Everything else is a defect, including <c>IndexOutOfRangeException</c>, <c>OverflowException</c>,
///         <c>NullReferenceException</c>, and <c>EndOfStreamException</c>.
///     </para>
/// </remarks>
internal static class FaceTarget
{
    /// <summary>The name that is given to the data.</summary>
    private const string Name = "fuzz.ttf";

    /// <summary>
    ///     Reads one font file.
    /// </summary>
    /// <param name="data">The bytes of the font file.</param>
    internal static void Run(byte[] data)
    {
        var face = TryFromBytes(data);
        if (face is not null)
        {
            FaceProbe.Inspect(face);

            // The selection API on the accepted face: embedding rule, overrides, equality, hash code, and the run split
            FaceProbe.InspectSelection(face, data, Name);

            // The collection reader must accept what the single-face reader accepted, and agree on the first face
            var faces = FontFace.ReadFaces(data, Name);
            FaceProbe.AssertSame(face, faces[0], "FromBytes and ReadFaces, first face");
        }

        CompareCollectionMembers(data);
    }

    /// <summary>
    ///     Reads the faces of a font file with the collection reader and checks the first few against the factory.
    /// </summary>
    /// <param name="data">The bytes of the font file.</param>
    private static void CompareCollectionMembers(byte[] data)
    {
        IReadOnlyList<FontFace> faces;
        try
        {
            faces = FontFace.ReadFaces(data, Name);
        }
        catch (InvalidDataException)
        {
            // Malformed data: the documented outcome
            return;
        }

        foreach (var member in faces.Take(FaceProbe.MaxComparedMembers))
        {
            FaceProbe.Inspect(member);
            FaceProbe.AssertMemberMatchesFactory(data, Name, member);
        }
    }

    /// <summary>
    ///     Makes the face of a font file.
    /// </summary>
    /// <param name="data">The bytes of the font file.</param>
    /// <returns>The face; null when the data is malformed.</returns>
    private static FontFace? TryFromBytes(byte[] data)
    {
        try
        {
            return FontFace.FromBytes(data, Name);
        }
        catch (InvalidDataException)
        {
            // Malformed font data: the documented outcome
            return null;
        }
    }
}
