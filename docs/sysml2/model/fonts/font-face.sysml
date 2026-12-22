package Fonts_FontFace {
    private import SoftwareItemMetadata::*;

    part def FontFace {
        doc /* One font face, embedded, from a file, or from bytes: family (which WithFamily can replace, keeping OriginalFamily), style flags, file name, license, the header metadata of the font (subfamily, weight, pitch, serif, embedding permission), character coverage, read-only access to the font file with its length and SHA-256 checksum, and value identity (Equals, GetHashCode, and the DataKey string: the same face index of the same font data, whatever the family). The internal font data sources are part of this unit. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/FontFace.cs", "src/DemaConsulting.Fonts/FontDataSource.cs", "src/DemaConsulting.Fonts/NamespaceDoc.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/FontFaceTests.cs", "test/DemaConsulting.Fonts.Tests/FontFaceIdentityTests.cs", "test/DemaConsulting.Fonts.Tests/FontFaceFamilyTests.cs", "test/DemaConsulting.Fonts.Tests/FontFaceDifferentialTests.cs", "test/DemaConsulting.Fonts.Tests/FontFaceRobustnessTests.cs", "test/DemaConsulting.Fonts.Tests/BundledFontData.cs", "test/DemaConsulting.Fonts.Tests/SampleFonts.cs", "test/TestSupport/SyntheticFontBuilder.cs", "test/TestSupport/TrueTypeReader.cs");
            designFiles = ("docs/design/fonts/font-face.md");
            verificationFiles = ("docs/verification/fonts/font-face.md");
            requirementFiles = ("docs/reqstream/fonts/font-face.yaml");
        }
    }
}
