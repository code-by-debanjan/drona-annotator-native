using System.Text.Json;
using System.Text.Json.Serialization;
using Drona.Core.Abstractions;

namespace Drona.Core.Application.ToolOptions;

// Tool options popup spec §12: "version": 1, "toolStyles": { "<tool>": { "weight": n, "opacity": n } }.
// This is the first schema this repo has ever persisted to settings.json (nothing wrote to it
// before this feature - see App.xaml.cs's old "Settings persistence will replace this later"
// comment), so there is no v1-global-to-v2-per-tool migration to perform; every tool simply starts
// at its own built-in default (ToolStyleStore's constructor) until a value is saved for it.
public sealed class JsonToolStyleRepository(IAppPaths paths) : IToolStyleRepository
{
    private static readonly JsonSerializerOptions SerializeOptions = new() { WriteIndented = true };

    private sealed class FileModel
    {
        [JsonPropertyName("version")]
        public int Version { get; set; } = 1;

        [JsonPropertyName("toolStyles")]
        public Dictionary<string, ToolStyleEntry> ToolStyles { get; set; } = [];
    }

    private sealed class ToolStyleEntry
    {
        [JsonPropertyName("weight")]
        public double Primary { get; set; }

        [JsonPropertyName("opacity")]
        public double Opacity { get; set; }
    }

    public IReadOnlyDictionary<Tool, ToolStyleValues> Load()
    {
        try
        {
            if (!File.Exists(paths.SettingsFilePath))
            {
                return new Dictionary<Tool, ToolStyleValues>();
            }

            var model = JsonSerializer.Deserialize<FileModel>(File.ReadAllText(paths.SettingsFilePath));
            var result = new Dictionary<Tool, ToolStyleValues>();
            foreach (var (key, entry) in model?.ToolStyles ?? [])
            {
                if (Enum.TryParse<Tool>(key, ignoreCase: true, out var tool))
                {
                    result[tool] = new ToolStyleValues(entry.Primary, entry.Opacity);
                }
            }

            return result;
        }
        catch
        {
            // Spec §12: a corrupt or unreadable settings file must never block startup.
            return new Dictionary<Tool, ToolStyleValues>();
        }
    }

    public void Save(IReadOnlyDictionary<Tool, ToolStyleValues> styles)
    {
        try
        {
            var model = new FileModel
            {
                ToolStyles = styles.ToDictionary(
                    kv => kv.Key.ToString(),
                    kv => new ToolStyleEntry { Primary = kv.Value.Primary, Opacity = kv.Value.Opacity }),
            };

            Directory.CreateDirectory(Path.GetDirectoryName(paths.SettingsFilePath)!);
            var json = JsonSerializer.Serialize(model, SerializeOptions);

            // Spec §12: write atomically so a crash mid-write can never corrupt the file.
            var tempPath = paths.SettingsFilePath + ".tmp";
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, paths.SettingsFilePath, overwrite: true);
        }
        catch
        {
            // Persisting is best-effort; losing one save must never crash the app.
        }
    }
}
