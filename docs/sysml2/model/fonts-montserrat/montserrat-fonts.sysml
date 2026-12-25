package FontsMontserrat_MontserratFonts {
    private import SoftwareItemMetadata::*;

    part def MontserratFonts {
        doc /* Static entry point of the Montserrat font package: the six faces (Light, Regular, Bold, ExtraBold, Italic, Bold Italic) as properties and as one collection with the license text and the provenance. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts.Montserrat/MontserratFonts.cs", "src/DemaConsulting.Fonts.Montserrat/NamespaceDoc.cs");
            testFiles = ("test/DemaConsulting.Fonts.Montserrat.Tests/MontserratFontsTests.cs");
            designFiles = ("docs/design/fonts-montserrat/montserrat-fonts.md");
            verificationFiles = ("docs/verification/fonts-montserrat/montserrat-fonts.md");
            requirementFiles = ("docs/reqstream/fonts-montserrat/montserrat-fonts.yaml");
        }

        // The unit creates FontFace and FontCollection values from the core library for the embedded fonts
        dependency MontserratFonts to Fonts_FontFace::FontFace;
        dependency MontserratFonts to Fonts_FontCollection::FontCollection;

        // The fonts, the license text, and the provenance document are the embedded files of the Montserrat fonts
        dependency MontserratFonts to OtsDependencies::MontserratData;
    }
}
