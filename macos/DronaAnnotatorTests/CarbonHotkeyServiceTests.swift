import Carbon.HIToolbox
import DronaCore
@testable import DronaAnnotator
import XCTest

final class CarbonHotkeyServiceTests: XCTestCase {
    func testEraserShortcutIsRegisteredOnlyWhenEnabledInDrawing() async {
        await MainActor.run {
            let native = FakeHotkeyNative()
            let service = CarbonHotkeyService(native: native, map: ShortcutMap(), supportedActions: [.toolSelect])
            defer { service.stop() }
            service.setAction(.toolSelect, enabled: false)
            service.start()
            service.setScope(.drawing, active: true)
            XCTAssertFalse(service.isRegistered(.toolSelect))
            service.setAction(.toolSelect, enabled: true)
            XCTAssertTrue(service.isRegistered(.toolSelect))
            service.setScope(.drawing, active: false)
            XCTAssertFalse(service.isRegistered(.toolSelect))
            service.setScope(.drawing, active: true)
            service.setAction(.toolSelect, enabled: false)
            XCTAssertFalse(service.isRegistered(.toolSelect))
            XCTAssertTrue(native.registrations.isEmpty)
        }
    }

    func testModeScopesSuspendAndDiscardStaleEvents() async throws {
        try await MainActor.run {
            let native = FakeHotkeyNative()
            let map = ShortcutMap()
            let service = CarbonHotkeyService(native: native, map: map,
                                              supportedActions: [.toggleClickThrough, .toolArrow, .undo])
            let effects = HotkeyModeEffects(service)
            let mode = ModeController(effects: effects)
            var received: [AppAction] = []
            service.onPressed = { received.append($0) }
            defer { service.stop() }
            service.start()
            XCTAssertEqual(native.registrations.count, 1)
            XCTAssertTrue(service.isRegistered(.toggleClickThrough))
            mode.handle(.showToolbar)
            XCTAssertEqual(native.registrations.count, 3)
            let arrowID = try XCTUnwrap(native.id(for: KeyCombo(key: .a)))
            native.press(arrowID)
            XCTAssertEqual(received, [.toolArrow])
            mode.handle(.toggleClickThrough)
            XCTAssertEqual(native.registrations.count, 1)
            native.press(arrowID)
            XCTAssertEqual(received, [.toolArrow])
            mode.handle(.toggleClickThrough)
            XCTAssertEqual(native.registrations.count, 3)
            XCTAssertNotEqual(native.id(for: KeyCombo(key: .a)), arrowID)
            service.suspendAll()
            XCTAssertTrue(native.registrations.isEmpty)
            service.setScope(.drawing, active: false)
            service.resumeAll()
            XCTAssertEqual(native.registrations.count, 1)
            for _ in 0..<100 {
                service.setScope(.drawing, active: true)
                service.setScope(.drawing, active: false)
            }
            XCTAssertEqual(native.registrations.count, 1)
            service.stop()
            XCTAssertTrue(native.registrations.isEmpty)
            XCTAssertTrue(native.stopped)
            native.press(arrowID)
            XCTAssertEqual(received, [.toolArrow])
        }
    }

