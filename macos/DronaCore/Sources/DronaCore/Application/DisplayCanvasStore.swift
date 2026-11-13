import Foundation
import Observation

@MainActor @Observable
public final class DisplayCanvasStore {
    private var byDisplay: [String: [Shape]] = [:]

    public init() {}

    public var hasAnyShapes: Bool {
        byDisplay.values.contains { !$0.isEmpty }
    }

    public func shapes(for displayID: String) -> [Shape] {
        byDisplay[displayID] ?? []
    }

    public func add(_ shape: Shape, to displayID: String) {
        byDisplay[displayID, default: []].append(shape)
    }

    public func insert(_ shape: Shape, at index: Int, in displayID: String) {
        precondition(index >= 0 && index <= shapes(for: displayID).count, "Invalid shape index")
        byDisplay[displayID, default: []].insert(shape, at: index)
    }

    public func replace(_ shape: Shape, in displayID: String) {
        guard let index = byDisplay[displayID]?.firstIndex(where: { $0.id == shape.id }) else {
            preconditionFailure("Cannot replace a missing shape")
        }
        byDisplay[displayID]?[index] = shape
    }

    public func remove(id: UUID, from displayID: String) {
        byDisplay[displayID]?.removeAll { $0.id == id }
    }

    public func clear() {
        byDisplay.removeAll()
    }

    public func clear(displayID: String) {
        byDisplay[displayID] = []
    }

    public func restore(_ shapes: [Shape], for displayID: String) {
        byDisplay[displayID] = shapes
    }

    public func snapshotAll() -> [String: [Shape]] {
        byDisplay
    }

    public func restoreAll(_ snapshot: [String: [Shape]]) {
        byDisplay = snapshot
    }
}
