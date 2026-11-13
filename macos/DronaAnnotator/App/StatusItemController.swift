import AppKit
import DronaCore

@MainActor
final class StatusItemController: NSObject, TrayHosting {
    var onAction: ((TrayAction) -> Void)?
    private let item = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
    private var menu = NSMenu()

    override init() {
        super.init()
        if let button = item.button {
            if let image = NSImage(systemSymbolName: "pencil.tip.crop.circle", accessibilityDescription: "Drona Annotator") {
                image.isTemplate = true
                button.image = image
            } else {
                NSLog("Could not load the menu-bar symbol")
                button.title = "D"
            }
            button.toolTip = "Drona Annotator"
            button.target = self
            button.action = #selector(statusClicked(_:))
            button.sendAction(on: [.leftMouseUp, .rightMouseUp])
        } else {
            NSLog("Could not create the menu-bar button")
        }
    }

    func setMenu(_ actions: [TrayAction]) {
        let menu = NSMenu()
        for action in actions {
            let title: String
            switch action {
            case .quickAnnotate: title = "Quick Annotate"
            case .showToolbar: title = "Show toolbar"
            case .focusToolbar: title = "Focus toolbar"
            case .settings: title = "Settings"
            case .about: title = "About"
            case .quit: title = "Quit"
            }
            let entry = NSMenuItem(title: title, action: #selector(selected(_:)), keyEquivalent: "")
            entry.representedObject = action.rawValue
            entry.target = self
            menu.addItem(entry)
        }
        self.menu = menu
    }

    func stop() {
        onAction = nil
        item.button?.target = nil
        NSStatusBar.system.removeStatusItem(item)
    }

    static func opensMenu(type: NSEvent.EventType?, modifiers: NSEvent.ModifierFlags) -> Bool {
        type == .rightMouseUp || modifiers.contains(.control)
    }

    @objc private func statusClicked(_ sender: NSStatusBarButton) {
        let event = NSApp.currentEvent
        if Self.opensMenu(type: event?.type, modifiers: event?.modifierFlags ?? []) {
            item.menu = menu
            sender.performClick(nil)
            item.menu = nil
        } else {
            onAction?(.quickAnnotate)
        }
    }

    @objc private func selected(_ sender: NSMenuItem) {
        guard let value = sender.representedObject as? String, let action = TrayAction(rawValue: value) else {
            NSLog("Invalid menu-bar action")
            return
        }
        onAction?(action)
    }
}
