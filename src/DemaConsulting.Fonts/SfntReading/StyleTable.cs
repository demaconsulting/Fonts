namespace DemaConsulting.Fonts;

/// <summary>
///     Derives the style metadata of a font (bold, italic, fixed pitch, weight class, embedding permission, and serif
///     class) from the optional <c>OS/2</c> and <c>post</c> tables and the required <c>head.macStyle</c> field.
/// </summary>
/// <remarks>
///     <para>
///     Every source table and field is consulted independently and the signals are OR'd together for the boolean flags:
///     every source that can contribute to a flag is always consulted, not only as a fallback for another source's
///     absence. In particular <c>head.macStyle</c> contributes next to <c>OS/2</c> and <c>post</c> when they exist, so
///     that a font whose <c>OS/2</c> table does not mark it bold but whose <c>head</c> table does is still bold.
///     </para>
///     <para>
///     <c>OS/2</c> and <c>post</c> are optional, and every field read from them is gated by its own minimum table length:
///     a table that is present but too short for one field only skips that field and never discards the whole table. The
///     class does not throw for malformed table content.
///     </para>
///     <para>
///     The serif class has no single authoritative source, so it is taken from the IBM family class of the <c>OS/2</c>
///     table (<c>sFamilyClass</c>) first, then from the PANOSE classification of the same table, and is
///     <see langword="null"/> when neither says: a font such as a symbol or emoji font has no serif class, and an
///     unknown value must not be mistaken for sans serif.
///     </para>
///     <para>
///     Instances are immutable, so they are safe to use from several threads at once.
///     </para>
/// </remarks>
internal sealed class StyleTable
{
    /// <summary>
    ///     The <c>OS/2 fsSelection</c> BOLD bit (bit 5, <c>0x20</c>).
    /// </summary>
    private const int Os2FsSelectionBold = 0x20;

    /// <summary>
    ///     The <c>OS/2 fsSelection</c> ITALIC bit (bit 0, <c>0x1</c>).
    /// </summary>
    private const int Os2FsSelectionItalic = 0x1;

    /// <summary>
    ///     The smallest <c>usWeightClass</c> that is treated as a bold design.
    /// </summary>
    private const int BoldWeightClassThreshold = 600;

    /// <summary>
    ///     The weight class that is reported for a regular face when the font states none.
    /// </summary>
    private const int DefaultRegularWeightClass = 400;

    /// <summary>
    ///     The weight class that is reported for a bold face when the font states none.
    /// </summary>
    private const int DefaultBoldWeightClass = 700;

    /// <summary>
    ///     The largest <c>usWeightClass</c> that the OpenType specification allows (the valid range is 1 to 1000).
    /// </summary>
    private const int MaxWeightClass = 1000;

    /// <summary>
    ///     The byte offset, within <c>OS/2</c>, of the 16-bit <c>usWeightClass</c> field.
    /// </summary>
    private const int Os2UsWeightClassOffset = 4;

    /// <summary>
    ///     The minimum <c>OS/2</c> table length required to read <c>usWeightClass</c>.
    /// </summary>
    private const int Os2UsWeightClassMinLength = 6;

    /// <summary>
    ///     The byte offset, within <c>OS/2</c>, of the 16-bit <c>fsType</c> field.
    /// </summary>
    private const int Os2FsTypeOffset = 8;

    /// <summary>
    ///     The minimum <c>OS/2</c> table length required to read <c>fsType</c>.
    /// </summary>
    private const int Os2FsTypeMinLength = 10;

    /// <summary>
    ///     The byte offset, within <c>OS/2</c>, of the 16-bit <c>sFamilyClass</c> field.
    /// </summary>
    private const int Os2FamilyClassOffset = 30;

    /// <summary>
    ///     The minimum <c>OS/2</c> table length required to read <c>sFamilyClass</c>.
    /// </summary>
    private const int Os2FamilyClassMinLength = 32;

    /// <summary>
    ///     The byte offset, within <c>OS/2</c>, of the ten PANOSE bytes.
    /// </summary>
    private const int Os2PanoseOffset = 32;

