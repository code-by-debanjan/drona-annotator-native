using Drona.Core.Application;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Domain.Style;
using Xunit;

namespace Drona.Core.Tests.Application.ToolOptions;

public class ToolStyleStoreTests
{
    [Fact]
    public void Defaults_match_the_apps_existing_weight_and_font_size_defaults()
    {
        var store = new ToolStyleStore();

        var arrow = store.Get(Tool.Arrow);
        Assert.Equal(4, arrow.Primary);
        Assert.Equal(1.0, arrow.Opacity);

        var text = store.Get(Tool.Text);
        Assert.Equal(24, text.Primary);
        Assert.Equal(1.0, text.Opacity);
    }

    // FR-5: each tool remembers its own Weight (Size, for Text) and Opacity independently.
    [Fact]
    public void Tools_are_independent_of_each_other()
    {
        var store = new ToolStyleStore();

        store.Set(Tool.Arrow, new ToolStyleValues(10, 0.5));

        Assert.Equal(10, store.Get(Tool.Arrow).Primary);
        Assert.Equal(4, store.Get(Tool.Rectangle).Primary); // untouched
    }

    [Fact]
    public void Set_clamps_weight_to_1_through_20_for_shape_tools()
    {
        var store = new ToolStyleStore();

        store.Set(Tool.Arrow, new ToolStyleValues(999, 1.0));
        Assert.Equal(20, store.Get(Tool.Arrow).Primary);

        store.Set(Tool.Arrow, new ToolStyleValues(-5, 1.0));
        Assert.Equal(1, store.Get(Tool.Arrow).Primary);
    }

    [Fact]
    public void Set_clamps_font_size_to_14_through_72_for_text()
    {
        var store = new ToolStyleStore();

        store.Set(Tool.Text, new ToolStyleValues(999, 1.0));
        Assert.Equal(72, store.Get(Tool.Text).Primary);

        store.Set(Tool.Text, new ToolStyleValues(1, 1.0));
        Assert.Equal(14, store.Get(Tool.Text).Primary);
    }

    [Fact]
    public void Set_clamps_opacity_to_10_through_100_percent()
    {
        var store = new ToolStyleStore();

        store.Set(Tool.Arrow, new ToolStyleValues(4, 5.0));
        Assert.Equal(1.0, store.Get(Tool.Arrow).Opacity);

        store.Set(Tool.Arrow, new ToolStyleValues(4, 0.0));
        Assert.Equal(0.10, store.Get(Tool.Arrow).Opacity);
    }

    [Fact]
    public void Set_raises_Changed_only_for_the_tool_that_actually_changed()
    {
        var store = new ToolStyleStore();
        var changed = new List<Tool>();
        store.Changed += t => changed.Add(t);

        store.Set(Tool.Arrow, new ToolStyleValues(10, 1.0));
        store.Set(Tool.Arrow, new ToolStyleValues(10, 1.0)); // same value - no-op

        Assert.Equal([Tool.Arrow], changed);
    }

    [Fact]
    public void ToStyle_uses_weight_for_shape_tools_and_font_size_for_text()
    {
        var store = new ToolStyleStore();
        store.Set(Tool.Arrow, new ToolStyleValues(9, 0.5));
        store.Set(Tool.Text, new ToolStyleValues(40, 0.8));

        var arrowStyle = store.ToStyle(Tool.Arrow, Swatches.All[0]);
        Assert.Equal(9, arrowStyle.Weight);
        Assert.Equal(0.5, arrowStyle.Opacity);

        var textStyle = store.ToStyle(Tool.Text, Swatches.All[0]);
        Assert.Equal(40, textStyle.FontSize);
        Assert.Equal(0.8, textStyle.Opacity);
    }

    private sealed class FakeRepository : IToolStyleRepository
    {
        public Dictionary<Tool, ToolStyleValues> Saved { get; } = [];

        public int SaveCalls { get; private set; }

        public IReadOnlyDictionary<Tool, ToolStyleValues> Load() => new Dictionary<Tool, ToolStyleValues> { [Tool.Arrow] = new(7, 0.9) };

        public void Save(IReadOnlyDictionary<Tool, ToolStyleValues> styles)
        {
            SaveCalls++;
            Saved.Clear();
            foreach (var (tool, values) in styles)
            {
                Saved[tool] = values;
            }
        }
    }

    [Fact]
    public void Loads_saved_values_from_the_repository_on_construction()
    {
        var store = new ToolStyleStore(new FakeRepository());

        Assert.Equal(7, store.Get(Tool.Arrow).Primary);
        Assert.Equal(0.9, store.Get(Tool.Arrow).Opacity);
    }

    // Spec §12: flush immediately (e.g. on popup close/app exit) rather than waiting out the debounce.
    [Fact]
    public void Flush_saves_immediately_without_waiting_for_the_debounce()
    {
        var repository = new FakeRepository();
        var store = new ToolStyleStore(repository);

        store.Set(Tool.Rectangle, new ToolStyleValues(15, 0.75));
        store.Flush();

        Assert.True(repository.SaveCalls > 0);
        Assert.Equal(15, repository.Saved[Tool.Rectangle].Primary);
    }
}
