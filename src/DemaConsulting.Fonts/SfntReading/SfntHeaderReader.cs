namespace DemaConsulting.Fonts;

/// <summary>
///     The descriptive metadata of one font face, as read by <see cref="SfntHeaderReader"/>.
/// </summary>
/// <param name="FamilyName">The <c>name</c> table family name, or <see langword="null"/> when the face has none.</param>
/// <param name="SubfamilyName">The <c>name</c> table subfamily name, or <see langword="null"/> when the face has none.</param>
/// <param name="Bold">Whether the face is bold (see <see cref="StyleTable.IsBold"/>).</param>
/// <param name="Italic">Whether the face is italic (see <see cref="StyleTable.IsItalic"/>).</param>
/// <param name="FixedPitch">Whether the face is fixed pitch (see <see cref="StyleTable.IsFixedPitch"/>).</param>
/// <param name="WeightClass">The weight class (see <see cref="StyleTable.WeightClass"/>).</param>
/// <param name="FsType">The raw embedding permission bits (see <see cref="StyleTable.FsType"/>).</param>
/// <param name="Serif">The serif class, or <see langword="null"/> when unknown (see <see cref="StyleTable.IsSerif"/>).</param>
internal readonly record struct SfntFaceInfo(
    string? FamilyName,
    string? SubfamilyName,
    bool Bold,
    bool Italic,
    bool FixedPitch,
    int WeightClass,
    ushort FsType,
    bool? Serif)
{
    /// <summary>
    ///     Gets a value indicating whether the font license permits embedding the font (see
    ///     <see cref="StyleTable.AllowsEmbedding"/>).
    /// </summary>
    public bool IsEmbeddable => StyleTable.AllowsEmbedding(FsType);
}

/// <summary>
///     Reads the header-level metadata of a face (face count, names, style, and the <c>cmap</c> table) from a seekable
///     font stream, without loading the whole font file the way an in-memory parse does.
/// </summary>
/// <remarks>
///     <para>
///     Only the 12-byte offset table, the table directory, the leading 54 bytes of <c>head</c>, the first 6 bytes of
///     <c>maxp</c>, the <c>name</c> table, the leading 64 bytes of <c>OS/2</c>, and the leading 16 bytes of <c>post</c> are
///     read for the metadata of a face, and the <c>cmap</c> table when it is asked for: never the glyph, outline, or
///     metrics data. The structural checks match <see cref="SfntContainer.Parse(byte[], int)"/> (every table directory
///     entry lies inside the file, and an <c>OTTO</c> font has a <c>CFF </c> table), plus presence-only checks for the
///     tables that a font needs to be usable (<c>head</c>, <c>maxp</c>, <c>hhea</c>, <c>hmtx</c>, and <c>loca</c> with
///     <c>glyf</c> unless the font is <c>OTTO</c>), a non-zero <c>head.unitsPerEm</c>, a valid
///     <c>head.indexToLocFormat</c> for a face with TrueType outlines, and a <c>maxp</c> version that matches the
///     outline flavor. The outline flavor is declared by <c>sfntVersion</c>: <c>'OTTO'</c> means CFF outlines, and
///     <c>0x00010000</c> or <c>'true'</c> means TrueType outlines, so a TrueType face needs <c>glyf</c> and
///     <c>loca</c> and a version 1.0 <c>maxp</c> whether or not it also carries a (then ignored) <c>CFF </c> table,
///     while an <c>OTTO</c> face needs its <c>CFF </c> table and a version 0.5 <c>maxp</c> whether or not it also
///     carries <c>glyf</c> and <c>loca</c>. The outline data itself is not
///     validated, so a face whose headers are well formed but whose glyph data is corrupt is accepted here.
///     </para>
///     <para>
///     Names and style are derived by <see cref="NameTable"/> and <see cref="StyleTable"/>, the same readers that the
///     in-memory path uses, so a valid font yields identical metadata on both paths.
///     </para>
///     <para>
///     The work is bounded whatever the file declares. The directory is at most 65535 entries of 16 bytes; a <c>name</c>
///     table longer than <see cref="MaxNameTableBytes"/> makes the face malformed, and a <c>cmap</c> table longer than
///     <see cref="MaxCmapTableBytes"/> is treated as having no coverage; neither is allocated from its declared length
///     before it is checked. A stream that ends before data that its own directory promised is malformed data, reported as
///     <see cref="InvalidDataException"/> (not as an end-of-stream error).
///     </para>
///     <para>
///     The class keeps no state, so it is safe to use from several threads at once as long as each thread uses its own
///     stream.
///     </para>
/// </remarks>
internal static class SfntHeaderReader
{
    /// <summary>
    ///     The largest <c>name</c> table, in bytes, that is read: the table is read whole, so a declared length (which only
    ///     has to lie within the file) must not decide how much is allocated. A real name table is a few tens of kilobytes at
    ///     most (the largest among the bundled and the system fonts of a typical machine is about 26 KB), so 1 MiB is far
    ///     above any real font; a face that declares more is treated as malformed.
    /// </summary>
    internal const int MaxNameTableBytes = 1024 * 1024;

