using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Drona.Core.Application;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Domain.Input;
using Drona.Core.Domain.Style;
using Drona.Wpf.Overlay;
using Xunit;
using Style = Drona.Core.Domain.Style.Style;

namespace Drona.Wpf.Tests.Overlay;

public class CursorIndicatorTests
{
    [WpfFact]
    public void Selecting_and_restoring_select_tool_tracks_its_shortcut_without_throwing()
    {
        var tool = new ToolController(Style.Create(Swatches.All[0], 1, 4, 24));
        var shortcuts = new ShortcutMap(DefaultShortcuts.Windows);
        using var indicator = new CursorIndicator(tool, shortcuts);
        tool.CurrentTool = Tool.Select;
        Assert.Equal("E", indicator.Text);
        shortcuts.Set(AppAction.ToolSelect, KeyCombo.Parse("E"));
        Assert.Equal("E", indicator.Text);
        using var restored = new CursorIndicator(tool, shortcuts);
        Assert.Equal("E", restored.Text);
        shortcuts.Set(AppAction.ToolSelect, null);
        Assert.Empty(indicator.Text);
        Assert.Empty(restored.Text);
    }

    [WpfFact]
    public void Tracks_active_tool_and_current_binding_including_remaps()
    {
        var tool = new ToolController(Style.Create(Swatches.All[0], 1, 4, 24));
        var shortcuts = new ShortcutMap(DefaultShortcuts.Windows);
        using var indicator = new CursorIndicator(tool, shortcuts);
        Assert.Equal("A", indicator.Text);
        tool.CurrentTool = Tool.Pen;
        Assert.Equal("P", indicator.Text);
        shortcuts.Set(AppAction.ToolPen, KeyCombo.Parse("Ctrl+Q"));
        Assert.Equal("Q", indicator.Text);
        shortcuts.Set(AppAction.ToolPen, null);
        Assert.Empty(indicator.Text);
    }

    [WpfFact]
    public void Chip_sits_close_to_the_right_of_the_pointer()
    {
        var tool = new ToolController(Style.Create(Swatches.All[0], 1, 4, 24));
        using var indicator = new CursorIndicator(tool, new ShortcutMap(DefaultShortcuts.Windows));
        indicator.SetDrawingEnabled(true);
        indicator.MoveTo(new Point(100, 100));
        Assert.Equal(104, Canvas.GetLeft(indicator));
        Assert.Equal(100 - indicator.DesiredSize.Height / 2, Canvas.GetTop(indicator));
        indicator.MoveTo(new Point(0, 0));
        Assert.Equal(4, Canvas.GetLeft(indicator));
        Assert.Equal(0, Canvas.GetTop(indicator));
    }

    [WpfFact]
    public void Click_through_and_pointer_exit_hide_the_chip()
    {
        var tool = new ToolController(Style.Create(Swatches.All[0], 1, 4, 24));
        using var indicator = new CursorIndicator(tool, new ShortcutMap(DefaultShortcuts.Windows));
        indicator.SetDrawingEnabled(true);
        indicator.MoveTo(new Point(100, 100));
        Assert.Equal(Visibility.Visible, indicator.Visibility);
        Assert.True(indicator.HasAnimatedProperties);
        tool.IsInputSuspended = true;
        Assert.Equal(Visibility.Collapsed, indicator.Visibility);
        tool.IsInputSuspended = false;
        Assert.Equal(Visibility.Visible, indicator.Visibility);
        indicator.SetDrawingEnabled(false);
        Assert.Equal(Visibility.Collapsed, indicator.Visibility);
        indicator.SetDrawingEnabled(true);
        Assert.Equal(Visibility.Collapsed, indicator.Visibility);
        indicator.MoveTo(new Point(100, 100));
        indicator.HidePointer();
        Assert.Equal(Visibility.Collapsed, indicator.Visibility);
    }

    [WpfFact]
    public void Chip_does_not_intercept_canvas_hit_testing()
    {
        var tool = new ToolController(Style.Create(Swatches.All[0], 1, 4, 24));
        using var indicator = new CursorIndicator(tool, new ShortcutMap(DefaultShortcuts.Windows));
        var surface = new Grid { Background = Brushes.Transparent };
        var layer = new Canvas { IsHitTestVisible = false };
        layer.Children.Add(indicator);
        var root = new Grid();
        root.Children.Add(surface);
        root.Children.Add(layer);
        var window = new Window { Content = root, Width = 200, Height = 200 };
        try
        {
            window.Show();
            indicator.SetDrawingEnabled(true);
            indicator.MoveTo(new Point(100, 100));
            root.UpdateLayout();
            Assert.False(indicator.IsHitTestVisible);
            Assert.Same(surface, root.InputHitTest(new Point(Canvas.GetLeft(indicator) + 5, Canvas.GetTop(indicator) + 5)));
        }
        finally
        {
            window.Close();
        }
    }
}