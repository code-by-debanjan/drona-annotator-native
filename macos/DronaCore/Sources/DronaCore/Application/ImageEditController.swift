import Foundation
import Observation

@MainActor @Observable
public final class ImageEditController {
    public private(set) var selectedID: UUID?
    private var before: BoardImage?
    private var origin = Vec2(x: 0, y: 0)
    private var handle: ImageHandle = .none

    public init() {}
    public var isDragging: Bool { before != nil }

    public func select(_ id: UUID?) { selectedID = id }

    public func clear() {
        before = nil
        selectedID = nil
    }

    @discardableResult
    public func pointerDown(images: [BoardImage], point: Vec2) -> Bool {
        guard before == nil else { return false }
        if let selected = images.first(where: { $0.id == selectedID }) {
            let handle = ImageGeometry.hitHandle(selected.bounds, point: point)
            if handle != .none {
                begin(selected, point: point, handle: handle)
                return true
            }
        }
        if let image = images.reversed().first(where: { ImageGeometry.contains($0.bounds, point: point) }) {
            selectedID = image.id
            begin(image, point: point, handle: .none)
            return true
        }
        clear()
        return false
    }

    public func pointerMove(_ point: Vec2, boardWidth: Double, boardHeight: Double) -> BoardImage? {
        guard let before else { return nil }
        let bounds: Rect2
        if handle == .none {
            bounds = ImageGeometry.clampMove(before.bounds,
                                             delta: Vec2(x: point.x - origin.x, y: point.y - origin.y),
                                             boardWidth: boardWidth, boardHeight: boardHeight)
        } else {
            bounds = ImageGeometry.resize(before.bounds, handle: handle, pointer: point)
        }
        return before.replacingBounds(bounds)
    }

    public func pointerUp(_ point: Vec2, boardWidth: Double, boardHeight: Double) -> (before: BoardImage, after: BoardImage)? {
        guard let before, let after = pointerMove(point, boardWidth: boardWidth, boardHeight: boardHeight) else {
            return nil
        }
        self.before = nil
        return (before, after)
    }

    public func cancel() -> BoardImage? {
        let original = before
        before = nil
        return original
    }

    private func begin(_ image: BoardImage, point: Vec2, handle: ImageHandle) {
        before = image
        origin = point
        self.handle = handle
    }
}
