using System.ComponentModel;
using Drona.Core.Abstractions;

namespace Drona.Core.Application.Settings;

public sealed class GeneralSettingsViewModel(IStartupService startup) : INotifyPropertyChanged
{
    private bool _changeUnavailable;
    public StartupState State { get; private set; } = StartupState.Unavailable;
    public bool LaunchAtLogin => State == StartupState.Enabled;
    public bool IsBusy { get; private set; }
    public bool CanToggle => !IsBusy && !_changeUnavailable && State is StartupState.Enabled or StartupState.Disabled;
    public bool ShowSystemSettings => _changeUnavailable || State is StartupState.DisabledByUser or StartupState.DisabledByPolicy;
    public string Status { get; private set; } = string.Empty;
    public event PropertyChangedEventHandler? PropertyChanged;

    public void Refresh()
    {
        if (IsBusy) { return; }
        _changeUnavailable = false;
        try { Apply(startup.GetState()); }
        catch (Exception) { Apply(StartupState.Unavailable); }
    }

    public async Task SetEnabledAsync(bool enabled)
    {
        if (!CanToggle) { return; }
        IsBusy = true;
        Notify();
        try
        {
            await startup.SetEnabledAsync(enabled);
            Apply(startup.GetState());
            if (LaunchAtLogin != enabled && State is StartupState.Enabled or StartupState.Disabled)
            {
                _changeUnavailable = true;
                Status = "Couldn't change Launch at login. Windows did not apply the requested state.";
            }
        }
        catch (Exception)
        {
            _changeUnavailable = true;
            try { Apply(startup.GetState()); }
            catch (Exception) { Apply(StartupState.Unavailable); }
            Status = "Couldn't change Launch at login. Windows refused the change or the feature is unavailable.";
        }
        finally { IsBusy = false; Notify(); }
    }

    public void OpenSystemSettings()
    {
        try { startup.OpenSystemSettings(); }
        catch (Exception)
        {
            Status = "Couldn't open Windows Startup settings.";
            Notify();
        }
    }

    private void Apply(StartupState state)
    {
        State = state;
        Status = state switch
        {
            StartupState.DisabledByUser => "Turned off in Windows Startup settings. Turn it on there to use this option.",
            StartupState.DisabledByPolicy => "Launch at login is blocked by Windows policy.",
            StartupState.Unavailable => "Launch at login isn't available here. The app must be installed in a valid location and Windows must permit startup changes.",
            _ => string.Empty
        };
        Notify();
    }

    private void Notify()
    {
        foreach (var name in new[] { nameof(State), nameof(LaunchAtLogin), nameof(IsBusy), nameof(CanToggle), nameof(ShowSystemSettings), nameof(Status) })
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}