import Observation

public enum AppMode: String, Codable, CaseIterable, Sendable {
    case background = "Background"
    case quickDrawing = "QuickDrawing"
    case drawing = "Drawing"
    case clickThroughWithToolbar = "ClickThroughWithToolbar"
}

public enum ModeEvent: String, Codable, CaseIterable, Sendable {
    case quickAnnotate = "QuickAnnotate"
    case showToolbar = "ShowToolbar"
    case hideToolbar = "HideToolbar"
    case toggleClickThrough = "ToggleClickThrough"
    case escape = "Escape"
}

public enum HotkeyScope: Equatable, Sendable {
    case always, drawing
}

@MainActor
public protocol ModeEffects: AnyObject {
    func setOverlaysClickThrough(_ enabled: Bool)
    func setToolbarVisible(_ visible: Bool)
    func setHotkeyScopeActive(_ scope: HotkeyScope, active: Bool)
    func beginFrozenBackgroundCapture()
    func releaseFrozenBackground()
}

@MainActor @Observable
public final class ModeController {
    private let effects: any ModeEffects
    private var modeBeforeToolbar: AppMode = .background
    public private(set) var current: AppMode = .background
    public var onModeChanged: ((AppMode) -> Void)?

    public init(effects: any ModeEffects) {
        self.effects = effects
    }

    public func handle(_ event: ModeEvent) {
        let next: AppMode
        switch (current, event) {
        case (.background, .quickAnnotate):
            next = .quickDrawing
        case (.background, .showToolbar), (.background, .toggleClickThrough):
            next = .drawing
        case (.quickDrawing, .quickAnnotate), (.quickDrawing, .escape), (.quickDrawing, .toggleClickThrough):
            next = .background
        case (.quickDrawing, .showToolbar):
            next = .drawing
        case (.drawing, .toggleClickThrough):
            next = .clickThroughWithToolbar
        case (.drawing, .escape):
            next = .background
        case (.clickThroughWithToolbar, .toggleClickThrough):
            next = .drawing
        case (.drawing, .hideToolbar), (.clickThroughWithToolbar, .hideToolbar):
            next = modeBeforeToolbar
        default:
            return
        }
        if next == .drawing && (current == .background || current == .quickDrawing) {
            modeBeforeToolbar = current
        }
        current = next
        onModeChanged?(next)
        apply()
    }

    public func reapply() {
        apply()
    }

    private func apply() {
        let clickThrough: Bool
        let toolbar: Bool
        let drawingScope: Bool
        let frozen: Bool
        switch current {
        case .background:
            (clickThrough, toolbar, drawingScope, frozen) = (true, false, false, false)
        case .quickDrawing:
            (clickThrough, toolbar, drawingScope, frozen) = (false, false, true, true)
        case .drawing:
            (clickThrough, toolbar, drawingScope, frozen) = (false, true, true, true)
        case .clickThroughWithToolbar:
            (clickThrough, toolbar, drawingScope, frozen) = (true, true, false, false)
        }
        effects.setOverlaysClickThrough(clickThrough)
        effects.setToolbarVisible(toolbar)
        effects.setHotkeyScopeActive(.drawing, active: drawingScope)
        if frozen {
            effects.beginFrozenBackgroundCapture()
        } else {
            effects.releaseFrozenBackground()
        }
    }
}