    /// <summary>
    ///     The largest <c>cmap</c> table, in bytes, that is read. The table is read whole, so a declared length must not
    ///     decide how much is allocated. Real <c>cmap</c> tables are a few hundred kilobytes at most (a font that covers
    ///     the whole of Unicode with format 12 groups needs far less than 1 MiB), so 4 MiB is far above any real font; a
    ///     face that declares more is treated as having no coverage.
    /// </summary>
    internal const int MaxCmapTableBytes = 4 * 1024 * 1024;

    /// <summary>
    ///     The tables that every usable face must have, whatever its outline flavor.
    /// </summary>
    private static readonly string[] RequiredTables = { "head", "maxp", "hhea", "hmtx" };

    /// <summary>
    ///     The size in bytes of the part of <c>head</c> that is read (everything up to <c>glyphDataFormat</c>).
    /// </summary>
    private const int HeadSize = 54;

    /// <summary>
    ///     The largest number of bytes of <c>OS/2</c> that is read (up to and including <c>fsSelection</c>).
    /// </summary>
    private const int Os2Prefix = 64;

    /// <summary>
    ///     The largest number of bytes of <c>post</c> that is read (up to and including <c>isFixedPitch</c>).
    /// </summary>
    private const int PostPrefix = 16;

    /// <summary>
    ///     The number of bytes of <c>maxp</c> that is read (the version and the glyph count).
    /// </summary>
    private const int MaxpPrefix = 6;

    /// <summary>
    ///     The <c>maxp</c> version of a face with CFF outlines (<c>0.5</c>).
    /// </summary>
    private const uint MaxpVersionCff = 0x00005000;

    /// <summary>
    ///     The smallest length of a <c>maxp</c> table of version 1.0 (the TrueType version).
    /// </summary>
    private const int MaxpTrueTypeMinLength = 32;

    /// <summary>
    ///     Reports how many faces <paramref name="stream"/> holds: the <c>ttcf</c> face count, or <c>1</c> for a font file
    ///     that is not a collection.
    /// </summary>
    /// <param name="stream">A readable, seekable stream. Must not be null. Its position is changed.</param>
    /// <returns>The number of faces; at least 1.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream"/> is null.</exception>
    /// <exception cref="InvalidDataException">
    ///     Thrown when a <c>ttcf</c> header is truncated, has a version other than 1.0 or 2.0, declares no face, or
    ///     declares more faces than its offset table can hold in the file.
    /// </exception>
    public static int GetFaceCount(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var length = stream.Length;
        if (length < 4 || SfntContainer.ReadUInt32(ReadAt(stream, 0, 4), 0) != SfntContainer.TtcTag)
        {
            return 1;
        }

        return (int)Math.Min(ReadFaceCount(stream, length), int.MaxValue);
    }

