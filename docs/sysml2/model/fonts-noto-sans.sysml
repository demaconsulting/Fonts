package FontsNotoSans {
    public import FontsNotoSans_NotoSansFonts::*;
    private import SoftwareItemMetadata::*;

    doc
    /*
     * FontsNotoSans is the Noto Sans font package (NuGet package DemaConsulting.Fonts.NotoSans): the Noto Sans Regular,
     * Bold, Italic, and Bold Italic faces as embedded resources (the unmodified static files of the upstream release),
     * with the license text and the provenance document.
     */

    part def FontsNotoSansSystem {
        doc /* The Noto Sans font package as a whole: the four embedded faces and their collection. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.Fonts.NotoSans.Tests/FontsNotoSansTests.cs");
            designFiles = ("docs/design/fonts-noto-sans.md");
            verificationFiles = ("docs/verification/fonts-noto-sans.md");
            requirementFiles = ("docs/reqstream/fonts-noto-sans.yaml");
        }

        part notoSansFonts : NotoSansFonts;
        part notoSansData : OtsDependencies::NotoSansData;

        // The package is built on the core library (FontFace and FontCollection), a package dependency of the same version
        dependency FontsNotoSansSystem to Fonts::FontsSystem;
    }
}
