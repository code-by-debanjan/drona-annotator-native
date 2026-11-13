import AppKit
import DronaCore

@MainActor
final class AppModeEffects: ModeEffects {
    private let overlays: OverlayManager
    weak var toolbar: ToolbarPanel?
    weak var hotkeys: CarbonHotkeyService?
    weak var mode: ModeController?
    weak var frozenBackground: FrozenBackgroundService?
    private var editingDisplays: Set<String> = []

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
        hotkeys?.setScope(scope, active: active && (scope != .drawing || editingDisplays.isEmpty))
    }

    func setTextEditing(_ editing: Bool, displayID: String) {
        if editing { editingDisplays.insert(displayID) } else { editingDisplays.remove(displayID) }
        guard let mode else { return }
        let drawing = mode.current == .drawing || mode.current == .quickDrawing
        setHotkeyScopeActive(.drawing, active: drawing)
    }

    func beginFrozenBackgroundCapture() {
        frozenBackground?.beginDrawing()
    }

    func releaseFrozenBackground() { frozenBackground?.endDrawing() }
}
