import AppKit
import DronaCore
import Observation
@testable import DronaAnnotator
import XCTest

final class ToolbarViewModelTests: XCTestCase {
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
