package Fonts_FontCollection {
    private import SoftwareItemMetadata::*;

    part def FontCollection {
        doc /* A named, immutable set of font faces that finds a face by family and style and carries the license text and the provenance document. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/FontCollection.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/FontCollectionTests.cs");
            designFiles = ("docs/design/fonts/font-collection.md");
            verificationFiles = ("docs/verification/fonts/font-collection.md");
            requirementFiles = ("docs/reqstream/fonts/font-collection.yaml");
        }

        // A collection holds FontFace instances, reads its text resources through FontFace.OpenResource, and
        // is built from FontFace values; the face package is imported by qualified name only to avoid a cycle.
        dependency FontCollection to Fonts_FontFace::FontFace;
    }
}
