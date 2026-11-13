import AppKit
import DronaCore
@testable import DronaAnnotator
import XCTest

final class OverlayManagerTests: XCTestCase {
    @MainActor
    func testApplicationActivationCancelsImageGesturesOnEveryPanel() throws {
        let source = FakeDisplays()
        source.displays = [display("A"), display("B")]
        let factory = PanelFactory()
        let notifications = NotificationCenter()
        let manager = OverlayManager(displays: source,
                                     frameForDisplay: { _ in NSRect(x: 0, y: 0, width: 100, height: 100) },
                                     makePanel: { factory.make($0, $1) }, spaces: notifications)
        defer { manager.stop() }
        let first = try XCTUnwrap(factory.byID["A"]?.first)
        let second = try XCTUnwrap(factory.byID["B"]?.first)
        notifications.post(name: NSWorkspace.didActivateApplicationNotification, object: nil)
        XCTAssertEqual(first.imageGestureCancellations, 1)
        XCTAssertEqual(second.imageGestureCancellations, 1)
    }

    func testWhiteboardMovesBetweenPanelsAndExcludesCaptureTarget() async throws {
        try await MainActor.run {
            let source = FakeDisplays()
            source.displays = [display("A"), display("B")]
            let factory = PanelFactory()
            let manager = OverlayManager(displays: source,
                                         frameForDisplay: { _ in NSRect(x: 0, y: 0, width: 100, height: 100) },
                                         makePanel: { factory.make($0, $1) }, spaces: NotificationCenter())
            defer { manager.stop() }
            let a = try XCTUnwrap(factory.byID["A"]?.first)
            let b = try XCTUnwrap(factory.byID["B"]?.first)
            manager.setWhiteboard(displayID: "A", visible: true, color: "#1F3D2B")
            XCTAssertEqual(a.boardColor, "#1F3D2B")
            XCTAssertNil(b.boardColor)
            XCTAssertEqual(manager.captureDisplays.map(\.id), ["B"])
            manager.setWhiteboard(displayID: "B", visible: true, color: "#FFFFFF")
            XCTAssertNil(a.boardColor)
            XCTAssertEqual(b.boardColor, "#FFFFFF")
            XCTAssertEqual(manager.captureDisplays.map(\.id), ["A"])
            manager.setWhiteboard(displayID: "B", visible: false, color: "#FFFFFF")
            XCTAssertNil(b.boardColor)
            XCTAssertEqual(manager.captureDisplays.map(\.id), ["A"])
            manager.setWhiteboard(displayID: nil, visible: false, color: "#FFFFFF")
            XCTAssertEqual(manager.captureDisplays.map(\.id), ["A", "B"])
        }
    }

