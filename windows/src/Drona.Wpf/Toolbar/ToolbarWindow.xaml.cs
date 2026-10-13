using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Drona.Core.Abstractions;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Application.Settings;
using Drona.Core.Application.Shortcuts;
using Drona.Core.Domain.Displays;
using Drona.Core.Domain.Geometry;
using Drona.Core.Domain.Input;
using Drona.Wpf.Settings;
using ToolEnum = Drona.Core.Application.Tool;
using WpfStyle = System.Windows.Style;
using SwatchColor = Drona.Core.Domain.Style.SwatchColor;
using Swatches = Drona.Core.Domain.Style.Swatches;

namespace Drona.Wpf.Toolbar;

// Toolbar UI spec: a separate, always-interactive window - never click-through - with a drag
// handle, 5 tool buttons, 8 swatches, undo/redo/clear, action buttons and window buttons, grouped
// with hairline dividers. Styling lives in ToolbarWindow.xaml (design tokens + control templates);
// this file assembles the content and wires live state.
public partial class ToolbarWindow : Window
{
    // Icon FACTORIES, not instances: a FrameworkElement can only live in one visual tree, and
    // multiple ToolbarWindow instances (e.g. in tests) would otherwise fight over shared icons.
    private static readonly (ToolEnum Tool, Func<FrameworkElement> Icon, AppAction Action, string Name)[] Tools =
    [
        (ToolEnum.Arrow, ToolbarIcons.Arrow, AppAction.ToolArrow, "Arrow"),
        (ToolEnum.Rectangle, ToolbarIcons.Rectangle, AppAction.ToolRectangle, "Rectangle"),
        (ToolEnum.Ellipse, ToolbarIcons.Ellipse, AppAction.ToolEllipse, "Ellipse"),
        (ToolEnum.Pen, ToolbarIcons.Pen, AppAction.ToolPen, "Pen"),
        (ToolEnum.Text, ToolbarIcons.Text, AppAction.ToolText, "Text"),
        (ToolEnum.Select, ToolbarIcons.Eraser, AppAction.ToolSelect, "Eraser"),
    ];

    private readonly IWindowController _controller;
    private readonly ToolbarViewModel _viewModel;
    private readonly ToolbarGate _gate;
    private readonly ToolOptionsController _toolOptions;
    private readonly IDisplayService _displayService;
    private readonly ShortcutMap _shortcuts;
    private readonly ToolOptionsPopup _popup;
    private readonly Dictionary<ToolEnum, RadioButton> _toolButtons = [];
    private ToggleButton? _hideAnnotationsButton;
    private ContentControl? _hideAnnotationsIconHost;
    private FrameworkElement? _dragHandle;
    private bool _lastOpenWasKeyboard;
    private string _placementDisplayId;
    private bool _keyboardNavigation;
    private nint _keyboardPreviousForeground;

