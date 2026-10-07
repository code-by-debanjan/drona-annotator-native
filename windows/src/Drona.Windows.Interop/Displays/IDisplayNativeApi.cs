using Drona.Core.Domain.Displays;

namespace Drona.Windows.Interop.Displays;

// Raw monitor bounds/scale as GDI reports them. GdiDeviceName (e.g. "\\.\DISPLAY1") is NOT stable
// across replugs/reboots - only used to join against DisplayPathInfo for the real stable id.
public sealed record RawMonitor(string GdiDeviceName, PixelRect Bounds, double Scale, bool IsPrimary);

// From the active display-config paths: the stable monitor device path (D15) and friendly name,
// keyed by the GDI device name of the path's source so WindowsDisplayService can join the two.
public sealed record DisplayPathInfo(string SourceGdiDeviceName, string StableId, string FriendlyName);

// Puts the raw Win32 calls behind an interface so WindowsDisplayService's sorting, id-fallback and
// debounce logic can be tested with fakes (Roadmap Scenario 7 plan step 7).
public interface IDisplayNativeApi
{
    IReadOnlyList<RawMonitor> EnumerateMonitors();

    IReadOnlyList<DisplayPathInfo> QueryDisplayPaths();
}
