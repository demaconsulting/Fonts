package Fonts_SystemFontCatalog {
    private import SoftwareItemMetadata::*;

    part def SystemFontCatalog {
        doc /* Opt-in discovery of the fonts installed on the operating system (scanned once per process, on first use), and the matching of a family name and style or weight against discovered faces by the font matching of CSS Fonts Level 4 (the italic state first, then the nearest weight), optionally only among faces that may be embedded; it is the one home of that matching, which the collection, the fallback chain, and the resolver use. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/FontDiscovery/SystemFontCatalog.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/FontDiscovery/SystemFontCatalogTests.cs", "test/DemaConsulting.Fonts.Tests/FontDiscovery/SystemFontCatalogWeightTests.cs", "test/DemaConsulting.Fonts.Tests/FontDiscovery/SystemFontCatalogRealDiscoveryTests.cs", "test/DemaConsulting.Fonts.Tests/FontDiscovery/DiscoveryTestFonts.cs", "test/DemaConsulting.Fonts.Tests/BundledFontData.cs", "test/TestSupport/SyntheticFontBuilder.cs");
            designFiles = ("docs/design/fonts/font-discovery/system-font-catalog.md");
            verificationFiles = ("docs/verification/fonts/font-discovery/system-font-catalog.md");
            requirementFiles = ("docs/reqstream/fonts/font-discovery/system-font-catalog.yaml");
        }

        // The catalog scans the well-known font directories of the platform with the directory scanner and matches
        // against the faces that it returns.
        dependency SystemFontCatalog to Fonts_FontDirectoryScanner::FontDirectoryScanner;
        dependency SystemFontCatalog to Fonts_FontFace::FontFace;
    }
}
