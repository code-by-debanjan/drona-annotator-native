public enum BackgroundStrategy: String, Sendable {
    case transparent = "Transparent"
    case frozen = "Frozen"
    case live = "Live"
    case board = "Board"
}

public enum BackgroundPolicy {
    public static func resolve(frozen: Bool, live: Bool, board: Bool, liveAvailable: Bool) -> BackgroundStrategy {
        if board { return .board }
        if live && liveAvailable { return .live }
        return frozen ? .frozen : .transparent
    }
}
