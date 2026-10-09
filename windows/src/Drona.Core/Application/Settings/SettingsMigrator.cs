using System.Text.Json.Nodes;
using System.Text.Json;

namespace Drona.Core.Application.Settings;

public static class SettingsMigrator
{
    private static readonly IReadOnlyDictionary<int, Action<JsonObject>> Upgrades = new Dictionary<int, Action<JsonObject>>
    {
        [0] = document =>
        {
            document["fontSize"] ??= 24;
            document["frozenBackground"] ??= true;
        },
    };

    public static JsonObject Migrate(JsonObject document)
    {
        var migrated = (JsonObject)document.DeepClone();
        var version = migrated["schemaVersion"]?.GetValue<int>() ?? 0;
        if (version < 0)
        {
            throw new System.Text.Json.JsonException("Invalid settings schema version.");
        }

        while (version < AppSettings.CurrentSchemaVersion)
        {
            Upgrades[version](migrated);
            migrated["schemaVersion"] = ++version;
        }
        var defaults = JsonSerializer.SerializeToNode(new AppSettings(), SettingsJsonContext.Default.AppSettings)!.AsObject();
        FillMissing(migrated, defaults);
        return migrated;
    }

    private static void FillMissing(JsonObject target, JsonObject defaults)
    {
        foreach (var (key, value) in defaults)
        {
            if (!target.ContainsKey(key))
            {
                target[key] = value?.DeepClone();
            }
            else if (target[key] is JsonObject child && value is JsonObject childDefaults)
            {
                FillMissing(child, childDefaults);
            }
        }
    }
}