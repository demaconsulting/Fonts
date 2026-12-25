package Fonts_FontResolver {
    private import SoftwareItemMetadata::*;

    part def FontResolver {
        doc /* Resolves a CSS font-family list and a weight (or the bold flag) and the italic flag to a face (a ResolvedFont, with its FontSource and the Weight of the face) deterministically and without failing for any text, from the fallback chain (generic keywords and the last resort), the named additional faces of the caller (found by family name and style, never the default, not filtered by the embeddable-only option), the common aliases (a face of the caller or of the chain with exactly the name of an alias wins), the additional directories, and, only when enabled, the installed fonts, choosing within a family by the weight matching of the system font catalog; the only exceptions are the OperationCanceledException of a canceled scan and the ArgumentOutOfRangeException for a weight outside 1 to 1000; remembers its answers in a bounded least-recently-used cache (FontResolverOptions.MaxCachedRequests, 1,024 by default, and no cache for a family list longer than 4,096 characters) that never changes a result; selects faces and builds nothing that draws. Configured by FontResolverOptions. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/FontSelection/FontResolver.cs", "src/DemaConsulting.Fonts/FontSelection/FontResolverOptions.cs", "src/DemaConsulting.Fonts/FontSelection/ResolvedFont.cs", "src/DemaConsulting.Fonts/FontSelection/FontSource.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/FontSelection/FontResolverTests.cs", "test/DemaConsulting.Fonts.Tests/FontSelection/SelectionTestFonts.cs", "test/DemaConsulting.Fonts.Tests/FontDiscovery/DiscoveryTestFonts.cs", "test/TestSupport/SyntheticFontBuilder.cs");
            designFiles = ("docs/design/fonts/font-selection/font-resolver.md");
            verificationFiles = ("docs/verification/fonts/font-selection/font-resolver.md");
            requirementFiles = ("docs/reqstream/fonts/font-selection/font-resolver.yaml");
        }

        // The resolver reads the family list with GenericFontFamilies, takes bundled faces from the chain, scans the
        // additional directories and matches installed faces with the FontDiscovery subsystem.
        dependency FontResolver to Fonts_GenericFontFamilies::GenericFontFamilies;
        dependency FontResolver to Fonts_FontFallbackChain::FontFallbackChain;
        dependency FontResolver to Fonts_FontDirectoryScanner::FontDirectoryScanner;
        dependency FontResolver to Fonts_SystemFontCatalog::SystemFontCatalog;
        dependency FontResolver to Fonts_FontFace::FontFace;
    }
}
