package Fonts_FontFace {
    private import SoftwareItemMetadata::*;

    part def FontFace {
        doc /* One font face, embedded, from a file, or from bytes: family, style flags, file name, license, the header metadata of the font (subfamily, weight, pitch, serif, embedding permission), character coverage, and read-only access to the font file with its length and SHA-256 checksum. The internal font data sources are part of this unit. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/FontFace.cs", "src/DemaConsulting.Fonts/FontDataSource.cs", "src/DemaConsulting.Fonts/NamespaceDoc.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/FontFaceTests.cs", "test/DemaConsulting.Fonts.Tests/FontFaceDifferentialTests.cs", "test/DemaConsulting.Fonts.Tests/FontFaceRobustnessTests.cs", "test/DemaConsulting.Fonts.Tests/BundledFontData.cs", "test/DemaConsulting.Fonts.Tests/SampleFonts.cs", "test/TestSupport/SyntheticFontBuilder.cs", "test/TestSupport/TrueTypeReader.cs");
            designFiles = ("docs/design/fonts/font-face.md");
            verificationFiles = ("docs/verification/fonts/font-face.md");
            requirementFiles = ("docs/reqstream/fonts/font-face.yaml");
        }
    }
}
