import AppKit
import DronaCore
import Foundation
import Observation

enum ToolbarLayout {
    case horizontal, vertical
}

enum ToolbarPreference {
    case tool, color, size, opacity, layout, eraser, history
}

@MainActor @Observable
final class ToolbarViewModel {
    private let store: DisplayCanvasStore
    private let history: UndoCoordinator
    private let mode: ModeController
    private let onSelectionChanged: (DrawingTool, Style) -> Void
    private let onQuit: () -> Void
    private let shortcuts: ShortcutMap
    private let isShortcutRegistered: ((AppAction) -> Bool)?
    private let idleTimer: any ToolbarIdleTiming
    private let isMousePressed: () -> Bool
    var onPreferencesChanged: ((ToolbarPreference) -> Void)?
    var onOpenSettings: (() -> Void)?
    var onExportScreenshot: (@MainActor () async throws -> URL)?
    var onCopyScreenshot: (@MainActor () async throws -> Void)?
    var onFrozenChanged: ((Bool) -> Void)?
    var onLiveChanged: ((Bool) -> Void)?
    var onRefreshFrozen: (() -> Void)?
    var onFocusToolbar: (() -> Void)?
    var onOpenColorDialog: ((Int) -> Void)?
    var onOpenBoardColorDialog: (() -> Void)?
    var onOpenAddImage: (() -> Void)?
    var onImageEditingChanged: ((Bool) -> Void)?
    var onCancelImageGesture: (() -> Bool)?
    var whiteboard: WhiteboardController?
    var onEraserEnabledChanged: ((Bool) -> Void)?
    var onEraserModeChanged: ((EraserMode) -> Void)?
    var onCancelPixelErase: (() -> Bool)?
    var shortcutDisplayID: (() -> String?)?
    private(set) var toolbarDisplayID: String?
    private(set) var tool: DrawingTool = .arrow
    private(set) var colorIndex = 0
    private(set) var customColor: String?
    private(set) var weight = 4.0
    private(set) var fontSize = 24.0
    private(set) var opacity = 1.0
    private(set) var layout: ToolbarLayout = .horizontal
    private(set) var isCollapsed = false
    private(set) var isDimmed = false
    private(set) var isExporting = false
    private(set) var exportMessage = ""
    private(set) var frozen = true
    private(set) var liveBackground = false
    private(set) var eraserEnabled = false
    private(set) var eraserMode: EraserMode = .shape
    private(set) var historyMessage = ""
    private(set) var imageEditing = false
    private var keyboardFocused = false
    var panelOnLeft = false

    init(store: DisplayCanvasStore, history: UndoCoordinator, mode: ModeController,
         onSelectionChanged: @escaping (DrawingTool, Style) -> Void, onQuit: @escaping () -> Void,
         shortcuts: ShortcutMap? = nil, isShortcutRegistered: ((AppAction) -> Bool)? = nil,
         idleTimer: (any ToolbarIdleTiming)? = nil, isMousePressed: @escaping () -> Bool = { NSEvent.pressedMouseButtons != 0 }) {
        self.store = store
        self.history = history
        self.mode = mode
        self.onSelectionChanged = onSelectionChanged
        self.onQuit = onQuit
        self.shortcuts = shortcuts ?? ShortcutMap()
        self.isShortcutRegistered = isShortcutRegistered
        self.idleTimer = idleTimer ?? ToolbarIdleTimer()
        self.isMousePressed = isMousePressed
        observeMode()
    }

    var perDisplayUndo: Bool { history.perDisplay }
    var boardVisible: Bool { whiteboard?.isVisible == true }
    var boardColor: String { whiteboard?.color ?? "#FFFFFF" }
    var clearLabel: String { boardVisible ? "Clear whiteboard" : (perDisplayUndo ? "Clear this display" : "Clear all") }
    var canUndo: Bool {
        if let board = whiteboard, board.isVisible, let id = board.displayID { return board.history.canUndo(for: id) }
        guard history.perDisplay else { return history.canUndo }
        return toolbarDisplayID.map { history.canUndo(for: $0) } ?? false
    }
    var canRedo: Bool {
        if let board = whiteboard, board.isVisible, let id = board.displayID { return board.history.canRedo(for: id) }
        guard history.perDisplay else { return history.canRedo }
        return toolbarDisplayID.map { history.canRedo(for: $0) } ?? false
    }
    var canClear: Bool {
        if let board = whiteboard, board.isVisible, let id = board.displayID { return !board.store.shapes(for: id).isEmpty }
        guard history.perDisplay else { return store.hasAnyShapes }
        return toolbarDisplayID.map { !store.shapes(for: $0).isEmpty } ?? false
    }
    var clickThrough: Bool { mode.current == .clickThroughWithToolbar }
    var style: Style { Style.make(color: Swatches.resolve(index: colorIndex, customColor: customColor),
                                  opacity: opacity, weight: weight, fontSize: fontSize) }
    var sizeLabel: String { tool == .text ? "Font size" : "Weight" }
    var sizeRange: ClosedRange<Double> { tool == .text ? 14...72 : 1...20 }
    var sizeValue: Double { tool == .text ? fontSize : weight }

