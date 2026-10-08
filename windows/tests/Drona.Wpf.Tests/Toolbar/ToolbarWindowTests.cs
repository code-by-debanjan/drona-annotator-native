using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Controls;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.History;
using Drona.Wpf.Toolbar;
using Xunit;
using CoreStyle = Drona.Core.Domain.Style.Style;
using Swatches = Drona.Core.Domain.Style.Swatches;

namespace Drona.Wpf.Tests.Toolbar;

public class ToolbarWindowTests
{
    private sealed class FakeDisplayService : IDisplayService
    {
        private readonly IReadOnlyList<DisplayInfo> _displays;

        public FakeDisplayService(DisplayInfo display) => _displays = [display];

        public IReadOnlyList<DisplayInfo> GetDisplays() => _displays;

        public event EventHandler? DisplaysChanged { add { } remove { } }
    }

    private static ToolbarWindow MakeWindow(IWindowController controller, DisplayInfo display) =>
        new(MakeViewModel(), controller, display, new ToolbarGate(), new ToolOptionsController(new ToolbarGate()), new ToolStyleStore(), new FakeDisplayService(display));
    private sealed class RecordingWindowController : IWindowController
    {
        public List<(nint Hwnd, OverlayLayer Layer)> Configured { get; } = [];

        public List<(nint Hwnd, bool Enabled)> ClickThroughCalls { get; } = [];

        public List<(nint Hwnd, OverlayLayer Layer)> BroughtToFront { get; } = [];

        public void Configure(nint hwnd, OverlayLayer layer) => Configured.Add((hwnd, layer));

        public void SetBounds(nint hwnd, DisplayInfo display)
        {
        }

        public void SetClickThrough(nint hwnd, bool enabled) => ClickThroughCalls.Add((hwnd, enabled));

        public void SetActivatable(nint hwnd, bool activatable)
        {
        }

        public void BringToFront(nint hwnd, OverlayLayer layer) => BroughtToFront.Add((hwnd, layer));

        public IDisposable ExcludeFromCapture(nint hwnd) => throw new NotSupportedException();

        public nint GetForegroundWindow() => nint.Zero;

        public void RestoreForegroundWindow(nint hwnd)
        {
        }
    }

    private static ToolbarViewModel MakeViewModel() =>
        new(new ToolController(CoreStyle.Create(Swatches.All[0], 1.0, 4, 24)), new UndoCoordinator(), new DisplayCanvasStore(), new ModeController(new NoopModeEffects()));

    private sealed class NoopModeEffects : IModeEffects
    {
        public void SetOverlaysClickThrough(bool enabled)
        {
        }

        public void SetToolbarVisible(bool visible)
        {
        }

        public void SetHotkeyScopeActive(HotkeyScope scope, bool active)
        {
        }

        public void BeginFrozenBackgroundCapture()
        {
        }

        public void ReleaseFrozenBackground()
        {
        }
    }

    // contract: C-TBR-1
    [WpfFact]
    public void Is_configured_as_the_toolbar_layer_and_is_never_made_click_through()
    {
        var controller = new RecordingWindowController();
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1.0, true);
        var window = MakeWindow(controller, display);

        window.Show();

        Assert.Contains(controller.Configured, c => c.Layer == OverlayLayer.Toolbar);
        Assert.Empty(controller.ClickThroughCalls); // never click-through, Spec 3.5/C-TBR-1

        window.BringToFront();
        Assert.Contains(controller.BroughtToFront, c => c.Layer == OverlayLayer.Toolbar);

        window.Close();
    }

    // Roadmap Scenario 10 acceptance: "Given any button, then its tooltip shows the current
    // shortcut and it has an accessibility name."
    [WpfFact]
    public void Tool_and_action_buttons_have_tooltips_and_accessibility_names()
    {
        var controller = new RecordingWindowController();
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1.0, true);
        var window = MakeWindow(controller, display);
        window.Show();

        var buttons = FindButtons(window).ToList();

        Assert.NotEmpty(buttons);
        foreach (var button in buttons)
        {
            Assert.False(string.IsNullOrEmpty(AutomationProperties.GetName(button)));
        }

        var arrowButton = buttons.First(b => Equals(AutomationProperties.GetName(b), "Tool: Arrow"));
        Assert.Contains("Arrow", GetTooltipText(arrowButton));
        Assert.Contains("A", GetTooltipText(arrowButton));

        var undoButton = buttons.First(b => Equals(AutomationProperties.GetName(b), "Undo"));
        Assert.Contains("Ctrl+Z", GetTooltipText(undoButton));

        window.Close();
    }

    [WpfFact]
    public void Has_eight_color_swatches_and_five_tool_buttons()
    {
        var controller = new RecordingWindowController();
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1.0, true);
        var window = MakeWindow(controller, display);
        window.Show();

        var buttons = FindButtons(window).ToList();
        var toolButtons = buttons.Where(b => (AutomationProperties.GetName(b) ?? string.Empty).StartsWith("Tool:")).ToList();
        var colorButtons = buttons.Where(b => (AutomationProperties.GetName(b) ?? string.Empty).StartsWith("Color:")).ToList();

        Assert.Equal(5, toolButtons.Count);
        Assert.Equal(8, colorButtons.Count);

        window.Close();
    }

    [WpfFact]
    public void The_freeze_background_button_is_a_disabled_placeholder()
    {
        var controller = new RecordingWindowController();
        var display = new DisplayInfo("primary", "Primary", new PixelRect(0, 0, 1920, 1080), 1.0, true);
        var window = MakeWindow(controller, display);
        window.Show();

        var buttons = FindButtons(window).ToList();
        var freezeButton = buttons.First(b => Equals(AutomationProperties.GetName(b), "Freeze background (coming soon)"));

        Assert.False(freezeButton.IsEnabled);

        window.Close();
    }

    private static string GetTooltipText(ButtonBase button) =>
        button.ToolTip switch
        {
            string text => text,
            FrameworkElement element => string.Concat(FindTextBlocks(element).Select(t => t.Text)),
            _ => string.Empty,
        };

    private static IEnumerable<TextBlock> FindTextBlocks(DependencyObject root)
    {
        var childCount = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < childCount; i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            if (child is TextBlock textBlock)
            {
                yield return textBlock;
            }

            foreach (var descendant in FindTextBlocks(child))
            {
                yield return descendant;
            }
        }
    }

    private static IEnumerable<ButtonBase> FindButtons(DependencyObject root)
    {
        var childCount = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < childCount; i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);

            // RepeatButton is a ButtonBase too, but here it only ever appears deep inside a
            // Slider's own default template (Track.DecreaseRepeatButton/IncreaseRepeatButton) -
            // not a toolbar action we added, so it never gets (or needs) an automation name.
            if (child is ButtonBase button and not RepeatButton)
            {
                yield return button;
            }

            foreach (var descendant in FindButtons(child))
            {
                yield return descendant;
            }
        }
    }
}
