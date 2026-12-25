// Views rendered into docs/design/generated/ for the Design document.
// Per SysML2Tools syntax, 'expose' is only valid inside a named 'view' usage
// (not a 'view def' definition), and it - not 'render' - is what scopes the
// rendered diagram content.
package FontsDesignViews {
    private import StandardViewDefinitions::*;
    private import Fonts::*;
    private import FontsLiberation::*;
    private import FontsMontserrat::*;
    private import FontsNotoEmoji::*;
    private import FontsNotoMath::*;
    private import FontsNotoSans::*;
    private import FontsNotoSymbols::*;

    // Every system of the repository as a frame with its direct units and runtime OTS items
    view SoftwareStructureView : InterconnectionView {
        expose Fonts::FontsSystem;
        expose FontsLiberation::FontsLiberationSystem;
        expose FontsMontserrat::FontsMontserratSystem;
        expose FontsNotoEmoji::FontsNotoEmojiSystem;
        expose FontsNotoMath::FontsNotoMathSystem;
        expose FontsNotoSans::FontsNotoSansSystem;
        expose FontsNotoSymbols::FontsNotoSymbolsSystem;
        filter not (@SysML::Documentation);
    }

    view FontsView {
        expose FontsSystem;
    }

    view SfntReadingView {
        expose SfntReadingSubsystem;
    }

    view FontDiscoveryView {
        expose FontDiscoverySubsystem;
    }

    view FontSelectionView {
        expose FontSelectionSubsystem;
    }

    view FontsLiberationView {
        expose FontsLiberationSystem;
    }

    view FontsMontserratView {
        expose FontsMontserratSystem;
    }

    view FontsNotoEmojiView {
        expose FontsNotoEmojiSystem;
    }

    view FontsNotoMathView {
        expose FontsNotoMathSystem;
    }

    view FontsNotoSansView {
        expose FontsNotoSansSystem;
    }

    view FontsNotoSymbolsView {
        expose FontsNotoSymbolsSystem;
    }

    view ToolchainView : InterconnectionView {
        expose OtsTools::Toolchain;
        filter not (@SysML::Documentation);
    }
}
