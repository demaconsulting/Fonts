package FontsNotoMath {
    public import FontsNotoMath_NotoMathFonts::*;
    private import SoftwareItemMetadata::*;

    doc
    /*
     * FontsNotoMath is the Noto Math font package (NuGet package DemaConsulting.Fonts.NotoMath): the Noto Sans Math
     * Regular face as an unmodified embedded resource, with the license text and the provenance document.
     */

    part def FontsNotoMathSystem {
        doc /* The Noto Math font package as a whole: the embedded face and its collection. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.Fonts.NotoMath.Tests/FontsNotoMathTests.cs");
            designFiles = ("docs/design/fonts-noto-math.md");
            verificationFiles = ("docs/verification/fonts-noto-math.md");
            requirementFiles = ("docs/reqstream/fonts-noto-math.yaml");
        }

        part notoMathFonts : NotoMathFonts;
        part notoSansMathData : OtsDependencies::NotoSansMathData;

        // The package is built on the core library (FontFace and FontCollection), a package dependency of the same version
        dependency FontsNotoMathSystem to Fonts::FontsSystem;
    }
}
