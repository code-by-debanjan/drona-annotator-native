import AppKit
import DronaCore
import Observation
import SwiftUI

enum SettingsSection: Hashable {
    case general, shortcuts, appearance, layout, drawing, whiteboard, about
}

@MainActor @Observable
final class SettingsViewModel {
    let toolbar: ToolbarViewModel
    let map: ShortcutMap
    let settings: SettingsStore
    let hotkeys: CarbonHotkeyService?
    let diagnostics: DiagnosticsExporter?
    let general: GeneralSettingsViewModel
    private var monitor: Any?
    private var diagnosticsActive = false
    var section: SettingsSection = .shortcuts
    var showDiagnostics = false
    private(set) var recording: AppAction?
    private(set) var duplicate: AppAction?
    private(set) var message = ""
    private(set) var theme: ThemeMode
    var frozen: Bool { toolbar.frozen }
    var whiteboard: WhiteboardController?
    var availableDisplays: () -> [DisplayInfo] = { [] }
    var onBoardOpened: ((String) -> Void)?
    var onChooseBoardColor: (() -> Void)?
    var onAddImage: (() -> Void)?
    private(set) var boardDisplays: [DisplayInfo] = []
    var selectedBoardDisplayID = ""
    private(set) var boardMessage = ""

    static let actions: [AppAction] = [
        .toolArrow, .toolRectangle, .toolEllipse, .toolPen, .toolText, .toolSelect,
        .selectColor1, .selectColor2, .selectColor3, .selectColor4,
        .undo, .redo, .clearAll, .toggleLayout, .toggleFrozenBackground, .refreshBackground,
        .exitDrawing, .toggleClickThrough, .quickAnnotate, .focusToolbar
    ]

    init(toolbar: ToolbarViewModel, map: ShortcutMap, settings: SettingsStore, hotkeys: CarbonHotkeyService?,
         diagnostics: DiagnosticsExporter? = nil, loginItem: (any LoginItemControlling)? = nil) {
        self.toolbar = toolbar
        self.map = map
        self.settings = settings
        self.hotkeys = hotkeys
        self.diagnostics = diagnostics
        general = GeneralSettingsViewModel(service: loginItem ?? LoginItemService())
        theme = ThemeMode(rawValue: settings.current.theme) ?? .light
    }

    func setTheme(_ mode: ThemeMode) {
        theme = mode
        ThemeService.apply(mode, to: NSApplication.shared)
        settings.update { $0.theme = mode.rawValue }
    }

    func setFrozen(_ enabled: Bool) {
        settings.update { $0.frozenBackground = enabled }
        toolbar.setFrozen(enabled)
    }

    func refreshBoardDisplays(preferCurrentBoard: Bool = false) {
        boardDisplays = availableDisplays()
        let wanted = preferCurrentBoard ? (whiteboard?.displayID ?? toolbar.toolbarDisplayID) : selectedBoardDisplayID
        selectedBoardDisplayID = boardDisplays.first(where: { $0.id == wanted })?.id
            ?? boardDisplays.first(where: { $0.id == whiteboard?.displayID })?.id
            ?? boardDisplays.first(where: { $0.id == toolbar.toolbarDisplayID })?.id
            ?? boardDisplays.first?.id ?? ""
    }

    func boardDisplayLabel(_ display: DisplayInfo) -> String {
        var hints: [String] = []
        if display.isPrimary { hints.append("Primary") }
        if boardDisplays.count > 1 && display.id == toolbar.toolbarDisplayID { hints.append("Toolbar is here") }
        return hints.isEmpty ? display.name : "\(display.name) (\(hints.joined(separator: ", ")))"
    }

    func openBoard() {
        guard let whiteboard, whiteboard.open(displayID: selectedBoardDisplayID) else {
            boardMessage = "That display is no longer connected. Pick another one."
            refreshBoardDisplays()
            return
        }
        boardMessage = ""
        onBoardOpened?(selectedBoardDisplayID)
    }

    func beginDiagnostics() -> String? {
        cancelRecording()
        guard let diagnostics else {
            message = "Diagnostics are unavailable."
            return nil
        }
        hotkeys?.suspendAll()
        diagnosticsActive = true
        return diagnostics.report()
    }

    func endDiagnostics() {
        guard diagnosticsActive else { return }
        diagnosticsActive = false
        hotkeys?.resumeAll()
    }

    func beginRecording(_ action: AppAction) {
        cancelRecording()
        guard let hotkeys else {
            message = "Shortcuts are unavailable."
            return
        }
        hotkeys.suspendAll()
        recording = action
        message = "Press a shortcut, or Escape to cancel."
        monitor = NSEvent.addLocalMonitorForEvents(matching: .keyDown) { [weak self] event in
            guard let self else { return event }
            self.receive(event)
            return nil
        }
        if monitor == nil {
            message = "Could not start shortcut recording."
            recording = nil
            hotkeys.resumeAll()
        }
    }

