import AppKit
import DronaCore
import Observation
import UniformTypeIdentifiers

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate {
    private var log: DiagnosticLogging?
    private var overlayManager: OverlayManager?
    private var modeController: ModeController?
    private var modeEffects: AppModeEffects?
    private var hotkeys: CarbonHotkeyService?
    private var toolbar: ToolbarPanel?
    private weak var toolbarModel: ToolbarViewModel?
    private var settingsWindow: SettingsWindowController?
    private var settingsShortcutMonitor: Any?
    private var settingsStore: SettingsStore?
    private var displays: DisplayService?
    private var shortcuts: ShortcutMap?
    private var lastSavedShortcuts: [AppAction: KeyCombo] = [:]
    private var statusItem: StatusItemController?
    private var trayController: TrayController?
    private var drawingBackground: DrawingBackgroundService?
    private var whiteboard: WhiteboardController?
    private var boardImageService: BoardImageService?
    private var colorDialog: NativeColorDialogCoordinator?
    private var singleInstance: SingleInstance?
    private var isPrimaryInstance = false
    private var pendingReopen = false
    private let store = DisplayCanvasStore()
    private let history = UndoCoordinator()
    private var hotkeyErrors: [String] = []
    private var hotkeyErrorScheduled = false
    private var mustQuitForHotkeyError = false
    private var terminating = false

    func applicationWillFinishLaunching(_ notification: Notification) {
        guard let identifier = Bundle.main.bundleIdentifier else {
            NSLog("Cannot enforce single-instance behavior without a bundle identifier")
            NSApplication.shared.terminate(nil)
            return
        }
        let current = NSRunningApplication.current
        let instance = SingleInstance(bundleIdentifier: identifier,
                                      current: .init(pid: current.processIdentifier, launchDate: current.launchDate),
                                      showToolbar: { [weak self] in self?.showToolbarForReopen() },
                                      secondaryFinished: { success in
            if !success {
                let alert = NSAlert()
                alert.messageText = "Could not contact the running Drona Annotator"
                alert.informativeText = "The existing instance did not respond. Quit it before starting another instance."
                alert.window.level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 3)
                NSApplication.shared.activate(ignoringOtherApps: true)
                alert.runModal()
            }
            NSApplication.shared.terminate(nil)
        })
        singleInstance = instance
        let others = NSRunningApplication.runningApplications(withBundleIdentifier: identifier)
            .filter { !$0.isTerminated && $0.processIdentifier != current.processIdentifier }
            .map { SingleInstance.Process(pid: $0.processIdentifier, launchDate: $0.launchDate) }
        isPrimaryInstance = instance.start(others: others)
    }

    func applicationDidFinishLaunching(_ notification: Notification) {
        guard isPrimaryInstance else { return }
        do {
            let support = try FileManager.default.url(
                for: .applicationSupportDirectory, in: .userDomainMask,
                appropriateFor: nil, create: true
            )
            let directory = support.appendingPathComponent("DronaAnnotator/logs", isDirectory: true)
            let logger = try RollingFileDiagnosticLog(directory: directory)
            let version = Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String ?? "unknown"
            let build = Bundle.main.infoDictionary?["CFBundleVersion"] as? String ?? "unknown"
            try logger.write(
                level: .info, category: "startup",
                message: "version=\(version) build=\(build) os=\(ProcessInfo.processInfo.operatingSystemVersionString) architecture=\(architecture)"
            )
            log = logger
            let displays = DisplayService()
            self.displays = displays
            let settingsURL = support.appendingPathComponent("DronaAnnotator/settings.json")
            let settings = try SettingsStore(url: settingsURL) { message in
                NSLog("%@", message)
                do {
                    try logger.write(level: .warning, category: "settings", message: message)
                } catch {
                    NSLog("Could not write settings diagnostic: %@", String(describing: error))
                }
            }
            settingsStore = settings
            let theme: ThemeMode
            if let saved = ThemeMode(rawValue: settings.current.theme) {
                theme = saved
            } else {
                NSLog("Unknown saved theme %@; using Light", settings.current.theme)
                theme = .light
            }
            ThemeService.apply(theme, to: NSApplication.shared)
            let shortcuts = ShortcutMap()
            Self.restoreShortcuts(settings.current, into: shortcuts)
            self.shortcuts = shortcuts
            lastSavedShortcuts = shortcuts.bindings
            let boardStore = DisplayCanvasStore()
            let boardHistory = UndoCoordinator()
            let overlays = OverlayManager(
                displays: displays,
                frameForDisplay: { displays.screen(for: $0)?.frame },
                makePanel: { [weak self, store, history, boardStore, boardHistory, shortcuts] id, frame in
                    OverlayPanel(frame: frame, canvas: AnnotationCanvasView(store: store, history: history,
                                                                           displayID: id, shortcuts: shortcuts),
                                 boardCanvas: AnnotationCanvasView(store: boardStore, history: boardHistory,
                                                                   displayID: id, shortcuts: shortcuts),
                                 onTextEditingChange: { [weak self] editing in
                                     self?.modeEffects?.setTextEditing(editing, displayID: id)
                                 })
                }
            )
            overlayManager = overlays
            let effects = AppModeEffects(overlays: overlays)
            modeEffects = effects
            let mode = ModeController(effects: effects)
            modeController = mode
            effects.mode = mode
            let connectedDisplays = { [weak displays] () -> [DisplayInfo] in
                guard let displays else { return [] }
                let active = Set(NSScreen.screens.compactMap {
                    ($0.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber)?.uint32Value
                })
                return displays.displays.filter { display in
                    guard let number = displays.screen(for: display.id)?
                        .deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber else { return false }
                    return active.contains(number.uint32Value)
                }
            }
            let board = WhiteboardController(mode: mode, connectedDisplays: {
                Set(connectedDisplays().map(\.id))
            }, color: settings.current.boardColor, store: boardStore, history: boardHistory)
            whiteboard = board
            let hotkeyService: CarbonHotkeyService?
            do {
                let native = try CarbonHotkeyNative()
                let supported: Set<AppAction> = [.toolArrow, .toolRectangle, .toolEllipse, .toolPen, .toolText, .toolSelect,
                    .selectColor1, .selectColor2, .selectColor3, .selectColor4, .undo, .redo, .clearAll,
                    .exitDrawing, .toggleClickThrough, .quickAnnotate, .toggleLayout,
                    .toggleFrozenBackground, .refreshBackground, .focusToolbar]
                hotkeyService = CarbonHotkeyService(native: native, map: shortcuts, supportedActions: supported)
            } catch {
                hotkeyService = nil
                reportHotkeyFailure("Global shortcuts could not be initialized: \(error)", requiresQuit: false)
            }
            hotkeys = hotkeyService
            effects.hotkeys = hotkeyService
            let model = ToolbarViewModel(store: store, history: history, mode: mode,
                                         onSelectionChanged: { [weak overlays] tool, style in
                                             overlays?.setDrawingSettings(tool: tool, style: style)
                                         }, onQuit: { NSApp.terminate(nil) }, shortcuts: shortcuts,
                                         isShortcutRegistered: { [weak hotkeyService] in
                                             hotkeyService?.isRegistered($0) ?? false
                                         })
            toolbarModel = model
            model.whiteboard = board
            model.restore(settings.current)
            hotkeyService?.setAction(.toolSelect, enabled: model.eraserEnabled)
            overlays.setEraserMode(model.eraserMode)
            model.onEraserEnabledChanged = { [weak hotkeyService] enabled in
                hotkeyService?.setAction(.toolSelect, enabled: enabled)
            }
            model.onEraserModeChanged = { [weak overlays] mode in overlays?.setEraserMode(mode) }
            model.onCancelPixelErase = { [weak overlays] in overlays?.cancelPixelErase() ?? false }
            model.onCancelImageGesture = { [weak overlays] in overlays?.cancelImageGesture() ?? false }
            model.onImageEditingChanged = { [weak overlays] enabled in overlays?.setImageEditing(enabled) }
            overlays.onInputSuspended = { [weak model] in model?.setImageEditing(false) }
            boardImageService = BoardImageService(
                board: board,
                display: { [weak displays] id in displays?.displays.first { $0.id == id } },
                onAdded: { [weak model, weak overlays] id, imageID in
                    model?.setImageEditing(true)
                    overlays?.selectBoardImage(imageID, displayID: id)
                },
                report: { [weak model] message in model?.showStatus(message) }
            )
            model.onOpenAddImage = { [weak self] in self?.presentBoardImagePicker() }
            model.onPreferencesChanged = { [weak model, weak settings] changed in
                guard let model, let settings else { return }
                settings.update { model.savePreferences(to: &$0, changed: changed) }
            }
            observeShortcuts(shortcuts, settings: settings)
            hotkeyService?.onPressed = { [weak model] action in model?.handleShortcut(action) }
            hotkeyService?.onFailure = { [weak self] action, failure in
                let requiresQuit: Bool
                if case .unregister = failure { requiresQuit = true } else { requiresQuit = false }
                self?.reportHotkeyFailure("\(action.rawValue): \(failure.description)", requiresQuit: requiresQuit)
            }
            let saved = settings.current.toolbar
            let selectedDisplay = ToolbarPanel.resolveDisplay(savedID: saved.displayId, displays: displays.displays)
            let screen = selectedDisplay.flatMap { displays.screen(for: $0.id) } ?? NSScreen.screens.first
            let panel = ToolbarPanel(model: model, screen: screen, placement: saved)
            model.setToolbarDisplayID(selectedDisplay?.id)
            model.shortcutDisplayID = { [weak displays] in displays?.displayID(at: NSEvent.mouseLocation) }
            let colorDialog = NativeColorDialogCoordinator(overlays: overlays, hotkeys: hotkeyService, toolbar: panel,
                                                            report: { [weak model] message in
                                                                NSLog("%@", message)
                                                                model?.showStatus(message)
                                                            }) {
                [weak model] value in model?.selectCustomColor(value)
            }
            self.colorDialog = colorDialog
            model.onOpenColorDialog = { [weak colorDialog] index in
                colorDialog?.present(color: Swatches.all[index])
            }
            let chooseBoardColor = { [weak colorDialog, weak board] in
                guard let board, let color = Swatches.custom(board.color) else { return }
                colorDialog?.present(color: color, apply: { [weak board] in board?.setColor($0) })
            }
            model.onOpenBoardColorDialog = chooseBoardColor
            panel.onKeyboardFocusChanged = { [weak effects] focused in effects?.setToolbarFocused(focused) }
            model.onFocusToolbar = { [weak mode, weak panel] in
                mode?.handle(.showToolbar)
                panel?.beginKeyboardFocus()
            }
            var toolbarDisplayID = selectedDisplay?.id
            panel.onDragEnded = { [weak panel, weak displays, weak model] in
                guard let panel, let displays else { return }
                toolbarDisplayID = displays.displayID(at: panel.barAnchor)
                    ?? displays.displays.first(where: \.isPrimary)?.id
                model?.setToolbarDisplayID(toolbarDisplayID)
            }
            toolbar = panel
            let permission = ScreenRecordingPermission()
            let resolveDisplay: (DisplayInfo) -> CGDirectDisplayID? = { [weak displays] display in
                guard let displays, displays.displays.contains(where: {
                    $0.id == display.id && $0.bounds == display.bounds && $0.scale == display.scale
                }),
                      let screen = displays.screen(for: display.id),
                      let number = screen.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber else {
                    return nil
                }
                return CGDirectDisplayID(number.uint32Value)
            }
            let capture = ScreenCaptureService(permission: permission, resolveDisplay: resolveDisplay)
            let exporter = ExportService(capture: capture, compositor: LayerExportCompositor(), paths: DefaultAppPaths())
            let captureDisplay: () throws -> DisplayInfo = { [weak panel, weak displays] in
                guard let panel, let displays,
                      let display = displays.displays.first(where: {
                          displays.screen(for: $0.id)?.frame.contains(panel.barAnchor) == true
                      }) else { throw ScreenRecordingError.displayUnavailable }
                return display
            }
            model.onExportScreenshot = { [store, board] in
                let display = try captureDisplay()
                let isBoard = board.isVisible && board.displayID == display.id
                let shapes = (isBoard ? board.store : store).shapes(for: display.id)
                return try await exporter.save(display: display, shapes: shapes,
                                               boardBackground: isBoard ? board.color : nil)
            }
            let pasteboard = PasteboardService()
            model.onCopyScreenshot = { [store, board] in
                let display = try captureDisplay()
                let isBoard = board.isVisible && board.displayID == display.id
                let shapes = (isBoard ? board.store : store).shapes(for: display.id)
                try await exporter.copy(display: display, shapes: shapes, clipboard: pasteboard,
                                        boardBackground: isBoard ? board.color : nil)
            }
            let frozen = FrozenBackgroundService(
                enabled: settings.current.frozenBackground,
                displays: { [weak overlays] in overlays?.captureDisplays ?? [] },
                authorize: { try permission.ensureAccess() },
                capture: { try await capture.captureAuthorized($0) },
                pending: { [weak overlays] id, value in overlays?.setBackgroundPending(value, displayID: id) },
                setImage: { [weak overlays] id, image in overlays?.setFrozenBackground(image, displayID: id) },
                failure: { [weak model] error in
                    NSLog("Frozen background capture failed; drawing remains available")
                    model?.showStatus("Frozen background unavailable: \(error.localizedDescription)")
                },
                firstFrame: { [weak self] in self?.showFrozenHint() }
            )
            let live = LiveBackgroundService(
                displays: { [weak overlays] in overlays?.captureDisplays ?? [] },
                authorize: { try permission.ensureAccess() },
                makeSource: { LiveCaptureService(resolveDisplay: resolveDisplay) },
                pending: { [weak overlays] id, value in overlays?.setBackgroundPending(value, displayID: id) },
                setFrame: { [weak overlays] id, frame in overlays?.setLiveBackground(frame, displayID: id) }
            )
            let background = DrawingBackgroundService(frozen: frozen, live: live,
                                                      liveEnabled: settings.current.liveBackground)
            drawingBackground = background
            effects.background = background
            background.onLiveFailure = { [weak model] error, canRetryCapture in
                NSLog("Live background failed: %@", String(describing: error))
                let fallback = model?.frozen == true && canRetryCapture ? " Using the frozen screen instead." : ""
                model?.showStatus("Live background isn't available on this display. Drawing still works.\(fallback)")
            }
            var previousBoardID: String?
            board.onChanged = { [weak board, weak overlays, weak background, weak settings, weak model] in
                guard let board else { return }
                if !board.isVisible || previousBoardID != board.displayID { model?.setImageEditing(false) }
                previousBoardID = board.displayID
                overlays?.setWhiteboard(displayID: board.displayID, visible: board.isVisible, color: board.color)
                background?.reconcile()
                if let settings, settings.current.boardColor != board.color {
                    settings.update { $0.boardColor = board.color }
                }
            }
            board.onRemovedDisplay = { [weak model] in
                model?.showStatus("The whiteboard closed because its display was disconnected. Your marks will return with the display.")
            }
            overlays.onReconciled = { [weak self, weak board, weak background, weak panel, weak displays, weak model] in
                guard let displays else { return }
                board?.displaysChanged()
                let lostDisplay = toolbarDisplayID.map { id in !displays.displays.contains(where: { $0.id == id }) } ?? false
                panel?.ensureVisible(forcePrimary: lostDisplay)
                if lostDisplay, let primary = displays.displays.first(where: \.isPrimary) {
                    toolbarDisplayID = primary.id
                }
                if let panel, let actual = displays.displayID(at: panel.barAnchor) { toolbarDisplayID = actual }
                model?.setToolbarDisplayID(toolbarDisplayID)
                self?.settingsWindow?.model.refreshBoardDisplays()
                background?.reconcile()
            }
            model.onFrozenChanged = { [weak background, weak settings] enabled in
                if settings?.current.frozenBackground != enabled { settings?.update { $0.frozenBackground = enabled } }
                background?.setFrozen(enabled)
            }
            model.onLiveChanged = { [weak background, weak settings] enabled in
                if settings?.current.liveBackground != enabled { settings?.update { $0.liveBackground = enabled } }
                background?.setLive(enabled)
            }
            model.onRefreshFrozen = { [weak background] in background?.refresh() }
            let diagnostics = DiagnosticsExporter(displays: displays, log: logger, settings: settings)
            let settingsModel = SettingsViewModel(toolbar: model, map: shortcuts, settings: settings,
                                                  hotkeys: hotkeyService, diagnostics: diagnostics)
            settingsModel.whiteboard = board
            settingsModel.availableDisplays = connectedDisplays
            settingsModel.onChooseBoardColor = chooseBoardColor
            let settingsWindow = SettingsWindowController(model: settingsModel, toolbar: panel)
            settingsModel.onAddImage = { [weak settingsWindow, weak model] in
                settingsWindow?.window?.close()
                model?.addImage()
            }
            settingsModel.onBoardOpened = { [weak settingsWindow, weak settingsModel, weak board,
                                             weak displays, weak panel, weak model] id in
                guard let screen = displays?.screen(for: id), let panel else {
                    model?.showStatus("The whiteboard display is no longer available.")
                    board?.close()
                    settingsModel?.refreshBoardDisplays()
                    return
                }
                panel.move(to: screen)
                model?.setToolbarDisplayID(id)
                toolbarDisplayID = id
                settingsWindow?.window?.close()
            }
            settingsWindow.onKeyboardFocusChanged = { [weak effects] focused in effects?.setSettingsFocused(focused) }
            self.settingsWindow = settingsWindow
            model.onOpenSettings = { [weak settingsWindow] in settingsWindow?.present() }
            settingsShortcutMonitor = NSEvent.addLocalMonitorForEvents(matching: .keyDown) { [weak self] event in
                guard let self, NSApp.keyWindow != nil, self.colorDialog?.isPresented != true,
                      self.settingsWindow?.model.recording == nil,
                      KeyCodeMap.combo(for: event) == KeyCombo(modifiers: .cmd, key: .comma) else { return event }
                self.openSettings()
                return nil
            }
            if settingsShortcutMonitor == nil { NSLog("Could not install the local Settings shortcut") }
            NotificationCenter.default.addObserver(self, selector: #selector(toolbarMoved),
                                                   name: NSWindow.didMoveNotification, object: panel)
            effects.toolbar = panel
            overlays.orderOtherWindows = { [weak panel, weak settingsWindow, weak colorDialog] in
                if let panel, panel.isVisible { panel.orderFrontRegardless() }
                if let window = settingsWindow?.window, window.isVisible { window.orderFrontRegardless() }
                colorDialog?.orderFrontIfVisible()
            }
            let status = StatusItemController()
            statusItem = status
            trayController = TrayController(host: status, mode: mode,
                                            openSettings: { [weak self] in self?.openSettings() },
                                            openAbout: { [weak self] in self?.openAbout() },
                                            focusToolbar: { [weak panel] in panel?.beginKeyboardFocus() },
                                            quit: { NSApp.terminate(nil) })
            hotkeyService?.start()
            mode.reapply()
            if pendingReopen { showToolbarForReopen() }
            singleInstance?.markReady()
        } catch {
            NSLog("Drona Annotator could not initialize: %@", String(describing: error))
            NSApplication.shared.terminate(nil)
        }
    }

    private func presentBoardImagePicker() {
        guard whiteboard?.isVisible == true, let overlays = overlayManager, let service = boardImageService else {
            toolbarModel?.showStatus("Couldn't add the image: no whiteboard is visible.")
            return
        }
        let front = NSWorkspace.shared.frontmostApplication
        let previousApplication = front?.processIdentifier == ProcessInfo.processInfo.processIdentifier ? nil : front
        let previousWindow = NSApp.keyWindow
        let overlayToken = overlays.suspendInput()
        let hotkeyToken = hotkeys?.suspend()
        defer {
            overlays.resumeInput(overlayToken)
            if let hotkeyToken { hotkeys?.resume(hotkeyToken) }
            if let previousWindow, previousWindow.isVisible {
                previousWindow.makeKeyAndOrderFront(nil)
            } else if NSApp.isActive, let previousApplication, !previousApplication.isTerminated,
                      !previousApplication.activate(options: []) {
                NSLog("Could not restore the previous application after choosing images")
            }
        }
        if let hotkeys, !hotkeys.isSafelySuspended {
            toolbarModel?.showStatus("Couldn't add the image: shortcuts could not be suspended.")
            return
        }
        let panel = NSOpenPanel()
        panel.title = "Add images to the whiteboard"
        panel.allowedContentTypes = [.png, .jpeg, .bmp, .gif, .tiff, .ico, .svg]
        panel.allowsMultipleSelection = true
        panel.canChooseDirectories = false
        panel.canChooseFiles = true
        panel.level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 3)
        panel.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary]
        NSApp.activate(ignoringOtherApps: true)
        guard panel.runModal() == .OK else { return }
        let urls = panel.urls
        Task { await service.add(urls) }
    }

    func applicationWillTerminate(_ notification: Notification) {
        terminating = true
        singleInstance?.stop()
        singleInstance = nil
        colorDialog?.finish(confirmed: false)
        colorDialog = nil
        drawingBackground?.end()
        drawingBackground = nil
        boardImageService = nil
        whiteboard = nil
        if let settingsShortcutMonitor { NSEvent.removeMonitor(settingsShortcutMonitor) }
        settingsShortcutMonitor = nil
        settingsWindow?.window?.close()
        settingsWindow = nil
        hotkeys?.stop()
        hotkeys = nil
        NotificationCenter.default.removeObserver(self, name: NSWindow.didMoveNotification, object: toolbar)
        if let shortcuts, let settingsStore, shortcuts.bindings != lastSavedShortcuts {
            Self.saveShortcuts(shortcuts, to: settingsStore)
        }
        do {
            try settingsStore?.flush()
        } catch {
            NSLog("Could not save settings on exit: %@", String(describing: error))
        }
        settingsStore = nil
        shortcuts = nil
        displays = nil
        trayController = nil
        statusItem?.stop()
        statusItem = nil
        toolbar?.close()
        toolbar = nil
        modeController = nil
        overlayManager?.stop()
        overlayManager = nil
        modeEffects = nil
    }

    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool { false }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows flag: Bool) -> Bool {
        if isPrimaryInstance { showToolbarForReopen() }
        return false
    }

    private func showToolbarForReopen() {
        guard let modeController else {
            pendingReopen = true
            return
        }
        pendingReopen = false
        modeController.handle(.showToolbar)
    }

    private func showFrozenHint() {
        guard !terminating, let settings = settingsStore, !settings.current.frozenBackgroundHintShown else { return }
        settings.update { $0.frozenBackgroundHintShown = true }
        let previous = NSWorkspace.shared.frontmostApplication
        let alert = NSAlert()
        alert.messageText = "Background frozen"
        alert.informativeText = "The screen behind your annotations is a still image. Use the snowflake to turn freezing off or Refresh to update it."
        alert.window.level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 3)
        NSApp.activate(ignoringOtherApps: true)
        alert.runModal()
        if NSApp.isActive, let previous, previous.processIdentifier != ProcessInfo.processInfo.processIdentifier,
           !previous.isTerminated, !previous.activate(options: []) {
            NSLog("Could not restore the previous application after the frozen-background hint")
        }
    }

    @objc private func openSettings() { settingsWindow?.present() }
    @objc private func openAbout() {
        settingsWindow?.model.section = .about
        settingsWindow?.present()
    }

    @objc private func toolbarMoved() {
        guard let panel = toolbar, let settings = settingsStore, let displays else { return }
        let anchor = panel.barAnchor
        guard let display = displays.displays.first(where: { displays.screen(for: $0.id)?.frame.contains(anchor) == true })
                ?? displays.displays.first(where: \.isPrimary),
              let screen = displays.screen(for: display.id) else {
            NSLog("Could not determine the toolbar display for settings")
            return
        }
        toolbarModel?.setToolbarDisplayID(display.id)
        settings.update {
            $0.toolbar.displayId = display.id
            $0.toolbar.x = anchor.x - screen.visibleFrame.minX
            $0.toolbar.y = screen.visibleFrame.maxY - anchor.y
        }
    }

    static func restoreShortcuts(_ settings: AppSettings, into map: ShortcutMap) {
        for (savedName, savedCombo) in settings.shortcuts {
            let name = savedName == "ToggleQuickAnnotate" ? "QuickAnnotate" : savedName
            guard let action = AppAction(rawValue: name),
                  ![.deleteSelected, .selectColor5, .selectColor6, .selectColor7, .selectColor8].contains(action)
            else { continue }
            guard let value = savedCombo else {
                map.set(action, combo: nil)
                continue
            }
            do {
                var combo = try KeyCombo.parse(value)
                if action == .toolSelect && combo == KeyCombo(key: .s) {
                    combo = KeyCombo(key: .e)
                }
                guard !MacReservedShortcuts.contains(combo), KeyCodeMap.modifiers(for: combo.modifiers) != nil else {
                    NSLog("Ignoring unsupported saved shortcut for %@", name)
                    continue
                }
                map.set(action, combo: combo)
            } catch {
                NSLog("Ignoring invalid saved shortcut for %@: %@", name, String(describing: error))
            }
        }
    }

    func observeShortcuts(_ map: ShortcutMap, settings: SettingsStore) {
        withObservationTracking {
            _ = map.bindings
        } onChange: { [weak self, weak map, weak settings] in
            Task { @MainActor in
                guard let self, let map, let settings else { return }
                Self.saveShortcuts(map, to: settings)
                self.lastSavedShortcuts = map.bindings
                self.observeShortcuts(map, settings: settings)
            }
        }
    }

    private static func saveShortcuts(_ map: ShortcutMap, to settings: SettingsStore) {
        settings.update { saved in
            for action in AppAction.allCases {
                saved.shortcuts.updateValue(map.get(action)?.description, forKey: action.rawValue)
            }
        }
    }

    private func reportHotkeyFailure(_ message: String, requiresQuit: Bool) {
        NSLog("%@", message)
        guard !terminating else { return }
        if !hotkeyErrors.contains(message) { hotkeyErrors.append(message) }
        mustQuitForHotkeyError = mustQuitForHotkeyError || requiresQuit
        guard !hotkeyErrorScheduled else { return }
        hotkeyErrorScheduled = true
        DispatchQueue.main.async { [weak self] in self?.showHotkeyErrors() }
    }

    private func showHotkeyErrors() {
        guard !terminating, !hotkeyErrors.isEmpty else {
            hotkeyErrorScheduled = false
            return
        }
        let previous = NSWorkspace.shared.frontmostApplication
        let alert = NSAlert()
        alert.messageText = "Drona Annotator shortcuts"
        let quit = mustQuitForHotkeyError
        alert.informativeText = hotkeyErrors.joined(separator: "\n") +
            (quit ? "\nDrona will quit to ensure shortcuts are released." :
                "\nUse the toolbar or menu while these shortcuts are unavailable.")
        hotkeyErrors.removeAll()
        mustQuitForHotkeyError = false
        alert.window.level = NSWindow.Level(rawValue: NSWindow.Level.statusBar.rawValue + 3)
        NSApp.activate(ignoringOtherApps: true)
        alert.runModal()
        hotkeyErrorScheduled = false
        if quit {
            NSApp.terminate(nil)
        } else {
            if NSApp.isActive, let previous, previous.processIdentifier != ProcessInfo.processInfo.processIdentifier,
               !previous.isTerminated, !previous.activate(options: []) {
                NSLog("Could not restore the previous application after reporting hotkey errors")
            }
            if !hotkeyErrors.isEmpty {
                hotkeyErrorScheduled = true
                DispatchQueue.main.async { [weak self] in self?.showHotkeyErrors() }
            }
        }
    }

    private var architecture: String {
        #if arch(arm64)
        return "arm64"
        #elseif arch(x86_64)
        return "x86_64"
        #else
        return "unknown"
        #endif
    }
}
