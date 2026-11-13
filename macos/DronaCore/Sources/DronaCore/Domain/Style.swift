import Foundation

public struct SwatchColor: Codable, Equatable, Sendable {
    public let name: String
    public let hex: String
    public let checkInk: String
    public let defaultKey: String?
    public let isCustom: Bool

    public init(name: String, hex: String, checkInk: String, defaultKey: String?, isCustom: Bool = false) {
        self.name = name
        self.hex = hex
        self.checkInk = checkInk
        self.defaultKey = defaultKey
        self.isCustom = isCustom
    }
}

public enum Swatches {
    public static let all: [SwatchColor] = [
        SwatchColor(name: "Red", hex: "#D40007", checkInk: "#FFFFFF", defaultKey: "1"),
        SwatchColor(name: "Orange", hex: "#C54B00", checkInk: "#FFFFFF", defaultKey: "2"),
        SwatchColor(name: "Yellow", hex: "#FEE000", checkInk: "#1A1300", defaultKey: "3"),
        SwatchColor(name: "Green", hex: "#2A7350", checkInk: "#FFFFFF", defaultKey: "4"),
    ]
}

public struct Style: Codable, Equatable, Sendable {
    public let color: SwatchColor
    public let opacity: Double
    public let weight: Double
    public let fontSize: Double

    public static func make(color: SwatchColor, opacity: Double, weight: Double, fontSize: Double) -> Style {
        Style(color: color,
              opacity: min(max(opacity, 0.1), 1),
              weight: min(max(weight.rounded(.toNearestOrEven), 1), 20),
              fontSize: min(max(fontSize.rounded(.toNearestOrEven), 14), 72))
    }
}
