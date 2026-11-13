import Observation

@MainActor @Observable
public final class WhiteboardController {
    private let mode: ModeController
    private let connectedDisplays: () -> Set<String>
    public let store: DisplayCanvasStore
    public let history: UndoCoordinator
    public private(set) var displayID: String?
    public private(set) var presentationGeneration: UInt64 = 0
    public private(set) var color: String
    public var onChanged: (() -> Void)?
    public var onRemovedDisplay: (() -> Void)?

    public var isVisible: Bool { displayID != nil && mode.current == .drawing }

    public init(mode: ModeController, connectedDisplays: @escaping () -> Set<String>, color: String = "#FFFFFF",
                store: DisplayCanvasStore? = nil, history: UndoCoordinator? = nil) {
        self.mode = mode
        self.connectedDisplays = connectedDisplays
        self.color = CustomColor.parse(color) ?? "#FFFFFF"
        self.store = store ?? DisplayCanvasStore()
        self.history = history ?? UndoCoordinator()
        self.history.setPerDisplay(true)
        mode.onModeChanged = { [weak self] next in
            guard let self else { return }
            if self.displayID != nil && next != .drawing {
                self.presentationGeneration &+= 1
            }
            if next == .background || next == .quickDrawing {
                self.displayID = nil
            }
            self.onChanged?()
        }
    }

    @discardableResult
    public func open(displayID: String) -> Bool {
        guard connectedDisplays().contains(displayID) else { return false }
        presentationGeneration &+= 1
        self.displayID = displayID
        onChanged?()
        switch mode.current {
        case .background, .quickDrawing: mode.handle(.showToolbar)
        case .clickThroughWithToolbar: mode.handle(.toggleClickThrough)
        case .drawing: break
        }
        return true
    }

    public func close() {
        guard displayID != nil else { return }
        presentationGeneration &+= 1
        displayID = nil
        onChanged?()
    }

    public func displaysChanged() {
        guard let displayID, !connectedDisplays().contains(displayID) else { return }
        close()
        onRemovedDisplay?()
    }

    public func setColor(_ value: String) {
        guard let normalized = CustomColor.parse(value), color != normalized else { return }
        color = normalized
        onChanged?()
    }
}
