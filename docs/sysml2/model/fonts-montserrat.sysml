package FontsMontserrat {
    public import FontsMontserrat_MontserratFonts::*;
    private import SoftwareItemMetadata::*;

    doc
    /*
     * FontsMontserrat is the Montserrat font package (NuGet package DemaConsulting.Fonts.Montserrat): the Montserrat Light,
     * Regular, Bold, ExtraBold, Italic, and Bold Italic faces as embedded resources (the unmodified static files of the
     * upstream tag), with the license text and the provenance document.
     */

    part def FontsMontserratSystem {
        doc /* The Montserrat font package as a whole: the six embedded faces and their collection, selected by weight and style. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.Fonts.Montserrat.Tests/FontsMontserratTests.cs");
            designFiles = ("docs/design/fonts-montserrat.md");
            verificationFiles = ("docs/verification/fonts-montserrat.md");
            requirementFiles = ("docs/reqstream/fonts-montserrat.yaml");
        }

        part montserratFonts : MontserratFonts;
        part montserratData : OtsDependencies::MontserratData;

        // The package is built on the core library (FontFace and FontCollection), a package dependency of the same version
        dependency FontsMontserratSystem to Fonts::FontsSystem;
    }
}
