import Carbon.HIToolbox
import AppKit
import DronaCore

enum KeyCodeMap {
    static func combo(for event: NSEvent) -> KeyCombo? {
        guard let key = KeyCode.allCases.first(where: { code(for: $0) == UInt32(event.keyCode) }) else {
            return nil
        }
        let flags = event.modifierFlags.intersection(.deviceIndependentFlagsMask)
        var modifiers: ModifierKeys = []
        if flags.contains(.control) { modifiers.insert(.ctrl) }
        if flags.contains(.shift) { modifiers.insert(.shift) }
        if flags.contains(.option) { modifiers.insert(.alt) }
        if flags.contains(.command) { modifiers.insert(.cmd) }
        return KeyCombo(modifiers: modifiers, key: key)
    }

    static func code(for key: KeyCode) -> UInt32 {
        switch key {
        case .a: UInt32(kVK_ANSI_A)
        case .b: UInt32(kVK_ANSI_B)
        case .c: UInt32(kVK_ANSI_C)
        case .d: UInt32(kVK_ANSI_D)
        case .e: UInt32(kVK_ANSI_E)
        case .f: UInt32(kVK_ANSI_F)
        case .g: UInt32(kVK_ANSI_G)
        case .h: UInt32(kVK_ANSI_H)
        case .i: UInt32(kVK_ANSI_I)
        case .j: UInt32(kVK_ANSI_J)
        case .k: UInt32(kVK_ANSI_K)
        case .l: UInt32(kVK_ANSI_L)
        case .m: UInt32(kVK_ANSI_M)
        case .n: UInt32(kVK_ANSI_N)
        case .o: UInt32(kVK_ANSI_O)
        case .p: UInt32(kVK_ANSI_P)
        case .q: UInt32(kVK_ANSI_Q)
        case .r: UInt32(kVK_ANSI_R)
        case .s: UInt32(kVK_ANSI_S)
        case .t: UInt32(kVK_ANSI_T)
        case .u: UInt32(kVK_ANSI_U)
        case .v: UInt32(kVK_ANSI_V)
        case .w: UInt32(kVK_ANSI_W)
        case .x: UInt32(kVK_ANSI_X)
        case .y: UInt32(kVK_ANSI_Y)
        case .z: UInt32(kVK_ANSI_Z)
        case .digit0: UInt32(kVK_ANSI_0)
        case .digit1: UInt32(kVK_ANSI_1)
        case .digit2: UInt32(kVK_ANSI_2)
        case .digit3: UInt32(kVK_ANSI_3)
        case .digit4: UInt32(kVK_ANSI_4)
        case .digit5: UInt32(kVK_ANSI_5)
        case .digit6: UInt32(kVK_ANSI_6)
        case .digit7: UInt32(kVK_ANSI_7)
        case .digit8: UInt32(kVK_ANSI_8)
        case .digit9: UInt32(kVK_ANSI_9)
        case .escape: UInt32(kVK_Escape)
        case .delete: UInt32(kVK_Delete)
        case .comma: UInt32(kVK_ANSI_Comma)
        case .tab: UInt32(kVK_Tab)
        case .space: UInt32(kVK_Space)
        case .f1: UInt32(kVK_F1)
        case .f2: UInt32(kVK_F2)
        case .f3: UInt32(kVK_F3)
        case .f4: UInt32(kVK_F4)
        case .f5: UInt32(kVK_F5)
        case .f6: UInt32(kVK_F6)
        case .f7: UInt32(kVK_F7)
        case .f8: UInt32(kVK_F8)
        case .f9: UInt32(kVK_F9)
        case .f10: UInt32(kVK_F10)
        case .f11: UInt32(kVK_F11)
        case .f12: UInt32(kVK_F12)
        case .f13: UInt32(kVK_F13)
        case .f14: UInt32(kVK_F14)
        case .f15: UInt32(kVK_F15)
        case .f16: UInt32(kVK_F16)
        case .f17: UInt32(kVK_F17)
        case .f18: UInt32(kVK_F18)
        case .f19: UInt32(kVK_F19)
        case .f20: UInt32(kVK_F20)
        }
    }

    static func modifiers(for modifiers: ModifierKeys) -> UInt32? {
        let supported: ModifierKeys = [.ctrl, .shift, .alt, .cmd]
        guard modifiers.subtracting(supported).isEmpty else { return nil }
        var result: UInt32 = 0
        if modifiers.contains(.ctrl) { result |= UInt32(controlKey) }
        if modifiers.contains(.shift) { result |= UInt32(shiftKey) }
        if modifiers.contains(.alt) { result |= UInt32(optionKey) }
        if modifiers.contains(.cmd) { result |= UInt32(cmdKey) }
        return result
    }
}
