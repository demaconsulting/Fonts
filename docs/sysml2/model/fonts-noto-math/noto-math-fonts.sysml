package FontsNotoMath_NotoMathFonts {
    private import SoftwareItemMetadata::*;

    part def NotoMathFonts {
        doc /* Static entry point of the Noto Math font package: the face as a property and as one collection with the license text and the provenance. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts.NotoMath/NotoMathFonts.cs", "src/DemaConsulting.Fonts.NotoMath/NamespaceDoc.cs");
            testFiles = ("test/DemaConsulting.Fonts.NotoMath.Tests/NotoMathFontsTests.cs");
            designFiles = ("docs/design/fonts-noto-math/noto-math-fonts.md");
            verificationFiles = ("docs/verification/fonts-noto-math/noto-math-fonts.md");
            requirementFiles = ("docs/reqstream/fonts-noto-math/noto-math-fonts.yaml");
        }

        // The unit creates FontFace and FontCollection values from the core library for the embedded font
        dependency NotoMathFonts to Fonts_FontFace::FontFace;
        dependency NotoMathFonts to Fonts_FontCollection::FontCollection;

        // The font, the license text, and the provenance document are the embedded files of the Noto Sans Math font
        dependency NotoMathFonts to OtsDependencies::NotoSansMathData;
    }
}
