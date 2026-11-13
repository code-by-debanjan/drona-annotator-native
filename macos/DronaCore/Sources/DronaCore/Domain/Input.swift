import Foundation

public enum AppAction: String, Codable, CaseIterable, Sendable {
    case toolArrow = "ToolArrow", toolRectangle = "ToolRectangle", toolEllipse = "ToolEllipse"
    case toolPen = "ToolPen", toolText = "ToolText", toolSelect = "ToolSelect"
    case deleteSelected = "DeleteSelected"
    case selectColor1 = "SelectColor1", selectColor2 = "SelectColor2", selectColor3 = "SelectColor3", selectColor4 = "SelectColor4"
    case selectColor5 = "SelectColor5", selectColor6 = "SelectColor6", selectColor7 = "SelectColor7", selectColor8 = "SelectColor8"
    case undo = "Undo", redo = "Redo", clearAll = "ClearAll", toggleLayout = "ToggleLayout"
    case toggleFrozenBackground = "ToggleFrozenBackground", refreshBackground = "RefreshBackground"
    case exitDrawing = "ExitDrawing", toggleClickThrough = "ToggleClickThrough"
    case quickAnnotate = "QuickAnnotate", openSettings = "OpenSettings", focusToolbar = "FocusToolbar"
}

public enum KeyCode: String, Codable, CaseIterable, Sendable {
    case a = "A", b = "B", c = "C", d = "D", e = "E", f = "F", g = "G", h = "H", i = "I"
    case j = "J", k = "K", l = "L", m = "M", n = "N", o = "O", p = "P", q = "Q", r = "R"
    case s = "S", t = "T", u = "U", v = "V", w = "W", x = "X", y = "Y", z = "Z"
    case digit0 = "0", digit1 = "1", digit2 = "2", digit3 = "3", digit4 = "4"
    case digit5 = "5", digit6 = "6", digit7 = "7", digit8 = "8", digit9 = "9"
    case escape = "Esc", delete = "Delete", comma = ",", tab = "Tab", space = "Space"
    case f1 = "F1", f2 = "F2", f3 = "F3", f4 = "F4", f5 = "F5", f6 = "F6", f7 = "F7", f8 = "F8"
    case f9 = "F9", f10 = "F10", f11 = "F11", f12 = "F12", f13 = "F13", f14 = "F14", f15 = "F15"
    case f16 = "F16", f17 = "F17", f18 = "F18", f19 = "F19", f20 = "F20"
}

public struct ModifierKeys: OptionSet, Codable, Hashable, Sendable {
    public let rawValue: UInt8
    public init(rawValue: UInt8) { self.rawValue = rawValue }
    public static let ctrl = ModifierKeys(rawValue: 1 << 0)
    public static let shift = ModifierKeys(rawValue: 1 << 1)
    public static let alt = ModifierKeys(rawValue: 1 << 2)
    public static let cmd = ModifierKeys(rawValue: 1 << 3)
    public static let win = ModifierKeys(rawValue: 1 << 4)
}

public enum KeyComboError: Error, Equatable {
    case invalid(String)
}

public struct KeyCombo: Codable, Equatable, Hashable, Sendable, CustomStringConvertible {
    public let modifiers: ModifierKeys
    public let key: KeyCode

    public init(modifiers: ModifierKeys = [], key: KeyCode) {
        self.modifiers = modifiers
        self.key = key
    }

    public init(from decoder: Decoder) throws {
        let container = try decoder.singleValueContainer()
        let text = try container.decode(String.self)
        do {
            self = try Self.parse(text)
        } catch {
            throw DecodingError.dataCorruptedError(in: container, debugDescription: "Invalid key combination: \(text)")
        }
    }

    public func encode(to encoder: Encoder) throws {
        var container = encoder.singleValueContainer()
        try container.encode(description)
    }

    public static func parse(_ text: String) throws -> KeyCombo {
        var modifiers: ModifierKeys = []
        var key: KeyCode?
        for token in text.split(separator: "+", omittingEmptySubsequences: false) {
            switch token {
            case "Ctrl": modifiers.insert(.ctrl)
            case "Shift": modifiers.insert(.shift)
            case "Alt": modifiers.insert(.alt)
            case "Cmd": modifiers.insert(.cmd)
            case "Win": modifiers.insert(.win)
            default:
                let value = token == "Del" ? KeyCode.delete : KeyCode(rawValue: String(token))
                guard key == nil, let value else { throw KeyComboError.invalid(text) }
                key = value
            }
        }
        guard let key else { throw KeyComboError.invalid(text) }
        return KeyCombo(modifiers: modifiers, key: key)
    }

    public var description: String {
        var parts: [String] = []
        if modifiers.contains(.ctrl) { parts.append("Ctrl") }
        if modifiers.contains(.cmd) { parts.append("Cmd") }
        if modifiers.contains(.shift) { parts.append("Shift") }
        if modifiers.contains(.alt) { parts.append("Alt") }
        if modifiers.contains(.win) { parts.append("Win") }
        parts.append(key.rawValue)
        return parts.joined(separator: "+")
    }
}

public enum DefaultShortcuts {
    public static let macOS: [AppAction: KeyCombo] = [
        .toolArrow: KeyCombo(key: .a), .toolRectangle: KeyCombo(key: .r),
        .toolEllipse: KeyCombo(key: .c), .toolPen: KeyCombo(key: .p), .toolText: KeyCombo(key: .t),
        .toolSelect: KeyCombo(key: .e),
        .selectColor1: KeyCombo(key: .digit1), .selectColor2: KeyCombo(key: .digit2),
        .selectColor3: KeyCombo(key: .digit3), .selectColor4: KeyCombo(key: .digit4),
        .undo: KeyCombo(modifiers: .cmd, key: .z),
        .redo: KeyCombo(modifiers: [.cmd, .shift], key: .z),
        .clearAll: KeyCombo(modifiers: [.cmd, .shift], key: .delete),
        .toggleLayout: KeyCombo(modifiers: [.cmd, .shift], key: .l),
        .exitDrawing: KeyCombo(key: .escape),
        .toggleClickThrough: KeyCombo(modifiers: [.cmd, .shift], key: .a),
        .openSettings: KeyCombo(modifiers: .cmd, key: .comma),
    ]
}
