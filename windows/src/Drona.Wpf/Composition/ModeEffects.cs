namespace Drona.Wpf.Composition;

using System.Windows;
using Drona.Core.Abstractions;
using Drona.Core.Application;
using Drona.Wpf.Overlay;
using Drona.Wpf.Toolbar;

// Spec 3.1: side effects ModeController drives on every mode change.
//
// Roadmap Scenario 12 (OVL-2): OverlaysClickThrough and ToolbarVisible are wired for real.
// Roadmap Scenario 14 (KEY-2): SetHotkeyScopeActive is wired to the real IHotkeyService. The
// Scenario 25 delegates frozen-background capture and release to its lifecycle service.
//
// OverlayManager/ToolbarWindow/HotkeyService are assigned via settable properties, not constructor
// injection, because App.xaml.cs's composition has a real cycle: ToolbarWindow needs a
// ToolbarViewModel, which needs ModeController, which needs this ModeEffects - so both of those can
// only exist AFTER ModeController does. Nothing calls into ModeEffects before composition finishes
// (no mode transition happens until the user interacts with the already-visible toolbar), so the
// brief window where these are null is never actually observed.
public sealed class ModeEffects : IModeEffects
{
    public OverlayManager? OverlayManager { get; set; }

    public ToolbarWindow? ToolbarWindow { get; set; }

    public IHotkeyService? HotkeyService { get; set; }

    private bool _frozenBackgroundEnabled = true;
    private bool _liveBackgroundEnabled;
    private bool _drawing;
    private bool _toolbarVisible;
    private LiveBackgroundService? _liveBackgroundService;
    public bool FrozenBackgroundEnabled
    {
        get => _frozenBackgroundEnabled;
        set
        {
            _frozenBackgroundEnabled = value;
            ApplyBackground();
            ApplyToolbarVisibility();
        }
    }
    public FrozenBackgroundService? FrozenBackgroundService { get; set; }

    // Scenario 35: Live wins over Freeze; turning the setting on again retries a live view that failed earlier.
    public bool LiveBackgroundEnabled
    {
        get => _liveBackgroundEnabled;
        set
        {
            if (_liveBackgroundEnabled == value) { return; }
            _liveBackgroundEnabled = value;
            if (value) { _liveBackgroundService?.ResetAvailability(); }
            ApplyBackground();
            ApplyToolbarVisibility();
        }
    }

    public LiveBackgroundService? LiveBackgroundService
    {
        get => _liveBackgroundService;
        set
        {
            if (_liveBackgroundService is not null) { _liveBackgroundService.Unavailable -= OnLiveUnavailable; }
            _liveBackgroundService = value;
            if (value is not null) { value.Unavailable += OnLiveUnavailable; }
        }
    }

    private void OnLiveUnavailable(string reason) => ApplyBackground();

    // Spec 3.8a: the strategy comes from BackgroundPolicy; a display with a whiteboard is left out by the services' own target lists.
    private void ApplyBackground()
    {
        var strategy = BackgroundPolicy.Resolve(_frozenBackgroundEnabled, _liveBackgroundEnabled, false, _liveBackgroundService?.IsAvailable ?? false);
        if (strategy != BackgroundStrategy.Live) { _liveBackgroundService?.End(); }
        if (FrozenBackgroundService is not null) { FrozenBackgroundService.Enabled = strategy == BackgroundStrategy.Frozen; }
        if (strategy == BackgroundStrategy.Live && _drawing) { _liveBackgroundService?.Begin(); }
    }

    // Spec 3.1 (as amended): click-through also hides the drawn marks - "Hide annotations" means
    // what it says, not just "let clicks through while marks stay visible".
    public void SetOverlaysClickThrough(bool enabled)
    {
        if (OverlayManager is null)
        {
            return;
        }

        foreach (var window in OverlayManager.Windows.Values)
        {
            window.SetClickThrough(enabled);
            window.SetAnnotationsVisible(!enabled);
        }
    }

    public void SetToolbarVisible(bool visible)
    {
        _toolbarVisible = visible;
        ApplyToolbarVisibility();
    }

    private void ApplyToolbarVisibility()
    {
        if (ToolbarWindow is null)
        {
            return;
        }

        var show = _toolbarVisible && FrozenBackgroundService?.IsCapturing != true;
        ToolbarWindow.Visibility = show ? Visibility.Visible : Visibility.Hidden;
        if (show)
        {
            ToolbarWindow.BringToFront();
        }
    }

    public void SetHotkeyScopeActive(HotkeyScope scope, bool active) => HotkeyService?.SetScopeActive(scope, active);

    public void BeginFrozenBackgroundCapture()
    {
        if (FrozenBackgroundService is null) { return; }
        _drawing = true;
        ApplyBackground();
        FrozenBackgroundService.BeginDrawing();
        ApplyToolbarVisibility();
    }

    public void ReleaseFrozenBackground()
    {
        _drawing = false;
        _liveBackgroundService?.End();
        FrozenBackgroundService?.EndDrawing();
        ApplyToolbarVisibility();
    }
}
