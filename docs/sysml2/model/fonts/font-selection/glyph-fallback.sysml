package Fonts_GlyphFallback {
    private import SoftwareItemMetadata::*;

    part def GlyphFallback {
        doc /* Per-character glyph fallback: says which characters need a glyph, resolves a character to the first face of a fallback chain that covers it (as a GlyphResolution), lists the characters that no face covers, and splits a text into runs that each have one face (GlyphRun). Selects faces only. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/FontSelection/GlyphFallback.cs", "src/DemaConsulting.Fonts/FontSelection/GlyphResolution.cs", "src/DemaConsulting.Fonts/FontSelection/GlyphRun.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/FontSelection/GlyphFallbackTests.cs", "test/DemaConsulting.Fonts.Tests/FontSelection/GlyphFallbackSplitRunsTests.cs", "test/DemaConsulting.Fonts.Tests/FontSelection/SelectionTestFonts.cs", "test/TestSupport/SyntheticFontBuilder.cs");
            designFiles = ("docs/design/fonts/font-selection/glyph-fallback.md");
            verificationFiles = ("docs/verification/fonts/font-selection/glyph-fallback.md");
            requirementFiles = ("docs/reqstream/fonts/font-selection/glyph-fallback.yaml");
        }

        // Resolution asks the faces for their coverage and the chain for its candidates.
        dependency GlyphFallback to Fonts_FontFace::FontFace;
        dependency GlyphFallback to Fonts_FontFallbackChain::FontFallbackChain;
    }
}
