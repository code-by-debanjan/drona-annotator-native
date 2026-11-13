import Foundation

public enum Shape: Codable, Equatable, Sendable {
    case arrow(id: UUID, style: Style, start: Vec2, end: Vec2)
    case rectangle(id: UUID, style: Style, bounds: Rect2)
    case ellipse(id: UUID, style: Style, bounds: Rect2)
    case pen(id: UUID, style: Style, points: [Vec2])
    case text(id: UUID, style: Style, position: Vec2, text: String)

    public var id: UUID {
        switch self {
        case .arrow(let id, _, _, _), .rectangle(let id, _, _), .ellipse(let id, _, _),
             .pen(let id, _, _), .text(let id, _, _, _):
            return id
        }
    }

    public var style: Style {
        switch self {
        case .arrow(_, let style, _, _), .rectangle(_, let style, _), .ellipse(_, let style, _),
             .pen(_, let style, _), .text(_, let style, _, _):
            return style
        }
    }
}