    /// <summary>
    ///     Reads the metadata of face <paramref name="faceIndex"/> of <paramref name="stream"/>.
    /// </summary>
    /// <param name="stream">A readable, seekable stream. Must not be null. Its position is changed.</param>
    /// <param name="faceIndex">The zero-based face index; must be <c>0</c> for a file that is not a collection.</param>
    /// <returns>The metadata of the face.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream"/> is null.</exception>
    /// <exception cref="InvalidDataException">
    ///     Thrown when the headers are malformed, a required table is missing, the face index is outside the file, or the
    ///     stream ends inside data that the headers promise.
    /// </exception>
    public static SfntFaceInfo ReadFace(Stream stream, int faceIndex)
    {
        var (version, tables) = ReadTables(stream, faceIndex);

        // The outline flavor is what the sfntVersion declares ('OTTO' is CFF, anything else is TrueType); the presence
        // of a 'CFF ' table does not decide it (a TrueType font with a stray 'CFF ' table is still a TrueType font
        // and needs its glyf and loca tables), and an 'OTTO' font without one was already rejected with the directory
        var isCff = version == SfntContainer.OttoVersion;
        ValidateRequiredTables(tables, isCff);
        var macStyle = ValidateHeadAndMaxp(stream, tables, isCff);

        // The name table is optional and is read whole, up to the bound
        var name = tables.TryGetValue("name", out var nameRange)
            ? NameTable.Parse(ReadAt(stream, nameRange.Offset, RequireTableLength(nameRange.Length, MaxNameTableBytes, "name")), 0, (int)nameRange.Length)
            : NameTable.Empty;

        // OS/2 and post are packed, each cut to the bytes that StyleTable reads, into one small buffer
        var os2Length = tables.TryGetValue("OS/2", out var os2Range) ? (int)Math.Min(os2Range.Length, Os2Prefix) : -1;
        var postLength = tables.TryGetValue("post", out var postRange) ? (int)Math.Min(postRange.Length, PostPrefix) : -1;
        var packed = new byte[Math.Max(os2Length, 0) + Math.Max(postLength, 0)];
        if (os2Length >= 0)
        {
            ReadAt(stream, os2Range.Offset, os2Length).CopyTo(packed, 0);
        }

        if (postLength >= 0)
        {
            ReadAt(stream, postRange.Offset, postLength).CopyTo(packed, Math.Max(os2Length, 0));
        }

        (int, int)? os2 = os2Length >= 0 ? (0, os2Length) : null;
        (int, int)? post = postLength >= 0 ? (Math.Max(os2Length, 0), postLength) : null;
        var style = StyleTable.Parse(packed, macStyle, os2, post);
        return new SfntFaceInfo(
            name.FamilyName,
            name.SubfamilyName,
            style.IsBold,
            style.IsItalic,
            style.IsFixedPitch,
            style.WeightClass,
            style.FsType,
            style.IsSerif);
    }

    /// <summary>
    ///     Reads the <c>cmap</c> table of face <paramref name="faceIndex"/> of <paramref name="stream"/> and parses it.
    /// </summary>
    /// <remarks>
    ///     Only the table directory and the <c>cmap</c> table are read. A face without a <c>cmap</c> table, or with one
    ///     that is longer than <see cref="MaxCmapTableBytes"/>, has no coverage and gets the empty table; the table is
    ///     never allocated from a declared length above the bound. The face is not checked for the tables that
    ///     <see cref="ReadFace"/> requires, because coverage can be asked of a face that is known to be valid.
    /// </remarks>
    /// <param name="stream">A readable, seekable stream. Must not be null. Its position is changed.</param>
    /// <param name="faceIndex">The zero-based face index; must be <c>0</c> for a file that is not a collection.</param>
    /// <returns>The parsed <c>cmap</c> table, or <see cref="CmapTable.Empty"/> when there is no usable one.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream"/> is null.</exception>
    /// <exception cref="InvalidDataException">
    ///     Thrown when the headers are malformed, the face index is outside the file, or the stream ends inside the table.
    /// </exception>
    public static CmapTable ReadCmapTable(Stream stream, int faceIndex)
    {
        var (_, tables) = ReadTables(stream, faceIndex);
        if (!tables.TryGetValue("cmap", out var range) || range.Length > MaxCmapTableBytes)
        {
            return CmapTable.Empty;
        }

        var buffer = ReadAt(stream, range.Offset, (int)range.Length);
        return CmapTable.Parse(buffer, 0, buffer.Length);
    }