    func testWhiteboardSwapsSurfacesAndPreservesSeparateMarks() async throws {
        try await MainActor.run {
            let screenStore = DisplayCanvasStore()
            let boardStore = DisplayCanvasStore()
            let screenStyle = Style.make(color: Swatches.all[3], opacity: 1, weight: 6, fontSize: 24)
            let boardStyle = Style.make(color: Swatches.all[0], opacity: 1, weight: 6, fontSize: 24)
            screenStore.add(.pen(id: UUID(), style: screenStyle,
                                 points: [Vec2(x: 10, y: 20), Vec2(x: 100, y: 20)]), to: "A")
            boardStore.add(.pen(id: UUID(), style: boardStyle,
                                points: [Vec2(x: 10, y: 40), Vec2(x: 100, y: 40)]), to: "A")
            let screen = AnnotationCanvasView(store: screenStore, history: UndoCoordinator(), displayID: "A")
            let board = AnnotationCanvasView(store: boardStore, history: UndoCoordinator(), displayID: "A")
            let panel = OverlayPanel(frame: NSRect(x: 0, y: 0, width: 128, height: 80),
                                     canvas: screen, boardCanvas: board)
            defer { panel.close() }
            panel.setDrawingEnabled(true)
            panel.setBackgroundPending(true)
            XCTAssertTrue(panel.ignoresMouseEvents)
            panel.setWhiteboard(color: "#1F3D2B")
            XCTAssertFalse(panel.ignoresMouseEvents)
            XCTAssertTrue(screen.isHidden)
            XCTAssertFalse(board.isHidden)
            XCTAssertTrue(screen.superview === board.superview)
            XCTAssertTrue(panel.contentView?.hitTest(NSPoint(x: 20, y: 20)) === board)
            screen.layoutSubtreeIfNeeded()
            board.layoutSubtreeIfNeeded()
            let context = try XCTUnwrap(CGContext(data: nil, width: 128, height: 80, bitsPerComponent: 8,
                                                  bytesPerRow: 512,
                                                  space: XCTUnwrap(CGColorSpace(name: CGColorSpace.sRGB)),
                                                  bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
            try XCTUnwrap(board.layer).render(in: context)
            let bytes = try XCTUnwrap(context.data).assumingMemoryBound(to: UInt8.self)
            XCTAssertEqual(Array(UnsafeBufferPointer(start: bytes, count: 4)), [31, 61, 43, 255])
            let red = (0..<(128 * 80)).filter { bytes[$0 * 4] > 150 && bytes[$0 * 4 + 1] < 30 }
            XCTAssertGreaterThan(red.count, 100)
            panel.setWhiteboard(color: nil)
            XCTAssertFalse(screen.isHidden)
            XCTAssertTrue(board.isHidden)
            XCTAssertTrue(panel.ignoresMouseEvents)
            let screenContext = try XCTUnwrap(CGContext(data: nil, width: 128, height: 80, bitsPerComponent: 8,
                                                        bytesPerRow: 512,
                                                        space: XCTUnwrap(CGColorSpace(name: CGColorSpace.sRGB)),
                                                        bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue))
            try XCTUnwrap(screen.layer).render(in: screenContext)
            let screenBytes = try XCTUnwrap(screenContext.data).assumingMemoryBound(to: UInt8.self)
            let green = (0..<(128 * 80)).filter { screenBytes[$0 * 4 + 1] > 80 && screenBytes[$0 * 4] < 100 }
            XCTAssertGreaterThan(green.count, 100)
            XCTAssertEqual(screenStore.shapes(for: "A").count, 1)
            XCTAssertEqual(boardStore.shapes(for: "A").count, 1)
        }
    }

    func testColorDialogConfirmCancelAndNestedSuspension() async throws {
        try await MainActor.run {
            let source = FakeDisplays()
            source.displays = [display("A")]
            let factory = PanelFactory()
            let overlays = OverlayManager(displays: source,
                                          frameForDisplay: { _ in NSRect(x: 0, y: 0, width: 100, height: 100) },
                                          makePanel: { factory.make($0, $1) }, spaces: NotificationCenter())
            let overlay = try XCTUnwrap(factory.byID["A"]?.first)
            let native = FakeHotkeyNative()
            let hotkeys = CarbonHotkeyService(native: native, map: ShortcutMap(),
                                              supportedActions: [.toolArrow, .toggleClickThrough])
            hotkeys.start()
            hotkeys.setScope(.drawing, active: true)
            overlays.setDrawingEnabled(true)
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                         mode: ModeController(effects: AppModeEffects(overlays: overlays)),
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            let toolbar = ToolbarPanel(model: model, screen: nil)
            var applied: [String] = []
            let coordinator = NativeColorDialogCoordinator(overlays: overlays, hotkeys: hotkeys, toolbar: toolbar,
                                                            show: { _ in }, apply: { applied.append($0) })
            defer { coordinator.finish(confirmed: false); toolbar.close(); hotkeys.stop(); overlays.stop() }
            hotkeys.suspendAll()
            coordinator.present(color: Swatches.all[0])
            coordinator.present(color: Swatches.all[1])
            XCTAssertFalse(overlay.drawing)
            XCTAssertTrue(native.registrations.isEmpty)
            NSColorPanel.shared.color = NSColor(srgbRed: 1, green: 0.4, blue: 0, alpha: 1)
            coordinator.finish(confirmed: false)
            XCTAssertTrue(applied.isEmpty)
            XCTAssertTrue(overlay.drawing)
            XCTAssertTrue(native.registrations.isEmpty)
            hotkeys.resumeAll()
            XCTAssertTrue(hotkeys.isRegistered(.toolArrow))
            coordinator.present(color: Swatches.all[1])
            NSColorPanel.shared.color = NSColor(srgbRed: 1, green: 0.4, blue: 0, alpha: 1)
            overlays.setDrawingEnabled(false)
            coordinator.finish(confirmed: true)
            coordinator.finish(confirmed: true)
            XCTAssertEqual(applied, ["#FF6600"])
            var boardColor: String?
            coordinator.present(color: Swatches.all[0], apply: { boardColor = $0 })
            NSColorPanel.shared.color = NSColor(srgbRed: 0.1, green: 0.2, blue: 0.3, alpha: 1)
            coordinator.finish(confirmed: true)
            XCTAssertEqual(boardColor, "#1A334D")
            XCTAssertEqual(applied, ["#FF6600"])
            XCTAssertFalse(overlay.drawing)
            XCTAssertTrue(hotkeys.isRegistered(.toolArrow))
            overlays.setDrawingEnabled(true)
            coordinator.present(color: Swatches.all[2])
            XCTAssertFalse(coordinator.windowShouldClose(NSColorPanel.shared))
            XCTAssertFalse(coordinator.isPresented)
            XCTAssertTrue(overlay.drawing)
            XCTAssertTrue(hotkeys.isRegistered(.toolArrow))
            XCTAssertEqual(applied, ["#FF6600"])
        }
    }

    func testColorDialogDoesNotOpenIfHotkeysCannotBeReleased() async throws {
        try await MainActor.run {
            let source = FakeDisplays()
            source.displays = [display("A")]
            let factory = PanelFactory()
            let overlays = OverlayManager(displays: source,
                                          frameForDisplay: { _ in NSRect(x: 0, y: 0, width: 100, height: 100) },
                                          makePanel: { factory.make($0, $1) }, spaces: NotificationCenter())
            overlays.setDrawingEnabled(true)
            let native = FakeHotkeyNative()
            let hotkeys = CarbonHotkeyService(native: native, map: ShortcutMap(), supportedActions: [.toolArrow])
            hotkeys.start()
            hotkeys.setScope(.drawing, active: true)
            let id = try XCTUnwrap(native.id(for: KeyCombo(key: .a)))
            native.failedUnregisterIDs.insert(id)
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                         mode: ModeController(effects: AppModeEffects(overlays: overlays)),
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            let toolbar = ToolbarPanel(model: model, screen: nil)
            var shown = false
            var error: String?
            let coordinator = NativeColorDialogCoordinator(overlays: overlays, hotkeys: hotkeys, toolbar: toolbar,
                                                            show: { _ in shown = true }, report: { error = $0 },
                                                            apply: { _ in XCTFail("Unexpected color") })
            defer {
                native.failedUnregisterIDs.remove(id)
                hotkeys.stop()
                toolbar.close()
                overlays.stop()
            }
            coordinator.present(color: Swatches.all[0])
            XCTAssertFalse(shown)
            XCTAssertFalse(coordinator.isPresented)
            XCTAssertNotNil(error)
            XCTAssertTrue(try XCTUnwrap(factory.byID["A"]?.first).drawing)
        }
    }

    func testRepeatedDisplayRemovalClosesPanelsAndPreservesCurrentMode() async throws {
        try await MainActor.run {
            let source = FakeDisplays()
            let frames = Frames()
            let factory = PanelFactory()
            source.displays = [display("A")]
            frames.values = ["A": NSRect(x: 0, y: 0, width: 100, height: 100),
                             "B": NSRect(x: 100, y: 0, width: 100, height: 100)]
            let manager = OverlayManager(displays: source, frameForDisplay: { frames.values[$0] },
                                         makePanel: { factory.make($0, $1) }, spaces: NotificationCenter())
            defer { manager.stop() }
            for cycle in 0..<10 {
                manager.setDrawingEnabled(cycle.isMultiple(of: 2))
                source.displays = [display("A"), display("B")]
                source.notify()
                let added = try XCTUnwrap(factory.byID["B"]?.last)
                XCTAssertEqual(added.drawing, cycle.isMultiple(of: 2))
                source.displays = [display("A")]
                source.notify()
                XCTAssertEqual(added.closes, 1)
            }
            XCTAssertEqual(factory.byID["A"]?.count, 1)
            XCTAssertEqual(factory.byID["B"]?.count, 10)
        }
    }

    // contract: C-DISP-1
    func testReconcileAddsMovesRemovesAndRestoresDisplays() async throws {
        try await MainActor.run {
            let source = FakeDisplays()
            let spaces = NotificationCenter()
            let frames = Frames()
            let factory = PanelFactory()
            source.displays = [display("A"), display("B")]
            frames.values = ["A": NSRect(x: -100, y: 0, width: 100, height: 80),
                             "B": NSRect(x: 0, y: 0, width: 120, height: 100)]
            let store = DisplayCanvasStore()
            let style = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)
            let shape = Shape.rectangle(id: UUID(), style: style, bounds: Rect2(x: 1, y: 1, width: 5, height: 5))
            store.add(shape, to: "A")
            let manager = OverlayManager(displays: source, frameForDisplay: { frames.values[$0] },
                                         makePanel: { factory.make($0, $1) }, spaces: spaces)
            defer { manager.stop() }
            var otherWindowsOrdered = 0
            manager.orderOtherWindows = {
                XCTAssertGreaterThan(factory.byID["B"]?.first?.shows ?? 0, 0)
                otherWindowsOrdered += 1
            }
            let a = try XCTUnwrap(factory.byID["A"]?.first)
            let b = try XCTUnwrap(factory.byID["B"]?.first)
            XCTAssertEqual(a.frame, frames.values["A"])
            XCTAssertEqual(b.frame, frames.values["B"])
            XCTAssertFalse(a.drawing)
            manager.setDrawingEnabled(true)
            manager.setDrawingSettings(tool: .pen, style: style)
            XCTAssertTrue(a.drawing)
            XCTAssertEqual(a.tool, .pen)

            frames.values["B"] = NSRect(x: 50, y: -70, width: 200, height: 150)
            source.displays = [display("B"), display("C")]
            frames.values["C"] = NSRect(x: 250, y: 0, width: 100, height: 100)
            source.notify()
            XCTAssertEqual(a.closes, 1)
            XCTAssertEqual(b.frame, frames.values["B"])
            XCTAssertTrue(b.drawing)
            XCTAssertEqual(factory.byID["B"]?.count, 1)
            XCTAssertTrue(try XCTUnwrap(factory.byID["C"]?.first).drawing)
            XCTAssertEqual(store.shapes(for: "A"), [shape])

            source.displays = [display("A"), display("B")]
            source.notify()
            XCTAssertEqual(factory.byID["A"]?.count, 2)
            let reconnected = try XCTUnwrap(factory.byID["A"]?.last)
            XCTAssertTrue(reconnected.drawing)
            XCTAssertEqual(reconnected.tool, .pen)
            XCTAssertEqual(store.shapes(for: "A"), [shape])
            let bShows = b.shows
            spaces.post(name: NSWorkspace.activeSpaceDidChangeNotification, object: nil)
            XCTAssertEqual(b.shows, bShows + 1)
            XCTAssertEqual(factory.byID["B"]?.count, 1)
            let beforeActivation = b.shows
            spaces.post(name: NSWorkspace.didActivateApplicationNotification, object: nil)
            XCTAssertEqual(b.shows, beforeActivation + 1)
            XCTAssertEqual(otherWindowsOrdered, 4)
            manager.stop()
            let closed = b.closes
            source.notify()
            spaces.post(name: NSWorkspace.activeSpaceDidChangeNotification, object: nil)
            XCTAssertEqual(b.closes, closed)
        }
    }

    func testClickThroughChangesAllDisplaysWithoutRemovingMarks() async throws {
        try await MainActor.run {
            let source = FakeDisplays()
            let frames = Frames()
            let factory = PanelFactory()
            source.displays = [display("A"), display("B"), display("C")]
            for id in ["A", "B", "C"] { frames.values[id] = NSRect(x: 0, y: 0, width: 100, height: 100) }
            let store = DisplayCanvasStore()
            let style = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)
            for id in ["A", "B", "C"] {
                store.add(.rectangle(id: UUID(), style: style, bounds: Rect2(x: 1, y: 1, width: 5, height: 5)), to: id)
            }
            let manager = OverlayManager(displays: source, frameForDisplay: { frames.values[$0] },
                                         makePanel: { factory.make($0, $1) }, spaces: NotificationCenter())
            defer { manager.stop() }
            let mode = ModeController(effects: AppModeEffects(overlays: manager))
            mode.handle(.showToolbar)
            for id in ["A", "B", "C"] { XCTAssertTrue(try XCTUnwrap(factory.byID[id]?.first).drawing) }
            mode.handle(.toggleClickThrough)
            for id in ["A", "B", "C"] {
                XCTAssertFalse(try XCTUnwrap(factory.byID[id]?.first).drawing)
                XCTAssertEqual(store.shapes(for: id).count, 1)
            }
            mode.handle(.toggleClickThrough)
            for id in ["A", "B", "C"] { XCTAssertTrue(try XCTUnwrap(factory.byID[id]?.first).drawing) }
        }
    }

