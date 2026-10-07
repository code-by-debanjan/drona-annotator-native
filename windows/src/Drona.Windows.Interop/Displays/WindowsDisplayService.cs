using System.Timers;
using Drona.Core.Abstractions;
using Drona.Core.Domain.Displays;
using Drona.Windows.Interop.Native;
using Timer = System.Timers.Timer;

namespace Drona.Windows.Interop.Displays;

public sealed class WindowsDisplayService : IDisplayService, IDisposable
{
    private const int WM_DISPLAYCHANGE = 0x007E;
    private const int WM_SETTINGCHANGE = 0x001A;

    private readonly IDisplayNativeApi _api;
    private readonly IWindowMessageSource _messageSource;
    private readonly Timer _debounce;

    public WindowsDisplayService(IDisplayNativeApi api, IWindowMessageSource messageSource, double debounceMilliseconds = 300)
    {
        _api = api;
        _messageSource = messageSource;
        _debounce = new Timer(debounceMilliseconds) { AutoReset = false };
        _debounce.Elapsed += OnDebounceElapsed;
        _messageSource.Message += OnMessage;
    }

    public event EventHandler? DisplaysChanged;

    // Spec 3.4/D15: primary first; stable id and friendly name from the active display-config
    // paths, joined to GDI monitor data by the path's source device name; on any join failure, fall
    // back to the GDI device name as the id and "Display N" (1-based enumeration order) as the name.
    public IReadOnlyList<DisplayInfo> GetDisplays()
    {
        var monitors = _api.EnumerateMonitors();
        var pathsByGdiName = _api.QueryDisplayPaths().ToDictionary(path => path.SourceGdiDeviceName);

        var displays = new List<DisplayInfo>();
        for (var i = 0; i < monitors.Count; i++)
        {
            var monitor = monitors[i];
            var fallbackName = $"Display {i + 1}";

            string id;
            string name;
            if (pathsByGdiName.TryGetValue(monitor.GdiDeviceName, out var path))
            {
                id = path.StableId;
                name = string.IsNullOrWhiteSpace(path.FriendlyName) ? fallbackName : path.FriendlyName;
            }
            else
            {
                id = monitor.GdiDeviceName;
                name = fallbackName;
            }

            displays.Add(new DisplayInfo(id, name, monitor.Bounds, monitor.Scale, monitor.IsPrimary));
        }

        return [.. displays.OrderByDescending(display => display.IsPrimary)];
    }

    public void Dispose()
    {
        _messageSource.Message -= OnMessage;
        _debounce.Elapsed -= OnDebounceElapsed;
        _debounce.Dispose();
    }

    private bool OnMessage(int msg, nint wParam, nint lParam)
    {
        if (msg is WM_DISPLAYCHANGE or WM_SETTINGCHANGE)
        {
            // Restart on every message in a burst (e.g. docking); only the final one survives the
            // debounce window, so exactly one DisplaysChanged is raised (Roadmap Scenario 7).
            _debounce.Stop();
            _debounce.Start();
        }

        return false; // never claim handled; other listeners may care about the same message
    }

    private void OnDebounceElapsed(object? sender, ElapsedEventArgs e) => DisplaysChanged?.Invoke(this, EventArgs.Empty);
}
