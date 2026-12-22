package Fonts_GenericFontFamilies {
    private import SoftwareItemMetadata::*;

    part def GenericFontFamilies {
        doc /* Classifies a family name as the sans-serif, serif, or monospace design that a CSS generic keyword (or a common alias, including the serif and monospace names that this library adds to the alias table of CanvasNet) stands for, and splits a CSS font-family list into names, decoding quotes and backslash escapes. Stateless and safe for any text. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.Fonts/FontSelection/GenericFontFamilies.cs");
            testFiles = ("test/DemaConsulting.Fonts.Tests/FontSelection/GenericFontFamiliesTests.cs");
            designFiles = ("docs/design/fonts/font-selection/generic-font-families.md");
            verificationFiles = ("docs/verification/fonts/font-selection/generic-font-families.md");
            requirementFiles = ("docs/reqstream/fonts/font-selection/generic-font-families.yaml");
        }
    }
}
