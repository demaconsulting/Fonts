using System.Diagnostics;
using System.Runtime.InteropServices;
using DemaConsulting.Fonts.TestSupport;

namespace DemaConsulting.Fonts.Tests;

/// <summary>
///     Synthetic fonts and temporary directories for the tests of the FontDiscovery subsystem, so that no test depends
///     on a third-party font or on what is installed on the machine that runs it.
/// </summary>
internal static class DiscoveryTestFonts
{
    /// <summary>The <c>OS/2</c> <c>fsSelection</c> bit of an italic face.</summary>
    private const int SelectionItalic = 0x01;

    /// <summary>The <c>OS/2</c> <c>fsSelection</c> bit of a bold face.</summary>
    private const int SelectionBold = 0x20;

    /// <summary>The <c>OS/2</c> <c>fsSelection</c> bit of a regular face.</summary>
    private const int SelectionRegular = 0x40;

    /// <summary>
    ///     Builds a complete synthetic font file with <c>name</c>, <c>OS/2</c>, and <c>post</c> tables.
    /// </summary>
    /// <param name="family">The family name, or <see langword="null"/> for a font without a <c>name</c> table.</param>
    /// <param name="bold">Whether the face is bold.</param>
    /// <param name="italic">Whether the face is italic.</param>
    /// <param name="fixedPitch">Whether the face is fixed pitch.</param>
    /// <param name="fsType">The <c>OS/2</c> embedding permission bits.</param>
    /// <param name="codePoints">The code points that a <c>cmap</c> maps, or <see langword="null"/> for no <c>cmap</c>.</param>
    /// <returns>The font file.</returns>
    public static byte[] Font(
        string? family = "Synthetic Sans",
        bool bold = false,
        bool italic = false,
        bool fixedPitch = false,
        int fsType = 0,
        IReadOnlyList<int>? codePoints = null)
    {
        var subfamily = bold ? "Bold" : "Regular";
        if (italic)
        {
            subfamily = bold ? "Bold Italic" : "Italic";
        }

        var selection = (bold ? SelectionBold : 0) | (italic ? SelectionItalic : 0);
        if (!bold && !italic)
        {
            selection = SelectionRegular;
        }
        var builder = SyntheticFontBuilder.MinimalValid();
        if (family is not null)
        {
            builder.AddTable("name", SyntheticFontBuilder.Name(new[]
            {
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 1, family),
                new SyntheticFontBuilder.NameRecord(3, 1, 0x0409, 2, subfamily),
            }));
        }

        builder.AddTable("OS/2", SyntheticFontBuilder.Os2(bold ? 700 : 400, selection, fsType));
        builder.AddTable("post", SyntheticFontBuilder.Post(fixedPitch ? 1 : 0));
        if (codePoints is not null)
        {
            var mappings = new List<(int Codepoint, int GlyphId)>();
            for (var index = 0; index < codePoints.Count; index++)
            {
                mappings.Add((codePoints[index], index + 1));
            }

            builder.AddTable("cmap", SyntheticFontBuilder.CmapFormat4(3, 1, mappings));
        }

        return builder.Build();
    }

    /// <summary>
    ///     Builds a synthetic face in memory, as the catalog tests need candidates that no directory holds.
    /// </summary>
    /// <param name="family">The family name.</param>
    /// <param name="bold">Whether the face is bold.</param>
    /// <param name="italic">Whether the face is italic.</param>
    /// <param name="fixedPitch">Whether the face is fixed pitch.</param>
    /// <param name="fsType">The <c>OS/2</c> embedding permission bits.</param>
    /// <param name="name">The file name to give the face; it identifies the face in an assertion.</param>
    /// <returns>The face.</returns>
    public static FontFace Face(
        string family,
        bool bold = false,
        bool italic = false,
        bool fixedPitch = false,
        int fsType = 0,
        string name = "face.ttf") =>
        FontFace.FromBytes(Font(family, bold, italic, fixedPitch, fsType), name);

    /// <summary>
    ///     Creates a directory link without requiring administrator privileges where possible: a symbolic link, or on
    ///     Windows a junction.
    /// </summary>
    /// <param name="link">The path of the link to create.</param>
    /// <param name="target">The directory the link points at.</param>
    /// <returns><see langword="true"/> when the link was created.</returns>
    public static bool TryCreateDirectoryLink(string link, string target)
    {
#if NET6_0_OR_GREATER
        try
        {
            Directory.CreateSymbolicLink(link, target);
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or PlatformNotSupportedException)
        {
            // Fall through to the junction below, where the platform has one
        }
#endif

        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return false;
        }

        // A junction needs no privilege on Windows
        var info = new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var process = Process.Start(info);
        process?.StandardOutput.ReadToEnd();
        process?.WaitForExit();
        return process?.ExitCode == 0 && Directory.Exists(link);
    }
}

/// <summary>
///     A temporary directory, deleted with its content (links first, so nothing outside it is touched).
/// </summary>
internal sealed class TempFontDirectory : IDisposable
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="TempFontDirectory"/> class, creating the directory.
    /// </summary>
    public TempFontDirectory() =>
        Path = Directory.CreateDirectory(
            System.IO.Path.Join(System.IO.Path.GetTempPath(), "fonts-test-discovery-" + Guid.NewGuid())).FullName;

    /// <summary>
    ///     Gets the absolute path of the directory.
    /// </summary>
    public string Path { get; }

    /// <summary>
    ///     Writes a file into the directory, creating the folders of its path.
    /// </summary>
    /// <param name="data">The content of the file.</param>
    /// <param name="relativePath">The path to write to, relative to the directory.</param>
    /// <returns>The absolute path of the file written.</returns>
    public string Write(byte[] data, string relativePath)
    {
        var destination = System.IO.Path.Join(Path, relativePath);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(destination)!);
        File.WriteAllBytes(destination, data);
        return destination;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        RemoveLinks(Path);
        Directory.Delete(Path, recursive: true);
    }

    /// <summary>
    ///     Removes every directory link below a directory, so that deleting the tree cannot follow one.
    /// </summary>
    /// <param name="directory">The directory.</param>
    private static void RemoveLinks(string directory)
    {
        foreach (var entry in new DirectoryInfo(directory).EnumerateDirectories())
        {
            if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                entry.Delete();
            }
            else
            {
                RemoveLinks(entry.FullName);
            }
        }
    }
}