    func testToolbarFocusSuspendsOnlyDrawingShortcuts() async {
        await MainActor.run {
            let source = FakeDisplays()
            let manager = OverlayManager(displays: source, frameForDisplay: { _ in nil },
                                         makePanel: { _, frame in FakePanel(frame: frame) }, spaces: NotificationCenter())
            let effects = AppModeEffects(overlays: manager)
            let mode = ModeController(effects: effects)
            effects.mode = mode
            let native = FakeHotkeyNative()
            let shortcuts = ShortcutMap()
            shortcuts.set(.focusToolbar, combo: KeyCombo(modifiers: .cmd, key: .f4))
            let hotkeys = CarbonHotkeyService(native: native, map: shortcuts,
                                              supportedActions: [.focusToolbar, .toolArrow])
            effects.hotkeys = hotkeys
            defer { hotkeys.stop(); manager.stop() }
            hotkeys.start()
            mode.handle(.showToolbar)
            XCTAssertTrue(hotkeys.isRegistered(.toolArrow))
            XCTAssertTrue(hotkeys.isRegistered(.focusToolbar))
            effects.setToolbarFocused(true)
            XCTAssertFalse(hotkeys.isRegistered(.toolArrow))
            XCTAssertTrue(hotkeys.isRegistered(.focusToolbar))
            effects.setTextEditing(true, displayID: "A")
            effects.setToolbarFocused(false)
            XCTAssertFalse(hotkeys.isRegistered(.toolArrow))
            effects.setTextEditing(false, displayID: "A")
            XCTAssertTrue(hotkeys.isRegistered(.toolArrow))
            effects.setSettingsFocused(true)
            XCTAssertFalse(hotkeys.isRegistered(.toolArrow))
            effects.setToolbarFocused(true)
            effects.setSettingsFocused(false)
            XCTAssertFalse(hotkeys.isRegistered(.toolArrow))
            effects.setToolbarFocused(false)
            XCTAssertTrue(hotkeys.isRegistered(.toolArrow))
        }
    }

