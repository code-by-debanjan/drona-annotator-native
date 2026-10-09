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
using Drona.Wpf.Composition;
using Drona.Wpf.Overlay;
using Drona.Wpf.Toolbar;
using Drona.Wpf.Themes;
using Drona.Wpf.Settings;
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
    private OverlayManager? _overlayManager;
    private ToolbarWindow? _toolbarWindow;
    private WindowsHotkeyService? _hotkeyService;
    private ToolStyleStore? _styleStore;
    private JsonSettingsStore? _settingsStore;
    private SettingsBinding? _settingsBinding;
    private ThemeService? _themeService;
    private ShortcutBindingCoordinator? _shortcutBindings;
    private SettingsDialogService? _settingsDialog;
    private SettingsTrayIcon? _trayIcon;

    protected override void OnStartup(StartupEventArgs e)
    {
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
        var saved = settingsStore.Current;
        var themeService = new ThemeService(Resources, new WindowsSystemThemeSource(), saved.Theme);
        _themeService = themeService;
        var initialStyle = CoreStyle.Create(Swatches.All[saved.ColorIndex], saved.Opacity, saved.Weight, saved.FontSize);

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
        var toolbarViewModel = new ToolbarViewModel(tool, undo, store, mode, styleStore: styleStore);
        var settingsBinding = new SettingsBinding(settingsStore, toolbarViewModel, shortcuts);
        modeEffects.FrozenBackgroundEnabled = toolbarViewModel.FrozenBackground;
        toolbarViewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ToolbarViewModel.FrozenBackground))
            {
                modeEffects.FrozenBackgroundEnabled = toolbarViewModel.FrozenBackground;
            }
            else if (args.PropertyName == nameof(ToolbarViewModel.Theme))
            {
                themeService.SetMode(toolbarViewModel.Theme);
            }
        };
        var factory = new OverlayWindowFactory(store, undo, tool, controller, shortcuts);
        var overlayManager = new OverlayManager(factory, controller);

        var toolbarDisplay = ToolbarPlacement.ResolveDisplay(saved.Toolbar, displayService.GetDisplays());
        var toolbarWindow = new ToolbarWindow(toolbarViewModel, controller, toolbarDisplay, gate, toolOptions, styleStore, displayService,
            saved.Toolbar, shortcuts);
        toolbarWindow.Show();
        settingsBinding.AttachWindow(toolbarWindow, displayService);
        toolOptions.Closed += settingsStore.Flush;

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
        var settingsDialog = new SettingsDialogService(toolbarViewModel, toolbarWindow, shortcutEditor, shortcuts, controller, displayService, gate, settingsStore.Flush, about);
        toolbarViewModel.SettingsRequested += () =>
        {
            if (gate.IsLocked) { return; }
            settingsDialog.Open();
        };
        settingsDialog.Attach(toolbarWindow);
        var trayIcon = new SettingsTrayIcon(Dispatcher, () =>
        {
            toolOptions.Close();
            settingsDialog.Open();
        }, Shutdown, () =>
        {
            toolOptions.Close();
            settingsDialog.OpenAbout();
        });

        hotkeyService.SetScopeActive(HotkeyScope.Always, true);
        modeEffects.HotkeyService = hotkeyService;

        // Bug fix: ModeController starts in Background (Spec 3.1's own default), whose effects are
        // ClickThrough=true/Toolbar=false - but the toolbar is ALREADY visible and the overlays are
        // ALREADY interactive at this point (that's just how they're created), so nothing has ever
        // applied Background's real effects. Without this, the eye icon falsely showed "hidden" (it
        // reads mode.Current) while the user could still draw normally, AND Drawing-scope hotkeys
        // (tool/color/undo keys) silently did nothing until the FIRST manual eye toggle happened to
        // apply them for the first time. Driving the same (Background, ShowToolbar) -> Drawing
        // transition the toolbar's own "Show" button already uses brings every real effect in sync
        // with how the app actually looks on screen, right from the start.
        mode.Handle(ModeEvent.ShowToolbar);

        var hotkeyRouter = new HotkeyActionRouter(toolbarViewModel, mode, gate, toolOptions);
        hotkeyService.Pressed += (_, action) =>
        {
            if (settingsDialog.IsOpen && action == AppAction.ExitDrawing)
            {
                settingsDialog.HandleEscape();
                return;
            }
            hotkeyRouter.Handle(action);
        };

        void ReconcileAndReorder()
        {
            overlayManager.Reconcile(displayService.GetDisplays());
            foreach (var overlay in overlayManager.Windows.Values.OfType<Window>()) { settingsDialog.Attach(overlay); }
            toolbarWindow.BringToFront(); // Spec 3.4: layer order overlays < toolbar < dialogs
            settingsDialog.BringToFront();
        }

        var topmostWatcher = new TopmostWatcher(ReconcileAndReorder);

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
        _trayIcon = trayIcon;

        displayService.DisplaysChanged += (_, _) =>
        {
            toolOptions.OnDisplayChanged();
            Dispatcher.Invoke(() =>
            {
                ReconcileAndReorder();
                mode.Reapply();
                settingsDialog.DisplaysChanged();
                settingsDialog.BringToFront();
            });
        };

        ReconcileAndReorder();
        log.Info("Startup", $"Created {overlayManager.Windows.Count} overlay window(s) at startup.");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _settingsDialog?.Dispose();
        _trayIcon?.Dispose();
        _shortcutBindings?.Dispose();
        // Tool options popup spec §12: flush on exit, not just on the 300ms debounce.
        _styleStore?.Flush();
        _settingsBinding?.Dispose();
        _settingsStore?.Dispose();
        _themeService?.Dispose();
        _hotkeyService?.Dispose();
        base.OnExit(e);
    }
}


