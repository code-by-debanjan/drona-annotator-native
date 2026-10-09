using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Drona.Wpf.Composition;

public sealed class SettingsTrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly Forms.ContextMenuStrip _menu;

    public SettingsTrayIcon(Dispatcher dispatcher, Action openSettings, Action quit)
    {
        _menu = new Forms.ContextMenuStrip();
        _menu.Items.Add("Settings", null, (_, _) => dispatcher.Invoke(openSettings));
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add("Exit", null, (_, _) => dispatcher.Invoke(quit));
        _icon = new Forms.NotifyIcon
        {
            Text = "Drona Annotator", Icon = System.Drawing.SystemIcons.Application,
            ContextMenuStrip = _menu, Visible = true,
        };
        _icon.MouseDoubleClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) { dispatcher.Invoke(openSettings); }
        };
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
        _menu.Dispose();
    }
}