    /// <summary>
    ///     The minimum <c>OS/2</c> table length required to read the first two PANOSE bytes (the family type and the serif
    ///     style).
    /// </summary>
    private const int Os2PanoseMinLength = 34;

    /// <summary>
    ///     The byte offset, within <c>OS/2</c>, of the 16-bit <c>fsSelection</c> field.
    /// </summary>
    private const int Os2FsSelectionOffset = 62;

    /// <summary>
    ///     The minimum <c>OS/2</c> table length required to read <c>fsSelection</c>.
    /// </summary>
    private const int Os2FsSelectionMinLength = 64;

    /// <summary>
    ///     The byte offset, within <c>post</c>, of the 32-bit <c>italicAngle</c> field.
    /// </summary>
    private const int PostItalicAngleOffset = 4;

    /// <summary>
    ///     The minimum <c>post</c> table length required to read <c>italicAngle</c>.
    /// </summary>
    private const int PostItalicAngleMinLength = 8;

    /// <summary>
    ///     The byte offset, within <c>post</c>, of the 32-bit <c>isFixedPitch</c> field. The fixed 32-byte header is
    ///     <c>version</c> (4 bytes), <c>italicAngle</c> (4), <c>underlinePosition</c> (2), <c>underlineThickness</c> (2),
    ///     <c>isFixedPitch</c> (4), and four more 32-bit memory-usage fields.
    /// </summary>
    private const int PostIsFixedPitchOffset = 12;

    /// <summary>
    ///     The minimum <c>post</c> table length required to read <c>isFixedPitch</c>.
    /// </summary>
    private const int PostIsFixedPitchMinLength = 16;

    /// <summary>
    ///     The <c>head.macStyle</c> Bold bit (bit 0, <c>0x1</c>).
    /// </summary>
    private const int MacStyleBold = 0x1;

    /// <summary>
    ///     The <c>head.macStyle</c> Italic bit (bit 1, <c>0x2</c>).
    /// </summary>
    private const int MacStyleItalic = 0x2;

    /// <summary>
    ///     The <c>fsType</c> bit that marks restricted license embedding (bit 1, <c>0x0002</c>): the font must not be
    ///     embedded, unless a less restrictive usage permission is set too.
    /// </summary>
    private const int FsTypeRestrictedLicense = 0x0002;

    /// <summary>
    ///     The <c>fsType</c> bits of the usage permissions that are less restrictive than restricted license embedding:
    ///     preview and print (bit 2, <c>0x0004</c>) and editable (bit 3, <c>0x0008</c>).
    /// </summary>
    private const int FsTypeLessRestrictive = 0x000C;

    /// <summary>
    ///     The <c>fsType</c> bit that marks bitmap-only embedding (bit 9, <c>0x0200</c>): only bitmaps may be embedded.
    /// </summary>
    private const int FsTypeBitmapOnly = 0x0200;

    /// <summary>
    ///     The IBM family class that marks a sans serif design (<c>8</c>).
    /// </summary>
    private const int FamilyClassSansSerif = 8;

    /// <summary>
    ///     The PANOSE family type of Latin text (<c>2</c>), the only family type whose serif style is interpreted.
    /// </summary>
    private const int PanoseFamilyLatinText = 2;

    /// <summary>
    ///     Initializes a new instance of the <see cref="StyleTable"/> class.
    /// </summary>
    /// <param name="isBold">Whether the face is bold.</param>
    /// <param name="isItalic">Whether the face is italic.</param>
    /// <param name="isFixedPitch">Whether the face is fixed pitch.</param>
    /// <param name="weightClass">The weight class.</param>
    /// <param name="fsType">The embedding permission bits.</param>
    /// <param name="isSerif">The serif class, or null when unknown.</param>
    private StyleTable(bool isBold, bool isItalic, bool isFixedPitch, int weightClass, ushort fsType, bool? isSerif)
    {
        IsBold = isBold;
        IsItalic = isItalic;
        IsFixedPitch = isFixedPitch;
        WeightClass = weightClass;
        FsType = fsType;
        IsSerif = isSerif;
    }

