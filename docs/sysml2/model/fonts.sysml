package Fonts {
    public import Fonts_FontFace::*;
    public import Fonts_FontCollection::*;
    public import Fonts_SfntReadingSubsystem::*;
    public import Fonts_FontDiscoverySubsystem::*;
    public import Fonts_FontSelectionSubsystem::*;
    private import SoftwareItemMetadata::*;

    doc
    /*
     * Fonts is the core library of the DEMA Consulting font packages (NuGet package DemaConsulting.Fonts). It
     * describes embedded font faces and collections of them; it contains no font data. The font packages
     * (FontsLiberation and the other font systems) depend on it and provide the fonts.
     */

    part def FontsSystem {
        doc /* The core font library as a whole: FontFace (embedded, from a file, or from bytes) and FontCollection, with no font data, the internal SfntReading subsystem that reads font files, and the FontDiscovery subsystem that finds fonts in directories and, opt-in, on the operating system, and the FontSelection subsystem that reads CSS family lists, assembles the fallback chain, resolves a family list to a face, and finds the face that draws a character. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.Fonts.Tests/FontsTests.cs");
            designFiles = ("docs/design/fonts.md");
            verificationFiles = ("docs/verification/fonts.md");
            requirementFiles = ("docs/reqstream/fonts.yaml", "docs/reqstream/fonts/platform-requirements.yaml");
        }

        part fontFace : FontFace;
        part fontCollection : FontCollection;
        part sfntReading : SfntReadingSubsystem;
        part fontDiscovery : FontDiscoverySubsystem;
        part fontSelection : FontSelectionSubsystem;
    }
}
