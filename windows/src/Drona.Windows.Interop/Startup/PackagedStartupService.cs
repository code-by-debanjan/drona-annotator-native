using System.Diagnostics;
using Drona.Core.Abstractions;
using Windows.ApplicationModel;

namespace Drona.Windows.Interop.Startup;

public interface IPackagedStartupTask
{
    StartupState State { get; }
    Task<StartupState> RequestEnableAsync();
    void Disable();
}

public sealed class PackagedStartupService(Func<Task<IPackagedStartupTask>> getTask) : IStartupService
{
    public const string TaskId = "DronaStartup";
    public PackagedStartupService() : this(GetNativeTaskAsync) { }

    private IPackagedStartupTask Task => getTask().GetAwaiter().GetResult();

    public StartupState GetState()
    {
        try { return Task.State; }
        catch (Exception) { return StartupState.Unavailable; }
    }

    public async Task<StartupState> SetEnabledAsync(bool enabled)
    {
        try
        {
            var task = Task;
            if (task.State is StartupState.DisabledByUser or StartupState.DisabledByPolicy or StartupState.Unavailable) { return task.State; }
            if (enabled) { await task.RequestEnableAsync(); }
            else { task.Disable(); }
            return task.State;
        }
        catch (Exception) { return StartupState.Unavailable; }
    }

    public void OpenSystemSettings() => Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true });

    public static StartupState Map(StartupTaskState state) => state switch
    {
        StartupTaskState.Disabled => StartupState.Disabled,
        StartupTaskState.Enabled => StartupState.Enabled,
        StartupTaskState.EnabledByPolicy => StartupState.Enabled,
        StartupTaskState.DisabledByUser => StartupState.DisabledByUser,
        StartupTaskState.DisabledByPolicy => StartupState.DisabledByPolicy,
        _ => StartupState.Unavailable
    };

    private static async Task<IPackagedStartupTask> GetNativeTaskAsync() =>
        new NativeTask(await StartupTask.GetAsync(TaskId).AsTask().ConfigureAwait(false));

    private sealed class NativeTask(StartupTask task) : IPackagedStartupTask
    {
        public StartupState State => Map(task.State);
        public async Task<StartupState> RequestEnableAsync() => Map(await task.RequestEnableAsync());
        public void Disable() => task.Disable();
    }
}