    func receive(_ event: NSEvent) {
        guard let action = recording else { return }
        guard let combo = KeyCodeMap.combo(for: event) else {
            message = "This key is not supported."
            return
        }
        if combo.key == .escape && combo.modifiers.isEmpty {
            cancelRecording()
            return
        }
        apply(action, combo: combo)
    }

    func clear(_ action: AppAction) {
        cancelRecording()
        guard let hotkeys else { message = "Shortcuts are unavailable."; return }
        show(hotkeys.setBinding(action, combo: nil))
    }

    func reset() {
        cancelRecording()
        guard let hotkeys else { message = "Shortcuts are unavailable."; return }
        hotkeys.suspendAll()
        let result = hotkeys.resetBindings()
        hotkeys.resumeAll()
        switch result {
        case .success: message = "Shortcuts restored to defaults."
        case .failure(let failure): message = failure.description
        }
    }

    private func apply(_ action: AppAction, combo: KeyCombo) {
        guard let hotkeys else { return }
        switch hotkeys.setBinding(action, combo: combo) {
        case .success:
            cancelRecording()
            message = "Shortcut updated."
        case .failure(.duplicate(let other)):
            duplicate = other
            removeMonitor()
            message = "\(combo.description) is assigned to \(other.rawValue). Swap or cancel."
        case .failure(let failure):
            message = failure.description
        }
    }

    func swap() {
        guard let action = recording, let other = duplicate, let hotkeys else { return }
        switch hotkeys.swapBindings(action, other) {
        case .success:
            cancelRecording()
            message = "Shortcuts swapped."
        case .failure(let failure): message = failure.description
        }
    }

    func cancelRecording() {
        removeMonitor()
        let wasRecording = recording != nil
        recording = nil
        duplicate = nil
        message = ""
        if wasRecording { hotkeys?.resumeAll() }
    }

    private func removeMonitor() {
        if let monitor {
            NSEvent.removeMonitor(monitor)
            self.monitor = nil
        }
    }

    private func show(_ result: Result<Void, HotkeyFailure>) {
        switch result {
        case .success: message = "Shortcut cleared."
        case .failure(let failure): message = failure.description
        }
    }
}

@MainActor
final class SettingsWindowController: NSWindowController, NSWindowDelegate {
    let model: SettingsViewModel
    var onKeyboardFocusChanged: ((Bool) -> Void)?
    private weak var toolbar: ToolbarPanel?
    private var previousApplication: NSRunningApplication?

    init(model: SettingsViewModel, toolbar: ToolbarPanel) {
        self.model = model
        self.toolbar = toolbar
        let window = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 640, height: 480),
                              styleMask: [.titled, .closable, .resizable], backing: .buffered, defer: false)
        window.isReleasedWhenClosed = false
        window.title = "Settings"
        window.minSize = NSSize(width: 560, height: 420)
        window.level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 3)
        window.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
        window.contentView = NSHostingView(rootView: SettingsView(model: model))
        super.init(window: window)
        window.delegate = self
    }

    required init?(coder: NSCoder) { fatalError("Settings requires its model") }

    func present() {
        guard let window else { return }
        model.general.refresh()
        model.refreshBoardDisplays(preferCurrentBoard: true)
        if !window.isVisible {
            let front = NSWorkspace.shared.frontmostApplication
            previousApplication = front?.processIdentifier == ProcessInfo.processInfo.processIdentifier ? nil : front
            if let visible = toolbar?.screen?.visibleFrame {
                window.setFrameOrigin(NSPoint(x: visible.midX - window.frame.width / 2,
                                              y: visible.midY - window.frame.height / 2))
            }
        }
        NSApp.activate(ignoringOtherApps: true)
        window.makeKeyAndOrderFront(nil)
    }

    func windowWillClose(_ notification: Notification) {
        model.cancelRecording()
        model.showDiagnostics = false
        model.endDiagnostics()
        if NSApp.isActive, let previousApplication, !previousApplication.isTerminated,
           !previousApplication.activate(options: []) {
            NSLog("Could not restore the previous application after closing Settings")
        }
        previousApplication = nil
    }

    func windowDidBecomeKey(_ notification: Notification) { onKeyboardFocusChanged?(true) }
    func windowDidResignKey(_ notification: Notification) { onKeyboardFocusChanged?(false) }
}

@MainActor
private struct SettingsView: View {
    @Bindable var model: SettingsViewModel
    @State private var report: String?
    @State private var saveError: String?
    @State private var settingsError = false

