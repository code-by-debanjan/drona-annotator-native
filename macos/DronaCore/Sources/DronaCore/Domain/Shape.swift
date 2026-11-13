import Foundation

public enum EraserMode: String, Codable, Sendable {
    case shape = "Shape"
    case pixel = "Pixel"
}

public struct ErasedSegment: Codable, Equatable, Sendable {
    public let start: Vec2
    public let end: Vec2
    public let radius: Double

    public init(start: Vec2, end: Vec2, radius: Double) {
        precondition(radius.isFinite && radius > 0, "Invalid eraser radius")
        self.start = start
        self.end = end
        self.radius = radius
    }
}

public indirect enum Shape: Codable, Equatable, Sendable {
    case arrow(id: UUID, style: Style, start: Vec2, end: Vec2)
    case rectangle(id: UUID, style: Style, bounds: Rect2)
    case ellipse(id: UUID, style: Style, bounds: Rect2)
    case pen(id: UUID, style: Style, points: [Vec2])
    case text(id: UUID, style: Style, position: Vec2, text: String)
    case image(BoardImage)
    case erased(original: Shape, segments: [ErasedSegment])

    public var id: UUID {
        switch self {
        case .arrow(let id, _, _, _), .rectangle(let id, _, _), .ellipse(let id, _, _),
             .pen(let id, _, _), .text(let id, _, _, _):
            return id
        case .erased(let original, _):
            return original.id
        case .image(let image):
            return image.id
        }
    }

    public var style: Style {
        switch self {
        case .arrow(_, let style, _, _), .rectangle(_, let style, _), .ellipse(_, let style, _),
             .pen(_, let style, _), .text(_, let style, _, _):
            return style
        case .erased(let original, _):
            return original.style
        case .image:
            return Style.make(color: Swatches.all[0], opacity: 1, weight: 1, fontSize: 14)
        }
    }

    public var original: Shape {
        if case .erased(let shape, _) = self { return shape.original }
        return self
    }

    public var erasedSegments: [ErasedSegment] {
        if case .erased(let shape, let segments) = self { return shape.erasedSegments + segments }
        return []
    }

    public func addingErasedSegments(_ segments: [ErasedSegment]) -> Shape {
        guard !segments.isEmpty else { return self }
        return .erased(original: original, segments: erasedSegments + segments)
    }
}
