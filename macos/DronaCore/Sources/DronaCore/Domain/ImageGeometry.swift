import Foundation

public enum ImageHandle: String, Sendable {
    case none = "None", topLeft = "TopLeft", topRight = "TopRight"
    case bottomLeft = "BottomLeft", bottomRight = "BottomRight"
}

public enum ImageGeometry {
    public static let fitFraction = 0.6
    public static let minSide = 24.0
    public static let maxSide = 8000.0
    public static let minVisible = 24.0
    public static let handleSize = 10.0
    public static let handleHit = 14.0
    public static let cascadeOffset = 24.0

    public static func place(naturalWidth: Double, naturalHeight: Double,
                             boardWidth: Double, boardHeight: Double) -> Rect2 {
        precondition(naturalWidth > 0 && naturalHeight > 0 && boardWidth > 0 && boardHeight > 0)
        let scale = min(1, boardWidth * fitFraction / naturalWidth, boardHeight * fitFraction / naturalHeight)
        let width = naturalWidth * scale
        let height = naturalHeight * scale
        return Rect2(x: (boardWidth - width) / 2, y: (boardHeight - height) / 2, width: width, height: height)
    }

    public static func clampMove(_ rect: Rect2, delta: Vec2, boardWidth: Double, boardHeight: Double) -> Rect2 {
        precondition(boardWidth > 0 && boardHeight > 0 && rect.width > 0 && rect.height > 0)
        let visibleWidth = min(minVisible, boardWidth, rect.width)
        let visibleHeight = min(minVisible, boardHeight, rect.height)
        return Rect2(x: min(max(rect.x + delta.x, visibleWidth - rect.width), boardWidth - visibleWidth),
                     y: min(max(rect.y + delta.y, visibleHeight - rect.height), boardHeight - visibleHeight),
                     width: rect.width, height: rect.height)
    }

    public static func resize(_ rect: Rect2, handle: ImageHandle, pointer: Vec2) -> Rect2 {
        guard handle != .none, rect.width > 0, rect.height > 0 else { return rect }
        let right = handle == .topRight || handle == .bottomRight
        let bottom = handle == .bottomLeft || handle == .bottomRight
        let anchorX = right ? rect.x : rect.x + rect.width
        let anchorY = bottom ? rect.y : rect.y + rect.height
        let width = max(0, (right ? 1 : -1) * (pointer.x - anchorX))
        let height = max(0, (bottom ? 1 : -1) * (pointer.y - anchorY))
        let minimumScale = minSide / min(rect.width, rect.height)
        let maximumScale = max(minimumScale, maxSide / max(rect.width, rect.height))
        let scale = min(max(max(width / rect.width, height / rect.height), minimumScale), maximumScale)
        let newWidth = rect.width * scale
        let newHeight = rect.height * scale
        return Rect2(x: right ? anchorX : anchorX - newWidth, y: bottom ? anchorY : anchorY - newHeight,
                     width: newWidth, height: newHeight)
    }

    public static func hitHandle(_ rect: Rect2, point: Vec2) -> ImageHandle {
        func near(_ x: Double, _ y: Double) -> Bool {
            abs(point.x - x) <= handleHit / 2 && abs(point.y - y) <= handleHit / 2
        }
        if near(rect.x, rect.y) { return .topLeft }
        if near(rect.x + rect.width, rect.y) { return .topRight }
        if near(rect.x, rect.y + rect.height) { return .bottomLeft }
        if near(rect.x + rect.width, rect.y + rect.height) { return .bottomRight }
        return .none
    }

    public static func contains(_ rect: Rect2, point: Vec2) -> Bool {
        point.x >= rect.x && point.x <= rect.x + rect.width &&
            point.y >= rect.y && point.y <= rect.y + rect.height
    }
}