    /// <summary>
    ///     Gets a value indicating whether this font is a bold-weight design.
    /// </summary>
    public bool IsBold { get; }

    /// <summary>
    ///     Gets a value indicating whether this font is an italic or oblique design.
    /// </summary>
    public bool IsItalic { get; }

    /// <summary>
    ///     Gets a value indicating whether this font is a fixed-pitch (monospaced) design.
    /// </summary>
    public bool IsFixedPitch { get; }

    /// <summary>
    ///     Gets the weight class: the <c>OS/2</c> <c>usWeightClass</c> when it is present and valid (1 to 1000), otherwise
    ///     400, or 700 for a face that is bold.
    /// </summary>
    public int WeightClass { get; }

    /// <summary>
    ///     Gets the raw <c>OS/2</c> <c>fsType</c> embedding permission bits, or 0 when the font has no usable <c>OS/2</c>
    ///     table (no restriction is declared).
    /// </summary>
    public ushort FsType { get; }

    /// <summary>
    ///     Gets a value indicating whether the font license permits embedding the font (see
    ///     <see cref="AllowsEmbedding"/>).
    /// </summary>
    public bool IsEmbeddable => AllowsEmbedding(FsType);

    /// <summary>
    ///     Gets the serif class: <see langword="true"/> for a serif design, <see langword="false"/> for a sans serif
    ///     design, and <see langword="null"/> when the font does not say.
    /// </summary>
    public bool? IsSerif { get; }

    /// <summary>
    ///     Reports whether an <c>fsType</c> value permits embedding the font.
    /// </summary>
    /// <remarks>
    ///     Of the usage permissions (bits 1 to 3: restricted license, preview and print, editable) the least restrictive
    ///     one that is set applies, as the OpenType specification says for fonts that set several of them (some fonts set
    ///     bits 2 and 3 together, or 1, 2, and 3). Restricted license embedding (bit 1) therefore forbids embedding only
    ///     when neither preview and print (bit 2) nor editable (bit 3) is set; bitmap-only embedding (bit 9) always
    ///     forbids it, because no outline may be embedded. The reserved bit 0, the no-subsetting bit (bit 8), and the
    ///     reserved bits do not change the result, so a font without any restriction is embeddable. Shared so that every
    ///     reader of <c>fsType</c> applies the same rule.
    /// </remarks>
    /// <param name="fsType">The raw <c>fsType</c> bits.</param>
    /// <returns><see langword="true"/> when embedding is permitted; otherwise <see langword="false"/>.</returns>
    public static bool AllowsEmbedding(int fsType) =>
        (fsType & FsTypeBitmapOnly) == 0
        && !((fsType & FsTypeRestrictedLicense) != 0 && (fsType & FsTypeLessRestrictive) == 0);

    /// <summary>
    ///     Derives the style metadata from the given tables.
    /// </summary>
    /// <param name="data">The data that holds the tables (the font file, or a buffer that holds only the tables). Must not be null.</param>
    /// <param name="macStyle">The already decoded <c>head.macStyle</c> field.</param>
    /// <param name="os2">
    ///     The offset and length of the <c>OS/2</c> table within <paramref name="data"/>, or <see langword="null"/> when
    ///     the font has none.
    /// </param>
    /// <param name="post">
    ///     The offset and length of the <c>post</c> table within <paramref name="data"/>, or <see langword="null"/> when
    ///     the font has none.
    /// </param>
    /// <returns>The derived style.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="data"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when a range that is given is negative or not inside <paramref name="data"/>; the caller validates the
    ///     ranges (the table directory does).
    /// </exception>
    public static StyleTable Parse(byte[] data, int macStyle, (int Offset, int Length)? os2, (int Offset, int Length)? post)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (os2 is { } os2Check)
        {
            SfntContainer.RequireRange(data, os2Check.Offset, os2Check.Length);
        }

        if (post is { } postCheck)
        {
            SfntContainer.RequireRange(data, postCheck.Offset, postCheck.Length);
        }

