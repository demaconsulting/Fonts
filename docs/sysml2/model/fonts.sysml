package Fonts {
    public import Fonts_FontFace::*;
    public import Fonts_FontCollection::*;
    private import SoftwareItemMetadata::*;

    doc
    /*
     * Fonts is the core library of the DEMA Consulting font packages (NuGet package DemaConsulting.Fonts). It
     * describes embedded font faces and collections of them; it contains no font data. The font packages
     * (FontsLiberation and the other font systems) depend on it and provide the fonts.
     */

    part def FontsSystem {
        doc /* The core font library as a whole: FontFace and FontCollection, with no font data. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.Fonts.Tests/FontsTests.cs");
            designFiles = ("docs/design/fonts.md");
            verificationFiles = ("docs/verification/fonts.md");
            requirementFiles = ("docs/reqstream/fonts.yaml", "docs/reqstream/fonts/platform-requirements.yaml");
        }

        part fontFace : FontFace;
        part fontCollection : FontCollection;
    }
}
