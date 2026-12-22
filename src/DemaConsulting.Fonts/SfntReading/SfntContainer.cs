namespace DemaConsulting.Fonts;

/// <summary>
///     Parses the SFNT offset table and table directory shared by TrueType (<c>glyf</c>-based) and OpenType (CFF-based)
///     font files, parses the leading <c>ttcf</c> TrueType Collection header when present, and hosts the big-endian
///     primitive readers and the format constants that the other font readers of the library share.
/// </summary>
/// <remarks>
///     <para>
///     <c>sfntVersion</c> must be <c>0x00010000</c>, the classic Macintosh <c>'true'</c> tag, or the CFF/OpenType tag
///     <c>'OTTO'</c>; any other value is rejected with <see cref="InvalidDataException"/>. An <c>'OTTO'</c>-tagged font
///     whose table directory has no <c>CFF </c> table is structurally inconsistent (it claims CFF outlines and supplies
///     none), so it is rejected here, at the container level, from the table directory that this type already parses.
///     Whether a <c>'true'</c> or <c>0x00010000</c> font supplies the tables that its outlines need is not decided here:
///     that depends on what the caller wants to do with the font.
///     </para>
///     <para>
///     Every table directory entry's <c>offset</c> and <c>length</c> are validated against the length of the data with
///     <see langword="long"/> arithmetic (never raw <see langword="uint"/> addition), so a huge offset or length can never
///     overflow the bounds check itself. A directory that passes is therefore safe to read from by every other reader.
///     </para>
///     <para>
///     SFNT multi-byte fields are always big-endian regardless of the host. Every primitive reader here composes its
///     result from individual bytes (never <c>BitConverter</c> or <c>BinaryPrimitives</c>), so the code is correct on
///     every target framework, including .NET Framework and .NET Standard 2.0, which have no <c>BinaryPrimitives</c>.
///     </para>
///     <para>
///     Instances are immutable and the static members keep no state, so everything here is safe to use from several
///     threads at once.
///     </para>
/// </remarks>
internal sealed class SfntContainer
{
    /// <summary>
    ///     The <c>sfntVersion</c> value of a font with TrueType outlines.
    /// </summary>
    internal const uint TrueTypeVersion = 0x00010000;

    /// <summary>
    ///     The classic Macintosh <c>sfntVersion</c> tag (<c>'true'</c>) that some TrueType-outline fonts use.
    /// </summary>
    internal const uint MacTrueVersion = 0x74727565;

    /// <summary>
    ///     The CFF/OpenType <c>sfntVersion</c> tag (<c>'OTTO'</c>). It is accepted only when the table directory also
    ///     declares a <c>CFF </c> table (see the remarks of this class).
    /// </summary>
    internal const uint OttoVersion = 0x4F54544F;

    /// <summary>
    ///     The TrueType Collection <c>ttcTag</c> value (<c>'ttcf'</c>), which identifies a collection of several faces
    ///     instead of a bare SFNT offset table.
    /// </summary>
    internal const uint TtcTag = 0x74746366;

    /// <summary>
    ///     The size in bytes of the SFNT offset table.
    /// </summary>
    internal const int OffsetTableSize = 12;

    /// <summary>
    ///     The size in bytes of one table directory entry.
    /// </summary>
    internal const int TableDirectoryEntrySize = 16;

    /// <summary>
    ///     The size in bytes of the fixed <c>ttcf</c> header prefix (<c>ttcTag</c>, <c>majorVersion</c>,
    ///     <c>minorVersion</c>, <c>numFonts</c>) that precedes the per-face offset table.
    /// </summary>
    internal const int TtcHeaderPrefixSize = 12;

    /// <summary>
    ///     The size in bytes of the three digital-signature fields (the tag, the length, and the
    ///     offset) that a version 2.0 <c>ttcf</c> header carries after its face offset table.
    /// </summary>
    internal const int TtcSignatureFieldsSize = 12;

    /// <summary>
    ///     The <c>majorVersion</c> of a <c>ttcf</c> header that has no digital-signature fields (version 1.0).
    /// </summary>
    internal const ushort TtcMajorVersion1 = 1;

    /// <summary>
    ///     The <c>majorVersion</c> of a <c>ttcf</c> header that has the digital-signature fields (version 2.0).
    /// </summary>
    internal const ushort TtcMajorVersion2 = 2;

    /// <summary>
    ///     The byte range of every table, keyed by its four-character tag.
    /// </summary>
    private readonly Dictionary<string, (int Offset, int Length)> _tables;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SfntContainer"/> class over a validated table directory.
    /// </summary>
    /// <param name="tables">The byte range of every table, keyed by tag.</param>
    private SfntContainer(Dictionary<string, (int Offset, int Length)> tables)
    {
        _tables = tables;
    }

