using System.Configuration;
using System.Data;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Diagnostics;
using Drona.Core.Domain.History;
using Drona.Windows.Interop.Displays;
using Drona.Windows.Interop.Paths;
using Drona.Windows.Interop.Windowing;
using Drona.Wpf.Composition;
using Drona.Wpf.Overlay;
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

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var paths = new WindowsAppPaths();
        IDiagnosticLog log = new RollingFileDiagnosticLog(paths.LogsDirectory);
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        log.Info("Startup", $"Drona Annotator starting. Version={version}, OS={Environment.OSVersion}, Arch={RuntimeInformation.ProcessArchitecture}");

        // Spec 3.11 defaults: Arrow, swatch 1, weight 4, font size 24, opacity 1.0. Settings
        // persistence (Scenario 13+) will replace this fixed default later.
        var initialStyle = CoreStyle.Create(Swatches.All[0], opacity: 1.0, weight: 4, fontSize: 24);

        var store = new DisplayCanvasStore();
        var undo = new UndoCoordinator();
        var tool = new ToolController(initialStyle);
        IWindowController controller = new WindowController();

        var messageWindow = new MessageWindow();
        var displayService = new WindowsDisplayService(new Win32DisplayNativeApi(), messageWindow);
        var factory = new OverlayWindowFactory(store, undo, tool, controller);
        var overlayManager = new OverlayManager(factory, controller);
        var topmostWatcher = new TopmostWatcher(() => overlayManager.Reconcile(displayService.GetDisplays()));

        _messageWindow = messageWindow;
        _displayService = displayService;
        _overlayManager = overlayManager;
        _topmostWatcher = topmostWatcher;

        displayService.DisplaysChanged += (_, _) =>
            Dispatcher.Invoke(() => overlayManager.Reconcile(displayService.GetDisplays()));

        overlayManager.Reconcile(displayService.GetDisplays());
        log.Info("Startup", $"Created {overlayManager.Windows.Count} overlay window(s) at startup.");
    }
}

