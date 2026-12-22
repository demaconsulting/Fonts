package FontsLiberation_LiberationFonts {
    private import SoftwareItemMetadata::*;

    part def LiberationFonts {
        doc /* Static entry point of the Liberation font package: the 12 faces as properties and as one collection with the license text and the provenance. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts.Liberation/LiberationFonts.cs", "src/DemaConsulting.Fonts.Liberation/NamespaceDoc.cs");
            testFiles = ("test/DemaConsulting.Fonts.Liberation.Tests/LiberationFontsTests.cs");
            designFiles = ("docs/design/fonts-liberation/liberation-fonts.md");
            verificationFiles = ("docs/verification/fonts-liberation/liberation-fonts.md");
            requirementFiles = ("docs/reqstream/fonts-liberation/liberation-fonts.yaml");
        }

        // The unit creates FontFace and FontCollection values from the core library for the embedded fonts
        dependency LiberationFonts to Fonts_FontFace::FontFace;
        dependency LiberationFonts to Fonts_FontCollection::FontCollection;

        // The fonts, the license text, and the provenance document are the embedded files of the Liberation Fonts
        dependency LiberationFonts to OtsDependencies::LiberationFontData;
    }
}