    func testRebindIsTransactionalAndInactiveBindingsAreProbed() async throws {
        try await MainActor.run {
            let native = FakeHotkeyNative()
            let map = ShortcutMap()
            let service = CarbonHotkeyService(native: native, map: map, supportedActions: [.toolArrow, .undo])
            defer { service.stop() }
            service.start()
            service.setScope(.drawing, active: true)
            let old = try XCTUnwrap(native.id(for: KeyCombo(key: .a)))
            let occupied = KeyCombo(key: .f1)
            native.conflicts.insert(occupied)
            XCTAssertEqual(service.setBinding(.toolArrow, combo: occupied).failure, .alreadyInUse)
            XCTAssertEqual(map.get(.toolArrow), KeyCombo(key: .a))
            XCTAssertEqual(native.id(for: KeyCombo(key: .a)), old)
            XCTAssertEqual(service.setBinding(.toolArrow, combo: KeyCombo(modifiers: .cmd, key: .q)).failure, .reserved)
            XCTAssertEqual(service.setBinding(.toolArrow, combo: KeyCombo(modifiers: .cmd, key: .z)).failure,
                           .duplicate(.undo))
            XCTAssertEqual(service.setBinding(.toolArrow, combo: KeyCombo(modifiers: .win, key: .f1)).failure, .invalid)
            let replacement = KeyCombo(key: .f2)
            XCTAssertNil(service.setBinding(.toolArrow, combo: replacement).failure)
            XCTAssertNil(native.id(for: KeyCombo(key: .a)))
            XCTAssertNotNil(native.id(for: replacement))
            var received: [AppAction] = []
            service.onPressed = { received.append($0) }
            native.press(old)
            XCTAssertTrue(received.isEmpty)
            native.press(try XCTUnwrap(native.id(for: replacement)))
            XCTAssertEqual(received, [.toolArrow])
            service.setScope(.drawing, active: false)
            XCTAssertEqual(service.setBinding(.toolArrow, combo: occupied).failure, .alreadyInUse)
            XCTAssertEqual(map.get(.toolArrow), replacement)
            XCTAssertNil(service.setBinding(.toolArrow, combo: KeyCombo(key: .f3)).failure)
            XCTAssertTrue(native.registrations.isEmpty)
            service.setScope(.drawing, active: true)
            XCTAssertNotNil(native.id(for: KeyCombo(key: .f3)))
        }
    }

