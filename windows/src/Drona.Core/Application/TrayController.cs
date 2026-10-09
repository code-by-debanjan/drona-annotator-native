using Drona.Core.Abstractions;

namespace Drona.Core.Application;

public sealed class TrayController : IDisposable
{
    private readonly ITrayHost _tray;
    private readonly ModeController _mode;
    private readonly Action _showToolbar;
    private readonly Action _settings;
    private readonly Action _about;
    private readonly Action _quit;
    private readonly Func<bool> _isBlocked;

    public TrayController(ITrayHost tray, ModeController mode, Action showToolbar, Action settings, Action about, Action quit, Func<bool>? isBlocked = null)
    {
        _tray = tray;
        _mode = mode;
        _showToolbar = showToolbar;
        _settings = settings;
        _about = about;
        _quit = quit;
        _isBlocked = isBlocked ?? (() => false);
        _tray.Clicked += OnClicked;
        _tray.CommandInvoked += OnCommand;
        _mode.ModeChanged += OnModeChanged;
        Refresh();
    }

    private void OnClicked(object? sender, EventArgs e) => Handle(TrayAction.QuickAnnotate);
    private void OnCommand(object? sender, TrayAction action) => Handle(action);
    private void OnModeChanged(object? sender, EventArgs e) => Refresh();

    public void Handle(TrayAction action)
    {
        if (_isBlocked() && action is TrayAction.QuickAnnotate or TrayAction.ShowToolbar) { return; }
        switch (action)
        {
            case TrayAction.QuickAnnotate: _mode.Handle(ModeEvent.QuickAnnotate); break;
            case TrayAction.ShowToolbar:
                _mode.Handle(ModeEvent.ShowToolbar);
                _showToolbar();
                break;
            case TrayAction.Settings: _settings(); break;
            case TrayAction.About: _about(); break;
            case TrayAction.Quit: _quit(); break;
        }
    }

    public void Refresh()
    {
        var blocked = _isBlocked();
        _tray.SetMenu([
            new(TrayAction.QuickAnnotate, "Quick Annotate", !blocked && _mode.Current is AppMode.Background or AppMode.QuickDrawing, _mode.Current == AppMode.QuickDrawing),
            new(TrayAction.ShowToolbar, "Show Toolbar", !blocked),
            new(TrayAction.Settings, "Settings"),
            new(TrayAction.About, "About"),
            new(TrayAction.Quit, "Quit"),
        ]);
        _tray.SetIconState(_mode.Current);
    }

    public void Dispose()
    {
        _tray.Clicked -= OnClicked;
        _tray.CommandInvoked -= OnCommand;
        _mode.ModeChanged -= OnModeChanged;
    }
}