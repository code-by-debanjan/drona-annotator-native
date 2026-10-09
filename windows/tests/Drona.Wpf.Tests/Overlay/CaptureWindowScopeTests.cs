using System.Windows;
using Drona.Core.Application;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Domain.Style;
using Drona.Wpf.Overlay;
using Xunit;

namespace Drona.Wpf.Tests.Overlay;

public class CaptureWindowScopeTests
{
    [WpfFact]
    public async Task A_preparation_failure_restores_the_toolbar_and_input()
    {
        var toolbar = new Window { Width = 30, Height = 30, ShowActivated = false };
        var gate = new ToolbarGate();
        var tool = new ToolController(Drona.Core.Domain.Style.Style.Create(Swatches.All[0], 1, 4, 24));
        try
        {
            toolbar.Show();
            await Assert.ThrowsAsync<InvalidOperationException>(() => CaptureWindowScope.PrepareAsync(toolbar.Dispatcher, [toolbar],
                new Dictionary<Window, bool>(), gate, tool, CancellationToken.None, _ => null,
                () => throw new InvalidOperationException("Compositor failed")));
            Assert.True(toolbar.IsVisible);
            Assert.False(gate.IsLocked);
            Assert.False(tool.IsInputSuspended);
        }
        finally { toolbar.Close(); }
    }

    private sealed class Affinity(Action restored) : IDisposable
    {
        public void Dispose() => restored();
    }

    [WpfFact]
    public async Task Frozen_capture_keeps_exit_controls_available_and_does_not_restore_stale_ui_or_input()
    {
        var toolbar = new Window { Width = 30, Height = 30, ShowActivated = false };
        var gate = new ToolbarGate();
        var tool = new ToolController(Drona.Core.Domain.Style.Style.Create(Swatches.All[0], 1, 4, 24));
        try
        {
            toolbar.Show();
            var scope = await CaptureWindowScope.PrepareAsync(toolbar.Dispatcher, [toolbar],
                new Dictionary<Window, bool>(), gate, tool, CancellationToken.None,
                _ => null, () => { }, suspendInput: false, restoreHidden: _ => false);
            Assert.False(toolbar.IsVisible);
            Assert.False(gate.IsLocked);
            Assert.False(tool.IsInputSuspended);
            tool.IsInputSuspended = true;
            await scope.DisposeAsync();
            Assert.False(toolbar.IsVisible);
            Assert.True(tool.IsInputSuspended);
            Assert.False(gate.IsLocked);
        }
        finally { toolbar.Close(); }
    }

    [WpfFact]
    public async Task Unmarked_display_avoids_affinity_and_toolbar_is_hidden_before_capture()
    {
        var overlay = new Window { Width = 30, Height = 30, ShowActivated = false };
        var toolbar = new Window { Width = 30, Height = 30, ShowActivated = false };
        var gate = new ToolbarGate();
        var tool = new ToolController(Drona.Core.Domain.Style.Style.Create(Swatches.All[0], 1, 4, 24));
        var exclusions = 0;
        try
        {
            overlay.Show(); toolbar.Show();
            var scope = await CaptureWindowScope.PrepareAsync(overlay.Dispatcher, [overlay, toolbar],
                new Dictionary<Window, bool> { [overlay] = false }, gate, tool, CancellationToken.None,
                _ => { exclusions++; return null; }, () => { });
            Assert.Equal(0, exclusions);
            Assert.True(overlay.IsVisible);
            Assert.False(toolbar.IsVisible);
            Assert.True(gate.IsLocked);
            Assert.True(tool.IsInputSuspended);
            await scope.DisposeAsync();
            Assert.True(toolbar.IsVisible);
            Assert.False(gate.IsLocked);
            Assert.False(tool.IsInputSuspended);
        }
        finally { toolbar.Close(); overlay.Close(); }
    }

    [WpfTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Marked_overlays_use_affinity_or_opacity_fallback_and_restore(bool supported)
    {
        var overlay = new Window { Width = 30, Height = 30, ShowActivated = false, Opacity = 0.8 };
        var gate = new ToolbarGate();
        var tool = new ToolController(Drona.Core.Domain.Style.Style.Create(Swatches.All[0], 1, 4, 24));
        var restored = false;
        try
        {
            overlay.Show();
            var scope = await CaptureWindowScope.PrepareAsync(overlay.Dispatcher, [overlay],
                new Dictionary<Window, bool> { [overlay] = true }, gate, tool, CancellationToken.None,
                _ => supported ? new Affinity(() => restored = true) : null, () => { });
            Assert.Equal(supported ? 0.8 : 0, overlay.Opacity);
            await scope.DisposeAsync();
            Assert.Equal(0.8, overlay.Opacity);
            Assert.Equal(supported, restored);
        }
        finally { overlay.Close(); }
    }
}