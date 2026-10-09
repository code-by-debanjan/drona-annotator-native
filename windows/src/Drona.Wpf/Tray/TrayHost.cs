using System.Windows.Threading;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Wpf.Settings;
using Forms = System.Windows.Forms;

namespace Drona.Wpf.Tray;

public sealed class TrayHost : ITrayHost
{
    private readonly Dispatcher _dispatcher;
    private readonly Forms.NotifyIcon _icon;
    private readonly Forms.ContextMenuStrip _menu;
    private readonly System.Drawing.Icon _appIcon;
    private bool _disposed;

    public TrayHost(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _menu = new Forms.ContextMenuStrip();
        using var stream = System.Windows.Application.GetResourceStream(new Uri("/Drona.Wpf;component/Assets/Icons/Drona.ico", UriKind.Relative))!.Stream;
        _appIcon = new System.Drawing.Icon(stream);
        _icon = new Forms.NotifyIcon
        {
            Text = AppIdentity.Name, Icon = _appIcon, ContextMenuStrip = _menu, Visible = true,
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                _dispatcher.Invoke(() => { if (!_disposed) { Clicked?.Invoke(this, EventArgs.Empty); } });
            }
        };
    }

    public event EventHandler? Clicked;
    public event EventHandler<TrayAction>? CommandInvoked;

    public void SetMenu(IReadOnlyList<TrayMenuItem> items)
    {
        if (_disposed) { return; }
        var previous = _menu.Items.Cast<Forms.ToolStripItem>().ToArray();
        _menu.Items.Clear();
        foreach (var item in previous) { item.Dispose(); }
        foreach (var item in items)
        {
            if (item.Action == TrayAction.Quit) { _menu.Items.Add(new Forms.ToolStripSeparator()); }
            var menuItem = new Forms.ToolStripMenuItem(item.Label) { Enabled = item.Enabled, Checked = item.Checked };
            menuItem.Click += (_, _) => _dispatcher.Invoke(() =>
            {
                if (!_disposed) { CommandInvoked?.Invoke(this, item.Action); }
            });
            _menu.Items.Add(menuItem);
        }
    }

    public void SetIconState(AppMode mode)
    {
        if (!_disposed)
        {
            _icon.Text = mode == AppMode.QuickDrawing ? AppIdentity.Name + " - Quick Annotate active" : AppIdentity.Name;
        }
    }

    public void Dispose()
    {
        if (_disposed) { return; }
        _disposed = true;
        _icon.Visible = false;
        _icon.Dispose();
        _appIcon.Dispose();
        _menu.Dispose();
    }
}