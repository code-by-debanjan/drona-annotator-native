import Foundation

public struct DisplayInfo: Codable, Equatable, Sendable {
    public let id: String
    public let name: String
    public let bounds: Rect2
    public let scale: Double
    public let isPrimary: Bool

    public init(id: String, name: String, bounds: Rect2, scale: Double, isPrimary: Bool) {
        self.id = id
        self.name = name
        self.bounds = bounds
        self.scale = scale
        self.isPrimary = isPrimary
    }
}
