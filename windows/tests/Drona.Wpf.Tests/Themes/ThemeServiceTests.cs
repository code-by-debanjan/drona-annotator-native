using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.IO;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.History;
using Drona.Core.Domain.Style;
using Drona.Wpf.Composition;
using Drona.Wpf.Toolbar;
using Drona.Wpf.Themes;
using Xunit;
using ThemeMode = Drona.Core.Application.Settings.ThemeMode;

namespace Drona.Wpf.Tests.Themes;

public class ThemeServiceTests
{
    private sealed class NoopController : IWindowController
    {
        public void Configure(nint hwnd, OverlayLayer layer) { }
        public void SetBounds(nint hwnd, DisplayInfo display) { }
        public void SetClickThrough(nint hwnd, bool enabled) { }
        public void SetActivatable(nint hwnd, bool activatable) { }
        public void BringToFront(nint hwnd, OverlayLayer layer) { }
        public IDisposable ExcludeFromCapture(nint hwnd) => throw new NotSupportedException();
        public nint GetForegroundWindow() => nint.Zero;
        public void RestoreForegroundWindow(nint hwnd) { }
    }

    private sealed class OneDisplay(DisplayInfo display) : IDisplayService
    {
        public IReadOnlyList<DisplayInfo> GetDisplays() => [display];
        public event EventHandler? DisplaysChanged { add { } remove { } }
    }

    private sealed class FakeSystem : ISystemThemeSource
    {
        public bool IsLight { get; set; } = true;
        public bool IsHighContrast { get; set; }
        public event EventHandler? Changed;
        public void NotifyChanged() => Changed?.Invoke(this, EventArgs.Empty);
        public void Dispose() { }
    }

    // contract: C-SET-3
    [WpfFact]
    public void System_mode_updates_live_and_forced_modes_ignore_system_theme_changes()
    {
        var resources = new ResourceDictionary();
        var source = new FakeSystem();
        using var service = new ThemeService(resources, source);
        Assert.Equal(ThemeMode.Light, service.EffectiveTheme);
        var label = new TextBlock { Resources = resources };
        label.SetResourceReference(TextBlock.ForegroundProperty, "ink.primary");
        var light = Assert.IsType<SolidColorBrush>(label.Foreground).Color;
        source.IsLight = false;
        source.NotifyChanged();
        Assert.Equal(ThemeMode.Dark, service.EffectiveTheme);
        Assert.NotEqual(light, Assert.IsType<SolidColorBrush>(label.Foreground).Color);
        service.SetMode(ThemeMode.Light);
        source.NotifyChanged();
        Assert.Equal(ThemeMode.Light, service.EffectiveTheme);
        Assert.Equal(light, Assert.IsType<SolidColorBrush>(label.Foreground).Color);
        service.SetMode(ThemeMode.Dark);
        source.IsLight = true;
        source.NotifyChanged();
        Assert.Equal(ThemeMode.Dark, service.EffectiveTheme);
        Assert.Single(resources.MergedDictionaries);
    }

    [WpfFact]
    public void Themes_never_change_annotation_swatches_and_high_contrast_uses_system_colors()
    {
        var original = Swatches.All.ToArray();
        var resources = new ResourceDictionary();
        var source = new FakeSystem();
        using var service = new ThemeService(resources, source);
        service.SetMode(ThemeMode.Dark);
        source.IsHighContrast = true;
        source.NotifyChanged();
        Assert.Equal(SystemColors.WindowColor, ((SolidColorBrush)resources["Tb.Bg"]).Color);
        Assert.Equal(SystemColors.WindowTextColor, ((SolidColorBrush)resources["ink.primary"]).Color);
        Assert.Equal(original, Swatches.All);
        source.IsHighContrast = false;
        source.NotifyChanged();
        Assert.Single(resources.MergedDictionaries);
    }

