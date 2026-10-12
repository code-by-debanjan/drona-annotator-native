namespace Drona.Core.Abstractions;

public enum StartupState
{
    Disabled,
    Enabled,
    DisabledByUser,
    DisabledByPolicy,
    Unavailable
}

public interface IStartupService
{
    StartupState GetState();
    Task<StartupState> SetEnabledAsync(bool enabled);
    void OpenSystemSettings();
}