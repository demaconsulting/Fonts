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
}