    func selectTool(_ value: DrawingTool) {
        guard value != .eraser || eraserEnabled else { return }
        setImageEditing(false)
        tool = value
        onSelectionChanged(tool, style)
        onPreferencesChanged?(.tool)
    }

    func selectColor(_ index: Int) {
        precondition(Swatches.all.indices.contains(index), "Invalid swatch index")
        setImageEditing(false)
        colorIndex = index
        onSelectionChanged(tool, style)
        onPreferencesChanged?(.color)
    }

    func selectCustomColor(_ value: String) {
        guard let normalized = CustomColor.parse(value) else {
            NSLog("Invalid custom annotation color")
            return
        }
        setImageEditing(false)
        customColor = normalized
        colorIndex = 8
        onSelectionChanged(tool, style)
        onPreferencesChanged?(.color)
    }

    func setSize(_ value: Double) {
        let clamped = Style.make(color: style.color, opacity: opacity,
                                 weight: tool == .text ? weight : value,
                                 fontSize: tool == .text ? value : fontSize)
        weight = clamped.weight
        fontSize = clamped.fontSize
        onSelectionChanged(tool, style)
        onPreferencesChanged?(.size)
    }

    func setOpacity(_ value: Double) {
        opacity = Style.make(color: style.color, opacity: value, weight: weight, fontSize: fontSize).opacity
        onSelectionChanged(tool, style)
        onPreferencesChanged?(.opacity)
    }

    func setToolbarDisplayID(_ id: String?) { toolbarDisplayID = id }

    func setImageEditing(_ enabled: Bool) {
        guard !enabled || boardVisible else {
            showStatus("Open a whiteboard to edit images.")
            return
        }
        guard imageEditing != enabled else { return }
        imageEditing = enabled
        onImageEditingChanged?(enabled)
    }

    func addImage() {
        guard boardVisible else { showStatus("Open a whiteboard to add images."); return }
        guard let onOpenAddImage else { showStatus("Adding images is unavailable."); return }
        onOpenAddImage()
    }

    func setPerDisplayUndo(_ enabled: Bool) {
        guard history.perDisplay != enabled else { return }
        _ = onCancelPixelErase?()
        history.setPerDisplay(enabled)
        onPreferencesChanged?(.history)
        historyMessage = "Undo and redo history was reset on all displays."
        showStatus(historyMessage)
    }

    func undo() { undo(displayID: toolbarDisplayID) }
    func redo() { redo(displayID: toolbarDisplayID) }
    func clear() { clear(displayID: toolbarDisplayID) }

    private func undo(displayID: String?) {
        _ = onCancelPixelErase?()
        _ = onCancelImageGesture?()
        if let board = whiteboard, board.isVisible, let id = board.displayID {
            board.history.undo(displayID: id)
            return
        }
        guard !history.perDisplay || displayID != nil else { showStatus("No display is available for Undo."); return }
        history.undo(displayID: displayID)
    }

    private func redo(displayID: String?) {
        _ = onCancelPixelErase?()
        _ = onCancelImageGesture?()
        if let board = whiteboard, board.isVisible, let id = board.displayID {
            board.history.redo(displayID: id)
            return
        }
        guard !history.perDisplay || displayID != nil else { showStatus("No display is available for Redo."); return }
        history.redo(displayID: displayID)
    }

    private func clear(displayID: String?) {
        _ = onCancelPixelErase?()
        _ = onCancelImageGesture?()
        if let board = whiteboard, board.isVisible, let id = board.displayID {
            guard !board.store.shapes(for: id).isEmpty else { return }
            board.history.execute(ClearDisplayCommand(store: board.store, displayID: id))
            return
        }
        if history.perDisplay {
            guard let displayID else { showStatus("No display is available to clear."); return }
            guard !store.shapes(for: displayID).isEmpty else { return }
            history.execute(ClearDisplayCommand(store: store, displayID: displayID))
        } else {
            guard store.hasAnyShapes else { return }
            history.execute(ClearAllCommand(store: store))
        }
    }

