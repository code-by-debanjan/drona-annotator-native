import AppKit
import DronaCore
import ServiceManagement
import Observation
@testable import DronaAnnotator
import XCTest

final class ToolbarViewModelTests: XCTestCase {
    @MainActor
    func testBoardImageLoadingToCanvasEditingAndUndo() async throws {
        let mode = ModeController(effects: FakeModeEffects())
        let board = WhiteboardController(mode: mode, connectedDisplays: { ["A"] })
        let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(), mode: mode,
                                     onSelectionChanged: { _, _ in }, onQuit: {})
        model.whiteboard = board
        let boardCanvas = AnnotationCanvasView(store: board.store, history: board.history, displayID: "A")
        let screenCanvas = AnnotationCanvasView(store: DisplayCanvasStore(), history: UndoCoordinator(), displayID: "A")
        let panel = OverlayPanel(frame: NSRect(x: 0, y: 0, width: 1000, height: 800),
                                 canvas: screenCanvas, boardCanvas: boardCanvas)
        defer { panel.close() }
        board.onChanged = { panel.setWhiteboard(color: board.isVisible ? board.color : nil) }
        model.onImageEditingChanged = { panel.setImageEditing($0) }
        model.onCancelImageGesture = { panel.cancelImageGesture() }
        let display = DisplayInfo(id: "A", name: "Board", bounds: Rect2(x: 0, y: 0, width: 1000, height: 800),
                                  scale: 1, isPrimary: true)
        let service = BoardImageService(board: board, display: { _ in display }, onAdded: { _, id in
            model.setImageEditing(true)
            panel.selectBoardImage(id)
        }, report: { XCTFail($0) })
        XCTAssertTrue(board.open(displayID: "A"))
        panel.setDrawingEnabled(true)
        let fixture = try XCTUnwrap(Bundle(for: Self.self).url(forResource: "arrow-1x", withExtension: "png"))
        await service.add([fixture])
        guard case .image(let initial) = board.store.shapes(for: "A").first else {
            XCTFail("Expected image")
            return
        }
        XCTAssertTrue(model.imageEditing)
        let center = NSPoint(x: initial.bounds.x + initial.bounds.width / 2,
                             y: initial.bounds.y + initial.bounds.height / 2)
        boardCanvas.begin(at: center)
        boardCanvas.end(at: NSPoint(x: center.x + 20, y: center.y + 15))
        guard case .image(let moved) = board.store.shapes(for: "A").first else {
            XCTFail("Expected image")
            return
        }
        XCTAssertEqual(moved.bounds.x, initial.bounds.x + 20)
        XCTAssertEqual(moved.bounds.y, initial.bounds.y + 15)
        model.undo()
        XCTAssertEqual(board.store.shapes(for: "A"), [.image(initial)])
        model.undo()
        XCTAssertTrue(board.store.shapes(for: "A").isEmpty)
    }

    @MainActor
    func testBoardImageServicePlacementLimitsUndoAndSelection() async throws {
        let mode = ModeController(effects: FakeModeEffects())
        let board = WhiteboardController(mode: mode, connectedDisplays: { ["A"] })
        let display = DisplayInfo(id: "A", name: "Board", bounds: Rect2(x: 0, y: 0, width: 1000, height: 800),
                                  scale: 2, isPrimary: true)
        let bitmapContext = try XCTUnwrap(CGContext(data: nil, width: 1, height: 1, bitsPerComponent: 8,
                                                     bytesPerRow: 0, space: CGColorSpaceCreateDeviceRGB(),
                                                     bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        let bitmap = try XCTUnwrap(bitmapContext.makeImage())
        var selected: [UUID] = []
        var messages: [String] = []
        let service = BoardImageService(board: board, display: { $0 == "A" ? display : nil },
                                        onAdded: { _, id in selected.append(id) },
                                        report: { messages.append($0) },
                                        load: { url in
            let asset = ImageAsset(fileName: url.lastPathComponent, kind: .raster, data: Data([1]), width: 100, height: 50)
            return BoardImageService.Loaded(asset: asset, content: .raster(bitmap))
        })
        let files = [URL(fileURLWithPath: "/one.png"), URL(fileURLWithPath: "/two.png")]
        await service.add(files)
        XCTAssertTrue(board.store.shapes(for: "A").isEmpty)
        XCTAssertTrue(messages.last?.contains("no whiteboard") == true)
        XCTAssertTrue(board.open(displayID: "A"))
        await service.add(files)
        let shapes = board.store.shapes(for: "A")
        guard case .image(let first) = shapes.first, case .image(let second) = shapes.last else {
            XCTFail("Expected added images")
            return
        }
        XCTAssertEqual(first.bounds, Rect2(x: 450, y: 375, width: 100, height: 50))
        XCTAssertEqual(second.bounds, Rect2(x: 474, y: 399, width: 100, height: 50))
        XCTAssertEqual(selected, [first.id, second.id])
        board.history.undo(displayID: "A")
        XCTAssertEqual(board.store.shapes(for: "A"), [.image(first)])
        board.history.redo(displayID: "A")
        for _ in 0..<18 {
            board.store.add(.image(BoardImage(asset: first.asset, bounds: first.bounds)), to: "A")
        }
        await service.add([files[0]])
        XCTAssertEqual(board.store.shapes(for: "A").count, 20)
        XCTAssertTrue(messages.last?.contains("20 images") == true)
    }

    @MainActor
    func testBoardImageLoadIsDiscardedWhenBoardCloses() async throws {
        let mode = ModeController(effects: FakeModeEffects())
        let board = WhiteboardController(mode: mode, connectedDisplays: { ["A"] })
        let display = DisplayInfo(id: "A", name: "Board", bounds: Rect2(x: 0, y: 0, width: 100, height: 100),
                                  scale: 1, isPrimary: true)
        let context = try XCTUnwrap(CGContext(data: nil, width: 1, height: 1, bitsPerComponent: 8,
                                               bytesPerRow: 0, space: CGColorSpaceCreateDeviceRGB(),
                                               bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        let bitmap = try XCTUnwrap(context.makeImage())
        var message = ""
        let service = BoardImageService(board: board, display: { _ in display },
                                        onAdded: { _, _ in XCTFail("Added to a closed board") },
                                        report: { message = $0 }, load: { _ in
            board.close()
            return BoardImageService.Loaded(asset: ImageAsset(fileName: "test.png", kind: .raster,
                                                              data: Data([1]), width: 1, height: 1),
                                            content: .raster(bitmap))
        })
        XCTAssertTrue(board.open(displayID: "A"))
        await service.add([URL(fileURLWithPath: "/test.png")])
        XCTAssertTrue(board.store.shapes(for: "A").isEmpty)
        XCTAssertTrue(message.contains("no longer visible"))
    }

    @MainActor
    func testBoardImageLoadIsDiscardedAfterBoardReopensOrReturnsFromClickThrough() async throws {
        let display = DisplayInfo(id: "A", name: "Board", bounds: Rect2(x: 0, y: 0, width: 100, height: 100),
                                  scale: 1, isPrimary: true)
        let context = try XCTUnwrap(CGContext(data: nil, width: 1, height: 1, bitsPerComponent: 8,
                                               bytesPerRow: 0, space: CGColorSpaceCreateDeviceRGB(),
                                               bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
        let bitmap = try XCTUnwrap(context.makeImage())
        for hideInClickThrough in [false, true] {
            let mode = ModeController(effects: FakeModeEffects())
            let board = WhiteboardController(mode: mode, connectedDisplays: { ["A"] })
            var message = ""
            let service = BoardImageService(board: board, display: { _ in display },
                                            onAdded: { _, _ in XCTFail("Added after hiding") },
                                            report: { message = $0 }, load: { _ in
                if hideInClickThrough {
                    mode.handle(.toggleClickThrough)
                    mode.handle(.toggleClickThrough)
                } else {
                    board.close()
                    XCTAssertTrue(board.open(displayID: "A"))
                }
                return BoardImageService.Loaded(asset: ImageAsset(fileName: "test.png", kind: .raster,
                                                                  data: Data([1]), width: 1, height: 1),
                                                content: .raster(bitmap))
            })
            XCTAssertTrue(board.open(displayID: "A"))
            await service.add([URL(fileURLWithPath: "/test.png")])
            XCTAssertTrue(board.store.shapes(for: "A").isEmpty)
            XCTAssertTrue(message.contains("no longer visible"))
        }
    }

    @MainActor
    func testImageEditingTurnsOffForDrawingSelections() {
        let mode = ModeController(effects: FakeModeEffects())
        let board = WhiteboardController(mode: mode, connectedDisplays: { ["A"] })
        let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(), mode: mode,
                                     onSelectionChanged: { _, _ in }, onQuit: {})
        model.whiteboard = board
        model.setImageEditing(true)
        XCTAssertFalse(model.imageEditing)
        XCTAssertTrue(board.open(displayID: "A"))
        model.setImageEditing(true)
        model.selectTool(.arrow)
        XCTAssertFalse(model.imageEditing)
        model.setImageEditing(true)
        model.selectColor(0)
        XCTAssertFalse(model.imageEditing)
    }

    func testLivePreferencePreservesFreezeAndDisablesFreezeShortcuts() async {
        await MainActor.run {
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                         mode: ModeController(effects: FakeModeEffects()),
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            var settings = AppSettings()
            XCTAssertFalse(settings.liveBackground)
            settings.liveBackground = true
            settings.frozenBackground = true
            model.restore(settings)
            var refreshes = 0
            model.onRefreshFrozen = { refreshes += 1 }
            model.handleShortcut(.toggleFrozenBackground)
            model.handleShortcut(.refreshBackground)
            XCTAssertTrue(model.frozen)
            XCTAssertEqual(refreshes, 0)
            model.setFrozen(false)
            XCTAssertFalse(model.frozen)
            var changed: Bool?
            model.onLiveChanged = { changed = $0 }
            model.setLiveBackground(false)
            XCTAssertEqual(changed, false)
            XCTAssertFalse(model.frozen)
            model.handleShortcut(.toggleFrozenBackground)
            model.handleShortcut(.refreshBackground)
            XCTAssertTrue(model.frozen)
            XCTAssertEqual(refreshes, 1)
        }
    }

    func testWhiteboardHistoryOverridesScreenAndPointerRouting() async {
        await MainActor.run {
            for perDisplay in [false, true] {
                let store = DisplayCanvasStore()
                let history = UndoCoordinator()
                history.setPerDisplay(perDisplay)
                let mode = ModeController(effects: FakeModeEffects())
                let board = WhiteboardController(mode: mode, connectedDisplays: { ["A", "B"] })
                let model = ToolbarViewModel(store: store, history: history, mode: mode,
                                             onSelectionChanged: { _, _ in }, onQuit: {})
                model.whiteboard = board
                model.setToolbarDisplayID("A")
                model.shortcutDisplayID = { "A" }
                let screenShape = Shape.rectangle(id: UUID(), style: model.style,
                                                  bounds: Rect2(x: 0, y: 0, width: 10, height: 10))
                let boardShape = Shape.rectangle(id: UUID(), style: model.style,
                                                 bounds: Rect2(x: 0, y: 0, width: 10, height: 10))
                history.execute(CommitShapeCommand(store: store, displayID: "A", shape: screenShape))
                board.open(displayID: "B")
                board.history.execute(CommitShapeCommand(store: board.store, displayID: "B", shape: boardShape))
                XCTAssertEqual(model.clearLabel, "Clear whiteboard")
                XCTAssertTrue(model.canUndo)
                XCTAssertTrue(model.canClear)
                model.handleShortcut(.undo)
                XCTAssertTrue(board.store.shapes(for: "B").isEmpty)
                XCTAssertEqual(store.shapes(for: "A"), [screenShape])
                XCTAssertTrue(model.canRedo)
                model.redo()
                XCTAssertEqual(board.store.shapes(for: "B"), [boardShape])
                model.clear()
                XCTAssertTrue(board.store.shapes(for: "B").isEmpty)
                model.undo()
                XCTAssertEqual(board.store.shapes(for: "B"), [boardShape])
                mode.handle(.toggleClickThrough)
                XCTAssertFalse(model.boardVisible)
                model.undo()
                XCTAssertTrue(store.shapes(for: "A").isEmpty)
                XCTAssertEqual(board.store.shapes(for: "B"), [boardShape])
            }
        }
    }

    func testWhiteboardSettingsDisplayChoicesAndDisconnectedSelection() async throws {
        try await MainActor.run {
            let url = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
            let settings = try SettingsStore(url: url, report: { XCTFail($0) })
            let mode = ModeController(effects: FakeModeEffects())
            var displays = [
                DisplayInfo(id: "A", name: "Primary display", bounds: Rect2(x: 0, y: 0, width: 10, height: 10),
                            scale: 1, isPrimary: true),
                DisplayInfo(id: "B", name: "External", bounds: Rect2(x: 10, y: 0, width: 10, height: 10),
                            scale: 1, isPrimary: false)
            ]
            let board = WhiteboardController(mode: mode, connectedDisplays: { Set(displays.map(\.id)) })
            let toolbar = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(), mode: mode,
                                           onSelectionChanged: { _, _ in }, onQuit: {})
            toolbar.setToolbarDisplayID("B")
            let model = SettingsViewModel(toolbar: toolbar, map: ShortcutMap(), settings: settings, hotkeys: nil)
            model.whiteboard = board
            model.availableDisplays = { displays }
            model.refreshBoardDisplays(preferCurrentBoard: true)
            XCTAssertEqual(model.selectedBoardDisplayID, "B")
            XCTAssertEqual(model.boardDisplayLabel(displays[0]), "Primary display (Primary)")
            XCTAssertEqual(model.boardDisplayLabel(displays[1]), "External (Toolbar is here)")
            var opened: String?
            model.onBoardOpened = { opened = $0 }
            model.openBoard()
            XCTAssertEqual(opened, "B")
            XCTAssertTrue(board.isVisible)
            model.selectedBoardDisplayID = "A"
            displays.removeFirst()
            model.openBoard()
            XCTAssertEqual(board.displayID, "B")
            XCTAssertEqual(model.selectedBoardDisplayID, "B")
            XCTAssertFalse(model.boardMessage.isEmpty)
        }
    }

    func testPerDisplayHistoryRoutesButtonsAndShortcuts() async {
        await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let model = ToolbarViewModel(store: store, history: history,
                                         mode: ModeController(effects: FakeModeEffects()),
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            model.setToolbarDisplayID("A")
            model.setPerDisplayUndo(true)
            let style = model.style
            let a = Shape.rectangle(id: UUID(), style: style, bounds: Rect2(x: 0, y: 0, width: 10, height: 10))
            let b = Shape.rectangle(id: UUID(), style: style, bounds: Rect2(x: 0, y: 0, width: 10, height: 10))
            history.execute(CommitShapeCommand(store: store, displayID: "A", shape: a))
            history.execute(CommitShapeCommand(store: store, displayID: "B", shape: b))
            model.shortcutDisplayID = { "B" }
            model.handleShortcut(.undo)
            XCTAssertEqual(store.shapes(for: "A"), [a])
            XCTAssertTrue(store.shapes(for: "B").isEmpty)
            XCTAssertTrue(model.canUndo)
            XCTAssertFalse(model.canRedo)
            model.undo()
            XCTAssertTrue(store.shapes(for: "A").isEmpty)
            model.redo()
            XCTAssertEqual(store.shapes(for: "A"), [a])
            model.handleShortcut(.redo)
            XCTAssertEqual(store.shapes(for: "B"), [b])
            model.clear()
            XCTAssertTrue(store.shapes(for: "A").isEmpty)
            XCTAssertEqual(store.shapes(for: "B"), [b])
            model.undo()
            XCTAssertEqual(store.shapes(for: "A"), [a])
            model.shortcutDisplayID = { nil }
            model.handleShortcut(.clearAll)
            XCTAssertTrue(store.shapes(for: "A").isEmpty)
            XCTAssertEqual(store.shapes(for: "B"), [b])
            model.setPerDisplayUndo(false)
            XCTAssertFalse(history.canUndo)
            XCTAssertFalse(history.canRedo)
            XCTAssertFalse(model.historyMessage.isEmpty)
            var settings = AppSettings()
            model.setPerDisplayUndo(true)
            model.savePreferences(to: &settings, changed: .history)
            XCTAssertTrue(settings.perDisplayUndo)
        }
    }

    func testEraserEnableModeAndPersistence() async {
        await MainActor.run {
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                         mode: ModeController(effects: FakeModeEffects()),
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            model.handleShortcut(.toolSelect)
            XCTAssertEqual(model.tool, .arrow)
            model.setEraserEnabled(true)
            model.handleShortcut(.toolSelect)
            XCTAssertEqual(model.tool, .eraser)
            model.setEraserMode(.pixel)
            var settings = AppSettings()
            model.savePreferences(to: &settings, changed: .eraser)
            model.savePreferences(to: &settings, changed: .tool)
            let restored = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                            mode: ModeController(effects: FakeModeEffects()),
                                            onSelectionChanged: { _, _ in }, onQuit: {})
            restored.restore(settings)
            XCTAssertEqual(restored.tool, .eraser)
            XCTAssertEqual(restored.eraserMode, .pixel)
            restored.setEraserEnabled(false)
            XCTAssertEqual(restored.tool, .arrow)
        }
    }

    func testEraserMenuHasExactlyOneCheckedMode() async {
        await MainActor.run {
            let button = EraserButton.Button()
            for mode in [EraserMode.shape, .pixel] {
                button.mode = mode
                let menu = button.makeModeMenu()
                XCTAssertEqual(menu.items.map(\.title), ["Erase by Shape", "Erase by Pixel"])
                XCTAssertEqual(menu.items.filter { $0.state == .on }.count, 1)
                XCTAssertEqual(menu.items[mode == .shape ? 0 : 1].state, .on)
            }
        }
    }

    @MainActor
    func testToolbarResizesWhenEraserIsEnabled() async throws {
        let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                     mode: ModeController(effects: FakeModeEffects()),
                                     onSelectionChanged: { _, _ in }, onQuit: {})
        let panel = ToolbarPanel(model: model, screen: nil)
        defer { panel.close() }
        let originalWidth = panel.frame.width
        model.setEraserEnabled(true)
        for _ in 0..<100 where panel.frame.width <= originalWidth {
            try await Task.sleep(nanoseconds: 10_000_000)
        }
        XCTAssertGreaterThan(panel.frame.width, originalWidth)
    }

    func testSwatchMouseClicksSelectOnceAndOpenOnlyOnDoubleClick() async throws {
        try await MainActor.run {
            let window = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 80, height: 80),
                                  styleMask: [.borderless], backing: .buffered, defer: false)
            window.isReleasedWhenClosed = false
            defer { window.close() }
            let button = ColorSwatchButton.SwatchButton(frame: NSRect(x: 0, y: 0, width: 32, height: 32))
            window.contentView?.addSubview(button)
            var selected = 0
            var opened = 0
            button.select = { selected += 1 }
            button.open = { opened += 1 }
            for clicks in 1...3 {
                let event = try XCTUnwrap(NSEvent.mouseEvent(with: .leftMouseUp, location: NSPoint(x: 10, y: 10),
                                                             modifierFlags: [], timestamp: 0,
                                                             windowNumber: window.windowNumber, context: nil,
                                                             eventNumber: clicks, clickCount: clicks, pressure: 0))
                button.mouseUp(with: event)
            }
            XCTAssertEqual(selected, 1)
            XCTAssertEqual(opened, 1)
        }
    }

    func testCustomColorPersistsAndDoesNotMutateExistingStyle() async {
        await MainActor.run {
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                         mode: ModeController(effects: FakeModeEffects()),
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            model.selectCustomColor("#f60")
            let original = model.style
            model.setOpacity(0.5)
            model.setSize(10)
            XCTAssertEqual(model.style.color.hex, "#FF6600")
            XCTAssertEqual(original.opacity, 1)
            var settings = AppSettings()
            model.savePreferences(to: &settings, changed: .color)
            XCTAssertEqual(settings.colorIndex, 8)
            XCTAssertEqual(settings.customColor, "#FF6600")
            model.selectColor(1)
            model.savePreferences(to: &settings, changed: .color)
            XCTAssertEqual(settings.customColor, "#FF6600")
            settings.colorIndex = 8
            model.restore(settings)
            XCTAssertEqual(model.style.color.hex, "#FF6600")
            settings.customColor = "invalid"
            model.restore(settings)
            XCTAssertEqual(model.colorIndex, 0)
        }
    }

    func testLoginItemStatusMapping() async {
        await MainActor.run {
            XCTAssertEqual(LoginItemService.map(.enabled), .enabled)
            XCTAssertEqual(LoginItemService.map(.notRegistered), .disabled)
            XCTAssertEqual(LoginItemService.map(.requiresApproval), .disabledByUser)
            XCTAssertEqual(LoginItemService.map(.notFound), .unavailable)
        }
    }

    func testToolbarRecoveryKeepsVisibleFrameAndMovesLostFrameToPrimary() async throws {
        try await MainActor.run {
            let primary = NSRect(x: 0, y: 0, width: 1000, height: 800)
            let secondary = NSRect(x: -1000, y: 0, width: 1000, height: 800)
            let frame = NSRect(x: -900, y: 400, width: 300, height: 100)
            XCTAssertEqual(ToolbarPanel.visibleFrame(for: frame, visibleScreens: [primary, secondary]), frame)
            let recovered = try XCTUnwrap(ToolbarPanel.visibleFrame(for: frame, visibleScreens: [primary]))
            XCTAssertTrue(primary.contains(recovered))
            let automaticallyMoved = NSRect(x: -900, y: 400, width: 300, height: 100)
            let forced = try XCTUnwrap(ToolbarPanel.visibleFrame(for: automaticallyMoved,
                                                                 visibleScreens: [primary, secondary], forcePrimary: true))
            XCTAssertTrue(primary.contains(forced))
            let partial = NSRect(x: 900, y: 400, width: 300, height: 100)
            XCTAssertTrue(primary.contains(try XCTUnwrap(ToolbarPanel.visibleFrame(for: partial, visibleScreens: [primary]))))
            XCTAssertNil(ToolbarPanel.visibleFrame(for: frame, visibleScreens: []))
        }
    }

    // contract: C-FRZ-4
    func testFrozenBackgroundControlsAndRestoration() async {
        await MainActor.run {
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                         mode: ModeController(effects: FakeModeEffects()),
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            var settings = AppSettings()
            settings.frozenBackground = false
            model.restore(settings)
            var changes: [Bool] = []
            var refreshes = 0
            model.onFrozenChanged = { changes.append($0) }
            model.onRefreshFrozen = { refreshes += 1 }
            model.refreshFrozen()
            XCTAssertEqual(refreshes, 0)
            model.handleShortcut(.toggleFrozenBackground)
            XCTAssertTrue(model.frozen)
            model.handleShortcut(.refreshBackground)
            XCTAssertEqual(refreshes, 1)
            model.setFrozen(false)
            XCTAssertEqual(changes, [true, false])
        }
    }

    @MainActor
    func testScreenshotFeedbackShowsSuccessAndFailure() async throws {
        let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                     mode: ModeController(effects: FakeModeEffects()),
                                     onSelectionChanged: { _, _ in }, onQuit: {})
        model.onExportScreenshot = { URL(fileURLWithPath: "/tmp/example.png") }
        model.saveScreenshot()
        for _ in 0..<100 where model.isExporting { try await Task.sleep(nanoseconds: 10_000_000) }
        XCTAssertFalse(model.isExporting)
        XCTAssertEqual(model.exportMessage, "Screenshot saved: /tmp/example.png")
        model.onExportScreenshot = { throw CocoaError(.fileWriteNoPermission) }
        model.saveScreenshot()
        for _ in 0..<100 where model.isExporting { try await Task.sleep(nanoseconds: 10_000_000) }
        XCTAssertFalse(model.isExporting)
        XCTAssertTrue(model.exportMessage.hasPrefix("Could not save screenshot:"))
        model.onCopyScreenshot = {}
        model.copyScreenshot()
        for _ in 0..<100 where model.isExporting { try await Task.sleep(nanoseconds: 10_000_000) }
        XCTAssertEqual(model.exportMessage, "Screenshot copied to the clipboard.")
        model.onCopyScreenshot = { throw ExportError.clipboardUnavailable }
        model.copyScreenshot()
        for _ in 0..<100 where model.isExporting { try await Task.sleep(nanoseconds: 10_000_000) }
        XCTAssertTrue(model.exportMessage.hasPrefix("Could not copy screenshot:"))
    }

    func testStatusItemClickRouting() async {
        await MainActor.run {
            XCTAssertFalse(StatusItemController.opensMenu(type: .leftMouseUp, modifiers: []))
            XCTAssertTrue(StatusItemController.opensMenu(type: .rightMouseUp, modifiers: []))
            XCTAssertTrue(StatusItemController.opensMenu(type: .leftMouseUp, modifiers: .control))
            XCTAssertFalse(StatusItemController.opensMenu(type: nil, modifiers: []))
        }
    }

    @MainActor
    func testSecondInstanceWaitsForPrimaryAndShowsToolbarOnce() async throws {
        let identifier = "com.drona.annotator.test.\(UUID().uuidString)"
        let first = SingleInstance.Process(pid: 40001, launchDate: Date(timeIntervalSince1970: 1))
        let second = SingleInstance.Process(pid: 40002, launchDate: Date(timeIntervalSince1970: 2))
        XCTAssertEqual(SingleInstance.primary(current: first, others: [second]), first)
        XCTAssertEqual(SingleInstance.primary(current: second, others: [first]), first)
        let reply = expectation(description: "secondary received confirmation")
        var shows = 0
        let primary = SingleInstance(bundleIdentifier: identifier, current: first,
                                     showToolbar: { shows += 1 }, secondaryFinished: { _ in XCTFail("Primary exited") })
        let secondary = SingleInstance(bundleIdentifier: identifier, current: second,
                                       showToolbar: { XCTFail("Secondary showed toolbar") },
                                       secondaryFinished: { success in
                                           XCTAssertTrue(success)
                                           reply.fulfill()
                                       })
        defer { primary.stop(); secondary.stop() }
        XCTAssertTrue(primary.start(others: [second]))
        XCTAssertFalse(secondary.start(others: [first]))
        try await Task.sleep(nanoseconds: 600_000_000)
        XCTAssertEqual(shows, 0)
        primary.markReady()
        await fulfillment(of: [reply], timeout: 3)
        XCTAssertEqual(shows, 1)
    }

    func testQuickDrawingKeepsLastToolAndStyle() async {
        await MainActor.run {
            let effects = FakeModeEffects()
            let mode = ModeController(effects: effects)
            var selectedTool = DrawingTool.arrow
            var selectedStyle = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(), mode: mode,
                                         onSelectionChanged: { tool, style in selectedTool = tool; selectedStyle = style },
                                         onQuit: {})
            model.selectTool(.pen)
            model.selectColor(2)
            model.setSize(9)
            model.setOpacity(0.5)
            let expected = model.style
            mode.handle(.quickAnnotate)
            XCTAssertEqual(mode.current, .quickDrawing)
            XCTAssertEqual(selectedTool, .pen)
            XCTAssertEqual(selectedStyle, expected)
            mode.handle(.showToolbar)
            model.hide()
            XCTAssertEqual(mode.current, .quickDrawing)
            XCTAssertEqual(selectedTool, .pen)
            XCTAssertEqual(selectedStyle, expected)
            XCTAssertFalse(AppDelegate().applicationShouldTerminateAfterLastWindowClosed(NSApplication.shared))
        }
    }

    func testMacReservedShortcutPolicy() throws {
        for value in ["Cmd+Q", "Cmd+Space", "Cmd+Tab"] {
            XCTAssertTrue(MacReservedShortcuts.contains(try KeyCombo.parse(value)))
        }
        XCTAssertFalse(MacReservedShortcuts.contains(try KeyCombo.parse("Cmd+Shift+Q")))
        XCTAssertFalse(MacReservedShortcuts.contains(try KeyCombo.parse("Cmd+Z")))
    }

    func testSettingsRestoreAndToolbarPlacement() async {
        await MainActor.run {
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                         mode: ModeController(effects: FakeModeEffects()),
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            var settings = AppSettings()
            settings.tool = "Text"
            settings.colorIndex = 3
            settings.weight = 8
            settings.fontSize = 42
            settings.opacity = 0.5
            settings.toolbar.layout = "Vertical"
            settings.toolStyles["Text"] = ToolStyleSetting(weight: 36, opacity: 0.3)
            model.restore(settings)
            XCTAssertEqual(model.tool, .text)
            XCTAssertEqual(model.colorIndex, 3)
            XCTAssertEqual(model.fontSize, 36)
            XCTAssertEqual(model.opacity, 0.3)
            XCTAssertEqual(model.layout, .vertical)
            model.selectTool(.pen)
            model.setSize(11)
            model.savePreferences(to: &settings, changed: .tool)
            model.savePreferences(to: &settings, changed: .size)
            XCTAssertEqual(settings.tool, "Pen")
            XCTAssertEqual(settings.weight, 11)
            XCTAssertEqual(settings.fontSize, 36)
            XCTAssertEqual(settings.toolbar.layout, "Vertical")
            settings.toolbar.x = 9000
            settings.toolbar.y = -10
            let visible = NSRect(x: -1200, y: 30, width: 1200, height: 800)
            let frame = ToolbarPanel.restoredFrame(size: NSSize(width: 500, height: 100),
                                                  visible: visible, placement: settings.toolbar)
            XCTAssertEqual(frame.maxX, visible.maxX)
            XCTAssertEqual(frame.maxY, visible.maxY)
            let primary = DisplayInfo(id: "primary", name: "Primary",
                                      bounds: Rect2(x: 0, y: 0, width: 1200, height: 800), scale: 1, isPrimary: true)
            let secondary = DisplayInfo(id: "secondary", name: "Secondary",
                                        bounds: Rect2(x: -1200, y: 0, width: 1200, height: 800), scale: 1, isPrimary: false)
            XCTAssertEqual(ToolbarPanel.resolveDisplay(savedID: "missing", displays: [secondary, primary]), primary)
            XCTAssertEqual(ToolbarPanel.resolveDisplay(savedID: "secondary", displays: [secondary, primary]), secondary)
        }
    }

    func testSavedShortcutOverridesRestore() async {
        await MainActor.run {
            var settings = AppSettings()
            settings.shortcuts.updateValue(nil, forKey: "ToolArrow")
            settings.shortcuts["ToolPen"] = "Cmd+Shift+Q"
            settings.shortcuts["ToolSelect"] = "S"
            settings.shortcuts["ToolText"] = "invalid"
            settings.shortcuts["SelectColor5"] = "Cmd+F3"
            let map = ShortcutMap()
            AppDelegate.restoreShortcuts(settings, into: map)
            XCTAssertNil(map.get(.toolArrow))
            XCTAssertEqual(map.get(.toolPen), KeyCombo(modifiers: [.cmd, .shift], key: .q))
            XCTAssertEqual(map.get(.toolSelect), KeyCombo(key: .e))
            XCTAssertEqual(map.get(.toolText), KeyCombo(key: .t))
            XCTAssertNil(map.get(.selectColor5))
            settings.shortcuts["ToolSelect"] = "S"
            AppDelegate.restoreShortcuts(settings, into: map)
            XCTAssertEqual(map.get(.toolSelect), KeyCombo(key: .e))
            settings.shortcuts["ToolSelect"] = "F3"
            AppDelegate.restoreShortcuts(settings, into: map)
            XCTAssertEqual(map.get(.toolSelect), KeyCombo(key: .f3))
            settings.shortcuts.updateValue(nil, forKey: "ToolSelect")
            AppDelegate.restoreShortcuts(settings, into: map)
            XCTAssertNil(map.get(.toolSelect))
        }
    }

    func testToolbarPreferencesSurviveRestart() async throws {
        try await MainActor.run {
            let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
            try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
            defer { try? FileManager.default.removeItem(at: directory) }
            let file = directory.appendingPathComponent("settings.json")
            let store = try SettingsStore(url: file) { _ in XCTFail("Unexpected settings warning") }
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                         mode: ModeController(effects: FakeModeEffects()),
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            model.restore(store.current)
            model.onPreferencesChanged = { [weak model] changed in
                guard let model else { return }
                store.update { model.savePreferences(to: &$0, changed: changed) }
            }
            model.selectColor(2)
            model.setSize(10)
            model.selectTool(.text)
            model.setSize(38)
            model.setOpacity(0.6)
            model.toggleLayout()
            model.setPerDisplayUndo(true)
            try store.flush()
            let restoredStore = try SettingsStore(url: file) { _ in XCTFail("Unexpected settings warning") }
            let restored = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                            mode: ModeController(effects: FakeModeEffects()),
                                            onSelectionChanged: { _, _ in }, onQuit: {})
            restored.restore(restoredStore.current)
            XCTAssertEqual(restored.tool, .text)
            XCTAssertEqual(restored.colorIndex, 2)
            XCTAssertEqual(restored.weight, 10)
            XCTAssertEqual(restored.fontSize, 38)
            XCTAssertEqual(restored.opacity, 0.6)
            XCTAssertEqual(restored.layout, .vertical)
            XCTAssertTrue(restored.perDisplayUndo)

            model.selectCustomColor("#12AB34")
            try store.flush()
            let customStore = try SettingsStore(url: file) { _ in XCTFail("Unexpected settings warning") }
            restored.restore(customStore.current)
            XCTAssertEqual(restored.colorIndex, 8)
            XCTAssertEqual(restored.style.color.hex, "#12AB34")
        }
    }

    func testThemesAndDynamicTokenColors() async throws {
        try await MainActor.run {
            let app = NSApplication.shared
            let original = app.appearance
            defer { app.appearance = original }
            ThemeService.apply(.dark, to: app)
            XCTAssertEqual(app.appearance?.name, .darkAqua)
            ThemeService.apply(.light, to: app)
            XCTAssertEqual(app.appearance?.name, .aqua)
            ThemeService.apply(.system, to: app)
            XCTAssertNil(app.appearance)

            let color = Tokens.color("ink.primary")
            for (name, red) in [(NSAppearance.Name.aqua, 28.0 / 255), (.darkAqua, 236.0 / 255)] {
                let appearance = try XCTUnwrap(NSAppearance(named: name))
                appearance.performAsCurrentDrawingAppearance {
                    let rgb = color.usingColorSpace(.sRGB)
                    XCTAssertEqual(rgb?.redComponent ?? -1, red, accuracy: 0.001)
                }
            }
            XCTAssertEqual(Tokens.metrics["sizes.cursorChip.height"], 20)
            XCTAssertEqual(Tokens.fonts["ui"], "Space Grotesk")
        }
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
            var focused = false
            model.onFocusToolbar = { focused = true }
            model.handleShortcut(.focusToolbar)
            XCTAssertTrue(focused)
        }
    }

    func testKeyboardFocusKeepsClickThroughToolbarExpanded() async {
        let state = await MainActor.run {
            let timer = FakeToolbarIdleTimer()
            let mode = ModeController(effects: FakeModeEffects())
            mode.handle(.showToolbar)
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(), mode: mode,
                                         onSelectionChanged: { _, _ in }, onQuit: {}, idleTimer: timer)
            mode.handle(.toggleClickThrough)
            return (model, timer)
        }
        await Task.yield()
        await MainActor.run {
            let (model, timer) = state
            XCTAssertTrue(timer.scheduled)
            timer.fire()
            XCTAssertTrue(model.isCollapsed)
            model.setKeyboardFocused(true)
            XCTAssertFalse(model.isCollapsed)
            XCTAssertFalse(model.isDimmed)
            model.pointerExited()
            XCTAssertFalse(timer.scheduled)
            model.setKeyboardFocused(false)
            XCTAssertTrue(timer.scheduled)
            XCTAssertTrue(model.isDimmed)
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

    func testToolbarCanTemporarilyBecomeKeyAndReleaseFocus() async throws {
        try XCTSkipUnless(ProcessInfo.processInfo.environment["DRONA_TEST_NATIVE_FOCUS"] == "1",
                          "Native focus requires an unlocked interactive desktop.")
        let (panel, changes) = await MainActor.run {
            _ = NSApplication.shared
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                         mode: ModeController(effects: FakeModeEffects()),
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            let panel = ToolbarPanel(model: model, screen: NSScreen.screens.first)
            let changes = FocusChanges()
            panel.onKeyboardFocusChanged = { changes.values.append($0) }
            panel.beginKeyboardFocus()
            return (panel, changes)
        }
        try await Task.sleep(nanoseconds: 300_000_000)
        await MainActor.run {
            defer { panel.close() }
            XCTAssertTrue(panel.isKeyWindow)
            XCTAssertTrue(panel.canBecomeKey)
            XCTAssertFalse(panel.firstResponder === panel)
            let escape = NSEvent.keyEvent(with: .keyDown, location: .zero, modifierFlags: [],
                                          timestamp: 0, windowNumber: panel.windowNumber, context: nil,
                                          characters: "\u{1b}", charactersIgnoringModifiers: "\u{1b}",
                                          isARepeat: false, keyCode: 53)
            if let escape { panel.sendEvent(escape) } else { XCTFail("Could not create Escape event") }
            XCTAssertFalse(panel.canBecomeKey)
            XCTAssertEqual(changes.values, [true, false])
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

    func testClickThroughIdleCollapseAndPointerActivity() async {
        let state = await MainActor.run {
            let timer = FakeToolbarIdleTimer()
            let mouse = MouseState()
            let mode = ModeController(effects: FakeModeEffects())
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(), mode: mode,
                                         onSelectionChanged: { _, _ in }, onQuit: {},
                                         idleTimer: timer, isMousePressed: { mouse.pressed })
            mode.handle(.showToolbar)
            mode.handle(.toggleClickThrough)
            return (model, mode, timer, mouse)
        }
        await Task.yield()
        await MainActor.run {
            let (model, _, timer, mouse) = state
            XCTAssertTrue(model.isDimmed)
            XCTAssertTrue(timer.scheduled)
            mouse.pressed = true
            timer.fire()
            XCTAssertFalse(model.isCollapsed)
            XCTAssertTrue(timer.scheduled)
            mouse.pressed = false
            timer.fire()
            XCTAssertTrue(model.isCollapsed)
            model.pointerActivity()
            XCTAssertFalse(model.isCollapsed)
            XCTAssertFalse(model.isDimmed)
            XCTAssertTrue(timer.scheduled)
            model.pointerExited()
            XCTAssertTrue(model.isDimmed)
            timer.fire()
            XCTAssertTrue(model.isCollapsed)
            model.toggleClickThrough()
        }
        await Task.yield()
        await MainActor.run {
            XCTAssertFalse(state.0.isCollapsed)
            XCTAssertFalse(state.0.isDimmed)
            XCTAssertFalse(state.2.scheduled)
        }
    }

    func testIdleTimerUsesFourSecondDelay() async {
        let elapsed = expectation(description: "idle timer fires")
        let start = ProcessInfo.processInfo.systemUptime
        let timer = await MainActor.run {
            let timer = ToolbarIdleTimer()
            timer.restart {
                XCTAssertGreaterThanOrEqual(ProcessInfo.processInfo.systemUptime - start, 3.95)
                elapsed.fulfill()
            }
            return timer
        }
        await fulfillment(of: [elapsed], timeout: 7)
        await MainActor.run { timer.stop() }
    }

    func testPanelResizesForLayoutWithoutMovingToolbarTopLeft() async {
        let state = await MainActor.run {
            _ = NSApplication.shared
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                         mode: ModeController(effects: FakeModeEffects()),
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            let screen = NSScreen.screens.first
            let panel = ToolbarPanel(model: model, screen: screen)
            let origin = NSPoint(x: (screen?.visibleFrame.minX ?? 0) + 24,
                                 y: (screen?.visibleFrame.maxY ?? 1000) - 90 - panel.frame.height)
            panel.setFrameOrigin(origin)
            return (panel, model, panel.frame)
        }
        await MainActor.run { state.1.handleShortcut(.toggleLayout) }
        await Task.yield()
        await MainActor.run {
            let (panel, model, original) = state
            XCTAssertEqual(model.layout, .vertical)
            XCTAssertEqual(panel.frame.minX, original.minX, accuracy: 0.5)
            XCTAssertEqual(panel.frame.maxY, original.maxY, accuracy: 0.5)
            XCTAssertLessThan(panel.frame.width, original.width)
            XCTAssertGreaterThan(panel.frame.height, original.height)
            XCTAssertEqual(panel.contentView?.frame.size, panel.frame.size)
            model.handleShortcut(.toggleLayout)
        }
        await Task.yield()
        await MainActor.run {
            let (panel, _, original) = state
            defer { panel.close() }
            XCTAssertEqual(panel.frame.minX, original.minX, accuracy: 0.5)
            XCTAssertEqual(panel.frame.maxY, original.maxY, accuracy: 0.5)
            XCTAssertEqual(panel.frame.width, original.width, accuracy: 1)
            XCTAssertEqual(panel.frame.height, original.height, accuracy: 1)
        }
    }

    func testVerticalPanelUsesLeftSideNearScreenEdgeAndCollapseKeepsBarAnchor() async throws {
        let state = try await MainActor.run {
            _ = NSApplication.shared
            let screen = try XCTUnwrap(NSScreen.screens.first)
            let timer = FakeToolbarIdleTimer()
            let mode = ModeController(effects: FakeModeEffects())
            mode.handle(.showToolbar)
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(), mode: mode,
                                         onSelectionChanged: { _, _ in }, onQuit: {},
                                         idleTimer: timer, isMousePressed: { false })
            let panel = ToolbarPanel(model: model, screen: screen)
            let anchor = NSPoint(x: screen.visibleFrame.maxX - 48, y: screen.visibleFrame.maxY - 90)
            panel.setFrameOrigin(NSPoint(x: anchor.x, y: anchor.y - panel.frame.height))
            model.toggleLayout()
            return (panel, model, mode, timer, anchor)
        }
        await Task.yield()
        await MainActor.run {
            let (panel, model, mode, _, anchor) = state
            XCTAssertTrue(model.panelOnLeft)
            XCTAssertEqual(panel.frame.maxX - 48, anchor.x, accuracy: 0.5)
            XCTAssertEqual(panel.frame.maxY, anchor.y, accuracy: 0.5)
            mode.handle(.toggleClickThrough)
        }
        await Task.yield()
        await MainActor.run {
            XCTAssertTrue(state.3.scheduled)
            state.3.fire()
        }
        await Task.yield()
        await MainActor.run {
            let (panel, model, _, _, anchor) = state
            XCTAssertTrue(model.isCollapsed)
            XCTAssertEqual(panel.frame.minX, anchor.x, accuracy: 0.5)
            XCTAssertEqual(panel.frame.maxY, anchor.y, accuracy: 0.5)
            XCTAssertEqual(panel.frame.size, NSSize(width: 32, height: 32))
            XCTAssertEqual(panel.contentView?.frame.size, panel.frame.size)
            model.pointerActivity()
        }
        await Task.yield()
        await MainActor.run {
            let (panel, model, _, _, anchor) = state
            defer { panel.close() }
            XCTAssertFalse(model.isCollapsed)
            XCTAssertTrue(model.panelOnLeft)
            XCTAssertEqual(panel.frame.maxX - 48, anchor.x, accuracy: 0.5)
            XCTAssertEqual(panel.frame.maxY, anchor.y, accuracy: 0.5)
        }
    }
}

@MainActor
private final class FakeToolbarIdleTimer: ToolbarIdleTiming {
    private var action: (@MainActor () -> Void)?
    var scheduled: Bool { action != nil }
    func restart(_ action: @escaping @MainActor () -> Void) { self.action = action }
    func stop() { action = nil }
    func fire() {
        let current = action
        action = nil
        current?()
    }
}

@MainActor
private final class MouseState { var pressed = false }

@MainActor
private final class FocusChanges { var values: [Bool] = [] }

@MainActor
private final class FakeModeEffects: ModeEffects {
    var clickThrough = false
    func setOverlaysClickThrough(_ enabled: Bool) { clickThrough = enabled }
    func setToolbarVisible(_ visible: Bool) {}
    func setHotkeyScopeActive(_ scope: HotkeyScope, active: Bool) {}
    func beginFrozenBackgroundCapture() {}
    func releaseFrozenBackground() {}
}