    var body: some View {
        TabView(selection: $model.section) {
            Form {
                Toggle("Launch at login", isOn: Binding(get: { model.general.state == .enabled },
                                                        set: { model.general.setEnabled($0) }))
                    .disabled(model.general.error != nil || (model.general.state != .enabled && model.general.state != .disabled))
                Text("Start Drona Annotator quietly when you sign in. Only its icon appears; nothing opens.")
                    .foregroundStyle(.secondary)
                if model.general.state == .disabledByUser {
                    Text("Approve Drona Annotator in System Settings > General > Login Items.")
                    Button("Open Login Items settings") { model.general.openSystemSettings() }
                } else if model.general.state == .disabledByPolicy {
                    Text("Launch at login is disabled by policy.").foregroundStyle(.secondary)
                } else if model.general.state == .unavailable {
                    Text("Launch at login is unavailable for this app.").foregroundStyle(.secondary)
                }
                if let error = model.general.error {
                    Text("Could not change launch at login: \(error)").foregroundStyle(.red)
                }
            }.padding().tabItem { Text("General") }.tag(SettingsSection.general)
            shortcuts.tabItem { Text("Shortcuts") }.tag(SettingsSection.shortcuts)
            Form {
                Picker("Theme", selection: Binding(get: { model.theme }, set: { model.setTheme($0) })) {
                    Text("System").tag(ThemeMode.system)
                    Text("Light").tag(ThemeMode.light)
                    Text("Dark").tag(ThemeMode.dark)
                }
                .pickerStyle(.radioGroup)
            }.padding().tabItem { Text("Appearance") }.tag(SettingsSection.appearance)
            Form {
                Picker("Toolbar layout", selection: Binding(get: { model.toolbar.layout },
                                                           set: { model.toolbar.setLayout($0) })) {
                    Text("Horizontal").tag(ToolbarLayout.horizontal)
                    Text("Vertical").tag(ToolbarLayout.vertical)
                }
                .pickerStyle(.radioGroup)
            }.padding().tabItem { Text("Layout") }.tag(SettingsSection.layout)
            Form {
                Toggle("Enable Eraser tool", isOn: Binding(get: { model.toolbar.eraserEnabled },
                                                           set: { model.toolbar.setEraserEnabled($0) }))
                Toggle("Undo each display separately", isOn: Binding(get: { model.toolbar.perDisplayUndo },
                                                                      set: { model.toolbar.setPerDisplayUndo($0) }))
                if !model.toolbar.historyMessage.isEmpty {
                    Text(model.toolbar.historyMessage).foregroundStyle(.secondary)
                }
                Toggle("Freeze background while drawing", isOn: Binding(get: { model.frozen },
                                                                        set: { model.setFrozen($0) }))
                Text("A still image is shown behind annotations while drawing. Live background takes priority when enabled.")
                    .foregroundStyle(.secondary)
                Toggle("Live background (no freeze)", isOn: Binding(get: { model.toolbar.liveBackground },
                                                                     set: { model.toolbar.setLiveBackground($0) }))
                Text("The screen stays live behind marks. macOS may show a Screen Recording indicator. Protected video may appear black.")
                    .foregroundStyle(.secondary)
            }.padding().tabItem { Text("Drawing") }.tag(SettingsSection.drawing)
            Form {
                Picker("Display", selection: $model.selectedBoardDisplayID) {
                    if model.boardDisplays.isEmpty { Text("No displays available").tag("") }
                    ForEach(model.boardDisplays, id: \.id) { display in
                        Text(model.boardDisplayLabel(display)).tag(display.id)
                    }
                }
                HStack {
                    Button("Open board") { model.openBoard() }
                        .disabled(model.whiteboard == nil || model.selectedBoardDisplayID.isEmpty)
                    if model.whiteboard?.displayID != nil {
                        Button("Close board") { model.whiteboard?.close() }
                    }
                }
                Button("Add image...") { model.onAddImage?() }
                    .disabled(model.whiteboard?.isVisible != true || model.onAddImage == nil)
                if !model.boardMessage.isEmpty { Text(model.boardMessage).foregroundStyle(.red) }
                HStack {
                    Text("Board color")
                    if let board = model.whiteboard {
                        RoundedRectangle(cornerRadius: 4)
                            .fill(Color(nsColor: NSColor(cgColor: ShapeLayerFactory.color(from: board.color)) ?? .white))
                            .overlay(RoundedRectangle(cornerRadius: 4).strokeBorder(.secondary))
                            .frame(width: 48, height: 24)
                    }
                    Button("Choose color...") { model.onChooseBoardColor?() }
                }
                HStack {
                    ForEach([("White", "#FFFFFF"), ("Cream", "#FFF8E7"), ("Chalkboard", "#1F3D2B"),
                             ("Black", "#000000")], id: \.1) { name, color in
                        Button(name) { model.whiteboard?.setColor(color) }
                    }
                }
            }.padding().tabItem { Text("Whiteboard") }.tag(SettingsSection.whiteboard)
            about.tabItem { Text("About") }.tag(SettingsSection.about)
        }
        .padding()
        .onChange(of: model.section) { _, section in
            model.cancelRecording()
            if section == .general { model.general.refresh() }
        }
        .alert("Could not open Screen Recording settings", isPresented: $settingsError) {
            Button("OK") {}
        } message: { Text("Open System Settings > Privacy & Security > Screen & System Audio Recording manually.") }
        .sheet(isPresented: $model.showDiagnostics, onDismiss: { model.endDiagnostics() }) {
            VStack(alignment: .leading, spacing: 12) {
                Text("Diagnostics preview").font(.headline)
                Text("The app does not upload this report. A cloud-synced folder may synchronize it.")
                ScrollView { Text(report ?? "").textSelection(.enabled).frame(maxWidth: .infinity, alignment: .leading) }
                HStack {
                    Spacer()
                    Button("Cancel") { model.showDiagnostics = false }
                    Button("Save...") { saveReport() }
                }
            }
            .padding().frame(width: 520, height: 440)
            .alert("Could not export diagnostics", isPresented: Binding(get: { saveError != nil },
                                                                          set: { if !$0 { saveError = nil } })) {
                Button("OK") { saveError = nil }
            } message: { Text(saveError ?? "") }
        }
    }

