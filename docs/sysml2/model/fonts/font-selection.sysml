package Fonts_FontSelectionSubsystem {
    public import Fonts_GenericFontFamilies::*;
    public import Fonts_FontFallbackChain::*;
    public import Fonts_GlyphFallback::*;
    public import Fonts_FontResolver::*;
    private import SoftwareItemMetadata::*;

    part def FontSelectionSubsystem {
        doc /* Chooses fonts: reads a CSS font-family list, assembles the fonts that a program ships into a deterministic fallback chain, resolves a family list to a face, and finds the face that draws a character that the chosen face lacks. It selects faces and does not shape text. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.Fonts.Tests/FontSelection/FontSelectionTests.cs", "test/DemaConsulting.Fonts.Tests/FontSelection/SelectionTestFonts.cs", "test/TestSupport/SyntheticFontBuilder.cs");
            designFiles = ("docs/design/fonts/font-selection.md");
            verificationFiles = ("docs/verification/fonts/font-selection.md");
            requirementFiles = ("docs/reqstream/fonts/font-selection.yaml");
        }

        part genericFontFamilies : GenericFontFamilies;
        part fontFallbackChain : FontFallbackChain;
        part glyphFallback : GlyphFallback;
        part fontResolver : FontResolver;
    }
}
