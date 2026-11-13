import DronaCore
import Observation

@MainActor @Observable
final class ToolbarViewModel {
    private let store: DisplayCanvasStore
    private let history: UndoCoordinator
    private let mode: ModeController
    private let onSelectionChanged: (DrawingTool, Style) -> Void
    private let onQuit: () -> Void
    private(set) var tool: DrawingTool = .arrow
    private(set) var colorIndex = 0
    private(set) var weight = 4.0
    private(set) var fontSize = 24.0
    private(set) var opacity = 1.0

    init(store: DisplayCanvasStore, history: UndoCoordinator, mode: ModeController,
         onSelectionChanged: @escaping (DrawingTool, Style) -> Void, onQuit: @escaping () -> Void) {
        self.store = store
        self.history = history
        self.mode = mode
        self.onSelectionChanged = onSelectionChanged
        self.onQuit = onQuit
    }

    var canUndo: Bool { history.canUndo }
    var canRedo: Bool { history.canRedo }
    var canClear: Bool { store.hasAnyShapes }
    var clickThrough: Bool { mode.current == .clickThroughWithToolbar }
    var style: Style { Style.make(color: Swatches.all[colorIndex], opacity: opacity, weight: weight, fontSize: fontSize) }
    var sizeLabel: String { tool == .text ? "Font size" : "Weight" }
    var sizeRange: ClosedRange<Double> { tool == .text ? 14...72 : 1...20 }
    var sizeValue: Double { tool == .text ? fontSize : weight }

    func selectTool(_ value: DrawingTool) {
        tool = value
        onSelectionChanged(tool, style)
    }

    func selectColor(_ index: Int) {
        precondition(Swatches.all.indices.contains(index), "Invalid swatch index")
        colorIndex = index
        onSelectionChanged(tool, style)
    }

    func setSize(_ value: Double) {
        let clamped = Style.make(color: Swatches.all[colorIndex], opacity: opacity,
                                 weight: tool == .text ? weight : value,
                                 fontSize: tool == .text ? value : fontSize)
        weight = clamped.weight
        fontSize = clamped.fontSize
        onSelectionChanged(tool, style)
    }

    func setOpacity(_ value: Double) {
        opacity = Style.make(color: Swatches.all[colorIndex], opacity: value, weight: weight, fontSize: fontSize).opacity
        onSelectionChanged(tool, style)
    }

    func undo() { history.undo() }
    func redo() { history.redo() }
    func clear() {
        guard store.hasAnyShapes else { return }
        history.execute(ClearAllCommand(store: store))
    }
    func toggleClickThrough() { mode.handle(.toggleClickThrough) }
    func hide() { mode.handle(.hideToolbar) }
    func quit() { onQuit() }

    func tooltip(_ label: String, action: AppAction?) -> String {
        guard let action, let combo = DefaultShortcuts.macOS[action] else {
            return "\(label) (no shortcut)"
        }
        return "\(label) (\(combo.description); shortcut registration pending)"
    }
}