    private var about: some View {
        VStack(alignment: .leading, spacing: 12) {
            HStack {
                Image(nsImage: NSApp.applicationIconImage).resizable().frame(width: 48, height: 48)
                VStack(alignment: .leading) {
                    Text("Drona Annotator").font(.title2)
                    Text("Version \(Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String ?? "unknown") (build \(Bundle.main.infoDictionary?["CFBundleVersion"] as? String ?? "unknown")")
                }
            }
            Text("Copyright © 2026 Debanjan Bhattacharya. All rights reserved.")
            if let url = Bundle.main.url(forResource: "ThirdPartyNotices", withExtension: "txt"),
               let notices = try? String(contentsOf: url, encoding: .utf8), !notices.isEmpty {
                ScrollView { Text(notices).textSelection(.enabled).frame(maxWidth: .infinity, alignment: .leading) }
            } else {
                Text("Bundled notices are unavailable.").foregroundStyle(.red)
            }
            Text("Screen Recording access is used for screenshots and frozen backgrounds; nothing is uploaded.")
                .font(.caption)
            Button("Open Screen Recording settings...") {
                if !ScreenRecordingPermission.openSettings() {
                    NSLog("Could not open Screen Recording settings")
                    settingsError = true
                }
            }
            Button("Export diagnostics...") {
                if let preview = model.beginDiagnostics() {
                    report = preview
                    model.showDiagnostics = true
                }
            }
            .disabled(model.diagnostics == nil)
        }.padding().frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)
    }

    private func saveReport() {
        guard let report else { return }
        let panel = NSSavePanel()
        panel.nameFieldStringValue = "Drona-diagnostics.txt"
        panel.title = "Export diagnostics"
        panel.level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 4)
        guard panel.runModal() == .OK, let url = panel.url else { return }
        do {
            try DiagnosticsExporter.save(report, to: url)
            model.showDiagnostics = false
        } catch {
            NSLog("Could not export diagnostics: %@", String(describing: error))
            saveError = error.localizedDescription
        }
    }

    private var shortcuts: some View {
        VStack(alignment: .leading) {
            Button("Reset defaults") { model.reset() }
            ScrollView {
                VStack {
                    ForEach(SettingsViewModel.actions, id: \.self) { action in
                        HStack {
                            Text(action == .toolSelect ? "Eraser" : action.rawValue).frame(maxWidth: .infinity, alignment: .leading)
                            Text(ShortcutScopes.scope(for: action) == .always ? "Always" : "Drawing")
                                .foregroundStyle(.secondary)
                            Button(model.recording == action ? "Press keys..." : (model.map.get(action)?.description ?? "Not set")) {
                                model.beginRecording(action)
                            }
                            .frame(width: 140)
                            Button("Clear") { model.clear(action) }
                                .accessibilityLabel("Clear \(action == .toolSelect ? "Eraser" : action.rawValue) shortcut")
                        }
                    }
                }
            }
            Text(model.message).accessibilityLabel(model.message)
            if model.duplicate != nil {
                HStack {
                    Button("Swap") { model.swap() }
                    Button("Cancel") { model.cancelRecording() }.keyboardShortcut(.cancelAction)
                }
            } else if model.recording != nil {
                Button("Cancel") { model.cancelRecording() }.keyboardShortcut(.cancelAction)
            }
        }
        .padding()
    }
}
