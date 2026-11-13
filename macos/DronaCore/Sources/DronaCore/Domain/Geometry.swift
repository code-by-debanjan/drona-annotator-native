import Foundation

public struct Vec2: Codable, Equatable, Sendable {
    public let x: Double
    public let y: Double

    public init(x: Double, y: Double) {
        self.x = x
        self.y = y
    }
}

public struct Rect2: Codable, Equatable, Sendable {
    public let x: Double
    public let y: Double
    public let width: Double
    public let height: Double

    public init(x: Double, y: Double, width: Double, height: Double) {
        self.x = x
        self.y = y
        self.width = width
        self.height = height
    }

    public static func fromPoints(_ a: Vec2, _ b: Vec2) -> Rect2 {
        Rect2(x: min(a.x, b.x), y: min(a.y, b.y), width: abs(a.x - b.x), height: abs(a.y - b.y))
    }
}

public enum GeometryConstants {
    public static let arrowLengthPerWeight = 3.5
    public static let arrowLengthBase = 8.0
    public static let arrowHalfAngleDegrees = 28.0
    public static let penMinimumDistance = 1.5
}

public struct ArrowHead: Equatable, Sendable {
    public let headLength: Double
    public let pointA: Vec2
    public let pointB: Vec2
    public let shaftEnd: Vec2
}

public enum ArrowGeometry {
    public static func compute(start: Vec2, end: Vec2, weight: Double) -> ArrowHead {
        let length = GeometryConstants.arrowLengthPerWeight * weight + GeometryConstants.arrowLengthBase
        let backAngle = atan2(end.y - start.y, end.x - start.x) + .pi
        let halfAngle = GeometryConstants.arrowHalfAngleDegrees * .pi / 180
        let a = Vec2(x: end.x + length * cos(backAngle + halfAngle),
                     y: end.y + length * sin(backAngle + halfAngle))
        let b = Vec2(x: end.x + length * cos(backAngle - halfAngle),
                     y: end.y + length * sin(backAngle - halfAngle))
        return ArrowHead(headLength: length, pointA: a, pointB: b,
                         shaftEnd: Vec2(x: (a.x + b.x) / 2, y: (a.y + b.y) / 2))
    }
}

public struct PenSegment: Equatable, Sendable {
    public let control: Vec2
    public let end: Vec2
}

public struct SmoothedPath: Equatable, Sendable {
    public let keptPoints: [Vec2]
    public let start: Vec2?
    public let segments: [PenSegment]
    public let lineTo: Vec2?
}

public enum PenSmoothing {
    public static func smooth(_ points: [Vec2], minDistance: Double = GeometryConstants.penMinimumDistance) -> SmoothedPath {
        guard let first = points.first else {
            return SmoothedPath(keptPoints: [], start: nil, segments: [], lineTo: nil)
        }
        var kept = [first]
        for point in points.dropFirst() {
            let last = kept[kept.count - 1]
            if hypot(point.x - last.x, point.y - last.y) >= minDistance {
                kept.append(point)
            }
        }
        guard kept.count >= 2 else {
            return SmoothedPath(keptPoints: kept, start: first, segments: [], lineTo: nil)
        }
        var segments: [PenSegment] = []
        if kept.count > 2 {
            for index in 1..<(kept.count - 1) {
                let point = kept[index]
                let next = kept[index + 1]
                segments.append(PenSegment(control: point,
                                           end: Vec2(x: (point.x + next.x) / 2, y: (point.y + next.y) / 2)))
            }
        }
        return SmoothedPath(keptPoints: kept, start: first, segments: segments, lineTo: kept.last)
    }
}
