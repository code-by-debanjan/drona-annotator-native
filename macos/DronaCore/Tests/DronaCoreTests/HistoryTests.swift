import DronaCore
import Foundation
import Observation
import XCTest

final class HistoryTests: XCTestCase {
    func testReplacementUndoRedoPreservesOrderAndOtherDisplays() async {
        await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let first = shape()
            let before = shape()
            let last = shape()
            let other = shape()
            let after = before.addingErasedSegments([
                ErasedSegment(start: Vec2(x: 0, y: 0), end: Vec2(x: 1, y: 1), radius: 2)
            ])
            store.restore([first, before, last], for: "A")
            store.restore([other], for: "B")
            store.replace(after, in: "A")
            history.record(applied: ReplaceShapeCommand(store: store, displayID: "A", before: before, after: after))
            history.undo()
            XCTAssertEqual(store.shapes(for: "A"), [first, before, last])
            history.redo()
            XCTAssertEqual(store.shapes(for: "A"), [first, after, last])
            XCTAssertEqual(store.shapes(for: "B"), [other])
        }
    }

    func testEraseCommandsRestoreOrderAndPixelGestures() async {
        await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let a = shape()
            let b = shape()
            let other = shape()
            store.restore([a, b], for: "A")
            store.restore([other], for: "B")
            history.execute(DeleteShapeCommand(store: store, displayID: "A", shape: a, index: 0))
            XCTAssertEqual(store.shapes(for: "A"), [b])
            history.undo()
            XCTAssertEqual(store.shapes(for: "A"), [a, b])
            history.redo()
            XCTAssertEqual(store.shapes(for: "A"), [b])
            history.undo()
            let segment = ErasedSegment(start: Vec2(x: 0, y: 0), end: Vec2(x: 2, y: 0), radius: 10)
            let erasedA = a.addingErasedSegments([segment])
            let erasedB = b.addingErasedSegments([segment])
            store.replace(erasedA, in: "A")
            store.replace(erasedB, in: "A")
            history.record(applied: ErasePixelsCommand(store: store, displayID: "A",
                                                       before: [a, b], after: [erasedA, erasedB]))
            XCTAssertEqual(store.shapes(for: "A"), [erasedA, erasedB])
            history.undo()
            XCTAssertEqual(store.shapes(for: "A"), [a, b])
            history.redo()
            XCTAssertEqual(store.shapes(for: "A"), [erasedA, erasedB])
            XCTAssertEqual(store.shapes(for: "B"), [other])
            XCTAssertEqual(erasedA.id, a.id)
            XCTAssertEqual(erasedA.style, a.style)
        }
    }

    func testPerDisplayEraseHistoryDoesNotChangeOtherDisplay() async {
        await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            history.setPerDisplay(true)
            let a = shape()
            let b = shape()
            history.execute(CommitShapeCommand(store: store, displayID: "A", shape: a))
            history.execute(CommitShapeCommand(store: store, displayID: "B", shape: b))
            let cut = ErasedSegment(start: Vec2(x: 0, y: 0), end: Vec2(x: 1, y: 0), radius: 10)
            let erased = a.addingErasedSegments([cut])
            store.replace(erased, in: "A")
            history.record(applied: ErasePixelsCommand(store: store, displayID: "A", before: [a], after: [erased]))
            history.undo(displayID: "A")
            XCTAssertEqual(store.shapes(for: "A"), [a])
            XCTAssertEqual(store.shapes(for: "B"), [b])
            history.redo(displayID: "A")
            XCTAssertEqual(store.shapes(for: "A"), [erased])
            history.execute(DeleteShapeCommand(store: store, displayID: "B", shape: b, index: 0))
            history.undo(displayID: "B")
            XCTAssertEqual(store.shapes(for: "B"), [b])
            XCTAssertEqual(store.shapes(for: "A"), [erased])
        }
    }

    // contract: C-HIST-1,C-HIST-2,C-HIST-3,C-HIST-6,C-HIST-8
    func testSharedHistorySequences() async throws {
        let data = try Data(contentsOf: SharedVectors.url("history-sequences.json"))
        let vectors = try JSONDecoder().decode(HistoryVectors.self, from: data)
        try await MainActor.run {
            for sequence in vectors.sequences {
                let store = DisplayCanvasStore()
                let history = UndoCoordinator()
                history.setPerDisplay(sequence.perDisplayUndo ?? false)
                var ids: [String: UUID] = [:]
                XCTAssertEqual(sequence.steps.count, sequence.after.count, sequence.name)
                for (offset, step) in sequence.steps.enumerated() {
                    switch step.op {
                    case "commit":
                        let display = try XCTUnwrap(step.display)
                        let name = try XCTUnwrap(step.id)
                        let id = ids[name] ?? UUID()
                        ids[name] = id
                        history.execute(CommitShapeCommand(store: store, displayID: display, shape: shape(id)))
                    case "clear":
                        if history.perDisplay {
                            history.execute(ClearDisplayCommand(store: store, displayID: try XCTUnwrap(step.target)))
                        } else {
                            history.execute(ClearAllCommand(store: store))
                        }
                    case "undo":
                        history.undo(displayID: step.target)
                    case "redo":
                        history.redo(displayID: step.target)
                    default:
                        XCTFail("Unknown operation \(step.op) in \(sequence.name)")
                    }
                    guard offset < sequence.after.count else { continue }
                    let expected = sequence.after[offset]
                    for (display, names) in expected {
                        let expectedIDs = try names.map { try XCTUnwrap(ids[$0]) }
                        XCTAssertEqual(store.shapes(for: display).map(\.id), expectedIDs,
                                       "\(sequence.name), step \(offset), display \(display)")
                    }
                    let unexpected = store.snapshotAll().filter { expected[$0.key] == nil && !$0.value.isEmpty }
                    XCTAssertTrue(unexpected.isEmpty, "\(sequence.name), step \(offset): unexpected displays")
                }
            }
        }
    }

    // contract: C-HIST-4,C-HIST-5
    func testGlobalDepthCapAndRetainedDisplayShapes() async {
        await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let first = shape()
            history.execute(CommitShapeCommand(store: store, displayID: "unplugged", shape: first))
            for _ in 0..<200 {
                history.execute(CommitShapeCommand(store: store, displayID: "active", shape: shape()))
            }
            for _ in 0..<200 { history.undo() }
            XCTAssertFalse(history.canUndo)
            XCTAssertTrue(history.canRedo)
            XCTAssertEqual(store.shapes(for: "unplugged"), [first])
            XCTAssertTrue(store.shapes(for: "active").isEmpty)
            history.undo()
            XCTAssertEqual(store.shapes(for: "unplugged"), [first])
        }
    }

    // contract: C-HIST-3
    func testClearCanBeUndoneAgainAfterRedo() async {
        await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            let first = shape()
            let second = shape()
            history.execute(CommitShapeCommand(store: store, displayID: "A", shape: first))
            history.execute(CommitShapeCommand(store: store, displayID: "B", shape: second))
            history.execute(ClearAllCommand(store: store))
            XCTAssertFalse(store.hasAnyShapes)
            history.undo()
            XCTAssertEqual(store.shapes(for: "A"), [first])
            XCTAssertEqual(store.shapes(for: "B"), [second])
            history.redo()
            XCTAssertFalse(store.hasAnyShapes)
            history.undo()
            XCTAssertEqual(store.shapes(for: "A"), [first])
            XCTAssertEqual(store.shapes(for: "B"), [second])
        }
    }

    // contract: C-HIST-7,C-HIST-8
    func testPerDisplayDepthAndModeChange() async {
        await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            history.setPerDisplay(true)
            let first = shape()
            history.execute(CommitShapeCommand(store: store, displayID: "A", shape: first))
            let other = shape()
            history.execute(CommitShapeCommand(store: store, displayID: "B", shape: other))
            for _ in 0..<200 {
                history.execute(CommitShapeCommand(store: store, displayID: "A", shape: shape()))
            }
            for _ in 0..<200 { history.undo(displayID: "A") }
            XCTAssertEqual(store.shapes(for: "A"), [first])
            XCTAssertFalse(history.canUndo(for: "A"))
            XCTAssertTrue(history.canUndo(for: "B"))
            XCTAssertTrue(history.canRedo(for: "A"))
            history.setPerDisplay(true)
            XCTAssertTrue(history.canRedo(for: "A"))
            history.setPerDisplay(false)
            XCTAssertFalse(history.canUndo)
            XCTAssertFalse(history.canRedo)
            XCTAssertEqual(store.shapes(for: "A"), [first])
            XCTAssertEqual(store.shapes(for: "B"), [other])
        }
    }

    func testObservationNotifiesForHistoryAndCanvasChanges() async {
        let canvasChanged = expectation(description: "canvas changed")
        let historyChanged = expectation(description: "history changed")
        await MainActor.run {
            let store = DisplayCanvasStore()
            let history = UndoCoordinator()
            withObservationTracking {
                _ = store.shapes(for: "A")
            } onChange: {
                canvasChanged.fulfill()
            }
            withObservationTracking {
                _ = history.canUndo
            } onChange: {
                historyChanged.fulfill()
            }
            history.execute(CommitShapeCommand(store: store, displayID: "A", shape: shape()))
        }
        await fulfillment(of: [canvasChanged, historyChanged], timeout: 1)
    }

    private func shape(_ id: UUID = UUID()) -> Shape {
        .rectangle(id: id,
                   style: Style.make(color: Swatches.all[0], opacity: 1, weight: 4, fontSize: 24),
                   bounds: Rect2(x: 0, y: 0, width: 1, height: 1))
    }
}

private struct HistoryVectors: Decodable {
    struct Sequence: Decodable {
        struct Step: Decodable {
            let op: String
            let display, id, target: String?
        }
        let name: String
        let perDisplayUndo: Bool?
        let steps: [Step]
        let after: [[String: [String]]]
    }
    let sequences: [Sequence]
}
