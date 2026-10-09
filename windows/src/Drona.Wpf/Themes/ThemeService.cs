using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using ThemeMode = Drona.Core.Application.Settings.ThemeMode;

namespace Drona.Wpf.Themes;

public interface ISystemThemeSource : IDisposable
{
    bool IsLight { get; }
    bool IsHighContrast { get; }
    event EventHandler? Changed;
}

public sealed class ThemeService : IDisposable
{
    private readonly ResourceDictionary _resources;
    private readonly ISystemThemeSource _system;
    private readonly Dispatcher _dispatcher;
    private ResourceDictionary? _palette;
    private ResourceDictionary? _highContrast;
    private bool _disposed;

    public ThemeService(ResourceDictionary resources, ISystemThemeSource system, ThemeMode mode = ThemeMode.System)
    {
        _resources = resources;
        _system = system;
        _dispatcher = Dispatcher.CurrentDispatcher;
        Mode = mode;
        _palette = resources.MergedDictionaries.FirstOrDefault(dictionary =>
            dictionary.Source?.OriginalString.Contains("Tokens.", StringComparison.Ordinal) == true);
        _system.Changed += OnSystemChanged;
        Apply();
    }

    public ThemeMode Mode { get; private set; }
    public ThemeMode EffectiveTheme { get; private set; }
    public event EventHandler? Changed;

    public void SetMode(ThemeMode mode)
    {
        Mode = mode;
        Apply();
    }

    private void OnSystemChanged(object? sender, EventArgs e)
    {
        if (_dispatcher.CheckAccess())
        {
            Apply();
        }
        else
        {
            _dispatcher.BeginInvoke(Apply);
        }
    }

    private void Apply()
    {
        if (_disposed) { return; }
        EffectiveTheme = Mode == ThemeMode.System ? (_system.IsLight ? ThemeMode.Light : ThemeMode.Dark) : Mode;
        var next = (ResourceDictionary)Application.LoadComponent(
            new Uri($"/Drona.Wpf;component/Themes/Tokens.{EffectiveTheme}.xaml", UriKind.Relative));
        _resources.MergedDictionaries.Add(next);
        if (_palette is not null) { _resources.MergedDictionaries.Remove(_palette); }
        _palette = next;
        if (_highContrast is not null) { _resources.MergedDictionaries.Remove(_highContrast); }
        _highContrast = null;
        if (_system.IsHighContrast)
        {
            _highContrast = HighContrastPalette(next);
            _resources.MergedDictionaries.Add(_highContrast);
        }
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static ResourceDictionary HighContrastPalette(ResourceDictionary palette)
    {
        var result = new ResourceDictionary();
        foreach (var key in palette.Keys.OfType<string>())
        {
            if (palette[key] is not SolidColorBrush) { continue; }
            var color = key.StartsWith("surface.") || key is "Tb.Bg" or "Tooltip.Bg" or "shadow" or "Danger.Ink"
                ? SystemColors.WindowColor
                : key.StartsWith("accent") || key is "hover" or "pressed" or "Btn.Hover" or "Btn.Active"
                    ? SystemColors.HighlightColor
                    : key is "ink.onAccent" or "Icon.Active" ? SystemColors.HighlightTextColor : SystemColors.WindowTextColor;
            result[key] = new SolidColorBrush(color);
        }
        return result;
    }

    public void Dispose()
    {
        if (_disposed) { return; }
        _disposed = true;
        _system.Changed -= OnSystemChanged;
        _system.Dispose();
    }
}