    func testMissingFrameClosesPanel() async throws {
        try await MainActor.run {
            let source = FakeDisplays()
            let frames = Frames()
            let factory = PanelFactory()
            source.displays = [display("A")]
            frames.values["A"] = NSRect(x: 0, y: 0, width: 100, height: 100)
            let manager = OverlayManager(displays: source, frameForDisplay: { frames.values[$0] },
                                         makePanel: { factory.make($0, $1) }, spaces: NotificationCenter())
            defer { manager.stop() }
            let panel = try XCTUnwrap(factory.byID["A"]?.first)
            frames.values.removeValue(forKey: "A")
            source.notify()
            XCTAssertEqual(panel.closes, 1)
        }
    }

    func testNativePanelConfiguration() async {
        await MainActor.run {
            _ = NSApplication.shared
            let frame = NSRect(x: -150, y: -100, width: 150, height: 100)
            let canvas = AnnotationCanvasView(store: DisplayCanvasStore(), history: UndoCoordinator(), displayID: "A")
            let panel = OverlayPanel(frame: frame, canvas: canvas)
            defer { panel.close() }
            XCTAssertEqual(panel.frame, frame)
            XCTAssertFalse(panel.isOpaque)
            XCTAssertFalse(panel.hasShadow)
            XCTAssertTrue(panel.ignoresMouseEvents)
            XCTAssertTrue(panel.collectionBehavior.contains(.canJoinAllSpaces))
            XCTAssertTrue(panel.collectionBehavior.contains(.fullScreenAuxiliary))
            XCTAssertEqual(panel.level.rawValue, NSWindow.Level.statusBar.rawValue + 1)
            XCTAssertFalse(panel.canBecomeKey)
            panel.setDrawingEnabled(true)
            XCTAssertFalse(panel.ignoresMouseEvents)
            panel.setDrawingEnabled(false)
            XCTAssertTrue(panel.ignoresMouseEvents)
        }
    }

