import AppKit
import DronaCore

@MainActor
final class OverlayManager: NSObject {
    private let displays: any DisplayProviding
    private let frameForDisplay: (String) -> NSRect?
    private let makePanel: (String, NSRect) -> any ManagedOverlay
    private let spaces: NotificationCenter
    private var observation: UUID?
    private var panels: [String: any ManagedOverlay] = [:]
    private var drawingEnabled = false
    private var inputSuspensions: Set<UUID> = []
    private var tool: DrawingTool = .arrow
    private var eraserMode: EraserMode = .shape
    private var boardDisplayID: String?
    private var boardVisible = false
    private var imageEditing = false
    private var boardColor = "#FFFFFF"
    private var style = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)
    var orderOtherWindows: (() -> Void)?
    var onReconciled: (() -> Void)?
    var onInputSuspended: (() -> Void)?
    var captureDisplays: [DisplayInfo] {
        displays.displays.filter { panels[$0.id] != nil && $0.id != boardDisplayID }
    }

    init(displays: any DisplayProviding, frameForDisplay: @escaping (String) -> NSRect?,
         makePanel: @escaping (String, NSRect) -> any ManagedOverlay,
         spaces: NotificationCenter = NSWorkspace.shared.notificationCenter) {
        self.displays = displays
        self.frameForDisplay = frameForDisplay
        self.makePanel = makePanel
        self.spaces = spaces
        super.init()
        observation = displays.observeChanges { [weak self] in self?.reconcile() }
        spaces.addObserver(self, selector: #selector(spaceChanged),
                           name: NSWorkspace.activeSpaceDidChangeNotification, object: nil)
        spaces.addObserver(self, selector: #selector(applicationActivated),
                           name: NSWorkspace.didActivateApplicationNotification, object: nil)
        reconcile()
    }

    func stop() {
        if let observation {
            displays.removeObserver(observation)
            self.observation = nil
        }
        spaces.removeObserver(self)
        panels.values.forEach { $0.close() }
        panels.removeAll()
    }

    func setDrawingEnabled(_ enabled: Bool) {
        drawingEnabled = enabled
        updateInput()
    }

    func suspendInput() -> UUID {
        let token = UUID()
        inputSuspensions.insert(token)
        onInputSuspended?()
        updateInput()
        return token
    }

    func resumeInput(_ token: UUID) {
        guard inputSuspensions.remove(token) != nil else {
            NSLog("Unknown overlay input suspension token")
            return
        }
        updateInput()
    }

    private func updateInput() {
        panels.values.forEach { $0.setDrawingEnabled(drawingEnabled && inputSuspensions.isEmpty) }
    }

    func setDrawingSettings(tool: DrawingTool, style: Style) {
        self.tool = tool
        self.style = style
        panels.values.forEach { $0.setDrawingSettings(tool: tool, style: style) }
    }

    func setEraserMode(_ mode: EraserMode) {
        eraserMode = mode
        panels.values.forEach { $0.setEraserMode(mode) }
    }

    @discardableResult
    func cancelPixelErase() -> Bool {
        var cancelled = false
        for panel in panels.values {
            if panel.cancelPixelErase() { cancelled = true }
        }
        return cancelled
    }

    func setBackgroundPending(_ pending: Bool, displayID: String) {
        panels[displayID]?.setBackgroundPending(pending)
    }

    func setFrozenBackground(_ capture: CapturedImage?, displayID: String) {
        panels[displayID]?.setFrozenBackground(capture)
    }

    func setLiveBackground(_ frame: LiveFrame?, displayID: String) {
        panels[displayID]?.setLiveBackground(frame)
    }

    func setWhiteboard(displayID: String?, visible: Bool, color: String) {
        boardDisplayID = displayID
        boardVisible = visible
        boardColor = color
        for (id, panel) in panels {
            panel.setWhiteboard(color: visible && id == displayID ? color : nil)
            panel.setImageEditing(imageEditing && visible && id == displayID)
        }
    }

    func setImageEditing(_ enabled: Bool) {
        imageEditing = enabled
        for (id, panel) in panels {
            panel.setImageEditing(enabled && boardVisible && id == boardDisplayID)
        }
    }

    func selectBoardImage(_ id: UUID, displayID: String) {
        panels[displayID]?.selectBoardImage(id)
    }

    @discardableResult
    func cancelImageGesture() -> Bool {
        var cancelled = false
        for panel in panels.values {
            if panel.cancelImageGesture() { cancelled = true }
        }
        return cancelled
    }

    @objc private func spaceChanged() {
        reconcile()
    }

    @objc private func applicationActivated() {
        _ = cancelImageGesture()
        orderAll()
    }

    func orderAll() {
        panels.values.forEach { $0.show() }
        orderOtherWindows?()
    }

    private func reconcile() {
        let wanted = Set(displays.displays.map(\.id))
        for id in panels.keys.filter({ !wanted.contains($0) }) {
            panels.removeValue(forKey: id)?.close()
        }
        for display in displays.displays {
            guard let frame = frameForDisplay(display.id) else {
                NSLog("Could not resolve a screen for an overlay; closing its panel")
                panels.removeValue(forKey: display.id)?.close()
                continue
            }
            let panel: any ManagedOverlay
            if let existing = panels[display.id] {
                panel = existing
            } else {
                panel = makePanel(display.id, frame)
                panels[display.id] = panel
            }
            panel.updateFrame(frame)
            panel.setDrawingSettings(tool: tool, style: style)
            panel.setEraserMode(eraserMode)
            panel.setWhiteboard(color: boardVisible && display.id == boardDisplayID ? boardColor : nil)
            panel.setImageEditing(imageEditing && boardVisible && display.id == boardDisplayID)
            panel.setDrawingEnabled(drawingEnabled && inputSuspensions.isEmpty)
        }
        orderAll()
        onReconciled?()
    }
}
