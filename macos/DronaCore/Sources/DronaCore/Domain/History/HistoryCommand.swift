import Foundation

@MainActor
public protocol HistoryCommand {
    var displayIDs: Set<String> { get }
    func apply()
    func revert()
}

@MainActor
public final class CommitShapeCommand: HistoryCommand {
    private let store: DisplayCanvasStore
    private let displayID: String
    private let shape: Shape

    public init(store: DisplayCanvasStore, displayID: String, shape: Shape) {
        self.store = store
        self.displayID = displayID
        self.shape = shape
    }

    public var displayIDs: Set<String> { [displayID] }
    public func apply() { store.add(shape, to: displayID) }
    public func revert() { store.remove(id: shape.id, from: displayID) }
}

@MainActor
public final class ClearAllCommand: HistoryCommand {
    private let store: DisplayCanvasStore
    private var snapshot: [String: [Shape]]?

    public init(store: DisplayCanvasStore) {
        self.store = store
    }

    public var displayIDs: Set<String> {
        Set((snapshot ?? store.snapshotAll()).filter { !$0.value.isEmpty }.keys)
    }

    public func apply() {
        snapshot = store.snapshotAll()
        store.clear()
    }

    public func revert() {
        if let snapshot {
            store.restoreAll(snapshot)
        }
    }
}

@MainActor
public final class ClearDisplayCommand: HistoryCommand {
    private let store: DisplayCanvasStore
    private let displayID: String
    private var snapshot: [Shape] = []

    public init(store: DisplayCanvasStore, displayID: String) {
        self.store = store
        self.displayID = displayID
    }

    public var displayIDs: Set<String> { [displayID] }

    public func apply() {
        snapshot = store.shapes(for: displayID)
        store.clear(displayID: displayID)
    }

    public func revert() {
        store.restore(snapshot, for: displayID)
    }
}
