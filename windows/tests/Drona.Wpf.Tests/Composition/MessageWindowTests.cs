using Drona.Wpf.Composition;
using Xunit;

namespace Drona.Wpf.Tests.Composition;

public class MessageWindowTests
{
    private const int WM_DISPLAYCHANGE = 0x007E;

    [WpfFact]
    public void Creates_a_real_hidden_message_only_window()
    {
        using var window = new MessageWindow();

        Assert.NotEqual(nint.Zero, window.Handle);
    }

    [WpfFact]
    public void Forwards_window_messages_to_subscribers()
    {
        using var window = new MessageWindow();
        int? receivedMsg = null;
        window.Message += (msg, _, _) =>
        {
            receivedMsg = msg;
            return false;
        };

        SendMessage(window.Handle, WM_DISPLAYCHANGE, nint.Zero, nint.Zero);

        Assert.Equal(WM_DISPLAYCHANGE, receivedMsg);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern nint SendMessage(nint hWnd, int msg, nint wParam, nint lParam);
}