    /// <summary>
    ///     Checks a declared table length against a bound before the table is allocated.
    /// </summary>
    /// <param name="length">The declared length.</param>
    /// <param name="bound">The largest length that is read.</param>
    /// <param name="tag">The table tag, for the message.</param>
    /// <returns>The length as an <see cref="int"/>.</returns>
    /// <exception cref="InvalidDataException">Thrown when the length exceeds the bound.</exception>
    private static int RequireTableLength(long length, int bound, string tag) =>
        length <= bound
            ? (int)length
            : throw new InvalidDataException($"The '{tag}' table is larger than any real font's.");

    /// <summary>
    ///     Resolves the face and reads its table directory.
    /// </summary>
    /// <param name="stream">The stream. Must not be null.</param>
    /// <param name="faceIndex">The zero-based face index.</param>
    /// <returns>
    ///     The <c>sfntVersion</c> of the face and the offset and length of every table of the face, keyed by tag.
    /// </returns>
    private static (uint Version, Dictionary<string, (long Offset, long Length)> Tables) ReadTables(Stream stream, int faceIndex)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var length = stream.Length;
        var offsetTableStart = ResolveOffsetTableStart(stream, length, faceIndex);
        return ReadTableDirectory(stream, offsetTableStart, length);
    }

    /// <summary>
    ///     Finds the offset table of a face: its position in the collection, or 0 for a file that is not a collection.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="length">The length of the stream.</param>
    /// <param name="faceIndex">The zero-based face index.</param>
    /// <returns>The offset of the offset table.</returns>
    private static long ResolveOffsetTableStart(Stream stream, long length, int faceIndex)
    {
        if (length >= 4 && SfntContainer.ReadUInt32(ReadAt(stream, 0, 4), 0) == SfntContainer.TtcTag)
        {
            return ReadFaceOffset(stream, length, faceIndex);
        }

        if (faceIndex != 0)
        {
            throw new InvalidDataException("Face index must be 0 for a non-collection font file.");
        }

        return 0L;
    }

    /// <summary>
    ///     Reads the offset table and the table directory of one face, validating every entry against the file length.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="offsetTableStart">The offset of the offset table.</param>
    /// <param name="length">The length of the stream.</param>
    /// <returns>The <c>sfntVersion</c> and the offset and length of every table, keyed by tag.</returns>
    private static (uint Version, Dictionary<string, (long Offset, long Length)> Tables) ReadTableDirectory(
        Stream stream, long offsetTableStart, long length)
    {
        if (offsetTableStart + SfntContainer.OffsetTableSize > length)
        {
            throw new InvalidDataException("Font data is too short to contain an SFNT offset table.");
        }

        var header = ReadAt(stream, offsetTableStart, SfntContainer.OffsetTableSize);
        var version = SfntContainer.ReadUInt32(header, 0);
        if (!SfntContainer.IsRecognizedVersion(version))
        {
            throw new InvalidDataException($"Unrecognized SFNT version 0x{version:X8}.");
        }

        var numTables = SfntContainer.ReadUInt16(header, 4);
        var directoryBytes = (long)numTables * SfntContainer.TableDirectoryEntrySize;
        if (offsetTableStart + SfntContainer.OffsetTableSize + directoryBytes > length)
        {
            throw new InvalidDataException("Font data is too short to contain its declared table directory.");
        }

        // The directory is at most 65535 entries of 16 bytes, so reading it whole is bounded
        var directory = ReadAt(stream, offsetTableStart + SfntContainer.OffsetTableSize, (int)directoryBytes);
        var tables = new Dictionary<string, (long Offset, long Length)>(numTables, StringComparer.Ordinal);
        for (var index = 0; index < numTables; index++)
        {
            var entry = index * SfntContainer.TableDirectoryEntrySize;
            var tag = SfntContainer.ReadTag(directory, entry);
            var tableOffset = SfntContainer.ReadUInt32(directory, entry + 8);
            var tableLength = SfntContainer.ReadUInt32(directory, entry + 12);
            if ((long)tableOffset + tableLength > length)
            {
                throw new InvalidDataException(
                    $"Table '{tag}' offset/length ({tableOffset}/{tableLength}) exceeds the font data bounds.");
            }

            tables[tag] = (tableOffset, tableLength);
        }

        if (version == SfntContainer.OttoVersion && !tables.ContainsKey("CFF "))
        {
            throw new InvalidDataException("Font uses CFF/OpenType ('OTTO') outlines but has no 'CFF ' table.");
        }

        return (version, tables);
    }

    /// <summary>
    ///     Checks that the tables that every usable face needs are present.
    /// </summary>
    /// <param name="tables">The table directory.</param>
    /// <param name="isCff">Whether the face has CFF outlines (<c>sfntVersion</c> <c>'OTTO'</c>).</param>
    /// <exception cref="InvalidDataException">Thrown when a required table is missing.</exception>
    private static void ValidateRequiredTables(Dictionary<string, (long Offset, long Length)> tables, bool isCff)
    {
        var missingTable = RequiredTables.FirstOrDefault(tag => !tables.ContainsKey(tag));
        if (missingTable is not null)
        {
            throw new InvalidDataException($"Required table '{missingTable}' is missing from the font.");
        }

        if (!isCff && (!tables.ContainsKey("loca") || !tables.ContainsKey("glyf")))
        {
            throw new InvalidDataException("Required table 'loca' or 'glyf' is missing from the font.");
        }
    }

    /// <summary>
    ///     Reads and validates the leading bytes of <c>head</c> and <c>maxp</c>.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="tables">The table directory.</param>
    /// <param name="isCff">Whether the face has CFF outlines (<c>sfntVersion</c> <c>'OTTO'</c>).</param>
    /// <returns>The <c>head.macStyle</c> field.</returns>
    /// <exception cref="InvalidDataException">Thrown when either table is too short or inconsistent.</exception>
    private static ushort ValidateHeadAndMaxp(Stream stream, Dictionary<string, (long Offset, long Length)> tables, bool isCff)
    {
        var head = tables["head"];
        if (head.Length < HeadSize)
        {
            throw new InvalidDataException("The 'head' table is too short.");
        }

        var headBytes = ReadAt(stream, head.Offset, HeadSize);
        if (SfntContainer.ReadUInt16(headBytes, 18) == 0)
        {
            throw new InvalidDataException("'head.unitsPerEm' must not be zero.");
        }

        // A face with TrueType outlines needs a valid loca format selector
        if (!isCff)
        {
            var indexToLocFormat = SfntContainer.ReadInt16(headBytes, 50);
            if (indexToLocFormat != 0 && indexToLocFormat != 1)
            {
                throw new InvalidDataException($"'head.indexToLocFormat' has an unsupported value ({indexToLocFormat}).");
            }
        }

        var macStyle = SfntContainer.ReadUInt16(headBytes, 44);

        var maxp = tables["maxp"];
        if (maxp.Length < MaxpPrefix)
        {
            throw new InvalidDataException("The 'maxp' table is too short.");
        }

        var maxpVersion = SfntContainer.ReadUInt32(ReadAt(stream, maxp.Offset, MaxpPrefix), 0);
        var consistent = isCff
            ? maxpVersion == MaxpVersionCff
            : maxpVersion == SfntContainer.TrueTypeVersion && maxp.Length >= MaxpTrueTypeMinLength;
        if (!consistent)
        {
            throw new InvalidDataException("The 'maxp' table is inconsistent with the font's outline flavor.");
        }

        return macStyle;
    }

    /// <summary>
    ///     Reads and validates the version and the face count that a <c>ttcf</c> header declares, without reading the
    ///     face offset table: the version must be 1.0 or 2.0, the count must be non-zero, and the declared header (the
    ///     face offset table and, for version 2.0, the digital-signature fields) must fit in the file, so a header that
    ///     cannot be true is rejected before anything is sized or read from it. Nothing is allocated from the count (a
    ///     face offset is read one at a time, only when a face is asked for), so a count above
    ///     <see cref="FontFace.MaxFacesPerFile"/> that does fit in the file is reported as it is, and the callers that
    ///     return faces (<c>FontFace.ReadFaces</c>) cap the work themselves.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="length">The length of the stream.</param>
    /// <returns>The declared face count.</returns>
    /// <exception cref="InvalidDataException">
    ///     Thrown when the header is truncated, its version is not 1.0 or 2.0, or the count cannot be true.
    /// </exception>
    private static uint ReadFaceCount(Stream stream, long length)
    {
        if (length < SfntContainer.TtcHeaderPrefixSize)
        {
            throw new InvalidDataException("Font data is too short to contain a 'ttcf' header.");
        }

        var prefix = ReadAt(stream, 0, SfntContainer.TtcHeaderPrefixSize);
        var majorVersion = SfntContainer.ReadUInt16(prefix, 4);
        var minorVersion = SfntContainer.ReadUInt16(prefix, 6);
        var numFonts = SfntContainer.ReadUInt32(prefix, 8);

        // The version decides the header layout, so it is validated (by the rule that the in-memory reader shares)
        // before the layout is used
        var headerLength = SfntContainer.TtcHeaderLength(majorVersion, minorVersion, numFonts);
        if (numFonts == 0)
        {
            throw new InvalidDataException("A 'ttcf' container must declare at least one font.");
        }

        if (headerLength > length)
        {
            throw new InvalidDataException("Font data is too short to contain its declared 'ttcf' header.");
        }

        return numFonts;
    }

    /// <summary>
    ///     Reads the offset of one face of a <c>ttcf</c> collection (only that entry of the face offset table).
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="length">The length of the stream.</param>
    /// <param name="faceIndex">The zero-based face index.</param>
    /// <returns>The offset of the offset table of the face.</returns>
    /// <exception cref="InvalidDataException">Thrown when the face index or the face offset is outside the file.</exception>
    private static long ReadFaceOffset(Stream stream, long length, int faceIndex)
    {
        var numFonts = ReadFaceCount(stream, length);
        if ((uint)faceIndex >= numFonts)
        {
            throw new InvalidDataException("Face index is outside the collection.");
        }

        var offset = SfntContainer.ReadUInt32(ReadAt(stream, SfntContainer.TtcHeaderPrefixSize + ((long)faceIndex * 4), 4), 0);
        if (offset > length)
        {
            throw new InvalidDataException("A 'ttcf' face offset exceeds the font data bounds.");
        }

        return offset;
    }

    /// <summary>
    ///     Reads exactly <paramref name="count"/> bytes at a position.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="position">The position of the first byte.</param>
    /// <param name="count">The number of bytes; the caller has bounded it.</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="InvalidDataException">
    ///     Thrown when the stream ends before <paramref name="count"/> bytes could be read, which means that the data that
    ///     the headers promised is not there.
    /// </exception>
    private static byte[] ReadAt(Stream stream, long position, int count)
    {
        var buffer = new byte[count];
        stream.Seek(position, SeekOrigin.Begin);
        try
        {
            stream.ReadExactly(buffer, 0, count);
        }
        catch (EndOfStreamException exception)
        {
            throw new InvalidDataException("The font data ends before the data that its headers declare.", exception);
        }

        return buffer;
    }
}
