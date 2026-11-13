import Observation

@MainActor @Observable
public final class UndoCoordinator {
    public static let maxDepth = 200
    private var undoStack: [any HistoryCommand] = []
    private var redoStack: [any HistoryCommand] = []
    public private(set) var perDisplay = false

    public init() {}

    public var canUndo: Bool { !undoStack.isEmpty }
    public var canRedo: Bool { !redoStack.isEmpty }

    public func canUndo(for displayID: String) -> Bool {
        perDisplay ? undoStack.contains { $0.displayIDs.contains(displayID) } : canUndo
    }

    public func canRedo(for displayID: String) -> Bool {
        perDisplay ? redoStack.contains { $0.displayIDs.contains(displayID) } : canRedo
    }

    public func setPerDisplay(_ enabled: Bool) {
        guard perDisplay != enabled else { return }
        perDisplay = enabled
        undoStack.removeAll()
        redoStack.removeAll()
    }

    public func execute(_ command: any HistoryCommand) {
        command.apply()
        record(applied: command)
    }

    public func record(applied command: any HistoryCommand) {
        undoStack.append(command)
        if perDisplay {
            let displayIDs = command.displayIDs
            redoStack.removeAll { !$0.displayIDs.isDisjoint(with: displayIDs) }
            for displayID in displayIDs {
                trim(displayID: displayID)
            }
        } else {
            redoStack.removeAll()
            if undoStack.count > Self.maxDepth {
                undoStack.removeFirst()
            }
        }
    }

    public func undo(displayID: String? = nil) {
        guard let index = index(in: undoStack, displayID: displayID) else { return }
        let command = undoStack.remove(at: index)
        command.revert()
        redoStack.append(command)
    }

    public func redo(displayID: String? = nil) {
        guard let index = index(in: redoStack, displayID: displayID) else { return }
        let command = redoStack.remove(at: index)
        command.apply()
        undoStack.append(command)
    }

    private func index(in stack: [any HistoryCommand], displayID: String?) -> Int? {
        if !perDisplay {
            return stack.indices.last
        }
        guard let displayID else { return nil }
        return stack.lastIndex { $0.displayIDs.contains(displayID) }
    }

    private func trim(displayID: String) {
        let excess = undoStack.filter { $0.displayIDs.contains(displayID) }.count - Self.maxDepth
        guard excess > 0 else { return }
        var remaining = excess
        undoStack.removeAll { command in
            guard remaining > 0, command.displayIDs.contains(displayID) else { return false }
            remaining -= 1
            return true
        }
    }
}
