package FontsNotoEmoji_NotoEmojiFonts {
    private import SoftwareItemMetadata::*;

    part def NotoEmojiFonts {
        doc /* Static entry point of the Noto Emoji font package: the face as a property and as one collection with the license text and the provenance. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts.NotoEmoji/NotoEmojiFonts.cs", "src/DemaConsulting.Fonts.NotoEmoji/NamespaceDoc.cs");
            testFiles = ("test/DemaConsulting.Fonts.NotoEmoji.Tests/NotoEmojiFontsTests.cs");
            designFiles = ("docs/design/fonts-noto-emoji/noto-emoji-fonts.md");
            verificationFiles = ("docs/verification/fonts-noto-emoji/noto-emoji-fonts.md");
            requirementFiles = ("docs/reqstream/fonts-noto-emoji/noto-emoji-fonts.yaml");
        }

        // The unit creates FontFace and FontCollection values from the core library for the embedded font
        dependency NotoEmojiFonts to Fonts_FontFace::FontFace;
        dependency NotoEmojiFonts to Fonts_FontCollection::FontCollection;

        // The font, the license text, and the provenance document are the embedded files of the Noto Emoji font
        dependency NotoEmojiFonts to OtsDependencies::NotoEmojiData;
    }
}
