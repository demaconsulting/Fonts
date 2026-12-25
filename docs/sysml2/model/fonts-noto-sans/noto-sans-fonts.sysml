package FontsNotoSans_NotoSansFonts {
    private import SoftwareItemMetadata::*;

    part def NotoSansFonts {
        doc /* Static entry point of the Noto Sans font package: the four faces (Regular, Bold, Italic, Bold Italic) as properties and as one collection with the license text and the provenance. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts.NotoSans/NotoSansFonts.cs", "src/DemaConsulting.Fonts.NotoSans/NamespaceDoc.cs");
            testFiles = ("test/DemaConsulting.Fonts.NotoSans.Tests/NotoSansFontsTests.cs");
            designFiles = ("docs/design/fonts-noto-sans/noto-sans-fonts.md");
            verificationFiles = ("docs/verification/fonts-noto-sans/noto-sans-fonts.md");
            requirementFiles = ("docs/reqstream/fonts-noto-sans/noto-sans-fonts.yaml");
        }

        // The unit creates FontFace and FontCollection values from the core library for the embedded fonts
        dependency NotoSansFonts to Fonts_FontFace::FontFace;
        dependency NotoSansFonts to Fonts_FontCollection::FontCollection;

        // The fonts, the license text, and the provenance document are the embedded files of the Noto Sans fonts
        dependency NotoSansFonts to OtsDependencies::NotoSansData;
    }
}