    func setEraserEnabled(_ enabled: Bool) {
        guard eraserEnabled != enabled else { return }
        eraserEnabled = enabled
        if !enabled && tool == .eraser { selectTool(.arrow) }
        onEraserEnabledChanged?(enabled)
        onPreferencesChanged?(.eraser)
    }

    func setEraserMode(_ mode: EraserMode) {
        guard eraserMode != mode else { return }
        _ = onCancelPixelErase?()
        eraserMode = mode
        onEraserModeChanged?(mode)
        onPreferencesChanged?(.eraser)
    }
    func toggleClickThrough() { mode.handle(.toggleClickThrough) }
    func hide() { mode.handle(.hideToolbar) }
    func quit() { onQuit() }

    func setFrozen(_ enabled: Bool) {
        guard frozen != enabled else { return }
        frozen = enabled
        onFrozenChanged?(enabled)
    }

    func setLiveBackground(_ enabled: Bool) {
        guard liveBackground != enabled else { return }
        liveBackground = enabled
        onLiveChanged?(enabled)
    }

    func toggleFrozen() { if !liveBackground { setFrozen(!frozen) } }
    func refreshFrozen() { if frozen && !liveBackground { onRefreshFrozen?() } }
    func showStatus(_ message: String) { exportMessage = message }

    func saveScreenshot() {
        guard !isExporting else { return }
        guard let export = onExportScreenshot else {
            exportMessage = "Screen capture is not available yet."
            return
        }
        isExporting = true
        exportMessage = "Saving screenshot..."
        Task { [weak self] in
            do {
                let url = try await export()
                self?.exportMessage = "Screenshot saved: \(url.path)"
            } catch is CancellationError {
                self?.exportMessage = "Screenshot export cancelled."
            } catch {
                self?.exportMessage = "Could not save screenshot: \(error.localizedDescription)"
            }
            self?.isExporting = false
        }
    }

    func copyScreenshot() {
        guard !isExporting else { return }
        guard let copy = onCopyScreenshot else {
            exportMessage = "Screen capture is not available yet."
            return
        }
        isExporting = true
        exportMessage = "Copying screenshot..."
        Task { [weak self] in
            do {
                try await copy()
                self?.exportMessage = "Screenshot copied to the clipboard."
            } catch is CancellationError {
                self?.exportMessage = "Screenshot copy cancelled."
            } catch {
                self?.exportMessage = "Could not copy screenshot: \(error.localizedDescription)"
            }
            self?.isExporting = false
        }
    }

    func toggleLayout() {
        layout = layout == .horizontal ? .vertical : .horizontal
        onPreferencesChanged?(.layout)
    }

    func setLayout(_ value: ToolbarLayout) {
        guard layout != value else { return }
        layout = value
        onPreferencesChanged?(.layout)
    }

    func openSettings() {
        guard let onOpenSettings else {
            NSLog("Settings window is unavailable")
            return
        }
        onOpenSettings()
    }

    func restore(_ settings: AppSettings) {
        history.setPerDisplay(settings.perDisplayUndo)
        eraserEnabled = settings.shapeSelectionEnabled
        eraserMode = EraserMode(rawValue: settings.eraserMode) ?? .shape
        switch settings.tool {
        case "Arrow": tool = .arrow
        case "Rectangle": tool = .rectangle
        case "Ellipse": tool = .ellipse
        case "Pen": tool = .pen
        case "Text": tool = .text
        case "Select" where eraserEnabled: tool = .eraser
        default:
            NSLog("Unsupported saved tool %@; using Arrow", settings.tool)
            tool = .arrow
        }
        customColor = CustomColor.parse(settings.customColor)
        colorIndex = Swatches.all.indices.contains(settings.colorIndex) || (settings.colorIndex == 8 && customColor != nil)
            ? settings.colorIndex : 0
        let savedStyle = settings.toolStyles[settings.tool]
        let restored = Style.make(color: Swatches.resolve(index: colorIndex, customColor: customColor),
                                  opacity: savedStyle?.opacity ?? settings.opacity,
                                  weight: tool == .text ? settings.weight : (savedStyle?.weight ?? settings.weight),
                                  fontSize: tool == .text ? (savedStyle?.weight ?? settings.fontSize) : settings.fontSize)
        weight = restored.weight
        fontSize = restored.fontSize
        opacity = restored.opacity
        layout = settings.toolbar.layout == "Vertical" ? .vertical : .horizontal
        frozen = settings.frozenBackground
        liveBackground = settings.liveBackground
        onSelectionChanged(tool, style)
    }

