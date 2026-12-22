// Views rendered into docs/design/generated/ for the Design document.
// Per SysML2Tools syntax, 'expose' is only valid inside a named 'view' usage
// (not a 'view def' definition), and it - not 'render' - is what scopes the
// rendered diagram content.
package FontsDesignViews {
    private import StandardViewDefinitions::*;
    private import Fonts::*;
    private import FontsLiberation::*;

    // Every system of the repository as a frame with its direct units and runtime OTS items
    view SoftwareStructureView : InterconnectionView {
        expose Fonts::FontsSystem;
        expose FontsLiberation::FontsLiberationSystem;
        filter not (@SysML::Documentation);
    }

    view FontsView {
        expose FontsSystem;
    }

    view FontsLiberationView {
        expose FontsLiberationSystem;
    }

    view ToolchainView : InterconnectionView {
        expose OtsTools::Toolchain;
        filter not (@SysML::Documentation);
    }
}
