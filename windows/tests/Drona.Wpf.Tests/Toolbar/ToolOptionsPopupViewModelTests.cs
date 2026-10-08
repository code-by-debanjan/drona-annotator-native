using Drona.Core.Application;
using Drona.Core.Application.ToolOptions;
using Drona.Wpf.Toolbar;
using Xunit;

namespace Drona.Wpf.Tests.Toolbar;

// Tool options popup spec: the two rows (Weight-or-Size, Opacity) for whichever tool currently owns
// the popup, backed by the per-tool ToolStyleStore. Replaces the deleted ToolbarStyleControlsTests
// (the old inline always-visible slider panel no longer exists - FR-16).
public class ToolOptionsPopupViewModelTests
{
    [Fact]
    public void Binding_a_shape_tool_shows_weight_in_its_1_to_20_range()
    {
        var store = new ToolStyleStore();
        var viewModel = new ToolOptionsPopupViewModel(store);

        viewModel.Bind(Tool.Rectangle);

        Assert.False(viewModel.IsTextToolActive);
        Assert.Equal("Weight", viewModel.PrimaryLabel);
        Assert.Equal(1, viewModel.PrimaryMinimum);
        Assert.Equal(20, viewModel.PrimaryMaximum);
        Assert.Equal(4, viewModel.PrimaryValue); // store's default
    }

    // Spec §6: the first row is relabeled "Size" for Text, 14-72.
    [Fact]
    public void Binding_the_text_tool_relabels_the_primary_row_to_size()
    {
        var store = new ToolStyleStore();
        var viewModel = new ToolOptionsPopupViewModel(store);

        viewModel.Bind(Tool.Text);

        Assert.True(viewModel.IsTextToolActive);
        Assert.Equal("Size", viewModel.PrimaryLabel);
        Assert.Equal(14, viewModel.PrimaryMinimum);
        Assert.Equal(72, viewModel.PrimaryMaximum);
        Assert.Equal(24, viewModel.PrimaryValue); // store's default
    }

    // FR-5: each tool remembers its own values independently.
    [Fact]
    public void Each_tool_remembers_its_own_values_independently()
    {
        var store = new ToolStyleStore();
        var viewModel = new ToolOptionsPopupViewModel(store);

        viewModel.Bind(Tool.Arrow);
        viewModel.PrimaryValue = 12;
        viewModel.OpacityPercent = 70;

        viewModel.Bind(Tool.Rectangle);
        Assert.Equal(4, viewModel.PrimaryValue); // untouched, still the default

        viewModel.Bind(Tool.Arrow);
        Assert.Equal(12, viewModel.PrimaryValue);
        Assert.Equal(70, viewModel.OpacityPercent);
    }

    // FR-4: slider changes apply immediately, through the shared store - no OK button.
    [Fact]
    public void Slider_changes_write_straight_through_to_the_shared_store()
    {
        var store = new ToolStyleStore();
        var viewModel = new ToolOptionsPopupViewModel(store);
        viewModel.Bind(Tool.Pen);

        viewModel.PrimaryValue = 9;
        viewModel.OpacityPercent = 55;

        var values = store.Get(Tool.Pen);
        Assert.Equal(9, values.Primary);
        Assert.Equal(0.55, values.Opacity, 3);
    }
}
