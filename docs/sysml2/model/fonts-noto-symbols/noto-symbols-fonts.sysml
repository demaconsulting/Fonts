package FontsNotoSymbols_NotoSymbolsFonts {
    private import SoftwareItemMetadata::*;

    part def NotoSymbolsFonts {
        doc /* Static entry point of the Noto Symbols font package: the 2 faces as properties and as one collection with the license text and the provenance. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts.NotoSymbols/NotoSymbolsFonts.cs", "src/DemaConsulting.Fonts.NotoSymbols/NamespaceDoc.cs");
            testFiles = ("test/DemaConsulting.Fonts.NotoSymbols.Tests/NotoSymbolsFontsTests.cs");
            designFiles = ("docs/design/fonts-noto-symbols/noto-symbols-fonts.md");
            verificationFiles = ("docs/verification/fonts-noto-symbols/noto-symbols-fonts.md");
            requirementFiles = ("docs/reqstream/fonts-noto-symbols/noto-symbols-fonts.yaml");
        }

        // The unit creates FontFace and FontCollection values from the core library for the embedded fonts
        dependency NotoSymbolsFonts to Fonts_FontFace::FontFace;
        dependency NotoSymbolsFonts to Fonts_FontCollection::FontCollection;

        // The fonts, the license text, and the provenance document are the embedded files of the Noto Sans Symbols fonts
        dependency NotoSymbolsFonts to OtsDependencies::NotoSansSymbolsData;
    }
}