    /// <summary>
    ///     Parses the SFNT offset table and table directory that start at the beginning of <paramref name="data"/>.
    /// </summary>
    /// <param name="data">The complete font file. Must not be null.</param>
    /// <returns>A container that describes the byte range of every table.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="data"/> is null.</exception>
    /// <exception cref="InvalidDataException">See <see cref="Parse(byte[], int)"/>.</exception>
    public static SfntContainer Parse(byte[] data) => Parse(data, 0);

    /// <summary>
    ///     Parses the SFNT offset table and table directory of one face, starting at
    ///     <paramref name="offsetTableStart"/> within <paramref name="data"/>.
    /// </summary>
    /// <remarks>
    ///     Exists as a separate overload because a TrueType Collection holds several offset tables in one file: the
    ///     table offsets of every face are absolute from the start of the file, so the whole file is passed in and only
    ///     the start of the offset table selects the face.
    /// </remarks>
    /// <param name="data">
    ///     The complete font file. For a <c>ttcf</c> collection this is the whole collection. Must not be null.
    /// </param>
    /// <param name="offsetTableStart">
    ///     The offset in <paramref name="data"/> where the 12-byte offset table of the face begins: <c>0</c> for a font
    ///     file that is not a collection, or one of the offsets that <see cref="TryReadTtcHeader"/> reports.
    /// </param>
    /// <returns>A container that describes the byte range of every table of the face.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="data"/> is null.</exception>
    /// <exception cref="InvalidDataException">
    ///     Thrown when <paramref name="offsetTableStart"/> is negative or the data is too short for the offset table or
    ///     the declared table directory, when <c>sfntVersion</c> is not a recognized value, when the version is
    ///     <c>'OTTO'</c> but there is no <c>CFF </c> table, or when any table lies outside the data.
    /// </exception>
    public static SfntContainer Parse(byte[] data, int offsetTableStart)
    {
        ArgumentNullException.ThrowIfNull(data);

        // The offset table: a version and the number of tables, validated before anything is sized from it
        if (offsetTableStart < 0 || (long)offsetTableStart + OffsetTableSize > data.Length)
        {
            throw new InvalidDataException("Font data is too short to contain an SFNT offset table.");
        }

        var version = ReadUInt32(data, offsetTableStart);
        if (!IsRecognizedVersion(version))
        {
            throw new InvalidDataException($"Unrecognized SFNT version 0x{version:X8}.");
        }

        var numTables = ReadUInt16(data, offsetTableStart + 4);
        var directoryEnd = (long)offsetTableStart + OffsetTableSize + ((long)numTables * TableDirectoryEntrySize);
        if (directoryEnd > data.Length)
        {
            throw new InvalidDataException("Font data is too short to contain its declared table directory.");
        }

        // The table directory: every table must lie inside the data (checked in long arithmetic)
        var tables = new Dictionary<string, (int Offset, int Length)>(numTables, StringComparer.Ordinal);
        for (var index = 0; index < numTables; index++)
        {
            var entryOffset = offsetTableStart + OffsetTableSize + (index * TableDirectoryEntrySize);
            var tag = ReadTag(data, entryOffset);
            var tableOffset = ReadUInt32(data, entryOffset + 8);
            var tableLength = ReadUInt32(data, entryOffset + 12);
            if ((long)tableOffset + tableLength > data.Length)
            {
                throw new InvalidDataException(
                    $"Table '{tag}' offset/length ({tableOffset}/{tableLength}) exceeds the font data bounds.");
            }

            tables[tag] = ((int)tableOffset, (int)tableLength);
        }

        if (version == OttoVersion && !tables.ContainsKey("CFF "))
        {
            throw new InvalidDataException("Font uses CFF/OpenType ('OTTO') outlines but has no 'CFF ' table.");
        }

        return new SfntContainer(tables);
    }

    /// <summary>
    ///     Reports whether an <c>sfntVersion</c> value is one that the readers accept.
    /// </summary>
    /// <remarks>
    ///     Shared by the in-memory parser here and by the stream-based header reader, so that both accept exactly the
    ///     same versions.
    /// </remarks>
    /// <param name="version">The <c>sfntVersion</c> value of an offset table.</param>
    /// <returns>
    ///     <see langword="true"/> for <c>0x00010000</c>, <c>'true'</c>, and <c>'OTTO'</c>; otherwise
    ///     <see langword="false"/>.
    /// </returns>
    public static bool IsRecognizedVersion(uint version) =>
        version == TrueTypeVersion || version == MacTrueVersion || version == OttoVersion;

