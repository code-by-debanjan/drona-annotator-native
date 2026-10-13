using System.ComponentModel;
using System.Windows;
using Drona.Core.Abstractions;
using Drona.Core.Application.Settings;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Domain.Input;
using Drona.Core.Domain.Style;
using Drona.Wpf.Toolbar;

namespace Drona.Wpf.Composition;

public sealed class SettingsBinding : IDisposable
{
    private readonly JsonSettingsStore _store;
    private readonly ToolbarViewModel _toolbar;
    private readonly ShortcutMap _shortcuts;
    private ToolbarWindow? _window;
    private IDisplayService? _displays;

    public SettingsBinding(JsonSettingsStore store, ToolbarViewModel toolbar, ShortcutMap shortcuts)
    {
        _store = store;
        _toolbar = toolbar;
        _shortcuts = shortcuts;
        var saved = store.Current;
        foreach (var (tool, values) in saved.GetToolStyles())
        {
            toolbar.StyleStore.Set(tool, values);
        }
        toolbar.SelectToolCommand.Execute(saved.Tool);
        toolbar.SelectColorCommand.Execute(Swatches.Resolve(saved.ColorIndex, saved.CustomColor));
        toolbar.Layout = saved.Toolbar.Layout;
        toolbar.Theme = saved.Theme;
        toolbar.FrozenBackground = saved.FrozenBackground;
        toolbar.LiveBackground = saved.LiveBackground;
        toolbar.ShapeSelectionEnabled = saved.ShapeSelectionEnabled;
        toolbar.LoadPerDisplayUndo(saved.PerDisplayUndo);
        toolbar.BoardColor = saved.BoardColor;
        toolbar.EraserMode = saved.EraserMode;
        var bindings = new Dictionary<AppAction, KeyCombo?>(DefaultShortcuts.Windows);
        foreach (var (name, combo) in saved.Shortcuts)
        {
            bindings[Enum.Parse<AppAction>(name)] = combo is null ? null : KeyCombo.Parse(combo);
        }
        shortcuts.ResetToDefaults(bindings);
        toolbar.PropertyChanged += OnToolbarChanged;
        toolbar.StyleStore.Changed += OnStyleChanged;
        shortcuts.Changed += OnShortcutsChanged;
    }

    public void AttachWindow(ToolbarWindow window, IDisplayService displays)
    {
        _window = window;
        _displays = displays;
        window.LocationChanged += OnLocationChanged;
        CaptureLocation();
    }

    private void OnToolbarChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(ToolbarViewModel.CurrentTool) or nameof(ToolbarViewModel.CurrentColor)
            or nameof(ToolbarViewModel.Layout) or nameof(ToolbarViewModel.Theme)
            or nameof(ToolbarViewModel.FrozenBackground) or nameof(ToolbarViewModel.LiveBackground) or nameof(ToolbarViewModel.ShapeSelectionEnabled)
            or nameof(ToolbarViewModel.PerDisplayUndo) or nameof(ToolbarViewModel.BoardColor)
            or nameof(ToolbarViewModel.EraserMode)))
        {
            return;
        }
        CapturePreferences();
    }

    private void OnStyleChanged(Drona.Core.Application.Tool tool) => CapturePreferences();

    private void CapturePreferences()
    {
        var active = _toolbar.StyleStore.Get(_toolbar.CurrentTool);
        _store.Update(settings => settings with
        {
            Tool = _toolbar.CurrentTool,
            ColorIndex = _toolbar.CurrentColor.IsCustom ? 8 : Math.Clamp(Swatches.All.ToList().IndexOf(_toolbar.CurrentColor), 0, Swatches.All.Count - 1),
            CustomColor = _toolbar.CurrentColor.IsCustom ? _toolbar.CurrentColor.Hex : null,
            Weight = _toolbar.CurrentTool == Drona.Core.Application.Tool.Text ? settings.Weight : active.Primary,
            FontSize = _toolbar.CurrentTool == Drona.Core.Application.Tool.Text ? active.Primary : settings.FontSize,
            Opacity = active.Opacity,
            Toolbar = settings.Toolbar with { Layout = _toolbar.Layout },
            Theme = _toolbar.Theme,
            FrozenBackground = _toolbar.FrozenBackground,
            LiveBackground = _toolbar.LiveBackground,
            ShapeSelectionEnabled = _toolbar.ShapeSelectionEnabled,
            PerDisplayUndo = _toolbar.PerDisplayUndo,
            BoardColor = _toolbar.BoardColor,
            EraserMode = _toolbar.EraserMode,
            ToolStyles = Enum.GetValues<Drona.Core.Application.Tool>().ToDictionary(tool => tool.ToString(), tool =>
            {
                var values = _toolbar.StyleStore.Get(tool);
                return new ToolStyleSetting(values.Primary, values.Opacity);
            }),
        });
    }

    private void OnShortcutsChanged(object? sender, EventArgs e) => _store.Update(settings => settings with
    {
        Shortcuts = _shortcuts.Bindings.ToDictionary(entry => entry.Key.ToString(), entry => entry.Value?.ToString()),
    });

    private void OnLocationChanged(object? sender, EventArgs e) => CaptureLocation();

    private void CaptureLocation()
    {
        if (_window is null || _displays is null || PresentationSource.FromVisual(_window) is null)
        {
            return;
        }
        var position = _window.PointToScreen(new Point());
        var displays = _displays.GetDisplays();
        var display = displays.FirstOrDefault(display => position.X >= display.Bounds.X && position.X < display.Bounds.X + display.Bounds.Width
            && position.Y >= display.Bounds.Y && position.Y < display.Bounds.Y + display.Bounds.Height)
            ?? displays.First(display => display.IsPrimary);
        _store.Update(settings => settings with
        {
            Toolbar = settings.Toolbar with
            {
                DisplayId = display.Id,
                X = (position.X - display.Bounds.X) / display.Scale,
                Y = (position.Y - display.Bounds.Y) / display.Scale,
            },
        });
    }

    public void Dispose()
    {
        _toolbar.PropertyChanged -= OnToolbarChanged;
        _toolbar.StyleStore.Changed -= OnStyleChanged;
        _shortcuts.Changed -= OnShortcutsChanged;
        if (_window is not null)
        {
            _window.LocationChanged -= OnLocationChanged;
        }
        _store.Flush();
    }
}