    func savePreferences(to settings: inout AppSettings, changed: ToolbarPreference) {
        let toolName: String
        switch tool {
        case .arrow: toolName = "Arrow"
        case .rectangle: toolName = "Rectangle"
        case .ellipse: toolName = "Ellipse"
        case .pen: toolName = "Pen"
        case .text: toolName = "Text"
        case .eraser: toolName = "Select"
        }
        switch changed {
        case .tool:
            settings.tool = toolName
            settings.weight = weight
            settings.fontSize = fontSize
            settings.opacity = opacity
            settings.toolStyles[toolName] = ToolStyleSetting(weight: tool == .text ? fontSize : weight, opacity: opacity)
        case .color:
            settings.colorIndex = colorIndex
            settings.customColor = customColor
        case .size, .opacity:
            settings.weight = weight
            settings.fontSize = fontSize
            settings.opacity = opacity
            settings.toolStyles[toolName] = ToolStyleSetting(weight: tool == .text ? fontSize : weight, opacity: opacity)
        case .layout:
            settings.toolbar.layout = layout == .vertical ? "Vertical" : "Horizontal"
        case .eraser:
            settings.shapeSelectionEnabled = eraserEnabled
            settings.eraserMode = eraserMode.rawValue
        case .history:
            settings.perDisplayUndo = history.perDisplay
        }
    }

    func pointerActivity() {
        guard clickThrough else { return }
        isCollapsed = false
        isDimmed = false
        restartIdleTimer()
    }

    func pointerExited() {
        guard clickThrough else { return }
        guard !keyboardFocused else { return }
        isDimmed = true
        restartIdleTimer()
    }

    private func restartIdleTimer() {
        guard !keyboardFocused else { idleTimer.stop(); return }
        idleTimer.restart { [weak self] in
            guard let self, clickThrough else { return }
            if isMousePressed() {
                restartIdleTimer()
            } else {
                isCollapsed = true
            }
        }
    }

    func setKeyboardFocused(_ focused: Bool) {
        keyboardFocused = focused
        if focused {
            idleTimer.stop()
            isCollapsed = false
            isDimmed = false
        } else if clickThrough {
            isDimmed = true
            restartIdleTimer()
        }
    }

    private func observeMode() {
        let current = withObservationTracking {
            mode.current
        } onChange: { [weak self] in
            Task { @MainActor [weak self] in self?.observeMode() }
        }
        if current == .clickThroughWithToolbar {
            isDimmed = !keyboardFocused
            restartIdleTimer()
        } else {
            idleTimer.stop()
            isDimmed = false
            isCollapsed = false
        }
    }

    func handleShortcut(_ action: AppAction) {
        switch action {
        case .toolArrow: selectTool(.arrow)
        case .toolRectangle: selectTool(.rectangle)
        case .toolEllipse: selectTool(.ellipse)
        case .toolPen: selectTool(.pen)
        case .toolText: selectTool(.text)
        case .toolSelect: selectTool(.eraser)
        case .selectColor1: selectColor(0)
        case .selectColor2: selectColor(1)
        case .selectColor3: selectColor(2)
        case .selectColor4: selectColor(3)
        case .undo: undo(displayID: shortcutDisplayID?() ?? toolbarDisplayID)
        case .redo: redo(displayID: shortcutDisplayID?() ?? toolbarDisplayID)
        case .clearAll: clear(displayID: shortcutDisplayID?() ?? toolbarDisplayID)
        case .toggleLayout: toggleLayout()
        case .toggleFrozenBackground: toggleFrozen()
        case .refreshBackground: refreshFrozen()
        case .exitDrawing:
            if onCancelPixelErase?() != true { mode.handle(.escape) }
        case .toggleClickThrough: toggleClickThrough()
        case .quickAnnotate: mode.handle(.quickAnnotate)
        case .focusToolbar: onFocusToolbar?()
        default: NSLog("Unsupported shortcut action: %@", action.rawValue)
        }
    }

    func tooltip(_ label: String, action: AppAction?) -> String {
        guard let action, let combo = shortcuts.get(action) else {
            return "\(label) (no shortcut)"
        }
        guard let isShortcutRegistered else { return "\(label) (\(combo.description); shortcut registration pending)" }
        return isShortcutRegistered(action) ? "\(label) (\(combo.description))" :
            "\(label) (\(combo.description); shortcut inactive or unavailable)"
    }
}
