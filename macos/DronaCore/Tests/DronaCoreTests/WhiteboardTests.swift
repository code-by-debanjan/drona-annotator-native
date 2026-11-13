import DronaCore
import Foundation
import XCTest

final class WhiteboardTests: XCTestCase {
    // contract: C-WB-1,C-WB-2,C-WB-3,C-WB-4,C-WB-5
    func testSharedWhiteboardSequences() async throws {
        let data = try Data(contentsOf: SharedVectors.url("whiteboard.json"))
        let vectors = try JSONDecoder().decode(WhiteboardVectors.self, from: data)
        try await MainActor.run {
            for sequence in vectors.sequences {
                var displays = Set(sequence.displays)
                let mode = ModeController(effects: WhiteboardEffects())
                let board = WhiteboardController(mode: mode, connectedDisplays: { displays })
                let screen = DisplayCanvasStore()
                let screenHistory = UndoCoordinator()
                var ids: [String: UUID] = [:]
                XCTAssertEqual(sequence.steps.count, sequence.after.count, sequence.name)
                for (index, step) in sequence.steps.enumerated() {
                    switch step.op {
                    case "open":
                        board.open(displayID: try XCTUnwrap(step.display))
                    case "commit":
                        let display = try XCTUnwrap(step.display)
                        let name = try XCTUnwrap(step.id)
                        let id = ids[name] ?? UUID()
                        ids[name] = id
                        let shape = Shape.rectangle(id: id,
                            style: Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24),
                            bounds: Rect2(x: 0, y: 0, width: 1, height: 1))
                        let isBoard = board.isVisible && board.displayID == display
                        let store = isBoard ? board.store : screen
                        let history = isBoard ? board.history : screenHistory
                        history.execute(CommitShapeCommand(store: store, displayID: display, shape: shape))
                    case "undo":
                        if board.isVisible { board.history.undo(displayID: board.displayID) }
                        else { screenHistory.undo() }
                    case "redo":
                        if board.isVisible { board.history.redo(displayID: board.displayID) }
                        else { screenHistory.redo() }
                    case "toggleClickThrough": mode.handle(.toggleClickThrough)
                    case "escape": mode.handle(.escape)
                    case "hideToolbar": mode.handle(.hideToolbar)
                    case "quickAnnotate": mode.handle(.quickAnnotate)
                    case "removeDisplay":
                        displays.remove(try XCTUnwrap(step.display))
                        board.displaysChanged()
                    case "addDisplay":
                        displays.insert(try XCTUnwrap(step.display))
                        board.displaysChanged()
                    case "color": board.setColor(try XCTUnwrap(step.value))
                    default: XCTFail("Unknown operation \(step.op)")
                    }
                    let expected = sequence.after[index]
                    let context = "\(sequence.name), step \(index)"
                    if expected.checksBoard { XCTAssertEqual(board.displayID, expected.board, context) }
                    if let visible = expected.visible { XCTAssertEqual(board.isVisible, visible, context) }
                    if let expectedMode = expected.mode { XCTAssertEqual(mode.current.rawValue, expectedMode, context) }
                    if let color = expected.color { XCTAssertEqual(board.color, color, context) }
                    for (display, names) in expected.boardShapes ?? [:] {
                        XCTAssertEqual(board.store.shapes(for: display).map(\.id),
                                       try names.map { try XCTUnwrap(ids[$0]) }, context)
                    }
                    for (display, names) in expected.screenShapes ?? [:] {
                        XCTAssertEqual(screen.shapes(for: display).map(\.id),
                                       try names.map { try XCTUnwrap(ids[$0]) }, context)
                    }
                }
            }
        }
    }

    func testInitialColorAndRemovalNotification() async {
        await MainActor.run {
            var displays: Set<String> = ["A"]
            let mode = ModeController(effects: WhiteboardEffects())
            let board = WhiteboardController(mode: mode, connectedDisplays: { displays }, color: "invalid")
            var removals = 0
            board.onRemovedDisplay = { removals += 1 }
            XCTAssertEqual(board.color, "#FFFFFF")
            XCTAssertTrue(board.open(displayID: "A"))
            displays.remove("A")
            board.displaysChanged()
            board.displaysChanged()
            XCTAssertNil(board.displayID)
            XCTAssertEqual(removals, 1)
        }
    }
}

@MainActor
private final class WhiteboardEffects: ModeEffects {
    func setOverlaysClickThrough(_ enabled: Bool) {}
    func setToolbarVisible(_ visible: Bool) {}
    func setHotkeyScopeActive(_ scope: HotkeyScope, active: Bool) {}
    func beginFrozenBackgroundCapture() {}
    func releaseFrozenBackground() {}
}

private struct WhiteboardVectors: Decodable {
    struct Sequence: Decodable {
        struct Step: Decodable {
            let op: String
            let display, id, value: String?
        }
        struct Expected: Decodable {
            let checksBoard: Bool
            let board: String?
            let visible: Bool?
            let mode, color: String?
            let boardShapes, screenShapes: [String: [String]]?

            enum CodingKeys: String, CodingKey {
                case board, visible, mode, color, boardShapes, screenShapes
            }

            init(from decoder: Decoder) throws {
                let container = try decoder.container(keyedBy: CodingKeys.self)
                checksBoard = container.contains(.board)
                board = try container.decodeIfPresent(String.self, forKey: .board)
                visible = try container.decodeIfPresent(Bool.self, forKey: .visible)
                mode = try container.decodeIfPresent(String.self, forKey: .mode)
                color = try container.decodeIfPresent(String.self, forKey: .color)
                boardShapes = try container.decodeIfPresent([String: [String]].self, forKey: .boardShapes)
                screenShapes = try container.decodeIfPresent([String: [String]].self, forKey: .screenShapes)
            }
        }
        let name: String
        let displays: [String]
        let steps: [Step]
        let after: [Expected]
    }
    let sequences: [Sequence]
}
