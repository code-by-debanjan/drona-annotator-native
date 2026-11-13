import AppKit

enum ThemeMode: String {
    case system = "System"
    case light = "Light"
    case dark = "Dark"
}

@MainActor
enum ThemeService {
    static func apply(_ mode: ThemeMode, to application: NSApplication) {
        switch mode {
        case .system: application.appearance = nil
        case .light: application.appearance = NSAppearance(named: .aqua)
        case .dark: application.appearance = NSAppearance(named: .darkAqua)
        }
    }
}
