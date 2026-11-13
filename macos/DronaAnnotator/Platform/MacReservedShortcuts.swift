import DronaCore

enum MacReservedShortcuts {
    static func contains(_ combo: KeyCombo) -> Bool {
        combo.modifiers == .cmd && [.q, .space, .tab].contains(combo.key)
    }
}
