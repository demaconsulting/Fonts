package Fonts_NameTable {
    private import SoftwareItemMetadata::*;

    part def NameTable {
        doc /* Reads the name table of a font and resolves the family, subfamily, full, and PostScript names of a face (internal). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/SfntReading/NameTable.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/SfntReading/NameTableTests.cs", "test/TestSupport/SyntheticFontBuilder.cs");
            designFiles = ("docs/design/fonts/sfnt-reading/name-table.md");
            verificationFiles = ("docs/verification/fonts/sfnt-reading/name-table.md");
            requirementFiles = ("docs/reqstream/fonts/sfnt-reading/name-table.yaml");
        }

        // The name table reads its records with the big-endian primitives and the range check of the container.
        dependency NameTable to Fonts_SfntContainer::SfntContainer;
    }
}
