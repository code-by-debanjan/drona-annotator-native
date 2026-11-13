import Observation

@MainActor @Observable
public final class ShortcutMap {
    public private(set) var bindings: [AppAction: KeyCombo]

    public init(defaults: [AppAction: KeyCombo] = DefaultShortcuts.macOS) {
        bindings = defaults
    }

    public func get(_ action: AppAction) -> KeyCombo? {
        bindings[action]
    }

    public func set(_ action: AppAction, combo: KeyCombo?) {
        bindings[action] = combo
    }

    public func resetToDefaults(_ defaults: [AppAction: KeyCombo] = DefaultShortcuts.macOS) {
        bindings = defaults
    }
}

public enum ShortcutScopes {
    public static func scope(for action: AppAction) -> HotkeyScope {
        switch action {
        case .quickAnnotate, .toggleClickThrough, .focusToolbar: .always
        default: .drawing
        }
    }
}

public enum ShortcutValidationResult: Equatable, Sendable {
    case ok
    case duplicate(AppAction)
    case reserved
    case invalid
}

public enum ShortcutValidator {
    @MainActor
    public static func validate(_ action: AppAction, combo: KeyCombo, map: ShortcutMap,
                                isReserved: (KeyCombo) -> Bool) -> ShortcutValidationResult {
        let validModifiers: ModifierKeys = [.ctrl, .shift, .alt, .cmd, .win]
        guard combo.modifiers.subtracting(validModifiers).isEmpty else { return .invalid }
        if isReserved(combo) { return .reserved }
        for other in AppAction.allCases where other != action && map.get(other) == combo {
            return .duplicate(other)
        }
        return .ok
    }
}
