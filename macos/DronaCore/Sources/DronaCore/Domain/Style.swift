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

    public static func custom(_ value: String) -> SwatchColor? {
        guard let hex = CustomColor.parse(value) else { return nil }
        return SwatchColor(name: "Custom", hex: hex, checkInk: CustomColor.checkInk(hex), defaultKey: nil, isCustom: true)
    }

    public static func resolve(index: Int, customColor: String?) -> SwatchColor {
        if all.indices.contains(index) { return all[index] }
        if index == 8, let value = customColor, let color = custom(value) { return color }
        return all[0]
    }
}

public enum CustomColor {
    public static func parse(_ value: String?) -> String? {
        guard var digits = value?.trimmingCharacters(in: .whitespacesAndNewlines), !digits.isEmpty else { return nil }
        if digits.hasPrefix("#") { digits.removeFirst() }
        if digits.utf8.count == 3 { digits = digits.map { String(repeating: String($0), count: 2) }.joined() }
        guard digits.utf8.count == 6, digits.utf8.allSatisfy({
            (48...57).contains($0) || (65...70).contains($0) || (97...102).contains($0)
        }) else { return nil }
        return "#" + digits.uppercased()
    }

    public static func checkInk(_ hex: String) -> String {
        precondition(parse(hex) != nil, "Invalid custom color")
        let background = luminance(hex)
        let dark = luminance("#1A1300")
        let white = luminance("#FFFFFF")
        func contrast(_ a: Double, _ b: Double) -> Double {
            (max(a, b) + 0.05) / (min(a, b) + 0.05)
        }
        return contrast(background, dark) >= contrast(background, white) ? "#1A1300" : "#FFFFFF"
    }

    private static func luminance(_ hex: String) -> Double {
        guard let normalized = parse(hex), let rgb = UInt32(normalized.dropFirst(), radix: 16) else {
            preconditionFailure("Invalid color for luminance")
        }
        func channel(_ byte: UInt32) -> Double {
            let value = Double(byte) / 255
            return value <= 0.03928 ? value / 12.92 : pow((value + 0.055) / 1.055, 2.4)
        }
        return 0.2126 * channel((rgb >> 16) & 255) + 0.7152 * channel((rgb >> 8) & 255) + 0.0722 * channel(rgb & 255)
    }
}

public struct Hsv: Equatable, Sendable {
    public let hue: Double
    public let saturation: Double
    public let value: Double

    public init?(hex: String) {
        guard let normalized = CustomColor.parse(hex), let rgb = UInt32(normalized.dropFirst(), radix: 16) else { return nil }
        let red = Double((rgb >> 16) & 255) / 255
        let green = Double((rgb >> 8) & 255) / 255
        let blue = Double(rgb & 255) / 255
        let high = max(red, green, blue)
        let delta = high - min(red, green, blue)
        var angle = 0.0
        if delta != 0 {
            if high == red { angle = ((green - blue) / delta).truncatingRemainder(dividingBy: 6) }
            else if high == green { angle = (blue - red) / delta + 2 }
            else { angle = (red - green) / delta + 4 }
        }
        hue = (angle * 60 + 360).truncatingRemainder(dividingBy: 360)
        saturation = high == 0 ? 0 : delta / high
        value = high
    }

    public var hex: String {
        let chroma = value * saturation
        let x = chroma * (1 - abs((hue / 60).truncatingRemainder(dividingBy: 2) - 1))
        let offset = value - chroma
        let channels: (Double, Double, Double)
        switch Int(hue / 60) {
        case 0: channels = (chroma, x, 0)
        case 1: channels = (x, chroma, 0)
        case 2: channels = (0, chroma, x)
        case 3: channels = (0, x, chroma)
        case 4: channels = (x, 0, chroma)
        default: channels = (chroma, 0, x)
        }
        func byte(_ component: Double) -> Int { Int(((component + offset) * 255).rounded(.toNearestOrEven)) }
        return String(format: "#%02X%02X%02X", byte(channels.0), byte(channels.1), byte(channels.2))
    }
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
