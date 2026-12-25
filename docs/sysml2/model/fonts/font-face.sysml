package Fonts_FontFace {
    private import SoftwareItemMetadata::*;

    part def FontFace {
        doc /* One font face, embedded, from a file, or from bytes: family, weight (1 to 1000; the bold flag is the weight 600 or more) and italic flag (which WithFamily and WithStyle can replace, keeping OriginalFamily), file name, license, the header metadata of the font (subfamily, weight class, pitch, serif, embedding permission, read by the OpenType least-restrictive rule), character coverage, read-only access to the font file with its length and SHA-256 checksum, and value identity (Equals and GetHashCode: the same face index, family, weight, italic flag, and font data). The internal font data sources are part of this unit. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/FontFace.cs", "src/DemaConsulting.Fonts/FontDataSource.cs", "src/DemaConsulting.Fonts/NamespaceDoc.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/FontFaceTests.cs", "test/DemaConsulting.Fonts.Tests/FontFaceIdentityTests.cs", "test/DemaConsulting.Fonts.Tests/FontFaceFamilyTests.cs", "test/DemaConsulting.Fonts.Tests/FontFaceWeightTests.cs", "test/DemaConsulting.Fonts.Tests/FontFaceDifferentialTests.cs", "test/DemaConsulting.Fonts.Tests/FontFaceRobustnessTests.cs", "test/DemaConsulting.Fonts.Tests/BundledFontData.cs", "test/DemaConsulting.Fonts.Tests/SampleFonts.cs", "test/TestSupport/SyntheticFontBuilder.cs", "test/TestSupport/TrueTypeReader.cs");
            designFiles = ("docs/design/fonts/font-face.md");
            verificationFiles = ("docs/verification/fonts/font-face.md");
            requirementFiles = ("docs/reqstream/fonts/font-face.yaml");
        }
    }
}
