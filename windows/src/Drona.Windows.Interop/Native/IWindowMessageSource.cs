namespace Drona.Windows.Interop.Native;

// Lets WPF-free Interop services react to Win32 messages without depending on HwndSource.
// Implemented in Drona.Wpf by MessageWindow.
public interface IWindowMessageSource
{
    event Func<int, nint, nint, bool>? Message;
}