        // head.macStyle contributes even when OS/2 and post exist
        var isBold = (macStyle & MacStyleBold) != 0;
        var isItalic = (macStyle & MacStyleItalic) != 0;
        var isFixedPitch = false;
        var weightClass = 0;
        ushort fsType = 0;
        bool? isSerif = null;

        // OS/2: selection bits, weight class, embedding permission, and the serif classification
        if (os2 is { } os2Range)
        {
            if (os2Range.Length >= Os2FsSelectionMinLength)
            {
                var fsSelection = SfntContainer.ReadUInt16(data, os2Range.Offset + Os2FsSelectionOffset);
                isBold |= (fsSelection & Os2FsSelectionBold) != 0;
                isItalic |= (fsSelection & Os2FsSelectionItalic) != 0;
            }

            if (os2Range.Length >= Os2UsWeightClassMinLength)
            {
                var usWeightClass = SfntContainer.ReadUInt16(data, os2Range.Offset + Os2UsWeightClassOffset);
                isBold |= usWeightClass >= BoldWeightClassThreshold;
                if (usWeightClass is >= 1 and <= MaxWeightClass)
                {
                    weightClass = usWeightClass;
                }
            }

            if (os2Range.Length >= Os2FsTypeMinLength)
            {
                fsType = SfntContainer.ReadUInt16(data, os2Range.Offset + Os2FsTypeOffset);
            }

            isSerif = ReadSerifClass(data, os2Range);
        }

        // post: the italic angle and the fixed-pitch flag
        if (post is { } postRange)
        {
            if (postRange.Length >= PostItalicAngleMinLength)
            {
                isItalic |= SfntContainer.ReadInt32(data, postRange.Offset + PostItalicAngleOffset) != 0;
            }

            if (postRange.Length >= PostIsFixedPitchMinLength)
            {
                isFixedPitch = SfntContainer.ReadInt32(data, postRange.Offset + PostIsFixedPitchOffset) != 0;
            }
        }

        // A font that states no usable weight gets the conventional weight of its style
        if (weightClass == 0)
        {
            weightClass = isBold ? DefaultBoldWeightClass : DefaultRegularWeightClass;
        }

        return new StyleTable(isBold, isItalic, isFixedPitch, weightClass, fsType, isSerif);
    }

    /// <summary>
    ///     Reads the serif class from the family class and then the PANOSE bytes of an <c>OS/2</c> table.
    /// </summary>
    /// <remarks>
    ///     The IBM family class (high byte of <c>sFamilyClass</c>) decides when it is a serif class (1 to 5 and 7) or the
    ///     sans serif class (8). Class 0 (no classification) and the classes that say nothing about serifs (decorative,
    ///     scripts, symbolic) fall through to PANOSE, where Latin text (family type 2) states the serif style: styles 2 to
    ///     10 are serif designs and styles 11 to 15 are sans serif designs. Anything else is unknown.
    /// </remarks>
    /// <param name="data">The data that holds the table.</param>
    /// <param name="os2">The range of the <c>OS/2</c> table.</param>
    /// <returns>The serif class, or <see langword="null"/> when the table does not say.</returns>
    private static bool? ReadSerifClass(byte[] data, (int Offset, int Length) os2)
    {
        if (os2.Length >= Os2FamilyClassMinLength)
        {
            var familyClass = SfntContainer.ReadUInt16(data, os2.Offset + Os2FamilyClassOffset) >> 8;
            if (familyClass is >= 1 and <= 5 or 7)
            {
                return true;
            }

            if (familyClass == FamilyClassSansSerif)
            {
                return false;
            }
        }

        if (os2.Length >= Os2PanoseMinLength && data[os2.Offset + Os2PanoseOffset] == PanoseFamilyLatinText)
        {
            var serifStyle = data[os2.Offset + Os2PanoseOffset + 1];
            if (serifStyle is >= 2 and <= 10)
            {
                return true;
            }

            if (serifStyle is >= 11 and <= 15)
            {
                return false;
            }
        }

        return null;
    }
}