    func testRecreatedNativeCanvasRestoresDisplayMarks() async {
        await MainActor.run {
            _ = NSApplication.shared
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let style = Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24)
            let shape = Shape.rectangle(id: UUID(), style: style, bounds: Rect2(x: 1, y: 1, width: 5, height: 5))
            store.add(shape, to: "A")
            let first = AnnotationCanvasView(store: store, history: history, displayID: "A")
            let firstPanel = OverlayPanel(frame: NSRect(x: 0, y: 0, width: 100, height: 100), canvas: first)
            XCTAssertEqual(first.committedLayerAdditionCount, 1)
            firstPanel.close()
            let second = AnnotationCanvasView(store: store, history: history, displayID: "A")
            let secondPanel = OverlayPanel(frame: NSRect(x: 0, y: 0, width: 100, height: 100), canvas: second)
            defer { secondPanel.close() }
            XCTAssertEqual(second.committedLayerAdditionCount, 1)
            XCTAssertEqual(store.shapes(for: "A"), [shape])
        }
    }

    func testNativeTextFocusIsReleasedOnCommitAndClickThrough() async throws {
        try await MainActor.run {
            _ = NSApplication.shared
            let store = DisplayCanvasStore()
            let canvas = AnnotationCanvasView(store: store, history: UndoCoordinator(), displayID: "A")
            canvas.currentTool = .text
            let panel = OverlayPanel(frame: NSRect(x: 0, y: 0, width: 200, height: 100), canvas: canvas)
            defer { panel.close() }
            panel.setDrawingEnabled(true)
            canvas.begin(at: NSPoint(x: 10, y: 10))
            let field = try XCTUnwrap(canvas.subviews.first as? TextEntryField)
            XCTAssertTrue(panel.canBecomeKey)
            try XCTUnwrap(field.currentEditor()).string = "Hello"
            field.finish(commit: true)
            XCTAssertFalse(panel.canBecomeKey)
            XCTAssertEqual(store.shapes(for: "A").count, 1)
            canvas.begin(at: NSPoint(x: 20, y: 20))
            XCTAssertTrue(panel.canBecomeKey)
            panel.setDrawingEnabled(false)
            XCTAssertFalse(panel.canBecomeKey)
            XCTAssertTrue(panel.ignoresMouseEvents)
            XCTAssertTrue(canvas.subviews.isEmpty)
            XCTAssertEqual(store.shapes(for: "A").count, 1)
        }
    }

    func testTextEditingSuspendsDrawingHotkeysWithoutResumingInClickThrough() async throws {
        try await MainActor.run {
            _ = NSApplication.shared
            let source = FakeDisplays()
            source.displays = [display("A")]
            let holder = EditingHarness()
            let manager = OverlayManager(displays: source,
                                         frameForDisplay: { _ in NSRect(x: 0, y: 0, width: 200, height: 100) },
                                         makePanel: { [weak holder] id, frame in
                                             let canvas = AnnotationCanvasView(store: DisplayCanvasStore(),
                                                                               history: UndoCoordinator(), displayID: id)
                                             canvas.currentTool = .text
                                             holder?.canvas = canvas
                                             return OverlayPanel(frame: frame, canvas: canvas,
                                                                 onTextEditingChange: { [weak holder] editing in
                                                                     holder?.effects?.setTextEditing(editing, displayID: id)
                                                                 })
                                         }, spaces: NotificationCenter())
            let effects = AppModeEffects(overlays: manager)
            holder.effects = effects
            let mode = ModeController(effects: effects)
            effects.mode = mode
            let native = FakeHotkeyNative()
            let hotkeys = CarbonHotkeyService(native: native, map: ShortcutMap(),
                                              supportedActions: [.toggleClickThrough, .toolArrow, .undo])
            effects.hotkeys = hotkeys
            defer { hotkeys.stop(); manager.stop() }
            hotkeys.start()
            mode.handle(.showToolbar)
            XCTAssertEqual(native.registrations.count, 3)
            let canvas = try XCTUnwrap(holder.canvas)
            canvas.currentTool = .text
            canvas.begin(at: NSPoint(x: 10, y: 10))
            XCTAssertEqual(native.registrations.count, 1)
            XCTAssertTrue(hotkeys.isRegistered(.toggleClickThrough))
            mode.handle(.toggleClickThrough)
            XCTAssertEqual(mode.current, .clickThroughWithToolbar)
            XCTAssertTrue(canvas.subviews.isEmpty)
            XCTAssertEqual(native.registrations.count, 1)
            mode.handle(.toggleClickThrough)
            XCTAssertEqual(native.registrations.count, 3)
        }
    }

    private func display(_ id: String) -> DisplayInfo {
        DisplayInfo(id: id, name: id, bounds: Rect2(x: 0, y: 0, width: 100, height: 100),
                    scale: 1, isPrimary: false)
    }
}

