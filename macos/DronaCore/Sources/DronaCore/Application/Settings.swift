import CoreFoundation
import Foundation

public struct ToolbarSettings: Codable, Equatable, Sendable {
    public var layout = "Horizontal"
    public var displayId = ""
    public var x = 24.0
    public var y = 90.0

    public init() {}
}

public struct ToolStyleSetting: Codable, Equatable, Sendable {
    public var weight: Double
    public var opacity: Double

    public init(weight: Double, opacity: Double) {
        self.weight = weight
        self.opacity = opacity
    }
}

public struct AppSettings: Codable, Equatable, Sendable {
    public var schemaVersion = 1
    public var tool = "Arrow"
    public var colorIndex = 0
    public var customColor: String?
    public var weight = 4.0
    public var fontSize = 24.0
    public var opacity = 1.0
    public var toolbar = ToolbarSettings()
    public var theme = "Light"
    public var frozenBackground = true
    public var liveBackground = false
    public var shapeSelectionEnabled = false
    public var perDisplayUndo = false
    public var boardColor = "#FFFFFF"
    public var eraserMode = "Shape"
    public var trayHintShown = false
    public var frozenBackgroundHintShown = false
    public var shortcuts: [String: String?] = [:]
    public var toolStyles: [String: ToolStyleSetting] = [:]

    public init() {}
}

public enum SettingsError: Error {
    case invalidDocument
    case invalidVersion
}

public enum SettingsMigrator {
    public static func decode(_ data: Data) throws -> AppSettings {
        guard var document = try JSONSerialization.jsonObject(with: data) as? [String: Any] else {
            throw SettingsError.invalidDocument
        }

        let version: Int
        if let value = document["schemaVersion"] {
            guard let number = value as? NSNumber, CFGetTypeID(number) != CFBooleanGetTypeID(),
                  number.doubleValue.rounded() == number.doubleValue, number.doubleValue >= 0,
                  number.doubleValue <= Double(Int32.max) else { throw SettingsError.invalidVersion }
            version = number.intValue
        } else {
            version = 0
        }
        if version == 0 {
            if document["fontSize"] == nil { document["fontSize"] = 24 }
            if document["frozenBackground"] == nil { document["frozenBackground"] = true }
            document["schemaVersion"] = 1
        }
        let defaultsData = try JSONEncoder().encode(AppSettings())
        guard let defaults = try JSONSerialization.jsonObject(with: defaultsData) as? [String: Any] else {
            throw SettingsError.invalidDocument
        }
        fillMissing(&document, defaults: defaults)
        if var styles = document["toolStyles"] as? [String: Any] {
            for (name, value) in styles {
                guard var style = value as? [String: Any] else { continue }
                if style["weight"] == nil {
                    style["weight"] = document[name.lowercased() == "text" ? "fontSize" : "weight"]
                }
                if style["opacity"] == nil { style["opacity"] = document["opacity"] }
                styles[name] = style
            }
            document["toolStyles"] = styles
        }
        let migrated = try JSONSerialization.data(withJSONObject: document)
        return try JSONDecoder().decode(AppSettings.self, from: migrated)
    }

    private static func fillMissing(_ object: inout [String: Any], defaults: [String: Any]) {
        for (key, value) in defaults {
            if object[key] == nil {
                object[key] = value
            } else if var child = object[key] as? [String: Any], let childDefaults = value as? [String: Any] {
                fillMissing(&child, defaults: childDefaults)
                object[key] = child
            }
        }

    }
}
