package Fonts_SfntReadingSubsystem {
    public import Fonts_SfntContainer::*;
    public import Fonts_NameTable::*;
    public import Fonts_StyleTable::*;
    public import Fonts_CmapTable::*;
    public import Fonts_SfntHeaderReader::*;
    private import SoftwareItemMetadata::*;

    part def SfntReadingSubsystem {
        doc /* The internal reader of font files: finds the tables of a TrueType or OpenType file and of every face of a TrueType Collection, and reads names, style, and character coverage from them. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.Fonts.Tests/SfntReading/SfntReadingTests.cs", "test/DemaConsulting.Fonts.Tests/SfntReading/SfntReadingRobustnessTests.cs", "test/DemaConsulting.Fonts.Tests/BundledFontData.cs", "test/TestSupport/SyntheticFontBuilder.cs");
            designFiles = ("docs/design/fonts/sfnt-reading.md");
            verificationFiles = ("docs/verification/fonts/sfnt-reading.md");
            requirementFiles = ("docs/reqstream/fonts/sfnt-reading.yaml");
        }

        part sfntContainer : SfntContainer;
        part nameTable : NameTable;
        part styleTable : StyleTable;
        part cmapTable : CmapTable;
        part sfntHeaderReader : SfntHeaderReader;
    }
}
