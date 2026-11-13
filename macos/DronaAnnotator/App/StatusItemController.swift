import AppKit
import DronaCore

@MainActor
final class StatusItemController: NSObject, TrayHosting {
    var onAction: ((TrayAction) -> Void)?
    private let item = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)

    override init() {
        super.init()
        item.button?.title = "D"
    }

    func setMenu(_ actions: [TrayAction]) {
        let menu = NSMenu()
        for action in actions {
            let title: String
            switch action {
            case .quickAnnotate: title = "Quick Annotate"
            case .showToolbar: title = "Show toolbar"
            case .settings: title = "Settings"
            case .about: title = "About"
            case .quit: title = "Quit"
            }
            let entry = NSMenuItem(title: title, action: #selector(selected(_:)), keyEquivalent: "")
            entry.representedObject = action.rawValue
            entry.target = self
            menu.addItem(entry)
        }
        item.menu = menu
    }

    func stop() {
        onAction = nil
        NSStatusBar.system.removeStatusItem(item)
    }

    @objc private func selected(_ sender: NSMenuItem) {
        guard let value = sender.representedObject as? String, let action = TrayAction(rawValue: value) else {
            NSLog("Invalid menu-bar action")
            return
        }
        onAction?(action)
    }
}
