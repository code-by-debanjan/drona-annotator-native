import Carbon.HIToolbox
import Foundation

final class Hotkey {
    private var eventHandler: EventHandlerRef?
    private var hotkey: EventHotKeyRef?
    private let callback: () -> Void

    init(callback: @escaping () -> Void) throws {
        self.callback = callback
        var type = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed))
        let status = InstallEventHandler(GetApplicationEventTarget(), { _, event, context in
            guard let event, let context else { return OSStatus(eventNotHandledErr) }
            var identifier = EventHotKeyID()
            let result = GetEventParameter(event, EventParamName(kEventParamDirectObject), EventParamType(typeEventHotKeyID),
                                           nil, MemoryLayout<EventHotKeyID>.size, nil, &identifier)
            guard result == noErr, identifier.signature == 0x44524E41, identifier.id == 1 else {
                return OSStatus(eventNotHandledErr)
            }
            let owner = Unmanaged<Hotkey>.fromOpaque(context).takeUnretainedValue()
            DispatchQueue.main.async { owner.callback() }
            return noErr
        }, 1, &type, Unmanaged.passUnretained(self).toOpaque(), &eventHandler)
        guard status == noErr else { throw HotkeyError.install(status) }
        let registerStatus = RegisterEventHotKey(UInt32(kVK_ANSI_A), UInt32(controlKey | shiftKey),
                                                 EventHotKeyID(signature: 0x44524E41, id: 1),
                                                 GetApplicationEventTarget(), 0, &hotkey)
        guard registerStatus == noErr, hotkey != nil else {
            if let eventHandler { RemoveEventHandler(eventHandler) }
            eventHandler = nil
            throw HotkeyError.register(registerStatus)
        }
    }

    deinit {
        if let hotkey { UnregisterEventHotKey(hotkey) }
        if let eventHandler { RemoveEventHandler(eventHandler) }
    }
}

enum HotkeyError: Error {
    case install(OSStatus)
    case register(OSStatus)
}