    /// <summary>
    ///     Validates the version of a <c>ttcf</c> header and returns the size in bytes of everything up to the end of the
    ///     header: the fixed prefix, the face offset table, and, for version 2.0, the digital-signature fields.
    /// </summary>
    /// <remarks>
    ///     Shared by the in-memory header reader here and by the stream-based header reader, so that both accept exactly
    ///     the same versions and require the same header length. The OpenType specification defines exactly two header
    ///     versions, 1.0 and 2.0; any other version has an unknown layout, so a reader cannot know where the face offset
    ///     table ends or what follows it, and it is rejected rather than guessed at. The digital-signature fields of a
    ///     version 2.0 header are only required to be present: the signature is not verified, because the library does
    ///     not make a trust decision from it.
    /// </remarks>
    /// <param name="majorVersion">The <c>majorVersion</c> field of the header.</param>
    /// <param name="minorVersion">The <c>minorVersion</c> field of the header.</param>
    /// <param name="numFonts">The declared face count.</param>
    /// <returns>The header length in bytes, computed in <see langword="long"/> arithmetic.</returns>
    /// <exception cref="InvalidDataException">Thrown when the version is neither 1.0 nor 2.0.</exception>
    internal static long TtcHeaderLength(ushort majorVersion, ushort minorVersion, uint numFonts)
    {
        if (minorVersion != 0 || (majorVersion != TtcMajorVersion1 && majorVersion != TtcMajorVersion2))
        {
            throw new InvalidDataException($"Unsupported 'ttcf' header version {majorVersion}.{minorVersion}.");
        }

        return TtcHeaderPrefixSize + ((long)numFonts * 4) + (majorVersion == TtcMajorVersion2 ? TtcSignatureFieldsSize : 0);
    }

    /// <summary>
    ///     Attempts to parse a leading <c>ttcf</c> TrueType Collection header and returns the offset table position of
    ///     every face.
    /// </summary>
    /// <remarks>
    ///     Deliberately light: only the fixed header prefix and the face offset table are read; no face's own offset
    ///     table or table directory is parsed. Callers parse one face on demand with <see cref="Parse(byte[], int)"/>.
    ///     The face offsets are not checked against the data here (a face offset that lies outside the data is reported
    ///     when that face is parsed), so that one damaged face does not make the other faces of the collection unreadable,
    ///     which is also how a stream reader that reads one face offset at a time behaves. An offset that does not fit an
    ///     <see cref="int"/> is reported as <see cref="int.MaxValue"/>, which <see cref="Parse(byte[], int)"/> rejects.
    ///     A collection that declares more than <see cref="FontFace.MaxFacesPerFile"/> faces is not rejected: its
    ///     declared header must still fit in the data (so a count that cannot be true is malformed and is rejected before
    ///     anything is allocated), but only the first <see cref="FontFace.MaxFacesPerFile"/> offsets are reported, the same
    ///     cap that <see cref="FontFace.ReadFaces(byte[], string)"/> applies to the members it returns; the allocation
    ///     therefore never depends on the declared count.
    /// </remarks>
    /// <param name="data">The complete font file. Must not be null.</param>
    /// <param name="faceOffsets">
    ///     Receives the offset table position of every face, in declaration order, when this is a collection (at most the
    ///     first <see cref="FontFace.MaxFacesPerFile"/>); otherwise an empty list.
    /// </param>
    /// <returns>
    ///     <see langword="true"/> when <paramref name="data"/> begins with the <c>ttcf</c> tag; otherwise
    ///     <see langword="false"/> (an ordinary font file, which this method does not validate further).
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="data"/> is null.</exception>
    /// <exception cref="InvalidDataException">
    ///     Thrown when the data begins with the <c>ttcf</c> tag but is too short for the fixed header prefix or the
    ///     declared face offset table (and, for version 2.0, the digital-signature fields), when the header version is
    ///     not 1.0 or 2.0, or when it declares no faces.
    /// </exception>
    public static bool TryReadTtcHeader(byte[] data, out IReadOnlyList<int> faceOffsets)
    {
        ArgumentNullException.ThrowIfNull(data);

        faceOffsets = Array.Empty<int>();
        if (data.Length < 4 || ReadUInt32(data, 0) != TtcTag)
        {
            return false;
        }

        if (data.Length < TtcHeaderPrefixSize)
        {
            throw new InvalidDataException("Font data is too short to contain a 'ttcf' header.");
        }

        // The version decides the header layout, so it is validated before the layout is used; the face count then
        // decides how large the offset table is and is checked against the data before it sizes anything
        var majorVersion = ReadUInt16(data, 4);
        var minorVersion = ReadUInt16(data, 6);
        var numFonts = ReadUInt32(data, 8);
        var headerLength = TtcHeaderLength(majorVersion, minorVersion, numFonts);
        if (numFonts == 0)
        {
            throw new InvalidDataException("A 'ttcf' container must declare at least one font.");
        }

        if (headerLength > data.Length)
        {
            throw new InvalidDataException("Font data is too short to contain its declared 'ttcf' header.");
        }

        // Only the first MaxFacesPerFile offsets are reported, so that what the header declares (which can be as many as
        // the data has room for) does not decide how much is allocated
        var offsets = new int[(int)Math.Min(numFonts, FontFace.MaxFacesPerFile)];
        for (var index = 0; index < offsets.Length; index++)
        {
            offsets[index] = (int)Math.Min(ReadUInt32(data, TtcHeaderPrefixSize + (index * 4)), int.MaxValue);
        }

        faceOffsets = offsets;
        return true;
    }

