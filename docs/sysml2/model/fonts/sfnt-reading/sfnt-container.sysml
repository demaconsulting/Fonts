package Fonts_SfntContainer {
    private import SoftwareItemMetadata::*;

    part def SfntContainer {
        doc /* The table directory of a TrueType or OpenType font file and the header of a TrueType Collection, validated to lie inside the data, with the big-endian primitive readers that the other readers share (internal). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/SfntReading/SfntContainer.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/SfntReading/SfntContainerTests.cs", "test/TestSupport/SyntheticFontBuilder.cs");
            designFiles = ("docs/design/fonts/sfnt-reading/sfnt-container.md");
            verificationFiles = ("docs/verification/fonts/sfnt-reading/sfnt-container.md");
            requirementFiles = ("docs/reqstream/fonts/sfnt-reading/sfnt-container.yaml");
        }
    }
}
