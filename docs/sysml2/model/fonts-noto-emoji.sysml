package FontsNotoEmoji {
    public import FontsNotoEmoji_NotoEmojiFonts::*;
    private import SoftwareItemMetadata::*;

    doc
    /*
     * FontsNotoEmoji is the Noto Emoji font package (NuGet package DemaConsulting.Fonts.NotoEmoji): the monochrome Noto
     * Emoji Regular face as an unmodified embedded resource, with the license text and the provenance document.
     */

    part def FontsNotoEmojiSystem {
        doc /* The Noto Emoji font package as a whole: the embedded face and its collection. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.Fonts.NotoEmoji.Tests/FontsNotoEmojiTests.cs");
            designFiles = ("docs/design/fonts-noto-emoji.md");
            verificationFiles = ("docs/verification/fonts-noto-emoji.md");
            requirementFiles = ("docs/reqstream/fonts-noto-emoji.yaml");
        }

        part notoEmojiFonts : NotoEmojiFonts;
        part notoEmojiData : OtsDependencies::NotoEmojiData;

        // The package is built on the core library (FontFace and FontCollection), a package dependency of the same version
        dependency FontsNotoEmojiSystem to Fonts::FontsSystem;
    }
}
