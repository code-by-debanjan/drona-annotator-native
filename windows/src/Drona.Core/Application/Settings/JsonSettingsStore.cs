using System.Text.Json;
using System.Text.Json.Nodes;
using Drona.Core.Abstractions;

namespace Drona.Core.Application.Settings;

public sealed class JsonSettingsStore : IDisposable
{
    private readonly string _path;
    private readonly IDiagnosticLog _log;
    private readonly object _sync = new();
    private readonly Timer _timer;
    private readonly TimeSpan _debounce;
    private AppSettings _current;
    private bool _dirty;
    private bool _disposed;

    public JsonSettingsStore(IAppPaths paths, IDiagnosticLog log, TimeSpan? debounce = null)
    {
        _path = paths.SettingsFilePath;
        _log = log;
        _debounce = debounce ?? TimeSpan.FromMilliseconds(500);
        _current = Load();
        _timer = new Timer(_ => Flush(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public AppSettings Current
    {
        get { lock (_sync) { return _current.Normalize(); } }
    }

    public void Update(Func<AppSettings, AppSettings> update)
    {
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _current = update(_current.Normalize()).Normalize();
            _dirty = true;
            _timer.Change(_debounce, Timeout.InfiniteTimeSpan);
        }
    }

    private AppSettings Load()
    {
        try
        {
            if (!File.Exists(_path))
            {
                return new AppSettings().Normalize();
            }
            var document = JsonNode.Parse(File.ReadAllText(_path)) as JsonObject
                ?? throw new JsonException("Settings must be a JSON object.");
            var migrated = SettingsMigrator.Migrate(document);
            return (migrated.Deserialize(SettingsJsonContext.Default.AppSettings)
                ?? throw new JsonException("Empty settings.")).Normalize();
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException)
        {
            try
            {
                File.Move(_path, _path + ".bak", overwrite: true);
            }
            catch (Exception backupError) when (backupError is IOException or UnauthorizedAccessException)
            {
                _log.Warn("Settings", $"Could not back up settings: {backupError.Message}");
            }
            _log.Warn("Settings", $"Corrupt settings were backed up; using defaults: {exception.Message}");
            return new AppSettings().Normalize();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _log.Warn("Settings", $"Could not read settings; using defaults: {exception.Message}");
            return new AppSettings().Normalize();
        }
    }

    public void Flush()
    {
        lock (_sync)
        {
            if (!_dirty || _disposed)
            {
                return;
            }
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                File.WriteAllText(_path + ".tmp", JsonSerializer.Serialize(_current, SettingsJsonContext.Default.AppSettings));
                File.Move(_path + ".tmp", _path, overwrite: true);
                _dirty = false;
                _log.Info("Settings", "Settings saved.");
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _log.Warn("Settings", $"Could not save settings: {exception.Message}");
            }
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) { return; }
            Flush();
            _disposed = true;
            _timer.Dispose();
        }
    }
}