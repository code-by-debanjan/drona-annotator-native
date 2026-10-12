using CoreStyle = Drona.Core.Domain.Style.Style;
using SwatchColor = Drona.Core.Domain.Style.SwatchColor;

namespace Drona.Core.Application.ToolOptions;

// Tool options popup spec FR-5: each tool remembers its own Weight (Size, for Text) and Opacity
// independently. "Primary" holds Weight for the four shape tools and FontSize for Text - the same
// physical slot ToolbarViewModel's old PrimarySliderValue used, now owned here instead so every
// tool gets its own value rather than one shared across Arrow/Rectangle/Ellipse/Pen.
public readonly record struct ToolStyleValues(double Primary, double Opacity);

public sealed class ToolStyleStore
{
    private readonly IToolStyleRepository? _repository;
    private readonly Dictionary<Tool, ToolStyleValues> _styles;
    private readonly System.Threading.Timer _saveTimer;

    public ToolStyleStore(IToolStyleRepository? repository = null)
    {
        _repository = repository;

        // Spec 3.11 defaults: weight 4, font size 24 (kept distinct from the slider's own default
        // of 24 vs. the roadmap's "Size" default of 18 - this repo already shipped weight 4/font 24
        // as its real default, see App.xaml.cs; don't silently change it here).
        _styles = new Dictionary<Tool, ToolStyleValues>
        {
            [Tool.Arrow] = new(4, 1.0),
            [Tool.Rectangle] = new(4, 1.0),
            [Tool.Ellipse] = new(4, 1.0),
            [Tool.Pen] = new(4, 1.0),
            [Tool.Text] = new(24, 1.0),
            [Tool.Select] = new(4, 1.0),
        };

        foreach (var (tool, values) in _repository?.Load() ?? new Dictionary<Tool, ToolStyleValues>())
        {
            _styles[tool] = Clamp(tool, values);
        }

        _saveTimer = new System.Threading.Timer(_ => _repository?.Save(Snapshot()), null, Timeout.Infinite, Timeout.Infinite);
    }

    public event Action<Tool>? Changed;

    public ToolStyleValues Get(Tool tool) => _styles[tool];

    public void Set(Tool tool, ToolStyleValues values)
    {
        var clamped = Clamp(tool, values);
        if (_styles[tool] == clamped)
        {
            return;
        }

        _styles[tool] = clamped;
        Changed?.Invoke(tool);

        // Spec 12: debounce 300 ms after the last change rather than writing on every tick of a drag.
        _saveTimer.Change(300, Timeout.Infinite);
    }

    public CoreStyle ToStyle(Tool tool, SwatchColor color)
    {
        var values = Get(tool);
        return tool == Tool.Text
            ? CoreStyle.Create(color, values.Opacity, weight: 4, fontSize: values.Primary)
            : CoreStyle.Create(color, values.Opacity, weight: values.Primary, fontSize: 24);
    }

    // Spec 12: "also on app exit and on popup close" - flush immediately instead of waiting out
    // the debounce.
    public void Flush() => _repository?.Save(Snapshot());

    private Dictionary<Tool, ToolStyleValues> Snapshot() => new(_styles);

    // Weight keeps this repo's existing 1-20 range (Style.Create's own clamp); Text's Primary slot
    // is FontSize and keeps the existing 14-72 range. Deliberately NOT the popup spec's suggested
    // 1-24/8-72 table - spec 6 itself says to keep whatever range the current code already uses.
    private static ToolStyleValues Clamp(Tool tool, ToolStyleValues values) => tool == Tool.Text
        ? new(Math.Clamp(Math.Round(values.Primary), 14, 72), Math.Clamp(values.Opacity, 0.10, 1.0))
        : new(Math.Clamp(Math.Round(values.Primary), 1, 20), Math.Clamp(values.Opacity, 0.10, 1.0));
}
