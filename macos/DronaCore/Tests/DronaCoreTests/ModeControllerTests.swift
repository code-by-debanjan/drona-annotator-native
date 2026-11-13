import DronaCore
import Foundation
import Observation
import XCTest

final class ModeControllerTests: XCTestCase {
    func testTrayActionsDriveBackgroundFlowsAndCommands() async {
        await MainActor.run {
            let effects = RecordingEffects()
            let mode = ModeController(effects: effects)
            let host = FakeTrayHost()
            var commands: [String] = []
            let tray = TrayController(host: host, mode: mode,
                                      openSettings: { commands.append("settings") },
                                      openAbout: { commands.append("about") },
                                      focusToolbar: { commands.append("focus") },
                                      quit: { commands.append("quit") })
            XCTAssertEqual(host.actions, TrayAction.allCases)
            host.select(.quickAnnotate)
            XCTAssertEqual(mode.current, .quickDrawing)
            XCTAssertFalse(effects.toolbar)
            XCTAssertFalse(effects.clickThrough)
            XCTAssertTrue(effects.drawingScope)
            host.select(.showToolbar)
            XCTAssertEqual(mode.current, .drawing)
            mode.handle(.hideToolbar)
            XCTAssertEqual(mode.current, .quickDrawing)
            XCTAssertFalse(effects.toolbar)
            host.select(.quickAnnotate)
            XCTAssertEqual(mode.current, .background)
            host.select(.quickAnnotate)
            mode.handle(.escape)
            XCTAssertEqual(mode.current, .background)
            XCTAssertTrue(effects.clickThrough)
            XCTAssertFalse(effects.drawingScope)
            host.select(.focusToolbar)
            XCTAssertEqual(mode.current, .drawing)
            XCTAssertEqual(commands, ["focus"])
            host.select(.settings)
            host.select(.about)
            XCTAssertEqual(commands, ["focus", "settings", "about"])
            host.select(.quit)
            XCTAssertEqual(commands, ["focus", "settings", "about", "quit"])
            withExtendedLifetime(tray) {}
        }
    }

    // contract: C-MODE-1,C-MODE-2
    func testEverySharedTransitionAndEffects() async throws {
        let data = try Data(contentsOf: SharedVectors.url("mode-transitions.json"))
        let vectors = try JSONDecoder().decode(ModeVectors.self, from: data)
        try await MainActor.run {
            for row in vectors.transitions {
                let effects = RecordingEffects()
                let controller = ModeController(effects: effects)
                drive(controller, to: row.from)
                XCTAssertEqual(controller.current, row.from)
                controller.handle(row.event)
                let expected = row.to == "modeBeforeToolbar" ? .background : try XCTUnwrap(AppMode(rawValue: row.to))
                XCTAssertEqual(controller.current, expected, "\(row.from) \(row.event)")
                assertEffects(effects, try XCTUnwrap(vectors.effects[expected.rawValue]))
            }
        }
    }

    @MainActor
    private final class FakeTrayHost: TrayHosting {
        var onAction: ((TrayAction) -> Void)?
        var actions: [TrayAction] = []
        func setMenu(_ actions: [TrayAction]) { self.actions = actions }
        func select(_ action: TrayAction) { onAction?(action) }
    }

    // contract: C-MODE-3
    func testHideToolbarRestoresPreviousModeFromBothToolbarStates() async {
        await MainActor.run {
            for fromQuick in [false, true] {
                for clickThrough in [false, true] {
                    let controller = ModeController(effects: RecordingEffects())
                    if fromQuick { controller.handle(.quickAnnotate) }
                    controller.handle(.showToolbar)
                    if clickThrough { controller.handle(.toggleClickThrough) }
                    controller.handle(.hideToolbar)
                    XCTAssertEqual(controller.current, fromQuick ? .quickDrawing : .background)
                }
            }
        }
    }

    // contract: C-MODE-2
    func testReapplyAndUnrecognizedEvent() async {
        await MainActor.run {
            let effects = RecordingEffects()
            let controller = ModeController(effects: effects)
            controller.handle(.hideToolbar)
            XCTAssertEqual(effects.calls, 0)
            controller.reapply()
            XCTAssertEqual(effects.calls, 4)
            XCTAssertTrue(effects.clickThrough)
            XCTAssertFalse(effects.toolbar)
            XCTAssertFalse(effects.drawingScope)
            XCTAssertFalse(effects.frozen)
            controller.handle(.showToolbar)
            let before = effects.calls
            controller.reapply()
            XCTAssertEqual(controller.current, .drawing)
            XCTAssertEqual(effects.calls, before + 4)
            XCTAssertFalse(effects.clickThrough)
            XCTAssertTrue(effects.toolbar)
            XCTAssertTrue(effects.drawingScope)
            XCTAssertTrue(effects.frozen)
        }
    }

    func testModeIsObservable() async {
        let changed = expectation(description: "mode changed")
        await MainActor.run {
            let controller = ModeController(effects: RecordingEffects())
            withObservationTracking {
                _ = controller.current
            } onChange: {
                changed.fulfill()
            }
            controller.handle(.quickAnnotate)
        }
        await fulfillment(of: [changed], timeout: 1)
    }

    @MainActor
    private func drive(_ controller: ModeController, to mode: AppMode) {
        switch mode {
        case .background: break
        case .quickDrawing: controller.handle(.quickAnnotate)
        case .drawing: controller.handle(.showToolbar)
        case .clickThroughWithToolbar:
            controller.handle(.showToolbar)
            controller.handle(.toggleClickThrough)
        }
    }

    @MainActor
    private func assertEffects(_ actual: RecordingEffects, _ expected: ModeVectors.Effects) {
        XCTAssertEqual(actual.clickThrough, expected.clickThrough)
        XCTAssertEqual(actual.toolbar, expected.toolbar)
        XCTAssertEqual(actual.drawingScope, expected.drawingScope)
        XCTAssertEqual(actual.frozen, expected.frozenBackground)
        XCTAssertEqual(actual.scope, .drawing)
    }
}

@MainActor
private final class RecordingEffects: ModeEffects {
    var clickThrough = false
    var toolbar = false
    var drawingScope = false
    var frozen = false
    var scope: HotkeyScope?
    var calls = 0
    func setOverlaysClickThrough(_ enabled: Bool) { clickThrough = enabled; calls += 1 }
    func setToolbarVisible(_ visible: Bool) { toolbar = visible; calls += 1 }
    func setHotkeyScopeActive(_ scope: HotkeyScope, active: Bool) {
        self.scope = scope
        drawingScope = active
        calls += 1
    }
    func beginFrozenBackgroundCapture() { frozen = true; calls += 1 }
    func releaseFrozenBackground() { frozen = false; calls += 1 }
}

private struct ModeVectors: Decodable {
    struct Transition: Decodable {
        let from: AppMode
        let event: ModeEvent
        let to: String
    }
    struct Effects: Decodable {
        let clickThrough, toolbar, drawingScope, frozenBackground: Bool
    }
    let transitions: [Transition]
    let effects: [String: Effects]
}
