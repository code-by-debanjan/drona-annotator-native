import AppKit
import DronaCore

@MainActor
final class AppModeEffects: ModeEffects {
    private let overlays: OverlayManager
    weak var toolbar: ToolbarPanel?

    init(overlays: OverlayManager) {
        self.overlays = overlays
    }

    func setOverlaysClickThrough(_ enabled: Bool) {
        overlays.setDrawingEnabled(!enabled)
    }

    func setToolbarVisible(_ visible: Bool) {
        guard let toolbar else {
            NSLog("Toolbar is unavailable while applying mode effects")
            return
        }
        if visible {
            toolbar.orderFrontRegardless()
        } else {
            toolbar.orderOut(nil)
        }
    }

    func setHotkeyScopeActive(_ scope: HotkeyScope, active: Bool) {
        if active { NSLog("Drawing shortcut registration is not yet available") }
    }

    func beginFrozenBackgroundCapture() {
        NSLog("Frozen-background capture is not yet available")
    }

    func releaseFrozenBackground() {}
}
