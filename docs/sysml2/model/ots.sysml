package OtsDependencies {
    private import SoftwareItemMetadata::*;

    doc /* Runtime off-the-shelf (OTS) items: the third-party font files that the font packages embed and ship. */

    part def LiberationFontData {
        doc /* Runtime OTS item: the Liberation Fonts 2.1.5 (12 TrueType faces, SIL Open Font License 1.1), embedded unmodified in DemaConsulting.Fonts.Liberation. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/liberation-fonts.md");
            verificationFiles = ("docs/verification/ots/liberation-fonts.md");
            requirementFiles = ("docs/reqstream/ots/liberation-fonts.yaml");
        }
    }

    part def NotoSansSymbolsData {
        doc /* Runtime OTS item: the Noto Sans Symbols 2.003 and Noto Sans Symbols 2 2.008 Regular fonts (2 TrueType faces, SIL Open Font License 1.1), embedded unmodified in DemaConsulting.Fonts.NotoSymbols. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/noto-sans-symbols.md");
            verificationFiles = ("docs/verification/ots/noto-sans-symbols.md");
            requirementFiles = ("docs/reqstream/ots/noto-sans-symbols.yaml");
        }
    }

    part def NotoSansMathData {
        doc /* Runtime OTS item: the Noto Sans Math 3.000 Regular font (1 TrueType face, SIL Open Font License 1.1), embedded unmodified in DemaConsulting.Fonts.NotoMath. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/noto-sans-math.md");
            verificationFiles = ("docs/verification/ots/noto-sans-math.md");
            requirementFiles = ("docs/reqstream/ots/noto-sans-math.yaml");
        }
    }

    part def NotoSansData {
        doc /* Runtime OTS item: the Noto Sans 2.015 Regular, Bold, Italic, and Bold Italic fonts (4 TrueType faces, the unmodified static files of the upstream release, SIL Open Font License 1.1), embedded in DemaConsulting.Fonts.NotoSans. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/noto-sans.md");
            verificationFiles = ("docs/verification/ots/noto-sans.md");
            requirementFiles = ("docs/reqstream/ots/noto-sans.yaml");
        }
    }

    part def NotoEmojiData {
        doc /* Runtime OTS item: the Noto Emoji 3.006 Regular font (1 TrueType face, monochrome, SIL Open Font License 1.1), embedded unmodified in DemaConsulting.Fonts.NotoEmoji. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/noto-emoji.md");
            verificationFiles = ("docs/verification/ots/noto-emoji.md");
            requirementFiles = ("docs/reqstream/ots/noto-emoji.yaml");
        }
    }

    part def MontserratData {
        doc /* Runtime OTS item: the Montserrat 7.222 Light, Regular, Bold, ExtraBold, Italic, and Bold Italic fonts (6 TrueType faces, the unmodified static files of the upstream tag, SIL Open Font License 1.1), embedded in DemaConsulting.Fonts.Montserrat. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/montserrat.md");
            verificationFiles = ("docs/verification/ots/montserrat.md");
            requirementFiles = ("docs/reqstream/ots/montserrat.yaml");
        }
    }
}
