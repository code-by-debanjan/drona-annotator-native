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
public final class DeleteShapeCommand: HistoryCommand {
    private let store: DisplayCanvasStore
    private let displayID: String
    private let shape: Shape
    private let index: Int

    public init(store: DisplayCanvasStore, displayID: String, shape: Shape, index: Int) {
        self.store = store
        self.displayID = displayID
        self.shape = shape
        self.index = index
    }

    public var displayIDs: Set<String> { [displayID] }
    public func apply() { store.remove(id: shape.id, from: displayID) }
    public func revert() { store.insert(shape, at: index, in: displayID) }
}

@MainActor
public final class ErasePixelsCommand: HistoryCommand {
    private let store: DisplayCanvasStore
    private let displayID: String
    private let before: [Shape]
    private let after: [Shape]

    public init(store: DisplayCanvasStore, displayID: String, before: [Shape], after: [Shape]) {
        precondition(before.map(\.id) == after.map(\.id), "Erased shapes must retain their identities")
        self.store = store
        self.displayID = displayID
        self.before = before
        self.after = after
    }

    public var displayIDs: Set<String> { [displayID] }
    public func apply() { after.forEach { store.replace($0, in: displayID) } }
    public func revert() { before.forEach { store.replace($0, in: displayID) } }
}

@MainActor
public final class ReplaceShapeCommand: HistoryCommand {
    private let store: DisplayCanvasStore
    private let displayID: String
    private let before: Shape
    private let after: Shape

    public init(store: DisplayCanvasStore, displayID: String, before: Shape, after: Shape) {
        precondition(before.id == after.id, "Replacement must retain the shape identity")
        self.store = store
        self.displayID = displayID
        self.before = before
        self.after = after
    }

    public var displayIDs: Set<String> { [displayID] }
    public func apply() { store.replace(after, in: displayID) }
    public func revert() { store.replace(before, in: displayID) }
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