    func testHotkeyDispatchChangesToolsAndToggleScope() async throws {
        try await MainActor.run {
            let native = FakeHotkeyNative()
            let service = CarbonHotkeyService(native: native, map: ShortcutMap(),
                                              supportedActions: [.toggleClickThrough, .toolArrow, .toolPen])
            let mode = ModeController(effects: HotkeyModeEffects(service))
            let model = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(), mode: mode,
                                         onSelectionChanged: { _, _ in }, onQuit: {})
            service.onPressed = { [weak model] in model?.handleShortcut($0) }
            defer { service.stop() }
            service.start()
            mode.handle(.showToolbar)
            let penID = try XCTUnwrap(native.id(for: KeyCombo(key: .p)))
            native.press(penID)
            XCTAssertEqual(model.tool, .pen)
            let toggleID = try XCTUnwrap(native.id(for: KeyCombo(modifiers: [.cmd, .shift], key: .a)))
            native.press(toggleID)
            XCTAssertEqual(mode.current, .clickThroughWithToolbar)
            XCTAssertNil(native.id(for: KeyCombo(key: .p)))
            native.press(toggleID)
            XCTAssertEqual(mode.current, .drawing)
            native.press(try XCTUnwrap(native.id(for: KeyCombo(key: .a))))
            XCTAssertEqual(model.tool, .arrow)
        }
    }

    func testScopeFailuresAreReportedAndFailedReleaseIsRetriedOnStop() async throws {
        try await MainActor.run {
            let native = FakeHotkeyNative()
            native.conflicts.insert(KeyCombo(key: .a))
            let service = CarbonHotkeyService(native: native, map: ShortcutMap(), supportedActions: [.toolArrow, .undo])
            var failures: [(AppAction, HotkeyFailure)] = []
            service.onFailure = { failures.append(($0, $1)) }
            service.start()
            service.setScope(.drawing, active: true)
            XCTAssertEqual(failures.first?.0, .toolArrow)
            XCTAssertEqual(failures.first?.1, .alreadyInUse)
            XCTAssertFalse(service.isRegistered(.toolArrow))
            XCTAssertEqual(service.setBinding(.toolArrow, combo: KeyCombo(key: .a)).failure, .alreadyInUse)
            native.conflicts.remove(KeyCombo(key: .a))
            XCTAssertNil(service.setBinding(.toolArrow, combo: KeyCombo(key: .a)).failure)
            XCTAssertTrue(service.isRegistered(.toolArrow))
            let undoID = try XCTUnwrap(native.id(for: KeyCombo(modifiers: .cmd, key: .z)))
            native.failedUnregisterIDs.insert(undoID)
            service.setScope(.drawing, active: false)
            XCTAssertEqual(failures.last?.1, .unregister(-999))
            var pressed = false
            service.onPressed = { _ in pressed = true }
            native.press(undoID)
            XCTAssertFalse(pressed)
            native.failedUnregisterIDs.remove(undoID)
            service.stop()
            XCTAssertTrue(native.registrations.isEmpty)
        }
    }

    func testFailedReleaseDuringRebindKeepsOriginalBinding() async throws {
        try await MainActor.run {
            let native = FakeHotkeyNative()
            let map = ShortcutMap()
            let service = CarbonHotkeyService(native: native, map: map, supportedActions: [.toolArrow])
            defer { service.stop() }
            service.start()
            service.setScope(.drawing, active: true)
            let old = try XCTUnwrap(native.id(for: KeyCombo(key: .a)))
            native.failedUnregisterIDs.insert(old)
            var failure: HotkeyFailure?
            service.onFailure = { _, value in failure = value }
            XCTAssertEqual(service.setBinding(.toolArrow, combo: KeyCombo(key: .f1)).failure, .unregister(-999))
            XCTAssertEqual(failure, .unregister(-999))
            XCTAssertEqual(map.get(.toolArrow), KeyCombo(key: .a))
            XCTAssertEqual(native.id(for: KeyCombo(key: .a)), old)
            XCTAssertNil(native.id(for: KeyCombo(key: .f1)))
            native.failedUnregisterIDs.remove(old)
        }
    }

    func testKeyCodeAndModifierMappings() {
        XCTAssertEqual(KeyCodeMap.code(for: .a), UInt32(kVK_ANSI_A))
        XCTAssertEqual(KeyCodeMap.code(for: .escape), UInt32(kVK_Escape))
        XCTAssertEqual(Set(KeyCode.allCases.map(KeyCodeMap.code)).count, KeyCode.allCases.count)
        XCTAssertEqual(KeyCodeMap.modifiers(for: [.cmd, .shift]), UInt32(cmdKey | shiftKey))
        XCTAssertNil(KeyCodeMap.modifiers(for: .win))
    }

    func testRecordedKeyEventUsesPhysicalKeyAndModifiers() async throws {
        try await MainActor.run {
            let event = try XCTUnwrap(NSEvent.keyEvent(with: .keyDown, location: .zero,
                                                       modifierFlags: [.command, .shift], timestamp: 0,
                                                       windowNumber: 0, context: nil, characters: "Q",
                                                       charactersIgnoringModifiers: "q", isARepeat: false,
                                                       keyCode: UInt16(kVK_ANSI_Q)))
            XCTAssertEqual(KeyCodeMap.combo(for: event), KeyCombo(modifiers: [.cmd, .shift], key: .q))
            let unsupported = try XCTUnwrap(NSEvent.keyEvent(with: .keyDown, location: .zero, modifierFlags: [],
                                                             timestamp: 0, windowNumber: 0, context: nil,
                                                             characters: "", charactersIgnoringModifiers: "",
                                                             isARepeat: false, keyCode: UInt16(kVK_LeftArrow)))
            XCTAssertNil(KeyCodeMap.combo(for: unsupported))
        }
    }

    func testSwapWhileRecordingProbesAndPreservesBindingsOnConflict() async throws {
        try await MainActor.run {
            let native = FakeHotkeyNative()
            let map = ShortcutMap()
            let service = CarbonHotkeyService(native: native, map: map, supportedActions: [.toolArrow, .toolPen])
            defer { service.stop() }
            service.start()
            service.setScope(.drawing, active: true)
            XCTAssertEqual(service.swapBindings(.toolArrow, .toolPen).failure, .invalid)
            service.suspendAll()
            native.conflicts.insert(KeyCombo(key: .a))
            XCTAssertEqual(service.swapBindings(.toolArrow, .toolPen).failure, .alreadyInUse)
            XCTAssertEqual(map.get(.toolArrow), KeyCombo(key: .a))
            XCTAssertEqual(map.get(.toolPen), KeyCombo(key: .p))
            XCTAssertTrue(native.registrations.isEmpty)
            native.conflicts.remove(KeyCombo(key: .a))
            XCTAssertNil(service.swapBindings(.toolArrow, .toolPen).failure)
            XCTAssertEqual(map.get(.toolArrow), KeyCombo(key: .p))
            XCTAssertEqual(map.get(.toolPen), KeyCombo(key: .a))
            XCTAssertTrue(native.registrations.isEmpty)
            service.resumeAll()
            XCTAssertNotNil(native.id(for: KeyCombo(key: .p)))
            XCTAssertNotNil(native.id(for: KeyCombo(key: .a)))
        }
    }

    func testSettingsRecorderSuspendsSwapsCancelsAndPersistsPreferences() async throws {
        try await MainActor.run {
            _ = NSApplication.shared
            let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
            try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
            defer { try? FileManager.default.removeItem(at: directory) }
            let url = directory.appendingPathComponent("settings.json")
            let settings = try SettingsStore(url: url) { _ in XCTFail("Unexpected settings error") }
            let native = FakeHotkeyNative()
            let map = ShortcutMap()
            let hotkeys = CarbonHotkeyService(native: native, map: map, supportedActions: [.toolArrow, .toolPen])
            defer { hotkeys.stop() }
            hotkeys.start()
            hotkeys.setScope(.drawing, active: true)
            let toolbar = ToolbarViewModel(store: DisplayCanvasStore(), history: UndoCoordinator(),
                                           mode: ModeController(effects: HotkeyModeEffects(hotkeys)),
                                           onSelectionChanged: { _, _ in }, onQuit: {})
            let model = SettingsViewModel(toolbar: toolbar, map: map, settings: settings, hotkeys: hotkeys)
            model.beginRecording(.toolArrow)
            XCTAssertTrue(native.registrations.isEmpty)
            let penEvent = try XCTUnwrap(NSEvent.keyEvent(with: .keyDown, location: .zero, modifierFlags: [],
                                                          timestamp: 0, windowNumber: 0, context: nil,
                                                          characters: "p", charactersIgnoringModifiers: "p",
                                                          isARepeat: false, keyCode: UInt16(kVK_ANSI_P)))
            model.receive(penEvent)
            XCTAssertEqual(model.duplicate, .toolPen)
            model.swap()
            XCTAssertEqual(map.get(.toolArrow), KeyCombo(key: .p))
            XCTAssertEqual(map.get(.toolPen), KeyCombo(key: .a))
            XCTAssertNil(model.recording)
            XCTAssertEqual(native.registrations.count, 2)
            model.beginRecording(.toolPen)
            model.cancelRecording()
            XCTAssertEqual(native.registrations.count, 2)
            native.conflicts.insert(KeyCombo(key: .p))
            model.reset()
            XCTAssertEqual(map.get(.toolArrow), KeyCombo(key: .p))
            XCTAssertEqual(map.get(.toolPen), KeyCombo(key: .a))
            XCTAssertFalse(model.message.isEmpty)
            native.conflicts.remove(KeyCombo(key: .p))
            model.reset()
            XCTAssertEqual(map.get(.toolArrow), KeyCombo(key: .a))
            XCTAssertEqual(map.get(.toolPen), KeyCombo(key: .p))
            let originalAppearance = NSApp.appearance
            defer { NSApp.appearance = originalAppearance }
            model.setTheme(.dark)
            model.setFrozen(false)
            try settings.flush()
            let restored = try SettingsStore(url: url) { _ in XCTFail("Unexpected settings error") }
            XCTAssertEqual(restored.current.theme, "Dark")
            XCTAssertFalse(restored.current.frozenBackground)
        }
    }

    func testShortcutChangesPersistThroughApplicationBinding() async throws {
        let directory = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: directory) }
        let url = directory.appendingPathComponent("settings.json")
        let state = try await MainActor.run {
            let delegate = AppDelegate()
            let map = ShortcutMap()
            let settings = try SettingsStore(url: url) { _ in XCTFail("Unexpected settings error") }
            delegate.observeShortcuts(map, settings: settings)
            map.set(.toolPen, combo: KeyCombo(modifiers: [.cmd, .shift], key: .q))
            map.set(.toolArrow, combo: nil)
            return (delegate, map, settings)
        }
        try await Task.sleep(nanoseconds: 50_000_000)
        try await MainActor.run {
            let (_, _, settings) = state
            try settings.flush()
            let loaded = try SettingsStore(url: url) { _ in XCTFail("Unexpected settings error") }
            let restored = ShortcutMap()
            AppDelegate.restoreShortcuts(loaded.current, into: restored)
            XCTAssertEqual(restored.get(.toolPen), KeyCombo(modifiers: [.cmd, .shift], key: .q))
            XCTAssertNil(restored.get(.toolArrow))
        }
    }

    func testCarbonHandlerDispatchesHotkeyEvents() async throws {
        let received = expectation(description: "Carbon hotkey event delivered")
        let native = try await MainActor.run {
            let native = try CarbonHotkeyNative()
            var ready = false
            defer { if !ready { native.stop() } }
            native.onPressed = { id in
                XCTAssertEqual(id, 42)
                received.fulfill()
            }
            var event: EventRef?
            XCTAssertEqual(CreateEvent(nil, OSType(kEventClassKeyboard), UInt32(kEventHotKeyPressed), 0,
                                       EventAttributes(kEventAttributeNone), &event), noErr)
            let created = try XCTUnwrap(event)
            defer { ReleaseEvent(created) }
            var id = EventHotKeyID(signature: 0x44524E41, id: 42)
            XCTAssertEqual(SetEventParameter(created, EventParamName(kEventParamDirectObject),
                                             EventParamType(typeEventHotKeyID), MemoryLayout<EventHotKeyID>.size, &id), noErr)
            XCTAssertEqual(SendEventToEventTarget(created, GetApplicationEventTarget()), noErr)
            ready = true
            return native
        }
        await fulfillment(of: [received], timeout: 1)
        await MainActor.run { native.stop() }
    }

    func testNativeCarbonRegistrationAndReleaseWhenExplicitlyEnabled() async throws {
        guard ProcessInfo.processInfo.environment["DRONA_TEST_REAL_HOTKEY"] == "1" else {
            throw XCTSkip("Set DRONA_TEST_REAL_HOTKEY=1 to test a real temporary global hotkey")
        }
        try await MainActor.run {
            let native = try CarbonHotkeyNative()
            defer { native.stop() }
            let combo = KeyCombo(modifiers: [.ctrl, .alt, .shift, .cmd], key: .f20)
            let result = native.register(combo, id: 1)
            if result == OSStatus(eventHotKeyExistsErr) { throw XCTSkip("Temporary test shortcut is already in use") }
            XCTAssertEqual(result, noErr)
            guard result == noErr else { return }
            XCTAssertEqual(native.unregister(id: 1), noErr)
        }
    }
}

