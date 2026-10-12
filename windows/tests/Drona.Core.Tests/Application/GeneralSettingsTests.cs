using Drona.Core.Abstractions;
using Drona.Core.Application.Settings;
using Xunit;

namespace Drona.Core.Tests.Application;

public class GeneralSettingsTests
{
    private sealed class Startup : IStartupService
    {
        public StartupState State { get; set; }
        public int Writes { get; private set; }
        public bool Refuse { get; set; }
        public bool Fail { get; set; }
        public StartupState GetState() => State;
        public Task<StartupState> SetEnabledAsync(bool enabled)
        {
            Writes++;
            if (Fail) { throw new UnauthorizedAccessException(); }
            if (!Refuse) { State = enabled ? StartupState.Enabled : StartupState.Disabled; }
            return Task.FromResult(StartupState.Enabled);
        }
        public void OpenSystemSettings() { }
    }

    // contract: C-LOGIN-1
    [Theory]
    [InlineData(StartupState.Disabled, false, true)]
    [InlineData(StartupState.Enabled, true, true)]
    [InlineData(StartupState.DisabledByUser, false, false)]
    [InlineData(StartupState.DisabledByPolicy, false, false)]
    [InlineData(StartupState.Unavailable, false, false)]
    public void Opening_reads_every_OS_state_without_registering(StartupState state, bool enabled, bool canToggle)
    {
        var startup = new Startup { State = state };
        var model = new GeneralSettingsViewModel(startup);
        model.Refresh();
        Assert.Equal(enabled, model.LaunchAtLogin);
        Assert.Equal(canToggle, model.CanToggle);
        Assert.Equal(0, startup.Writes);
    }

    // contract: C-LOGIN-2
    [Fact]
    public async Task User_disabled_state_is_refreshed_and_never_overridden()
    {
        var startup = new Startup { State = StartupState.Enabled };
        var model = new GeneralSettingsViewModel(startup);
        model.Refresh();
        startup.State = StartupState.DisabledByUser;
        model.Refresh();
        await model.SetEnabledAsync(true);
        Assert.False(model.LaunchAtLogin);
        Assert.True(model.ShowSystemSettings);
        Assert.Contains("Windows Startup settings", model.Status);
        Assert.Equal(0, startup.Writes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Refusal_or_exception_rereads_OS_instead_of_assuming_success(bool fail)
    {
        var startup = new Startup { Refuse = true, Fail = fail };
        var model = new GeneralSettingsViewModel(startup);
        model.Refresh();
        await model.SetEnabledAsync(true);
        Assert.False(model.LaunchAtLogin);
        Assert.False(model.IsBusy);
        Assert.False(model.CanToggle);
        Assert.True(model.ShowSystemSettings);
        Assert.Contains("Couldn't change", model.Status);
    }
}