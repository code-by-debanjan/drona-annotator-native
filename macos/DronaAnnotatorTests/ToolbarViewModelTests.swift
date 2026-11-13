import AppKit
import DronaCore
import Observation
@testable import DronaAnnotator
import XCTest

final class ToolbarViewModelTests: XCTestCase {
    func testMacReservedShortcutPolicy() throws {
        for value in ["Cmd+Q", "Cmd+Space", "Cmd+Tab"] {
            XCTAssertTrue(MacReservedShortcuts.contains(try KeyCombo.parse(value)))
        }
        XCTAssertFalse(MacReservedShortcuts.contains(try KeyCombo.parse("Cmd+Shift+Q")))
        XCTAssertFalse(MacReservedShortcuts.contains(try KeyCombo.parse("Cmd+Z")))
    }

    func testActionsAndEnableStatesAcrossDisplays() async {
        await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let effects = FakeModeEffects()
            let mode = ModeController(effects: effects)
            let model = ToolbarViewModel(store: store, history: history, mode: mode,
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            XCTAssertFalse(model.canUndo)
            XCTAssertFalse(model.canRedo)
            XCTAssertFalse(model.canClear)
            let style = model.style
            let first = Shape.rectangle(id: UUID(), style: style, bounds: Rect2(x: 0, y: 0, width: 10, height: 10))
            let second = Shape.ellipse(id: UUID(), style: style, bounds: Rect2(x: 0, y: 0, width: 10, height: 10))
            history.execute(CommitShapeCommand(store: store, displayID: "A", shape: first))
            history.execute(CommitShapeCommand(store: store, displayID: "B", shape: second))
            XCTAssertTrue(model.canUndo)
            XCTAssertTrue(model.canClear)
            model.undo()
            XCTAssertEqual(store.shapes(for: "A"), [first])
            XCTAssertTrue(store.shapes(for: "B").isEmpty)
            XCTAssertTrue(model.canRedo)
            model.redo()
            XCTAssertEqual(store.shapes(for: "B"), [second])
            model.clear()
            XCTAssertFalse(model.canClear)
            model.undo()
            XCTAssertEqual(store.shapes(for: "A"), [first])
            XCTAssertEqual(store.shapes(for: "B"), [second])
        }
    }

