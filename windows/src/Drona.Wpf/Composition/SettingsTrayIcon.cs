using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace Drona.Wpf.Composition;

public sealed class SettingsTrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly Forms.ContextMenuStrip _menu;
    private readonly System.Drawing.Icon _appIcon;

    public SettingsTrayIcon(Dispatcher dispatcher, Action openSettings, Action quit, Action? openAbout = null)
    {
        _menu = new Forms.ContextMenuStrip();
        _menu.Items.Add("Settings", null, (_, _) => dispatcher.Invoke(openSettings));
        if (openAbout is not null) { _menu.Items.Add("About", null, (_, _) => dispatcher.Invoke(openAbout)); }
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add("Exit", null, (_, _) => dispatcher.Invoke(quit));
        using var iconStream = System.Windows.Application.GetResourceStream(new Uri("/Drona.Wpf;component/Assets/Icons/Drona.ico", UriKind.Relative))!.Stream;
        _appIcon = new System.Drawing.Icon(iconStream);
        _icon = new Forms.NotifyIcon
        {
            Text = Settings.AppIdentity.Name, Icon = _appIcon,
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
        _appIcon.Dispose();
        _menu.Dispose();
    }
}