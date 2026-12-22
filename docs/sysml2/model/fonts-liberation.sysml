package FontsLiberation {
    public import FontsLiberation_LiberationFonts::*;
    private import SoftwareItemMetadata::*;

    doc
    /*
     * FontsLiberation is the Liberation font package (NuGet package DemaConsulting.Fonts.Liberation): the twelve
     * Liberation Sans, Serif, and Mono faces as unmodified embedded resources, with the license text and the
     * provenance document.
     */

    part def FontsLiberationSystem {
        doc /* The Liberation font package as a whole: the 12 embedded faces and their collection. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.Fonts.Liberation.Tests/FontsLiberationTests.cs");
            designFiles = ("docs/design/fonts-liberation.md");
            verificationFiles = ("docs/verification/fonts-liberation.md");
            requirementFiles = ("docs/reqstream/fonts-liberation.yaml");
        }

        part liberationFonts : LiberationFonts;
        part liberationFontData : OtsDependencies::LiberationFontData;

        // The package is built on the core library (FontFace and FontCollection), a package dependency of the same version
        dependency FontsLiberationSystem to Fonts::FontsSystem;
    }
}