    func testSelectionAndModeActions() async {
        await MainActor.run {
            let effects = FakeModeEffects()
            let mode = ModeController(effects: effects)
            mode.handle(.showToolbar)
            var selection: (DrawingTool, Style)?
            var quit = false
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(), mode: mode,
                                         onSelectionChanged: { selection = ($0, $1) }, onQuit: { quit = true })
            model.selectTool(.ellipse)
            model.selectColor(2)
            XCTAssertEqual(selection?.0, .ellipse)
            XCTAssertEqual(selection?.1.color, Swatches.all[2])
            XCTAssertTrue(model.tooltip("Undo", action: .undo).contains("Cmd+Z"))
            XCTAssertTrue(model.tooltip("Quit", action: nil).contains("no shortcut"))
            model.toggleClickThrough()
            XCTAssertTrue(model.clickThrough)
            XCTAssertTrue(effects.clickThrough)
            model.hide()
            XCTAssertEqual(mode.current, .background)
            model.quit()
            XCTAssertTrue(quit)
        }
    }

    func testShortcutDispatchUsesToolbarActionsAndCurrentMode() async {
        await MainActor.run {
            let effects = FakeModeEffects()
            let mode = ModeController(effects: effects)
            mode.handle(.showToolbar)
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(), mode: mode,
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            model.handleShortcut(.toolPen)
            XCTAssertEqual(model.tool, .pen)
            model.handleShortcut(.selectColor4)
            XCTAssertEqual(model.colorIndex, 3)
            model.handleShortcut(.toggleClickThrough)
            XCTAssertEqual(mode.current, .clickThroughWithToolbar)
            model.handleShortcut(.toggleClickThrough)
            model.handleShortcut(.exitDrawing)
            XCTAssertEqual(mode.current, .background)
            model.handleShortcut(.quickAnnotate)
            XCTAssertEqual(mode.current, .quickDrawing)
        }
    }

    func testToolbarPanelStaysInteractiveAboveOverlays() async {
        await MainActor.run {
            _ = NSApplication.shared
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                         mode: ModeController(effects: FakeModeEffects()),
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            let panel = ToolbarPanel(model: model, screen: NSScreen.screens.first)
            defer { panel.close() }
            XCTAssertFalse(panel.ignoresMouseEvents)
            XCTAssertEqual(panel.level.rawValue, NSWindow.Level.statusBar.rawValue + 2)
            XCTAssertTrue(panel.collectionBehavior.contains(.canJoinAllSpaces))
            XCTAssertTrue(panel.collectionBehavior.contains(.fullScreenAuxiliary))
            XCTAssertFalse(panel.canBecomeKey)
            XCTAssertGreaterThan(panel.frame.width, 0)
            XCTAssertGreaterThan(panel.frame.height, 0)
            XCTAssertLessThan(panel.frame.width, 1000)
        }
    }

    func testEnableStatesAreObservable() async {
        let changed = expectation(description: "undo availability changed")
        await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let model = ToolbarViewModel(store: store, history: history,
                                         mode: ModeController(effects: FakeModeEffects()),
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            withObservationTracking {
                _ = model.canUndo
            } onChange: {
                changed.fulfill()
            }
            let shape = Shape.rectangle(id: UUID(), style: model.style,
                                        bounds: Rect2(x: 0, y: 0, width: 10, height: 10))
            history.execute(CommitShapeCommand(store: store, displayID: "A", shape: shape))
        }
        await fulfillment(of: [changed], timeout: 1)
    }

    // contract: C-TOOL-4,C-TOOL-5
    func testStyleRangesAndTextToolRemapping() async {
        await MainActor.run {
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                         mode: ModeController(effects: FakeModeEffects()),
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            XCTAssertEqual(model.sizeRange, 1...20)
            model.setSize(100)
            XCTAssertEqual(model.weight, 20)
            model.setSize(-1)
            XCTAssertEqual(model.weight, 1)
            model.setSize(4.5)
            XCTAssertEqual(model.weight, 4)
            model.selectTool(.text)
            XCTAssertEqual(model.sizeRange, 14...72)
            XCTAssertEqual(model.sizeValue, 24)
            model.setSize(100)
            XCTAssertEqual(model.fontSize, 72)
            model.setSize(2)
            XCTAssertEqual(model.fontSize, 14)
            model.setOpacity(0.01)
            XCTAssertEqual(model.opacity, 0.1)
            model.setOpacity(2)
            XCTAssertEqual(model.opacity, 1)
            model.selectTool(.pen)
            XCTAssertEqual(model.sizeValue, 4)
            model.selectTool(.text)
            XCTAssertEqual(model.sizeValue, 14)
        }
    }

    func testStyleChangesApplyOnlyToNewShapes() async {
        await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let canvas = AnnotationCanvasView(store: store, history: history, displayID: "A")
            let model = ToolbarViewModel(store: store, history: history,
                                         mode: ModeController(effects: FakeModeEffects()),
                                         onSelectionChanged: { tool, style in
                                             canvas.currentTool = tool
                                             canvas.currentStyle = style
                                         }, onQuit: {})
            canvas.begin(at: NSPoint(x: 10, y: 10))
            canvas.end(at: NSPoint(x: 30, y: 30))
            let first = store.shapes(for: "A")[0]
            model.setSize(12)
            model.setOpacity(0.4)
            canvas.begin(at: NSPoint(x: 10, y: 40))
            canvas.end(at: NSPoint(x: 30, y: 60))
            let shapes = store.shapes(for: "A")
            XCTAssertEqual(shapes[0], first)
            XCTAssertEqual(shapes[0].style.weight, 4)
            XCTAssertEqual(shapes[0].style.opacity, 1)
            XCTAssertEqual(shapes[1].style.weight, 12)
            XCTAssertEqual(shapes[1].style.opacity, 0.4, accuracy: 0.001)
        }
    }
}

@MainActor
private final class FakeModeEffects: ModeEffects {
    var clickThrough = false
    func setOverlaysClickThrough(_ enabled: Bool) { clickThrough = enabled }
    func setToolbarVisible(_ visible: Bool) {}
    func setHotkeyScopeActive(_ scope: HotkeyScope, active: Bool) {}
    func beginFrozenBackgroundCapture() {}
    func releaseFrozenBackground() {}
}