    public ToolbarWindow(
        ToolbarViewModel viewModel,
        IWindowController controller,
        DisplayInfo primaryDisplay,
        ToolbarGate gate,
        ToolOptionsController toolOptions,
        ToolStyleStore styleStore,
        IDisplayService displayService,
        ToolbarSettings? savedToolbar = null,
        ShortcutMap? shortcuts = null)
    {
        InitializeComponent();
        _controller = controller;
        _viewModel = viewModel;
        _gate = gate;
        _toolOptions = toolOptions;
        _displayService = displayService;
        _placementDisplayId = primaryDisplay.Id;
        _shortcuts = shortcuts ?? new ShortcutMap(DefaultShortcuts.Windows);
        DataContext = viewModel;
        _viewModel.ConfigureToolbarDisplay(() => _placementDisplayId);

        var position = savedToolbar ?? new ToolbarSettings { X = 24, Y = 24 };
        MaxWidth = primaryDisplay.Bounds.Width / primaryDisplay.Scale;
        MaxHeight = primaryDisplay.Bounds.Height / primaryDisplay.Scale;
        var initialPosition = ToolbarPlacement.Restore(position, primaryDisplay, 1, 1);
        Left = initialPosition.X;
        Top = initialPosition.Y;
        Loaded += (_, _) =>
        {
            var restored = ToolbarPlacement.Restore(position, primaryDisplay, ActualWidth, ActualHeight);
            Left = restored.X;
            Top = restored.Y;
        };

        BuildContent();
        ApplyLayout();
        ApplyIdleState();
        SourceInitialized += OnSourceInitialized;
        Deactivated += (_, _) => EndKeyboardNavigation(false);
        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible) { EndKeyboardNavigation(true); }
        };

        _popup = new ToolOptionsPopup(new ToolOptionsPopupViewModel(styleStore), controller, this);
        _popup.CloseRequested += () => _toolOptions.OnCloseCrossClicked();

        _gate.LockChanged += ApplyLockVisuals;
        _toolOptions.Opened += OnPopupOpened;
        _toolOptions.Closed += () => _popup.Hide();
        _toolOptions.BlockedClickCue += () => _popup.FlashCue();
        LockShield.MouseDown += (_, _) => _toolOptions.OnBlockedToolbarClick();

        // Roadmap Scenario 15: any activity over the toolbar keeps it expanded in
        // ClickThroughWithToolbar and restarts the idle-to-collapse countdown.
        MouseMove += (_, _) => _viewModel.NotifyActivity();
        MouseEnter += (_, _) => _viewModel.NotifyActivity();

        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ToolbarViewModel.Layout))
            {
                ApplyLayout();
                ClampAfterLayoutChange();
            }
            else if (e.PropertyName == nameof(ToolbarViewModel.ShapeSelectionEnabled))
            {
                _toolButtons[ToolEnum.Select].Visibility = _viewModel.ShapeSelectionEnabled ? Visibility.Visible : Visibility.Collapsed;
                ClampAfterLayoutChange();
            }
            else if (e.PropertyName is nameof(ToolbarViewModel.IsDimmed) or nameof(ToolbarViewModel.IsCollapsed))
            {
                ApplyIdleState();
            }
            else if (e.PropertyName == nameof(ToolbarViewModel.CurrentTool))
            {
                foreach (var (tool, button) in _toolButtons)
                {
                    button.IsChecked = tool == _viewModel.CurrentTool;
                }
            }
        };
    }

    public nint Hwnd { get; private set; }
    public bool IsDragging { get; private set; }
    public event Action? DragCompleted;

    public void FocusControls()
    {
        if (!IsVisible || _gate.IsLocked || Hwnd == nint.Zero) { return; }
        _viewModel.NotifyActivity();
        if (!_keyboardNavigation) { _keyboardPreviousForeground = _controller.GetForegroundWindow(); }
        _keyboardNavigation = true;
        _controller.SetActivatable(Hwnd, true);
        Activate();
        _toolButtons[_viewModel.CurrentTool].Focus();
    }

    private void EndKeyboardNavigation(bool restoreForeground)
    {
        if (!_keyboardNavigation) { return; }
        _keyboardNavigation = false;
        var ownsForeground = _controller.GetForegroundWindow() == Hwnd;
        _controller.SetActivatable(Hwnd, false);
        if (restoreForeground && ownsForeground) { _controller.RestoreForegroundWindow(_keyboardPreviousForeground); }
    }

    public void EnsureVisible()
    {
        if (IsDragging || Hwnd == nint.Zero) { return; }
        var displays = _displayService.GetDisplays();
        if (displays.Count == 0) { return; }
        var rect = GetScreenRect(this);
        var display = displays.FirstOrDefault(candidate => candidate.Id == _placementDisplayId);
        var relocate = display is null || rect.X < display.Bounds.X || rect.Y < display.Bounds.Y
            || rect.X + rect.Width > display.Bounds.X + display.Bounds.Width
            || rect.Y + rect.Height > display.Bounds.Y + display.Bounds.Height;
        if (relocate) { display = displays.FirstOrDefault(candidate => candidate.IsPrimary) ?? displays[0]; }
        var selected = display!;
        SetPlacementDisplay(selected.Id);
        MaxWidth = selected.Bounds.Width / selected.Scale;
        MaxHeight = selected.Bounds.Height / selected.Scale;
        UpdateLayout();
        var position = new ToolbarSettings
        {
            X = relocate ? 24 : (rect.X - selected.Bounds.X) / selected.Scale,
            Y = relocate ? 24 : (rect.Y - selected.Bounds.Y) / selected.Scale
        };
        var placed = ToolbarPlacement.Restore(position, selected, ActualWidth, ActualHeight);
        Left = placed.X;
        Top = placed.Y;
    }

    public void BringToFront()
    {
        _controller.BringToFront(Hwnd, OverlayLayer.Toolbar);
        if (_toolOptions.IsOpen)
        {
            _controller.BringToFront(_popup.Hwnd, OverlayLayer.Dialog);
        }
    }

    // Scenario 32: Undo, Redo and Clear all follow the display that holds the toolbar.
    private void SetPlacementDisplay(string displayId)
    {
        if (_placementDisplayId == displayId) { return; }
        _placementDisplayId = displayId;
        _viewModel.NotifyToolbarDisplayChanged();
    }

    // Scenario 34: the toolbar follows the whiteboard onto its display. Placed in physical pixels so
    // a move between monitors of different DPI lands where intended.
    public void MoveToDisplay(DisplayInfo display)
    {
        if (Hwnd == nint.Zero) { return; }
        SetPlacementDisplay(display.Id);
        if (Contains(display.Bounds, GetScreenRect(this))) { return; }
        var margin = (int)Math.Round(24 * display.Scale);
        const uint NoSize = 0x0001, NoZOrder = 0x0004, NoActivate = 0x0010;
        SetWindowPos(Hwnd, nint.Zero, display.Bounds.X + margin, display.Bounds.Y + margin, 0, 0, NoSize | NoZOrder | NoActivate);
        MaxWidth = display.Bounds.Width / display.Scale;
        MaxHeight = display.Bounds.Height / display.Scale;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    // Scenario 34: the board color button, shown only while a whiteboard is visible.
    private void AddBoardColorButton()
    {
        var swatch = ToolbarIcons.BoardColorSwatch();
        var button = new Button
        {
            Style = (WpfStyle)FindResource("ActionButtonStyle"),
            Content = swatch,
            ToolTip = MakeTooltip("Board color", null),
        };
        AutomationProperties.SetName(button, "Board color");
        void Refresh()
        {
            swatch.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(_viewModel.BoardColor));
            var visibility = _viewModel.IsBoardVisible ? Visibility.Visible : Visibility.Collapsed;
            if (button.Visibility == visibility) { return; }
            button.Visibility = visibility;
            ClampAfterLayoutChange();
        }

        button.Click += (_, _) =>
        {
            if (NativeColorPicker.Pick(_viewModel.BoardColor) is { } picked) { _viewModel.BoardColor = picked; }
        };
        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(ToolbarViewModel.IsBoardVisible) or nameof(ToolbarViewModel.BoardColor)) { Refresh(); }
        };
        button.Visibility = Visibility.Collapsed;
        swatch.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(_viewModel.BoardColor));
        RootPanel.Children.Add(button);
    }

    // Scenario 36: Add image and the Move and resize images toggle, shown only while a whiteboard is visible.
    private void AddBoardImageButtons()
    {
        var add = new Button
        {
            Style = (WpfStyle)FindResource("ActionButtonStyle"),
            Content = ToolbarIcons.Image(),
            Command = _viewModel.AddImageCommand,
            ToolTip = MakeTooltip("Add image", null),
            Visibility = Visibility.Collapsed,
        };
        AutomationProperties.SetName(add, "Add image");
        var edit = new ToggleButton
        {
            Style = (WpfStyle)FindResource("ToggleActionButtonStyle"),
            Content = ToolbarIcons.MoveResize(),
            ToolTip = MakeTooltip("Move and resize images", null),
            IsChecked = _viewModel.ImageEditing,
            Visibility = Visibility.Collapsed,
        };
        AutomationProperties.SetName(edit, "Move and resize images");
        edit.Click += (_, _) => _viewModel.ImageEditing = edit.IsChecked == true;
        void Refresh()
        {
            edit.IsChecked = _viewModel.ImageEditing;
            var visibility = _viewModel.IsBoardVisible ? Visibility.Visible : Visibility.Collapsed;
            if (add.Visibility == visibility) { return; }
            add.Visibility = visibility;
            edit.Visibility = visibility;
            ClampAfterLayoutChange();
        }

        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(ToolbarViewModel.IsBoardVisible) or nameof(ToolbarViewModel.ImageEditing)) { Refresh(); }
        };
        RootPanel.Children.Add(add);
        RootPanel.Children.Add(edit);
    }

    private void BuildContent()
    {
        _dragHandle = MakeDragHandle();
        RootPanel.Children.Add(_dragHandle);
        AddDivider();

        foreach (var (tool, icon, action, name) in Tools)
        {
            var optionsHint = tool == ToolEnum.Select ? null : "Double-click for options";
            var button = new RadioButton
            {
                Style = (WpfStyle)FindResource("ToolButtonStyle"),
                GroupName = "Tools",
                Content = icon(),
                ToolTip = MakeTooltip(name, Shortcut(action), hint: optionsHint),
                IsChecked = tool == _viewModel.CurrentTool,
                Visibility = tool == ToolEnum.Select && !_viewModel.ShapeSelectionEnabled ? Visibility.Collapsed : Visibility.Visible,
            };
            AutomationProperties.SetName(button, $"Tool: {name}");
            button.Checked += (_, _) => _viewModel.SelectToolCommand.Execute(tool);
            _shortcuts.Changed += (_, _) => button.ToolTip = MakeTooltip(name, Shortcut(action), optionsHint);

            if (tool == ToolEnum.Select)
            {
                var menu = new ContextMenu();
                var shapeItem = new MenuItem { Header = "Erase by Shape", IsCheckable = true };
                var pixelItem = new MenuItem { Header = "Erase by Pixel", IsCheckable = true };
                void RefreshMode()
                {
                    shapeItem.IsChecked = _viewModel.EraserMode == Drona.Core.Application.EraserMode.Shape;
                    pixelItem.IsChecked = _viewModel.EraserMode == Drona.Core.Application.EraserMode.Pixel;
                }
                shapeItem.Click += (_, _) => { _viewModel.EraserMode = Drona.Core.Application.EraserMode.Shape; RefreshMode(); };
                pixelItem.Click += (_, _) => { _viewModel.EraserMode = Drona.Core.Application.EraserMode.Pixel; RefreshMode(); };
                menu.Opened += (_, _) => RefreshMode();
                _viewModel.PropertyChanged += (_, args) =>
                {
                    if (args.PropertyName == nameof(ToolbarViewModel.EraserMode)) { RefreshMode(); }
                };
                menu.Items.Add(shapeItem);
                menu.Items.Add(pixelItem);
                button.ContextMenu = menu;
                RefreshMode();
            }

            // Tool options popup spec §5.2/§5.3: open on the SECOND pointer-up (not pointer-down).
            // MouseButtonEventArgs.ClickCount on the UP event is unreliable here (observed stuck at
            // 1 even on a genuine double-click) - only the DOWN event reliably reports 2, so capture
            // it there and act on the FOLLOWING up, rather than trusting the up event's own count.
            var pendingClickCount = 0;
            button.PreviewMouseLeftButtonDown += (_, e) => pendingClickCount = e.ClickCount;
            button.PreviewMouseLeftButtonUp += (_, _) =>
            {
                if (tool == ToolEnum.Select) { return; }
                _lastOpenWasKeyboard = false;
                _toolOptions.OnToolPointerUp(tool, pendingClickCount);
            };
            button.PreviewKeyDown += (_, e) =>
            {
                if (tool != ToolEnum.Select && (e.Key == Key.F4 || (e.Key == Key.Down && Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Alt)))
                {
                    _viewModel.SelectToolCommand.Execute(tool);
                    _lastOpenWasKeyboard = true;
                    _toolOptions.OnKeyboardOpenRequested(tool);
                    e.Handled = true;
                }
            };

            _toolButtons[tool] = button;
            RootPanel.Children.Add(button);
        }

        AddDivider();

        foreach (var swatch in Swatches.All)
        {
            RootPanel.Children.Add(MakeSwatchButton(swatch));
        }

        AddDivider();

        AddActionButton(ToolbarIcons.Undo(), "Undo", Shortcut(AppAction.Undo), _viewModel.UndoCommand, () => _viewModel.CanUndo, AppAction.Undo);
        AddActionButton(ToolbarIcons.Redo(), "Redo", Shortcut(AppAction.Redo), _viewModel.RedoCommand, () => _viewModel.CanRedo, AppAction.Redo);
        AddActionButton(ToolbarIcons.Trash(), "Clear all", Shortcut(AppAction.ClearAll), _viewModel.ClearAllCommand, () => _viewModel.HasShapes, AppAction.ClearAll,
            () => _viewModel.IsBoardVisible ? "Clear whiteboard" : _viewModel.PerDisplayUndo ? "Clear this display" : "Clear all");

        AddDivider();

        AddActionButton(ToolbarIcons.Save(), "Save screenshot", null, _viewModel.SaveScreenshotCommand);
        AddActionButton(ToolbarIcons.Copy(), "Copy screenshot", null, _viewModel.CopyScreenshotCommand);
        AddBoardColorButton();
        AddBoardImageButtons();

        var eyeIconHost = new ContentControl();
        _hideAnnotationsIconHost = eyeIconHost;
        UpdateEyeIcon();
        _hideAnnotationsButton = new ToggleButton
        {
            Style = (WpfStyle)FindResource("ToggleActionButtonStyle"),
            Content = eyeIconHost,
            Command = _viewModel.ToggleClickThroughCommand,
            ToolTip = MakeTooltip("Hide annotations", Shortcut(AppAction.ToggleClickThrough)),
            IsChecked = _viewModel.IsClickThroughOn,
        };
        AutomationProperties.SetName(_hideAnnotationsButton, "Hide annotations");
        _shortcuts.Changed += (_, _) => _hideAnnotationsButton.ToolTip = MakeTooltip("Hide annotations", Shortcut(AppAction.ToggleClickThrough));
        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ToolbarViewModel.IsClickThroughOn))
            {
                _hideAnnotationsButton.IsChecked = _viewModel.IsClickThroughOn;
                UpdateEyeIcon();
            }
        };
        RootPanel.Children.Add(_hideAnnotationsButton);

        var freezeBackground = new ToggleButton
        {
            Style = (WpfStyle)FindResource("ToggleActionButtonStyle"),
            Content = ToolbarIcons.Snowflake(),
            IsChecked = _viewModel.FrozenBackground,
            Command = _viewModel.ToggleFrozenBackgroundCommand,
            ToolTip = MakeTooltip("Freeze background", Shortcut(AppAction.ToggleFrozenBackground)),
        };
        AutomationProperties.SetName(freezeBackground, "Freeze background");
        ToolTipService.SetShowOnDisabled(freezeBackground, true);
        void RefreshFreezeTooltip() => freezeBackground.ToolTip = _viewModel.LiveBackground
            ? MakeTooltip(ToolbarViewModel.LiveBackgroundOnText, null)
            : MakeTooltip("Freeze background", Shortcut(AppAction.ToggleFrozenBackground));
        _viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ToolbarViewModel.FrozenBackground)) { freezeBackground.IsChecked = _viewModel.FrozenBackground; }
            else if (args.PropertyName == nameof(ToolbarViewModel.LiveBackground)) { RefreshFreezeTooltip(); }
        };
        _shortcuts.Changed += (_, _) => RefreshFreezeTooltip();
        RefreshFreezeTooltip();
        var refreshBackground = new MenuItem { Header = "Refresh background", Command = _viewModel.RefreshBackgroundCommand };
        freezeBackground.ContextMenu = new ContextMenu();
        freezeBackground.ContextMenu.Items.Add(refreshBackground);
        RootPanel.Children.Add(freezeBackground);

        AddActionButton(ToolbarIcons.Settings(), "Settings", Shortcut(AppAction.OpenSettings), _viewModel.OpenSettingsCommand, action: AppAction.OpenSettings);

        AddDivider();

        AddActionButton(ToolbarIcons.Minimize(), "Minimize", null, _viewModel.HideToolbarCommand);

        var closeButton = new Button
        {
            Style = (WpfStyle)FindResource("CloseButtonStyle"),
            Content = ToolbarIcons.Close(),
            Command = _viewModel.QuitCommand,
            ToolTip = MakeTooltip("Close", null),
        };
        AutomationProperties.SetName(closeButton, "Close");
        RootPanel.Children.Add(closeButton);
    }

    private void UpdateEyeIcon()
    {
        if (_hideAnnotationsIconHost is not null)
        {
            _hideAnnotationsIconHost.Content = ToolbarIcons.Eye(crossedOut: _viewModel.IsClickThroughOn);
        }
    }

    // Tool options popup spec §7.5/§8.2: exactly one of {toolbar, popup} is interactive. Disabling
    // RootPanel blocks real interaction outright; the owner tool's own selected look survives
    // because ToolButtonStyle's triggers key off IsChecked, not IsEnabled. Dividers/the bar border
    // are left unchanged per §8.2's table.
    private void ApplyLockVisuals()
    {
        var locked = _gate.IsLocked;
        _viewModel.SetInteractionLocked(locked);
        RootPanel.IsEnabled = !locked;
        ToolbarViewport.IsEnabled = !locked;
        LockShield.Visibility = locked ? Visibility.Visible : Visibility.Collapsed;

        var ownerButton = locked && _gate.OwnerTool is { } owner && _toolButtons.TryGetValue(owner, out var found) ? found : null;
        foreach (var child in RootPanel.Children)
        {
            if (child is not FrameworkElement { Tag: not "NoDim" } element)
            {
                continue;
            }

            element.Opacity = locked && !ReferenceEquals(element, ownerButton) ? 0.4 : 1.0;
        }
    }

    // §7.2: placement is computed once on open, in device pixels, on the monitor containing the
    // anchor tool button - then converted to DIP at that monitor's own scale for Window.Left/Top.
    private void OnPopupOpened(ToolEnum tool)
    {
        if (!_toolButtons.TryGetValue(tool, out var button))
        {
            return;
        }

        var anchor = GetScreenRect(button);
        var bar = GetScreenRect(this);
        var monitor = _displayService.GetDisplays().FirstOrDefault(d => Contains(d.Bounds, anchor))
            ?? _displayService.GetDisplays().First(d => d.IsPrimary);
        var scale = monitor.Scale;
        var clampRegion = new Rect2(monitor.Bounds.X, monitor.Bounds.Y, monitor.Bounds.Width, monitor.Bounds.Height);

        _popup.BindTool(tool);

        // Show near the anchor FIRST so the popup HWND is created at the correct monitor's DPI
        // context (same fix OverlayWindow needs for mixed-DPI setups), then move it to the precise
        // placement once its real measured size is known - staying on the same monitor, so this
        // second move never crosses a DPI boundary.
        _popup.ShowAt(anchor.X / scale, anchor.Y / scale, _lastOpenWasKeyboard);
        BringToFront();

        var vertical = _viewModel.Layout == Drona.Core.Application.ToolbarLayout.Vertical;
        var popupWidthPx = _popup.ActualWidth * scale;
        var popupHeightPx = _popup.ActualHeight * scale;
        var placed = vertical
            ? PopupPlacement.ForVerticalBar(anchor, bar, clampRegion, popupWidthPx, popupHeightPx, PopupDockSide.Left)
            : PopupPlacement.ForHorizontalBar(anchor, bar, clampRegion, popupWidthPx, popupHeightPx);

        _popup.Left = placed.X / scale;
        _popup.Top = placed.Y / scale;
    }

    private static Rect2 GetScreenRect(FrameworkElement element)
    {
        var topLeft = element.PointToScreen(new Point(0, 0));
        var bottomRight = element.PointToScreen(new Point(element.ActualWidth, element.ActualHeight));
        return new Rect2(topLeft.X, topLeft.Y, bottomRight.X - topLeft.X, bottomRight.Y - topLeft.Y);
    }

    private static bool Contains(Drona.Core.Domain.Displays.PixelRect bounds, Rect2 anchor)
    {
        var centerX = anchor.X + (anchor.Width / 2);
        var centerY = anchor.Y + (anchor.Height / 2);
        return centerX >= bounds.X && centerX < bounds.X + bounds.Width && centerY >= bounds.Y && centerY < bounds.Y + bounds.Height;
    }

    // Roadmap Scenario 15 (TBR-3): flips the bar between horizontal and vertical, rotating the drag
    // handle with it.
    private void ApplyLayout()
    {
        var vertical = _viewModel.Layout == Drona.Core.Application.ToolbarLayout.Vertical;
        var orientation = vertical ? Orientation.Vertical : Orientation.Horizontal;

        RootPanel.Orientation = orientation;
        if (_dragHandle is not null)
        {
            _dragHandle.LayoutTransform = vertical ? new RotateTransform(90) : Transform.Identity;
        }
    }

    // Roadmap Scenario 15: dim at once on entering ClickThroughWithToolbar, collapse to a dot after
    // the idle timer elapses; the style panel collapses with the bar so nothing is left floating.
    //
    // The dot is built fresh in code the first time it's needed, not declared Visibility="Collapsed"
    // in XAML from startup - an element that starts hidden and is never measured on its first real
    // layout pass left this AllowsTransparency window's layered surface stale (logic/size/hit-testing
    // all correct, but its pixels never painted, even after UpdateLayout/InvalidateVisual and even
    // after swapping Grid.Children instead of toggling Visibility).
    private void ApplyIdleState()
    {
        if (_viewModel.IsCollapsed)
        {
            BarHost.Children.Remove(BarBorder);
            var dot = EnsureCollapsedDot();
            if (!BarHost.Children.Contains(dot))
            {
                BarHost.Children.Add(dot);
            }
        }
        else
        {
            if (_collapsedDot is not null)
            {
                BarHost.Children.Remove(_collapsedDot);
            }

            if (!BarHost.Children.Contains(BarBorder))
            {
                BarHost.Children.Add(BarBorder);
            }

            BarBorder.Visibility = Visibility.Visible;
        }

        Opacity = _viewModel.IsCollapsed ? CollapsedDotOpacity : _viewModel.IsDimmed ? DimOpacity : 1.0;

        UpdateLayout();
        InvalidateVisual();
    }

    // Spec appendix C design tokens: motion.dimOpacity and sizes.collapsedDot.alpha/diameter.
    private const double DimOpacity = 0.60;
    private const double CollapsedDotOpacity = 0.85;
    private const double CollapsedDotSize = 24;

    private Ellipse? _collapsedDot;

    private Ellipse EnsureCollapsedDot()
    {
        if (_collapsedDot is not null) { return _collapsedDot; }
        _collapsedDot = new Ellipse { Width = CollapsedDotSize, Height = CollapsedDotSize, StrokeThickness = 1 };
        _collapsedDot.SetResourceReference(Ellipse.FillProperty, "Tb.Bg");
        _collapsedDot.SetResourceReference(Ellipse.StrokeProperty, "Tb.Border");
        return _collapsedDot;
    }

    // Tool options popup spec §8.2: dividers/the bar border stay unchanged while locked - tagged so
    // ApplyLockVisuals skips them.
    private void AddDivider() => RootPanel.Children.Add(new Border { Style = (WpfStyle)FindResource("DividerStyle"), Tag = "NoDim" });

    private void AddActionButton(FrameworkElement icon, string name, string? shortcut, ICommand command, Func<bool>? isAvailable = null, AppAction? action = null, Func<string>? dynamicName = null)
    {
        string CurrentName() => dynamicName?.Invoke() ?? name;
        var button = new Button
        {
            Style = (WpfStyle)FindResource("ActionButtonStyle"),
            Content = icon,
            Command = command,
            ToolTip = MakeTooltip(CurrentName(), shortcut),
        };
        AutomationProperties.SetName(button, CurrentName());
        if (action is { } shortcutAction)
        {
            _shortcuts.Changed += (_, _) => button.ToolTip = MakeTooltip(CurrentName(), Shortcut(shortcutAction));
        }

        if (dynamicName is not null)
        {
            _viewModel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName is not (nameof(ToolbarViewModel.PerDisplayUndo) or nameof(ToolbarViewModel.IsBoardVisible))) { return; }
                button.ToolTip = MakeTooltip(CurrentName(), action is { } current ? Shortcut(current) : shortcut);
                AutomationProperties.SetName(button, CurrentName());
            };
        }

        if (isAvailable is not null)
        {
            void Refresh() => button.Opacity = isAvailable() ? 1.0 : 0.4;
            Refresh();
            _viewModel.PropertyChanged += (_, _) => Refresh();
        }

        RootPanel.Children.Add(button);
    }

    private static FrameworkElement MakeTooltip(string name, string? shortcut, string? hint = null)
    {
        var panel = new StackPanel();
        var titleRow = new StackPanel { Orientation = Orientation.Horizontal };
        titleRow.Children.Add(new TextBlock { Text = name });
        if (shortcut is not null)
        {
            var shortcutText = new TextBlock { Text = $"   {shortcut}" };
            shortcutText.SetResourceReference(TextBlock.ForegroundProperty, "ink.secondary");
            titleRow.Children.Add(shortcutText);
        }

        panel.Children.Add(titleRow);
        if (hint is not null)
        {
            // §5.3: mouse discoverability for the double-click gesture.
            var hintText = new TextBlock { Text = hint, FontSize = 11 };
            hintText.SetResourceReference(TextBlock.ForegroundProperty, "ink.secondary");
            panel.Children.Add(hintText);
        }

        return panel;
    }

    private FrameworkElement MakeDragHandle()
    {
        var iconHost = new ContentControl { Content = ToolbarIcons.Grip() };
        iconHost.SetResourceReference(Control.ForegroundProperty, "Icon.Muted");
        var handle = new Border
        {
            Width = 20,
            Margin = new Thickness(0, 0, 0, 0),
            Background = Brushes.Transparent,
            Cursor = Cursors.SizeAll,
            Child = iconHost,
        };
        handle.SetResourceReference(TextElement.ForegroundProperty, "Icon.Muted");
        AutomationProperties.SetName(handle, "Drag toolbar");
        handle.MouseLeftButtonDown += OnDragHandleMouseDown;
        return handle;
    }

    private void OnDragHandleMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            IsDragging = true;
            try { DragMove(); }
            finally
            {
                IsDragging = false;
                var displays = _displayService.GetDisplays();
                var display = displays.FirstOrDefault(candidate => Contains(candidate.Bounds, GetScreenRect(this)));
                if (display is not null) { SetPlacementDisplay(display.Id); }
                EnsureVisible();
                DragCompleted?.Invoke();
            }
        }
    }

    private RadioButton MakeSwatchButton(SwatchColor swatch)
    {
        var action = (AppAction)((int)AppAction.SelectColor1 + Swatches.All.ToList().IndexOf(swatch));
        var button = new RadioButton
        {
            Style = (WpfStyle)FindResource("SwatchButtonStyle"),
            GroupName = "Colors",
            Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(swatch.Hex)),
            IsChecked = Equals(swatch, _viewModel.CurrentColor),
            ToolTip = MakeTooltip(swatch.Name, Shortcut(action)),
        };
        AutomationProperties.SetName(button, $"Color: {swatch.Name}");
        button.Checked += (_, _) => _viewModel.SelectColorCommand.Execute(swatch);
        button.MouseDoubleClick += (_, _) => OpenColorPicker(swatch);
        _shortcuts.Changed += (_, _) => button.ToolTip = MakeTooltip(swatch.Name, Shortcut(action));
        return button;
    }

    private void OpenColorPicker(SwatchColor swatch)
    {
        var dialog = new System.Windows.Forms.ColorDialog
        {
            AllowFullOpen = true,
            AnyColor = true,
            FullOpen = true,
            SolidColorOnly = false,
        };

        try
        {
            dialog.Color = System.Drawing.ColorTranslator.FromHtml(swatch.Hex);
        }
        catch
        {
            dialog.Color = System.Drawing.Color.Red;
        }

        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        var color = System.Drawing.ColorTranslator.ToHtml(dialog.Color);
        _viewModel.SelectColorCommand.Execute(Swatches.Custom(color));
    }

    private string? Shortcut(AppAction action) => _shortcuts.Get(action)?.ToString();

    private void ClampAfterLayoutChange()
    {
        if (Hwnd == nint.Zero || _viewModel.IsCollapsed) { return; }
        UpdateLayout();
        var anchor = GetScreenRect(this) with { Width = 1, Height = 1 };
        var displays = _displayService.GetDisplays();
        var display = displays.FirstOrDefault(candidate => Contains(candidate.Bounds, anchor)) ?? displays.First(candidate => candidate.IsPrimary);
        MaxWidth = display.Bounds.Width / display.Scale;
        MaxHeight = display.Bounds.Height / display.Scale;
        UpdateLayout();
        var position = new ToolbarSettings { X = Left - display.Bounds.X / display.Scale, Y = Top - display.Bounds.Y / display.Scale };
        var placed = ToolbarPlacement.Restore(position, display, ActualWidth, ActualHeight);
        Left = placed.X;
        Top = placed.Y;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        Hwnd = new WindowInteropHelper(this).Handle;
        _controller.Configure(Hwnd, OverlayLayer.Toolbar);
    }
}