@MainActor
private final class FakeDisplays: DisplayProviding {
    var displays: [DisplayInfo] = []
    private var handlers: [UUID: @MainActor () -> Void] = [:]
    func observeChanges(_ handler: @escaping @MainActor () -> Void) -> UUID {
        let id = UUID()
        handlers[id] = handler
        return id
    }
    func removeObserver(_ id: UUID) { handlers.removeValue(forKey: id) }
    func notify() { for handler in Array(handlers.values) { handler() } }
}

@MainActor
private final class Frames { var values: [String: NSRect] = [:] }

@MainActor
private final class EditingHarness {
    weak var effects: AppModeEffects?
    var canvas: AnnotationCanvasView?
}

@MainActor
private final class PanelFactory {
    var byID: [String: [FakePanel]] = [:]
    func make(_ id: String, _ frame: NSRect) -> any ManagedOverlay {
        let panel = FakePanel(frame: frame)
        byID[id, default: []].append(panel)
        return panel
    }
}

@MainActor
private final class FakePanel: ManagedOverlay {
    var frame: NSRect
    var drawing = false
    var shows = 0
    var closes = 0
    var tool: DrawingTool = .arrow
    var boardColor: String?
    var imageGestureCancellations = 0
    init(frame: NSRect) { self.frame = frame }
    func updateFrame(_ frame: NSRect) { self.frame = frame }
    func setDrawingEnabled(_ enabled: Bool) { drawing = enabled }
    func setDrawingSettings(tool: DrawingTool, style: Style) { self.tool = tool }
    func setEraserMode(_ mode: EraserMode) {}
    func cancelPixelErase() -> Bool { false }
    func setImageEditing(_ enabled: Bool) {}
    func selectBoardImage(_ id: UUID) {}
    func cancelImageGesture() -> Bool { imageGestureCancellations += 1; return false }
    func setBackgroundPending(_ pending: Bool) {}
    func setFrozenBackground(_ capture: CapturedImage?) {}
    func setLiveBackground(_ frame: LiveFrame?) {}
    func setWhiteboard(color: String?) { boardColor = color }
    func show() { shows += 1 }
    func close() { closes += 1 }
}
