using System.Configuration;
using System.Data;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Application.Settings;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Diagnostics;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Input;
using Drona.Windows.Interop.Displays;
using Drona.Windows.Interop.Hotkeys;
using Drona.Windows.Interop.Paths;
using Drona.Windows.Interop.Windowing;
using Drona.Windows.Interop.Tray;
using Drona.Windows.Interop.Capture;
using Drona.Windows.Interop.Startup;
using Drona.Core.Application.Export;
using Drona.Wpf.Composition;
using Drona.Wpf.Overlay;
using Drona.Wpf.Toolbar;
using Drona.Wpf.Themes;
using Drona.Wpf.Settings;
using Drona.Wpf.Tray;
using DefaultShortcuts = Drona.Core.Domain.Input.DefaultShortcuts;
using CoreStyle = Drona.Core.Domain.Style.Style;
using Swatches = Drona.Core.Domain.Style.Swatches;

namespace Drona.Wpf;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private MessageWindow? _messageWindow;
    private WindowsDisplayService? _displayService;
    private TopmostWatcher? _topmostWatcher;
    private DisplayChangeCoordinator? _displayChanges;
    private OverlayManager? _overlayManager;
    private ToolbarWindow? _toolbarWindow;
    private WindowsHotkeyService? _hotkeyService;
    private ToolStyleStore? _styleStore;
    private JsonSettingsStore? _settingsStore;
    private SettingsBinding? _settingsBinding;
    private ThemeService? _themeService;
    private ShortcutBindingCoordinator? _shortcutBindings;
    private SettingsDialogService? _settingsDialog;
    private ITrayHost? _trayHost;
    private TrayController? _trayController;
    private FrozenBackgroundService? _frozenBackgroundService;
    private LiveBackgroundService? _liveBackgroundService;
    private bool _quitting;
    private SingleInstance? _singleInstance;

    protected override void OnStartup(StartupEventArgs e)
    {
        var loginStartup = StartupServiceFactory.IsStartupLaunch(e.Args);
        var singleInstance = new SingleInstance();
        if (!singleInstance.IsPrimary)
        {
            try { if (!loginStartup) { singleInstance.NotifyPrimary(); } }
            finally { singleInstance.Dispose(); }
            Shutdown();
            return;
        }
        _singleInstance = singleInstance;
        base.OnStartup(e);

        var paths = new WindowsAppPaths();
        IDiagnosticLog log = new RollingFileDiagnosticLog(paths.LogsDirectory);
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        log.Info("Startup", $"Drona Annotator starting. Version={version}, OS={Environment.OSVersion}, Arch={RuntimeInformation.ProcessArchitecture}");

        // Spec 3.13: a crash should leave a trace in the local diagnostic log, not vanish silently.
        DispatcherUnhandledException += (_, ex) =>
        {
            log.Error("Crash", "Unhandled exception", ex.Exception);
        };

        // Spec 3.11 defaults: Arrow, swatch 1, weight 4, font size 24, opacity 1.0. ToolStyleStore
        // (tool options popup) now owns the real per-tool weight/font-size/opacity defaults; this is
        // just ToolController's bootstrap value before ToolbarViewModel's constructor overwrites it.
        var settingsStore = new JsonSettingsStore(paths, log);
        var startupService = StartupServiceFactory.Create();
        var saved = settingsStore.Current;
        var themeService = new ThemeService(Resources, new WindowsSystemThemeSource(), saved.Theme);
        _themeService = themeService;
        var selectedColor = Swatches.Resolve(saved.ColorIndex, saved.CustomColor);
        var initialStyle = CoreStyle.Create(selectedColor, saved.Opacity, saved.Weight, saved.FontSize);

        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var tool = new ToolController(initialStyle);
        var modeEffects = new ModeEffects();
        var mode = new ModeController(modeEffects);
        IWindowController controller = new WindowController();
        var styleStore = new ToolStyleStore();
        var gate = new ToolbarGate();
        var toolOptions = new ToolOptionsController(gate);

        var messageWindow = new MessageWindow();
        var displayService = new WindowsDisplayService(new Win32DisplayNativeApi(), messageWindow);
        var shortcuts = new ShortcutMap(DefaultShortcuts.Windows);
        var whiteboard = new WhiteboardController(mode, () => displayService.GetDisplays().Select(display => display.Id).ToArray());
        var toolbarViewModel = new ToolbarViewModel(tool, undo, store, mode, styleStore: styleStore, whiteboard: whiteboard);
        toolbarViewModel.QuitRequested += RequestQuit;
        var settingsBinding = new SettingsBinding(settingsStore, toolbarViewModel, shortcuts);
        modeEffects.FrozenBackgroundEnabled = toolbarViewModel.FrozenBackground;
        toolbarViewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ToolbarViewModel.FrozenBackground))
            {
                modeEffects.FrozenBackgroundEnabled = toolbarViewModel.FrozenBackground;
            }
            else if (args.PropertyName == nameof(ToolbarViewModel.LiveBackground))
            {
                modeEffects.LiveBackgroundEnabled = toolbarViewModel.LiveBackground;
            }
            else if (args.PropertyName == nameof(ToolbarViewModel.Theme))
            {
                themeService.SetMode(toolbarViewModel.Theme);
            }
        };
        var factory = new OverlayWindowFactory(store, undo, tool, controller, shortcuts, whiteboard);
        var overlayManager = new OverlayManager(factory, controller);

        var toolbarDisplay = ToolbarPlacement.ResolveDisplay(saved.Toolbar, displayService.GetDisplays());
        var toolbarWindow = new ToolbarWindow(toolbarViewModel, controller, toolbarDisplay, gate, toolOptions, styleStore, displayService,
            saved.Toolbar, shortcuts);
        toolbarWindow.Show();
        toolbarWindow.Hide();
        settingsBinding.AttachWindow(toolbarWindow, displayService);
        toolOptions.Closed += settingsStore.Flush;
        async Task<IAsyncDisposable> PrepareCaptureWindows(bool frozen, CancellationToken cancellation)
        {
            var snapshot = await Dispatcher.InvokeAsync(() =>
            {
                var windows = Windows.Cast<Window>().ToArray();
                var overlays = overlayManager.Windows.ToDictionary(pair => (Window)pair.Value,
                    pair => frozen || store.ShapesFor(pair.Key).Count > 0
                        || pair.Value is OverlayWindow { HasFrozenBackground: true });
                return (Windows: windows, Overlays: overlays);
            });
            return await CaptureWindowScope.PrepareAsync(Dispatcher, snapshot.Windows, snapshot.Overlays, gate, tool, cancellation,
                suspendInput: !frozen, restoreHidden: window => !_quitting && (window != toolbarWindow
                    || mode.Current is AppMode.Drawing or AppMode.ClickThroughWithToolbar));
        }
        var capture = new WindowsScreenCaptureService(new DxgiDesktopDuplicationCapture(), new GdiCapture(),
            (_, cancellation) => PrepareCaptureWindows(false, cancellation), log,
            cancellation => PrepareCaptureWindows(true, cancellation));
        var frozenBackground = new FrozenBackgroundService(Dispatcher,
            () => overlayManager.Windows.Values.OfType<IFrozenBackgroundTarget>().Where(target => target.Display.Id != whiteboard.DisplayId).ToArray(),
            capture.CaptureAllAsync, log)
        {
            Enabled = toolbarViewModel.FrozenBackground
        };
        _frozenBackgroundService = frozenBackground;
        modeEffects.FrozenBackgroundService = frozenBackground;
        toolbarViewModel.RefreshBackgroundRequested += frozenBackground.Refresh;

        // Scenario 35: the live mirror takes over from the freeze while the setting is on; a failure falls back (C-LIVE-3).
        var liveBackground = new LiveBackgroundService(Dispatcher,
            () => overlayManager.Windows.Values.OfType<IFrozenBackgroundTarget>().Where(target => target.Display.Id != whiteboard.DisplayId).ToArray(),
            () => new DxgiLiveCapture(),
            () => Windows.Cast<Window>().Select(window => new System.Windows.Interop.WindowInteropHelper(window).Handle).ToArray(), log);
        _liveBackgroundService = liveBackground;
        modeEffects.LiveBackgroundService = liveBackground;
        modeEffects.LiveBackgroundEnabled = toolbarViewModel.LiveBackground;
        liveBackground.Unavailable += _ => toolbarViewModel.ExportStatus = toolbarViewModel.FrozenBackground
            ? "Live background isn't available on this display. Drawing still works. Using the frozen screen instead."
            : "Live background isn't available on this display. Drawing still works.";

        // Scenario 34: a display that shows the whiteboard takes no screen capture and shows the board
        // surface and the board's own marks instead of the screen marks.
        void ApplyBoard()
        {
            foreach (var (displayId, window) in overlayManager.Windows)
            {
                if (window is not OverlayWindow overlay) { continue; }
                overlay.SetBoard(whiteboard.IsVisible && whiteboard.DisplayId == displayId, whiteboard.Color);
                if (whiteboard.DisplayId == displayId)
                {
                    overlay.SetFrozenBackground(null);
                    overlay.SetBackgroundPending(false);
                }
            }
            frozenBackground.TargetsChanged();
            liveBackground.TargetsChanged();
        }
        whiteboard.Changed += (_, _) => ApplyBoard();
        whiteboard.ClosedForRemovedDisplay += (_, _) => toolbarViewModel.ExportStatus =
            "The whiteboard closed because its display was disconnected. Your marks will return with the display.";
        var focusToolbarRequested = false;
        void FocusToolbarWhenReady()
        {
            if (!focusToolbarRequested || _quitting) { return; }
            if (mode.Current is not (AppMode.Drawing or AppMode.ClickThroughWithToolbar))
            {
                focusToolbarRequested = false;
                return;
            }
            if (frozenBackground.IsCapturing) { return; }
            focusToolbarRequested = false;
            toolbarWindow.BringToFront();
            toolbarWindow.FocusControls();
        }
        mode.ModeChanged += (_, _) =>
        {
            if (mode.Current is not (AppMode.Drawing or AppMode.ClickThroughWithToolbar)) { focusToolbarRequested = false; }
        };
        frozenBackground.CaptureFinished += () =>
        {
            if (!_quitting) { modeEffects.SetToolbarVisible(mode.Current is AppMode.Drawing or AppMode.ClickThroughWithToolbar); }
            FocusToolbarWhenReady();
        };
        toolbarViewModel.ConfigureExport(new ExportService(capture, new WpfExportCompositor(), paths, clipboard: new WpfClipboardService()), () =>
        {
            var center = toolbarWindow.PointToScreen(new Point(toolbarWindow.ActualWidth / 2, toolbarWindow.ActualHeight / 2));
            var displays = displayService.GetDisplays();
            return displays.FirstOrDefault(display => center.X >= display.Bounds.X && center.X < display.Bounds.X + display.Bounds.Width
                && center.Y >= display.Bounds.Y && center.Y < display.Bounds.Y + display.Bounds.Height)
                ?? displays.First(display => display.IsPrimary);
        });

        // Tool options popup spec FR-7/S24: a press on the canvas closes the popup, without
        // swallowing it - the stroke still begins normally right after.
        tool.CanvasPointerDown += toolOptions.OnCanvasPointerDown;

        // §5.1 close triggers: the whole app losing focus (Alt+Tab, clicking another app) and any
        // display/monitor-layout change both close the popup.
        Deactivated += (_, _) => toolOptions.OnAppDeactivated();

        // Scenario 12 (OVL-2): now that both exist, give ModeEffects the real references it needs
        // to drive click-through/toolbar-visibility side effects from ModeController transitions.
        modeEffects.OverlayManager = overlayManager;
        modeEffects.ToolbarWindow = toolbarWindow;

        // Scenario 14 (KEY-2): real global hotkeys. Always is active from startup (Spec 3.6);
        // Drawing follows ModeController through modeEffects.HotkeyService, assigned below.
        var hotkeyService = new WindowsHotkeyService(new Win32HotkeyNativeApi(), messageWindow, messageWindow.Handle);
        var shortcutBindings = new ShortcutBindingCoordinator(shortcuts, hotkeyService);
        var shortcutEditor = new ShortcutEditorViewModel(shortcuts, hotkeyService, shortcutBindings);
        var about = new AboutViewModel(() => DiagnosticsReportFactory.Create(paths, displayService,
            () => settingsStore.Current.SchemaVersion >= 1));
        var whiteboardSettings = new WhiteboardSettingsViewModel(whiteboard, displayService, () => toolbarViewModel.ToolbarDisplayId,
            addImages: () => toolbarViewModel.AddImagesAsync());
        var settingsDialog = new SettingsDialogService(toolbarViewModel, toolbarWindow, shortcutEditor, shortcuts, controller, displayService, gate, settingsStore.Flush, about, startupService, whiteboardSettings);
        whiteboardSettings.BoardOpened += displayId =>
        {
            if (displayService.GetDisplays().FirstOrDefault(display => display.Id == displayId) is { } boardDisplay)
            {
                toolbarWindow.MoveToDisplay(boardDisplay);
            }
            settingsDialog.Close();
            toolbarWindow.BringToFront();
        };
        // Scenario 36: pictures. The file dialog is owned by Settings or the toolbar so it stays above the overlays.
        toolbarViewModel.ConfigureImages(new BoardImageService(whiteboard, tool, displayService),
            () => ImageFilePicker.Pick(settingsDialog.CurrentWindow ?? toolbarWindow));
        whiteboardSettings.ImagesAdded += () =>
        {
            settingsDialog.Close();
            toolbarWindow.BringToFront();
        };
        toolbarViewModel.SettingsRequested += () =>
        {
            if (gate.IsLocked || frozenBackground.IsCapturing) { return; }
            settingsDialog.Open();
        };
        settingsDialog.Attach(toolbarWindow);
        var trayHost = new TrayHost(Dispatcher);
        frozenBackground.FrameReady += () =>
        {
            if (_quitting || settingsStore.Current.FrozenBackgroundHintShown) { return; }
            trayHost.ShowFrozenBackgroundHint();
            settingsStore.Update(settings => settings with { FrozenBackgroundHintShown = true });
            settingsStore.Flush();
        };
        var trayController = new TrayController(trayHost, mode, () =>
        {
            focusToolbarRequested = true;
            FocusToolbarWhenReady();
        }, () =>
        {
            if (frozenBackground.IsCapturing) { return; }
            toolOptions.Close();
            settingsDialog.Open();
        }, () =>
        {
            if (frozenBackground.IsCapturing) { return; }
            toolOptions.Close();
            settingsDialog.OpenAbout();
        }, RequestQuit, () => gate.IsLocked);
        gate.LockChanged += trayController.Refresh;

        hotkeyService.RegistrationFailed += (action, result) =>
        {
            var name = new ShortcutRow(action).Name;
            var reason = result == HotkeyResult.AlreadyInUse ? "Another app is using this shortcut." : "Windows rejected this shortcut.";
            shortcutEditor.Status = $"{name}: {reason} Choose another binding in Settings > Shortcuts.";
            log.Warn("Hotkeys", $"Registration failed for {action}: {result}.");
            trayHost.ShowHotkeyFailure(shortcutEditor.Status);
        };
        hotkeyService.SetScopeActive(HotkeyScope.Always, true);
        modeEffects.HotkeyService = hotkeyService;

        var hotkeyRouter = new HotkeyActionRouter(toolbarViewModel, mode, gate, toolOptions, new WindowsPointerLocator(displayService));
        hotkeyService.Pressed += (_, action) =>
        {
            if (settingsDialog.IsOpen && action == AppAction.ExitDrawing)
            {
                settingsDialog.HandleEscape();
                return;
            }
            hotkeyRouter.Handle(action);
            FocusToolbarWhenReady();
        };

        IReadOnlyList<Drona.Core.Domain.Displays.DisplayInfo>? previousDisplays = null;
        void ReconcileAndReorder(IReadOnlyList<Drona.Core.Domain.Displays.DisplayInfo> displays)
        {
            if (_quitting) { return; }
            var changed = previousDisplays is null || !previousDisplays.SequenceEqual(displays);
            if (changed) { toolOptions.OnDisplayChanged(); }
            whiteboard.DisplaysChanged();
            overlayManager.Reconcile(displays);
            ApplyBoard();
            whiteboardSettings.Refresh();
            foreach (var overlay in overlayManager.Windows.Values.OfType<Window>()) { settingsDialog.Attach(overlay); }
            toolbarWindow.EnsureVisible();
            mode.Reapply();
            if (changed && displays.Count > 0) { settingsDialog.DisplaysChanged(); }
            previousDisplays = displays.ToArray();
            toolbarWindow.BringToFront(); // Spec 3.4: layer order overlays < toolbar < dialogs
            settingsDialog.BringToFront();
        }

        var displayChanges = new DisplayChangeCoordinator(Dispatcher, displayService,
            () => toolbarWindow.IsDragging || _quitting, ReconcileAndReorder);
        toolbarWindow.DragCompleted += displayChanges.RequestReconcile;
        var topmostWatcher = new TopmostWatcher(displayChanges.RequestReconcile);

        _displayChanges = displayChanges;
        _messageWindow = messageWindow;
        _displayService = displayService;
        _overlayManager = overlayManager;
        _topmostWatcher = topmostWatcher;
        _toolbarWindow = toolbarWindow;
        _hotkeyService = hotkeyService;
        _styleStore = styleStore;
        _settingsStore = settingsStore;
        _settingsBinding = settingsBinding;
        _shortcutBindings = shortcutBindings;
        _settingsDialog = settingsDialog;
        _trayHost = trayHost;
        _trayController = trayController;

        ReconcileAndReorder(displayService.GetDisplays());
        singleInstance.StartListening(() => Dispatcher.BeginInvoke(() =>
        {
            if (_quitting) { return; }
            if (settingsDialog.IsOpen) { settingsDialog.BringToFront(); return; }
            toolOptions.Close();
            trayController.Handle(TrayAction.ShowToolbar);
        }));
        if (!loginStartup && OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) && !saved.TrayHintShown)
        {
            trayHost.ShowPinningHint();
            settingsStore.Update(settings => settings with { TrayHintShown = true });
            settingsStore.Flush();
        }
        log.Info("Startup", $"Created {overlayManager.Windows.Count} overlay window(s) at startup.");
    }

    private void RequestQuit()
    {
        if (_quitting) { return; }
        _quitting = true;
        _displayChanges?.Dispose();
        _frozenBackgroundService?.Dispose();
        _liveBackgroundService?.Dispose();
        _singleInstance?.Dispose();
        _singleInstance = null;
        _topmostWatcher?.Dispose();
        _hotkeyService?.Dispose();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _quitting = true;
        _displayChanges?.Dispose();
        _frozenBackgroundService?.Dispose();
        _liveBackgroundService?.Dispose();
        _singleInstance?.Dispose();
        _singleInstance = null;
        _topmostWatcher?.Dispose();
        _settingsDialog?.Dispose();
        _trayController?.Dispose();
        _trayHost?.Dispose();
        _shortcutBindings?.Dispose();
        // Tool options popup spec §12: flush on exit, not just on the 300ms debounce.
        _styleStore?.Flush();
        _settingsBinding?.Dispose();
        _settingsStore?.Dispose();
        _themeService?.Dispose();
        _hotkeyService?.Dispose();
        _displayService?.Dispose();
        _messageWindow?.Dispose();
        base.OnExit(e);
    }
}