    [WpfTheory]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    public void Enabled_text_and_danger_glyph_have_readable_contrast(ThemeMode mode)
    {
        var resources = new ResourceDictionary();
        using var service = new ThemeService(resources, new FakeSystem(), mode);
        var surface = ((SolidColorBrush)resources["Tb.Bg"]).Color;
        Assert.True(Contrast(((SolidColorBrush)resources["ink.primary"]).Color, surface) >= 4.5);
        Assert.True(Contrast(((SolidColorBrush)resources["ink.secondary"]).Color, surface) >= 4.5);
        Assert.True(Contrast(((SolidColorBrush)resources["Danger.Ink"]).Color, ((SolidColorBrush)resources["Danger"]).Color) >= 4.5);
    }

    private static double Contrast(Color first, Color second)
    {
        static double Channel(byte value)
        {
            var channel = value / 255.0;
            return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }
        static double Luminance(Color color) => 0.2126 * Channel(color.R) + 0.7152 * Channel(color.G) + 0.0722 * Channel(color.B);
        var firstLuminance = Luminance(first);
        var secondLuminance = Luminance(second);
        return (Math.Max(firstLuminance, secondLuminance) + 0.05) / (Math.Min(firstLuminance, secondLuminance) + 0.05);
    }

    [WpfFact]
    public async Task Real_toolbar_and_popup_update_without_reopening_and_render_both_palettes()
    {
        var resources = new ResourceDictionary();
        resources.MergedDictionaries.Add((ResourceDictionary)Application.LoadComponent(
            new Uri("/Drona.Wpf;component/Themes/Controls.xaml", UriKind.Relative)));
        using var service = new ThemeService(resources, new FakeSystem());
        var controller = new NoopController();
        var tool = new ToolController(Drona.Core.Domain.Style.Style.Create(Swatches.All[0], 1, 4, 24));
        var model = new ToolbarViewModel(tool, new UndoCoordinator(), new DisplayCanvasStore(), new ModeController(new ModeEffects()));
        var gate = new ToolbarGate();
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1, true);
        var toolbar = new ToolbarWindow(model, controller, display, gate, new ToolOptionsController(gate), model.StyleStore, new OneDisplay(display));
        var popup = new ToolOptionsPopup(new ToolOptionsPopupViewModel(model.StyleStore), controller, toolbar);
        toolbar.Resources.MergedDictionaries.Add(resources);
        popup.Resources.MergedDictionaries.Add(resources);
        try
        {
            toolbar.Show();
            popup.BindTool(Tool.Pen);
            popup.ShowAt(24, 100, false);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var bar = (Border)toolbar.FindName("BarBorder");
            var frame = (Border)popup.FindName("Frame");
            var light = ((SolidColorBrush)resources["Tb.Bg"]).Color;
            Assert.Equal(light, ((SolidColorBrush)bar.Background).Color);
            Assert.Equal(light, ((SolidColorBrush)frame.Background).Color);
            SaveScreenshot((FrameworkElement)toolbar.Content, "toolbar-light");
            SaveScreenshot((FrameworkElement)popup.Content, "popup-light");
            service.SetMode(ThemeMode.Dark);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var dark = ((SolidColorBrush)resources["Tb.Bg"]).Color;
            Assert.NotEqual(light, dark);
            Assert.Equal(dark, ((SolidColorBrush)bar.Background).Color);
            Assert.Equal(dark, ((SolidColorBrush)frame.Background).Color);
            SaveScreenshot((FrameworkElement)toolbar.Content, "toolbar-dark");
            SaveScreenshot((FrameworkElement)popup.Content, "popup-dark");
            foreach (var key in new[] { "font.ui", "font.mono" })
            {
                var source = ((FontFamily)resources[key]).Source;
                Assert.DoesNotContain("/Drona.Wpf;component", source);
                var faces = source.Split(", ").Select(family => new Typeface(family));
                Assert.Contains(faces, face => face.TryGetGlyphTypeface(out _));
            }
        }
        finally
        {
            popup.Close();
            toolbar.Close();
        }
    }

    private static void SaveScreenshot(FrameworkElement visual, string name)
    {
        visual.UpdateLayout();
        var image = new RenderTargetBitmap((int)Math.Ceiling(visual.ActualWidth), (int)Math.Ceiling(visual.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        image.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        var directory = Path.Combine(Path.GetTempPath(), "DronaThemeReview");
        Directory.CreateDirectory(directory);
        using var output = File.Create(Path.Combine(directory, name + ".png"));
        encoder.Save(output);
    }
}