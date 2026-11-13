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
