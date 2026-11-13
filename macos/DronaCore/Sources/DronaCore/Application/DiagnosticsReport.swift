import Foundation

public enum DiagnosticCheck: String, CaseIterable, Sendable {
    case displayEnumeration = "Display enumeration"
    case settingsLoaded = "Settings loaded"
    case logReadable = "Log readable"
    case noticesAvailable = "Notices available"
}

public enum DiagnosticsReport {
    public static func build(version: String, build: String, os: OperatingSystemVersion,
                             displays: [DisplayInfo], logLines: [String],
                             checks: [DiagnosticCheck: Bool]) -> String {
        var lines = [
            "Drona Annotator diagnostics",
            "Version: \(safeVersion(version))",
            "Build: \(safeVersion(build))",
            "macOS: \(os.majorVersion).\(os.minorVersion).\(os.patchVersion)",
            "Display layout:"
        ]
        for (index, display) in displays.enumerated() {
            let bounds = display.bounds
            lines.append("  Display \(index + 1): \(bounds.x),\(bounds.y) \(bounds.width)x\(bounds.height), scale \(display.scale), primary \(display.isPrimary)")
        }
        lines.append("Self-check results:")
        for check in DiagnosticCheck.allCases {
            guard let passed = checks[check] else { continue }
            lines.append("  \(check.rawValue): \(passed ? "PASS" : "FAIL")")
        }
        lines.append("Recent log metadata (free-form messages omitted for privacy):")
        let formatter = ISO8601DateFormatter()
        let categories: Set<String> = ["startup", "settings", "hotkeys", "crash", "display", "overlay"]
        for line in logLines.suffix(100) {
            let fields = line.split(separator: " ", maxSplits: 3, omittingEmptySubsequences: true)
            guard fields.count == 4, let time = formatter.date(from: String(fields[0])),
                  ["[INFO]", "[WARN]", "[ERROR]"].contains(String(fields[1])),
                  fields[2].hasSuffix(":") else { continue }
            let category = String(fields[2].dropLast())
            let safeCategory = categories.contains(category) ? category : "other"
            lines.append("  \(formatter.string(from: time)) \(fields[1]) \(safeCategory): [message omitted]")
        }
        return lines.joined(separator: "\n") + "\n"
    }

    private static func safeVersion(_ value: String) -> String {
        let parts = value.split(separator: ".", omittingEmptySubsequences: false)
        guard !parts.isEmpty, parts.count <= 4, value.count <= 32,
              parts.allSatisfy({ !$0.isEmpty && $0.allSatisfy { $0.isASCII && $0.isNumber } }) else {
            return "[redacted]"
        }
        return value
    }
}
