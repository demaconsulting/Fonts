package Fonts_FontFace {
    private import SoftwareItemMetadata::*;

    part def FontFace {
        doc /* One embedded font face: family, style flags, file name, license, and read-only access to the font file with its length and SHA-256 checksum. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/FontFace.cs", "src/DemaConsulting.Fonts/NamespaceDoc.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/FontFaceTests.cs", "test/DemaConsulting.Fonts.Tests/SampleFonts.cs");
            designFiles = ("docs/design/fonts/font-face.md");
            verificationFiles = ("docs/verification/fonts/font-face.md");
            requirementFiles = ("docs/reqstream/fonts/font-face.yaml");
        }
    }
}
