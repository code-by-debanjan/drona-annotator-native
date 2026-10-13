using System.Windows;
using System.Windows.Input;
using Drona.Core.Abstractions;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Domain.Input;
using Drona.Wpf.Toolbar;

namespace Drona.Wpf.Settings;

public sealed class SettingsDialogService : IDisposable
{
    private readonly ToolbarViewModel _toolbar;
    private readonly ToolbarWindow _owner;
    private readonly ShortcutEditorViewModel _editor;
    private readonly ShortcutMap _shortcuts;
    private readonly IWindowController _controller;
    private readonly IDisplayService _displays;
    private readonly ToolbarGate _gate;
    private bool _ownsToolbarLock;
    private bool _previousAnnotationSuspension;
    private bool _returnKeyboardFocus;
    private readonly Action? _flush;
    private readonly AboutViewModel _about;
    private readonly IStartupService? _startup;
    private readonly WhiteboardSettingsViewModel? _whiteboard;
    private SettingsWindow? _window;
    private readonly HashSet<Window> _wired = [];

    public SettingsDialogService(ToolbarViewModel toolbar, ToolbarWindow owner, ShortcutEditorViewModel editor,
        ShortcutMap shortcuts, IWindowController controller, IDisplayService displays, ToolbarGate gate, Action? flush = null, AboutViewModel? about = null,
        IStartupService? startup = null, WhiteboardSettingsViewModel? whiteboard = null)
    {
        _toolbar = toolbar;
        _owner = owner;
        _editor = editor;
        _shortcuts = shortcuts;
        _controller = controller;
        _displays = displays;
        _gate = gate;
        _flush = flush;
        _about = about ?? new AboutViewModel();
        _startup = startup;
        _whiteboard = whiteboard;
    }

    public bool IsOpen => _window?.IsVisible == true;

    // The open Settings window, so a file dialog can be owned by it and stay above the overlays.
    public Window? CurrentWindow => _window;

    public void Attach(Window window)
    {
        if (!_wired.Add(window)) { return; }
        window.PreviewKeyDown += OnLocalShortcut;
        window.Closed += OnWindowClosed;
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        if (sender is not Window window) { return; }
        window.PreviewKeyDown -= OnLocalShortcut;
        window.Closed -= OnWindowClosed;
        _wired.Remove(window);
    }

    private void OnLocalShortcut(object sender, KeyEventArgs e)
    {
        if (e.Handled || _editor.RecordingRow is not null) { return; }
        if (ShortcutRecorder.ReadCombo(e) is { } combo && combo == _shortcuts.Get(AppAction.OpenSettings))
        {
            _toolbar.OpenSettingsCommand.Execute(null);
            e.Handled = true;
        }
    }

    public void Open() => OpenSection(false);
    public void OpenAbout() => OpenSection(true);

    public void Close() => _window?.Close();

    private void OpenSection(bool about)
    {
        if (_window is not null)
        {
            if (about) { _window.SelectAbout(); }
            _window.Show();
            _window.Activate();
            BringToFront();
            return;
        }
        if (_gate.IsLocked) { return; }
        try
        {
            _returnKeyboardFocus = _owner.IsKeyboardFocusWithin;
            _previousAnnotationSuspension = _toolbar.IsAnnotationInputSuspended;
            _ownsToolbarLock = true;
            _toolbar.IsAnnotationInputSuspended = true;
            _gate.Lock();
            _window = new SettingsWindow(_toolbar, _editor, _owner, _controller, _displays, _about, _startup, _whiteboard);
            if (about) { _window.SelectAbout(); }
            var window = _window;
            window.Closed += (_, _) =>
            {
                _window = null;
                try { _flush?.Invoke(); }
                finally { ReleaseToolbarLock(); }
            };
            Attach(window);
            window.Show();
            window.Activate();
            BringToFront();
        }
        catch
        {
            try { _window?.Close(); }
            finally
            {
                _window = null;
                ReleaseToolbarLock();
            }
            throw;
        }
    }

    public void HandleEscape()
    {
        if (_about.IsPreviewVisible) { _about.ClosePreviewCommand.Execute(null); }
        else if (_editor.RecordingRow is not null || _editor.HasConflict) { _editor.Cancel(); }
        else { _window?.Close(); }
    }

    public void BringToFront()
    {
        if (_window?.IsVisible == true) { _window.BringToFront(); }
    }

    public void DisplaysChanged()
    {
        _editor.Cancel();
        _window?.PositionOnToolbarDisplay();
    }

    public void Dispose()
    {
        try { _window?.Close(); }
        finally
        {
            foreach (var window in _wired.ToArray()) { OnWindowClosed(window, EventArgs.Empty); }
            _editor.Dispose();
            ReleaseToolbarLock();
        }
    }

    private void ReleaseToolbarLock()
    {
        if (!_ownsToolbarLock) { return; }
        _ownsToolbarLock = false;
        try { _toolbar.IsAnnotationInputSuspended = _previousAnnotationSuspension; }
        finally
        {
            _gate.Unlock();
            if (_returnKeyboardFocus) { _owner.FocusControls(); }
            _returnKeyboardFocus = false;
        }
    }
}