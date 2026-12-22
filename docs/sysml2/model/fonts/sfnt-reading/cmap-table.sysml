package Fonts_CmapTable {
    private import SoftwareItemMetadata::*;

    part def CmapTable {
        doc /* Reads the cmap table of a font and maps Unicode code points to glyph indices (formats 4 and 12), from which the character coverage of a face follows (internal). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/SfntReading/CmapTable.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/SfntReading/CmapTableTests.cs", "test/TestSupport/SyntheticFontBuilder.cs");
            designFiles = ("docs/design/fonts/sfnt-reading/cmap-table.md");
            verificationFiles = ("docs/verification/fonts/sfnt-reading/cmap-table.md");
            requirementFiles = ("docs/reqstream/fonts/sfnt-reading/cmap-table.yaml");
        }

        // The cmap table reads its subtables with the big-endian primitives and the range check of the container.
        dependency CmapTable to Fonts_SfntContainer::SfntContainer;
    }
}
