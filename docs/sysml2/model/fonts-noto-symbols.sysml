package FontsNotoSymbols {
    public import FontsNotoSymbols_NotoSymbolsFonts::*;
    private import SoftwareItemMetadata::*;

    doc
    /*
     * FontsNotoSymbols is the Noto Symbols font package (NuGet package DemaConsulting.Fonts.NotoSymbols): the Noto Sans
     * Symbols and Noto Sans Symbols 2 Regular faces as unmodified embedded resources, with the license text and the
     * provenance document.
     */

    part def FontsNotoSymbolsSystem {
        doc /* The Noto Symbols font package as a whole: the 2 embedded faces and their collection. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.Fonts.NotoSymbols.Tests/FontsNotoSymbolsTests.cs");
            designFiles = ("docs/design/fonts-noto-symbols.md");
            verificationFiles = ("docs/verification/fonts-noto-symbols.md");
            requirementFiles = ("docs/reqstream/fonts-noto-symbols.yaml");
        }

        part notoSymbolsFonts : NotoSymbolsFonts;
        part notoSansSymbolsData : OtsDependencies::NotoSansSymbolsData;

        // The package is built on the core library (FontFace and FontCollection), a package dependency of the same version
        dependency FontsNotoSymbolsSystem to Fonts::FontsSystem;
    }
}
