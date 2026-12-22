package Fonts_FontDiscoverySubsystem {
    public import Fonts_FontDirectoryScanner::*;
    public import Fonts_SystemFontCatalog::*;
    private import SoftwareItemMetadata::*;

    part def FontDiscoverySubsystem {
        doc /* Finds fonts that are not part of a font package: the font files of directory trees that the caller names, and, only when the caller asks for them, the fonts installed on the operating system. Everything found is described as a FontFace. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.Fonts.Tests/FontDiscovery/FontDiscoveryTests.cs", "test/DemaConsulting.Fonts.Tests/FontDiscovery/DiscoveryTestFonts.cs", "test/TestSupport/SyntheticFontBuilder.cs");
            designFiles = ("docs/design/fonts/font-discovery.md");
            verificationFiles = ("docs/verification/fonts/font-discovery.md");
            requirementFiles = ("docs/reqstream/fonts/font-discovery.yaml");
        }

        part fontDirectoryScanner : FontDirectoryScanner;
        part systemFontCatalog : SystemFontCatalog;
    }
}
