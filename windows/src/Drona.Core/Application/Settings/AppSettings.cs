using System.Text.Json.Serialization;
using Drona.Core.Application.ToolOptions;
using Drona.Core.Domain.Input;

namespace Drona.Core.Application.Settings;

[JsonConverter(typeof(JsonStringEnumConverter<ThemeMode>))]
public enum ThemeMode { System, Light, Dark }

public sealed record ToolbarSettings
{
    [JsonConverter(typeof(JsonStringEnumConverter<ToolbarLayout>))]
    public ToolbarLayout Layout { get; init; }
    public string DisplayId { get; init; } = string.Empty;
    public double X { get; init; } = 24;
    public double Y { get; init; } = 90;
}

public sealed record ToolStyleSetting(double Weight = 4, double Opacity = 1);

public sealed record AppSettings
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
    [JsonConverter(typeof(JsonStringEnumConverter<Tool>))]
    public Tool Tool { get; init; } = Tool.Arrow;
    public int ColorIndex { get; init; }
    public string? CustomColor { get; init; }
    public double Weight { get; init; } = 4;
    public double FontSize { get; init; } = 24;
    public double Opacity { get; init; } = 1;
    public ToolbarSettings Toolbar { get; init; } = new();
    public ThemeMode Theme { get; init; } = ThemeMode.Light;
    public bool FrozenBackground { get; init; } = true;
    public bool LiveBackground { get; init; } = false;
    public bool ShapeSelectionEnabled { get; init; } = false;
    public bool PerDisplayUndo { get; init; } = false;
    public string BoardColor { get; init; } = WhiteboardController.DefaultColor;
    [JsonConverter(typeof(JsonStringEnumConverter<EraserMode>))]
    public EraserMode EraserMode { get; init; } = EraserMode.Shape;
    public bool TrayHintShown { get; init; }
    public bool FrozenBackgroundHintShown { get; init; }
    public Dictionary<string, string?> Shortcuts { get; init; } = [];
    public Dictionary<string, ToolStyleSetting> ToolStyles { get; init; } = [];

    public AppSettings Normalize()
    {
        var shortcuts = new Dictionary<string, string?>();
        foreach (var (actionName, combo) in Shortcuts ?? [])
        {
            var name = actionName == "ToggleQuickAnnotate" ? nameof(AppAction.QuickAnnotate) : actionName;
            if (!Enum.TryParse<AppAction>(name, out var action) || !Enum.IsDefined(action))
            {
                continue;
            }
            try
            {
                var normalizedCombo = combo is null ? null : KeyCombo.Parse(combo).ToString();
                shortcuts[name] = action == AppAction.ToolSelect && normalizedCombo == "S" ? "E"
                    : action == AppAction.DeleteSelected ? null : normalizedCombo;
            }
            catch (Exception exception) when (exception is ArgumentException or FormatException or OverflowException)
            {
            }
        }

        var styles = new Dictionary<string, ToolStyleSetting>();
        foreach (var activeTool in Enum.GetValues<Tool>())
        {
            var key = activeTool.ToString();
            var defaultPrimary = activeTool == Tool.Text ? FontSize : Weight;
            var value = (ToolStyles ?? []).FirstOrDefault(entry => string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase)).Value;
            var primary = value?.Weight ?? defaultPrimary;
            styles[key] = new ToolStyleSetting(
                Clamp(primary, activeTool == Tool.Text ? 14 : 1, activeTool == Tool.Text ? 72 : 20, activeTool == Tool.Text ? 24 : 4, true),
                Clamp(value?.Opacity ?? Opacity, 0.1, 1, 1));
        }

        var toolbar = Toolbar ?? new ToolbarSettings();
        var customColor = CustomColor is null || !Drona.Core.Domain.Style.CustomColor.TryParse(CustomColor, out var normalized)
            ? null
            : normalized;

        return this with
        {
            Tool = Enum.IsDefined(Tool) ? Tool : Tool.Arrow,
            ColorIndex = Math.Clamp(ColorIndex, 0, 8),
            CustomColor = customColor,
            BoardColor = Drona.Core.Domain.Style.CustomColor.Parse(BoardColor) ?? WhiteboardController.DefaultColor,
            Weight = Clamp(Weight, 1, 20, 4, true),
            FontSize = Clamp(FontSize, 14, 72, 24, true),
            Opacity = Clamp(Opacity, 0.1, 1, 1),
            Theme = Enum.IsDefined(Theme) ? Theme : ThemeMode.Light,
            ShapeSelectionEnabled = ShapeSelectionEnabled,
            EraserMode = Enum.IsDefined(EraserMode) ? EraserMode : EraserMode.Shape,
            Toolbar = toolbar with
            {
                Layout = Enum.IsDefined(toolbar.Layout) ? toolbar.Layout : ToolbarLayout.Horizontal,
                DisplayId = toolbar.DisplayId ?? string.Empty,
                X = double.IsFinite(toolbar.X) ? toolbar.X : 24,
                Y = double.IsFinite(toolbar.Y) ? toolbar.Y : 90,
            },
            Shortcuts = shortcuts,
            ToolStyles = styles,
        };
    }

    public IReadOnlyDictionary<Tool, ToolStyleValues> GetToolStyles() => Normalize().ToolStyles.ToDictionary(
        entry => Enum.Parse<Tool>(entry.Key), entry => new ToolStyleValues(entry.Value.Weight, entry.Value.Opacity));

    private static double Clamp(double value, double minimum, double maximum, double fallback, bool round = false) =>
        double.IsFinite(value) ? Math.Clamp(round ? Math.Round(value) : value, minimum, maximum) : fallback;
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true)]
[JsonSerializable(typeof(AppSettings))]
internal partial class SettingsJsonContext : JsonSerializerContext;