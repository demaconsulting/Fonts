package FontsNotoSans {
    public import FontsNotoSans_NotoSansFonts::*;
    private import SoftwareItemMetadata::*;

    doc
    /*
     * FontsNotoSans is the Noto Sans font package (NuGet package DemaConsulting.Fonts.NotoSans): the Noto Sans Regular
     * face as an embedded resource (a static instance of the upstream variable font), with the license text and the
     * provenance document.
     */

    part def FontsNotoSansSystem {
        doc /* The Noto Sans font package as a whole: the embedded face and its collection. */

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
