using System.Windows.Threading;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Wpf.Settings;
using Drona.Wpf.Themes;
using Forms = System.Windows.Forms;

namespace Drona.Wpf.Tray;

public sealed class TrayHost : ITrayHost
{
    private readonly Dispatcher _dispatcher;
    private readonly Forms.NotifyIcon _icon;
    private readonly Forms.ContextMenuStrip _menu;
    private System.Drawing.Icon _appIcon;
    private readonly ISystemThemeSource _system;
    private AppMode _mode;
    private bool _disposed;

    public TrayHost(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _menu = new Forms.ContextMenuStrip();
        _system = new WindowsSystemThemeSource(systemAppearance: true);
        _appIcon = TrayIconRenderer.Create(_system.IsLight, _system.IsHighContrast, false);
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
        _system.Changed += OnSystemThemeChanged;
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
            _mode = mode;
            RefreshIcon();
        }
    }

    private void OnSystemThemeChanged(object? sender, EventArgs e) => _dispatcher.BeginInvoke(() =>
    {
        if (!_disposed) { RefreshIcon(); }
    });

    private void RefreshIcon()
    {
        var next = TrayIconRenderer.Create(_system.IsLight, _system.IsHighContrast, _mode == AppMode.QuickDrawing);
        var previous = _appIcon;
        _appIcon = next;
        _icon.Icon = next;
        previous.Dispose();
    }

    public void ShowPinningHint()
    {
        if (_disposed) { return; }
        _icon.ShowBalloonTip(10000, AppIdentity.Name,
            "If Drona is hidden under the tray overflow arrow, drag its icon beside the clock or enable it in Taskbar settings > Other system tray icons.",
            Forms.ToolTipIcon.Info);
    }

    public void ShowHotkeyFailure(string message)
    {
        if (_disposed) { return; }
        _icon.ShowBalloonTip(10000, AppIdentity.Name, message, Forms.ToolTipIcon.Warning);
    }

    public void ShowFrozenBackgroundHint()
    {
        if (_disposed) { return; }
        _icon.ShowBalloonTip(10000, AppIdentity.Name,
            "The screen is frozen while drawing. Turn it off with the toolbar snowflake or Settings > Drawing. Refresh background captures a new frame.",
            Forms.ToolTipIcon.Info);
    }

    public void Dispose()
    {
        if (_disposed) { return; }
        _disposed = true;
        _system.Changed -= OnSystemThemeChanged;
        _system.Dispose();
        _icon.Visible = false;
        _icon.Dispose();
        _appIcon.Dispose();
        _menu.Dispose();
    }
}