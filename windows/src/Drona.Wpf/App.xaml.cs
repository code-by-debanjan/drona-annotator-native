using System.Configuration;
using System.Data;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Diagnostics;
using Drona.Core.Domain.History;
using Drona.Windows.Interop.Displays;
using Drona.Windows.Interop.Hotkeys;
using Drona.Windows.Interop.Paths;
using Drona.Windows.Interop.Windowing;
using Drona.Wpf.Composition;
using Drona.Wpf.Overlay;
using Drona.Wpf.Toolbar;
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

        // Spec 3.11 defaults: Arrow, swatch 1, weight 4, font size 24, opacity 1.0. Settings
        // persistence (Scenario 13+) will replace this fixed default later.
        var initialStyle = CoreStyle.Create(Swatches.All[0], opacity: 1.0, weight: 4, fontSize: 24);

        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var tool = new ToolController(initialStyle);
        var modeEffects = new ModeEffects();
        var mode = new ModeController(modeEffects);
        IWindowController controller = new WindowController();

        var messageWindow = new MessageWindow();
        var displayService = new WindowsDisplayService(new Win32DisplayNativeApi(), messageWindow);
        var factory = new OverlayWindowFactory(store, undo, tool, controller);
        var overlayManager = new OverlayManager(factory, controller);

        var toolbarViewModel = new ToolbarViewModel(tool, undo, store, mode);
        var primaryDisplay = displayService.GetDisplays().First(display => display.IsPrimary);
        var toolbarWindow = new ToolbarWindow(toolbarViewModel, controller, primaryDisplay);
        toolbarWindow.Show();

        // Scenario 12 (OVL-2): now that both exist, give ModeEffects the real references it needs
        // to drive click-through/toolbar-visibility side effects from ModeController transitions.
        modeEffects.OverlayManager = overlayManager;
        modeEffects.ToolbarWindow = toolbarWindow;

        // Scenario 14 (KEY-2): real global hotkeys. Always is active from startup (Spec 3.6);
        // Drawing follows ModeController through modeEffects.HotkeyService, assigned below.
        var hotkeyService = new WindowsHotkeyService(new Win32HotkeyNativeApi(), messageWindow, messageWindow.Handle);
        foreach (var (action, combo) in DefaultShortcuts.Windows)
        {
            if (combo is null)
            {
                continue;
            }

            var result = hotkeyService.Register(action, combo, ShortcutScopes.For(action));
            if (result != HotkeyResult.Ok)
            {
                log.Warn("Hotkeys", $"Could not register default shortcut for {action} ({combo}): {result}.");
            }
        }

        hotkeyService.SetScopeActive(HotkeyScope.Always, true);
        modeEffects.HotkeyService = hotkeyService;

        var hotkeyRouter = new HotkeyActionRouter(toolbarViewModel, mode);
        hotkeyService.Pressed += (_, action) => hotkeyRouter.Handle(action);

        void ReconcileAndReorder()
        {
            overlayManager.Reconcile(displayService.GetDisplays());
            toolbarWindow.BringToFront(); // Spec 3.4: layer order overlays < toolbar < dialogs
        }

        var topmostWatcher = new TopmostWatcher(ReconcileAndReorder);

        _messageWindow = messageWindow;
        _displayService = displayService;
        _overlayManager = overlayManager;
        _topmostWatcher = topmostWatcher;
        _toolbarWindow = toolbarWindow;
        _hotkeyService = hotkeyService;

        displayService.DisplaysChanged += (_, _) => Dispatcher.Invoke(ReconcileAndReorder);

        ReconcileAndReorder();
        log.Info("Startup", $"Created {overlayManager.Windows.Count} overlay window(s) at startup.");
    }
}