    /// <summary>
    ///     Attempts to look up the byte range of a table by tag.
    /// </summary>
    /// <param name="tag">The four-character table tag, for example <c>"cmap"</c>.</param>
    /// <param name="range">Receives the offset and length of the table within the font data when it is present.</param>
    /// <returns><see langword="true"/> when the table is present; otherwise <see langword="false"/>.</returns>
    public bool TryGetTable(string tag, out (int Offset, int Length) range) => _tables.TryGetValue(tag, out range);

    /// <summary>
    ///     Reads a big-endian unsigned 16-bit integer.
    /// </summary>
    /// <param name="data">The data to read from.</param>
    /// <param name="offset">The offset of the first byte; the caller guarantees that two bytes are available.</param>
    /// <returns>The value.</returns>
    public static ushort ReadUInt16(byte[] data, int offset) =>
        (ushort)((data[offset] << 8) | data[offset + 1]);

    /// <summary>
    ///     Reads a big-endian signed 16-bit integer.
    /// </summary>
    /// <param name="data">The data to read from.</param>
    /// <param name="offset">The offset of the first byte; the caller guarantees that two bytes are available.</param>
    /// <returns>The value.</returns>
    public static short ReadInt16(byte[] data, int offset) => (short)ReadUInt16(data, offset);

    /// <summary>
    ///     Reads a big-endian unsigned 32-bit integer.
    /// </summary>
    /// <param name="data">The data to read from.</param>
    /// <param name="offset">The offset of the first byte; the caller guarantees that four bytes are available.</param>
    /// <returns>The value.</returns>
    public static uint ReadUInt32(byte[] data, int offset) =>
        ((uint)data[offset] << 24) |
        ((uint)data[offset + 1] << 16) |
        ((uint)data[offset + 2] << 8) |
        data[offset + 3];

    /// <summary>
    ///     Reads a big-endian signed 32-bit integer.
    /// </summary>
    /// <param name="data">The data to read from.</param>
    /// <param name="offset">The offset of the first byte; the caller guarantees that four bytes are available.</param>
    /// <returns>The value.</returns>
    public static int ReadInt32(byte[] data, int offset) => (int)ReadUInt32(data, offset);

    /// <summary>
    ///     Checks that a table range lies inside the data it is read from; the table readers call it first, so that a
    ///     range that was not validated by the table directory is a reported programming error and never an index error.
    /// </summary>
    /// <param name="data">The data. Must not be null.</param>
    /// <param name="offset">The offset of the table.</param>
    /// <param name="length">The length of the table.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="data"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when the offset or the length is negative or the range is not inside <paramref name="data"/>.
    /// </exception>
    internal static void RequireRange(byte[] data, int offset, int length)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (offset < 0 || length < 0 || (long)offset + length > data.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(length), "The table range is not inside the font data.");
        }
    }

    /// <summary>
    ///     Reads a four-character table tag, one character per byte (Latin-1).
    /// </summary>
    /// <param name="data">The data to read from.</param>
    /// <param name="offset">The offset of the first byte; the caller guarantees that four bytes are available.</param>
    /// <returns>The tag.</returns>
    internal static string ReadTag(byte[] data, int offset)
    {
        var characters = new char[4];
        for (var index = 0; index < 4; index++)
        {
            characters[index] = (char)data[offset + index];
        }

        return new string(characters);
    }
}
