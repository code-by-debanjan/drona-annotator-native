namespace OverlaySpike.Wpf;

public interface ISpikeOverlayWindow
{
    nint Handle { get; }
    Interop.DisplayInfo Display { get; }
    void SetClickThrough(bool enabled);
    System.Windows.Point GetDotScreenCenter();
}
