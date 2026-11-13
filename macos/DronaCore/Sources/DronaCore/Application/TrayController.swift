public enum TrayAction: String, CaseIterable, Sendable {
    case quickAnnotate, showToolbar, focusToolbar, settings, about, quit
}

@MainActor
public protocol TrayHosting: AnyObject {
    var onAction: ((TrayAction) -> Void)? { get set }
    func setMenu(_ actions: [TrayAction])
}

@MainActor
public final class TrayController {
    private let host: any TrayHosting
    private let mode: ModeController
    private let openSettings: () -> Void
    private let openAbout: () -> Void
    private let focusToolbar: () -> Void
    private let quit: () -> Void

    public init(host: any TrayHosting, mode: ModeController, openSettings: @escaping () -> Void,
                openAbout: @escaping () -> Void, focusToolbar: @escaping () -> Void, quit: @escaping () -> Void) {
        self.host = host
        self.mode = mode
        self.openSettings = openSettings
        self.openAbout = openAbout
        self.focusToolbar = focusToolbar
        self.quit = quit
        host.setMenu(TrayAction.allCases)
        host.onAction = { [weak self] action in self?.handle(action) }
    }

    private func handle(_ action: TrayAction) {
        switch action {
        case .quickAnnotate: mode.handle(.quickAnnotate)
        case .showToolbar: mode.handle(.showToolbar)
        case .focusToolbar:
            mode.handle(.showToolbar)
            focusToolbar()
        case .settings: openSettings()
        case .about: openAbout()
        case .quit: quit()
        }
    }
}
