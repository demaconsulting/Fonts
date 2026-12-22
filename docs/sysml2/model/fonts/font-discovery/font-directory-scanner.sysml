package Fonts_FontDirectoryScanner {
    private import SoftwareItemMetadata::*;

    part def FontDirectoryScanner {
        doc /* Scans directory trees for font files in a deterministic order, within bounds (FontScanLimits), tolerant of every failure and safe against links, and describes every well-formed face as a FontFace by reading only the headers. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/FontDiscovery/FontDirectoryScanner.cs", "src/DemaConsulting.Fonts/FontDiscovery/FontScanLimits.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/FontDiscovery/FontDirectoryScannerTests.cs", "test/DemaConsulting.Fonts.Tests/FontDiscovery/DiscoveryTestFonts.cs", "test/TestSupport/SyntheticFontBuilder.cs");
            designFiles = ("docs/design/fonts/font-discovery/font-directory-scanner.md");
            verificationFiles = ("docs/verification/fonts/font-discovery/font-directory-scanner.md");
            requirementFiles = ("docs/reqstream/fonts/font-discovery/font-directory-scanner.yaml");
        }

        // The scanner reads the headers of each font file through the stream reader and creates the faces that it
        // reports through the internal face factory of FontFace.
        dependency FontDirectoryScanner to Fonts_FontFace::FontFace;
        dependency FontDirectoryScanner to Fonts_SfntHeaderReader::SfntHeaderReader;
    }
}
