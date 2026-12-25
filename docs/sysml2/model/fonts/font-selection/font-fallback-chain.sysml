package Fonts_FontFallbackChain {
    private import SoftwareItemMetadata::*;

    part def FontFallbackChain {
        doc /* An immutable ordered list of stages of faces: the standard chain built from font collections in the documented order, a chain in a caller-defined order, and faces that a caller adds before or after. Offers the default face and the best face of each stage for the design and the weight and italic state of a face, or of a font that is described only by its design and style flags or weight; the choice inside a stage is the weight matching of the system font catalog. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/FontSelection/FontFallbackChain.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/FontSelection/FontFallbackChainTests.cs", "test/DemaConsulting.Fonts.Tests/FontSelection/SelectionTestFonts.cs", "test/DemaConsulting.Fonts.Tests/FontDiscovery/DiscoveryTestFonts.cs", "test/TestSupport/SyntheticFontBuilder.cs");
            designFiles = ("docs/design/fonts/font-selection/font-fallback-chain.md");
            verificationFiles = ("docs/verification/fonts/font-selection/font-fallback-chain.md");
            requirementFiles = ("docs/reqstream/fonts/font-selection/font-fallback-chain.yaml");
        }

        // The chain is built from the faces of font collections and chooses among faces by their header metadata.
        dependency FontFallbackChain to Fonts_FontFace::FontFace;
        dependency FontFallbackChain to Fonts_FontCollection::FontCollection;
        dependency FontFallbackChain to Fonts_SystemFontCatalog::SystemFontCatalog;
    }
}
