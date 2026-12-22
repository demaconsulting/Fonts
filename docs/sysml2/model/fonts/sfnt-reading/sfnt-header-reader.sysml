package Fonts_SfntHeaderReader {
    private import SoftwareItemMetadata::*;

    part def SfntHeaderReader {
        doc /* Reads the face count, the names and style, and the cmap table of a face from a seekable font stream, reading only header data (internal). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/SfntReading/SfntHeaderReader.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/SfntReading/SfntHeaderReaderTests.cs", "test/TestSupport/SyntheticFontBuilder.cs");
            designFiles = ("docs/design/fonts/sfnt-reading/sfnt-header-reader.md");
            verificationFiles = ("docs/verification/fonts/sfnt-reading/sfnt-header-reader.md");
            requirementFiles = ("docs/reqstream/fonts/sfnt-reading/sfnt-header-reader.yaml");
        }

        // The stream reader composes the container rules and the three table readers over a stream: it shares the
        // format constants and primitives of the container and parses the name, style, and cmap tables.
        dependency SfntHeaderReader to Fonts_SfntContainer::SfntContainer;
        dependency SfntHeaderReader to Fonts_NameTable::NameTable;
        dependency SfntHeaderReader to Fonts_StyleTable::StyleTable;
        dependency SfntHeaderReader to Fonts_CmapTable::CmapTable;
    }
}
