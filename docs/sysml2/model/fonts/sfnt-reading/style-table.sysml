package Fonts_StyleTable {
    private import SoftwareItemMetadata::*;

    part def StyleTable {
        doc /* Derives the style of a face (bold, italic, fixed pitch, weight class, embedding permission, serif class) from the head, OS/2, and post tables (internal). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/SfntReading/StyleTable.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/SfntReading/StyleTableTests.cs", "test/TestSupport/SyntheticFontBuilder.cs");
            designFiles = ("docs/design/fonts/sfnt-reading/style-table.md");
            verificationFiles = ("docs/verification/fonts/sfnt-reading/style-table.md");
            requirementFiles = ("docs/reqstream/fonts/sfnt-reading/style-table.yaml");
        }

        // The style table reads its fields with the big-endian primitives and the range check of the container.
        dependency StyleTable to Fonts_SfntContainer::SfntContainer;
    }
}
