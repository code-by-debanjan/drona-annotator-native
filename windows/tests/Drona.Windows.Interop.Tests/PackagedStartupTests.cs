using Drona.Core.Abstractions;
using Drona.Windows.Interop.Startup;
using Windows.ApplicationModel;
using Xunit;

namespace Drona.Windows.Interop.Tests;

public class PackagedStartupTests
{
    private sealed class StartupTask : IPackagedStartupTask
    {
        public StartupState State { get; set; }
        public int Enables { get; private set; }
        public Task<StartupState> RequestEnableAsync() { Enables++; State = StartupState.Enabled; return Task.FromResult(State); }
        public void Disable() => State = StartupState.Disabled;
    }

    [Theory]
    [InlineData(StartupTaskState.Disabled, StartupState.Disabled)]
    [InlineData(StartupTaskState.Enabled, StartupState.Enabled)]
    [InlineData(StartupTaskState.EnabledByPolicy, StartupState.Enabled)]
    [InlineData(StartupTaskState.DisabledByUser, StartupState.DisabledByUser)]
    [InlineData(StartupTaskState.DisabledByPolicy, StartupState.DisabledByPolicy)]
    public void Native_states_map_without_assuming_enablement(StartupTaskState native, StartupState expected) =>
        Assert.Equal(expected, PackagedStartupService.Map(native));

    [Theory]
    [InlineData(StartupState.DisabledByUser)]
    [InlineData(StartupState.DisabledByPolicy)]
    public async Task System_disablement_never_requests_enable(StartupState state)
    {
        var task = new StartupTask { State = state };
        var service = new PackagedStartupService(() => Task.FromResult<IPackagedStartupTask>(task));
        Assert.Equal(state, await service.SetEnabledAsync(true));
        Assert.Equal(0, task.Enables);
    }

    [Fact]
    public async Task Missing_manifest_is_unavailable_and_explicit_enable_disable_rereads_state()
    {
        var unavailable = new PackagedStartupService(() => Task.FromException<IPackagedStartupTask>(new InvalidOperationException()));
        Assert.Equal(StartupState.Unavailable, unavailable.GetState());
        Assert.Equal(StartupState.Unavailable, await unavailable.SetEnabledAsync(true));
        var task = new StartupTask();
        var service = new PackagedStartupService(() => Task.FromResult<IPackagedStartupTask>(task));
        Assert.Equal(StartupState.Disabled, service.GetState());
        Assert.Equal(0, task.Enables);
        Assert.Equal(StartupState.Enabled, await service.SetEnabledAsync(true));
        Assert.Equal(StartupState.Disabled, await service.SetEnabledAsync(false));
    }

    // contract: C-LOGIN-3
    [Theory]
    [InlineData("--startup", true)]
    [InlineData("--STARTUP", true)]
    [InlineData("--not-startup", false)]
    public void Direct_startup_activation_is_explicit(string argument, bool expected) =>
        Assert.Equal(expected, StartupServiceFactory.IsStartupLaunch([argument]));
}