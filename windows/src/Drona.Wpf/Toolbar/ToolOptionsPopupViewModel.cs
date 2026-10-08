using CommunityToolkit.Mvvm.ComponentModel;
using Drona.Core.Application;
using Drona.Core.Application.ToolOptions;

namespace Drona.Wpf.Toolbar;

// Tool options popup spec §6/§8: the two rows (Weight-or-Size, Opacity) for whichever tool
// currently owns the popup. Mirrors ToolbarViewModel's old PrimarySlider* remapping pattern, now
// scoped to the popup and backed by the per-tool ToolStyleStore instead of one shared value.
public sealed partial class ToolOptionsPopupViewModel(ToolStyleStore store) : ObservableObject
{
    private Tool _tool;

    public void Bind(Tool tool)
    {
        _tool = tool;
        var values = store.Get(tool);
        PrimaryValue = values.Primary;
        OpacityPercent = values.Opacity * 100.0;

        OnPropertyChanged(nameof(ToolName));
        OnPropertyChanged(nameof(PrimaryLabel));
        OnPropertyChanged(nameof(PrimaryMinimum));
        OnPropertyChanged(nameof(PrimaryMaximum));
    }

    [ObservableProperty]
    public partial double PrimaryValue { get; set; }

    [ObservableProperty]
    public partial double OpacityPercent { get; set; }

    public Tool Tool => _tool;

    public bool IsTextToolActive => _tool == Tool.Text;

    public double PrimaryMinimum => IsTextToolActive ? 14 : 1;

    public double PrimaryMaximum => IsTextToolActive ? 72 : 20;

    // Spec §6: "Size" relabels the first row for Text.
    public string PrimaryLabel => IsTextToolActive ? "Size" : "Weight";

    public string ToolName => _tool switch
    {
        Tool.Arrow => "Arrow",
        Tool.Rectangle => "Rectangle",
        Tool.Ellipse => "Ellipse",
        Tool.Pen => "Pen",
        Tool.Text => "Text",
        _ => _tool.ToString(),
    };

    // FR-4: slider changes apply immediately, no OK button.
    partial void OnPrimaryValueChanged(double value) => store.Set(_tool, store.Get(_tool) with { Primary = value });

    partial void OnOpacityPercentChanged(double value) => store.Set(_tool, store.Get(_tool) with { Opacity = value / 100.0 });
}