@MainActor
final class FakeHotkeyNative: HotkeyNative {
    var onPressed: ((UInt32) -> Void)?
    var registrations: [UInt32: KeyCombo] = [:]
    var conflicts: Set<KeyCombo> = []
    var failedUnregisterIDs: Set<UInt32> = []
    var stopped = false

    func register(_ combo: KeyCombo, id: UInt32) -> OSStatus {
        guard !conflicts.contains(combo), !registrations.values.contains(combo) else { return OSStatus(eventHotKeyExistsErr) }
        registrations[id] = combo
        return noErr
    }
    func unregister(id: UInt32) -> OSStatus {
        guard !failedUnregisterIDs.contains(id) else { return -999 }
        guard registrations.removeValue(forKey: id) != nil else { return OSStatus(eventHotKeyInvalidErr) }
        return noErr
    }
    func stop() { stopped = true; onPressed = nil }
    func id(for combo: KeyCombo) -> UInt32? { registrations.first(where: { $0.value == combo })?.key }
    func press(_ id: UInt32) { onPressed?(id) }
}

@MainActor
private final class HotkeyModeEffects: ModeEffects {
    private let hotkeys: CarbonHotkeyService
    init(_ hotkeys: CarbonHotkeyService) { self.hotkeys = hotkeys }
    func setOverlaysClickThrough(_ enabled: Bool) {}
    func setToolbarVisible(_ visible: Bool) {}
    func setHotkeyScopeActive(_ scope: HotkeyScope, active: Bool) { hotkeys.setScope(scope, active: active) }
    func beginFrozenBackgroundCapture() {}
    func releaseFrozenBackground() {}
}

private extension Result where Success == Void, Failure == HotkeyFailure {
    var failure: HotkeyFailure? {
        if case .failure(let value) = self { return value }
        return nil
    }
}
