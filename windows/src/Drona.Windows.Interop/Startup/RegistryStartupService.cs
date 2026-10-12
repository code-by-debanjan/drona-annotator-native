using System.Diagnostics;
using System.Security;
using Drona.Core.Abstractions;
using Microsoft.Win32;

namespace Drona.Windows.Interop.Startup;

public sealed class RegistryStartupService(RegistryKey root, string executablePath, RegistryKey? machineRoot = null) : IStartupService
{
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string ApprovalKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    public const string PolicyKey = @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer";
    public const string ValueName = "DronaAnnotator";
    private string Command => $"\"{executablePath}\" --startup";

    public StartupState GetState()
    {
        try
        {
            if (IsBlockedByPolicy()) { return StartupState.DisabledByPolicy; }
            if (!ValidExecutable()) { return StartupState.Unavailable; }
            using var run = root.OpenSubKey(RunKey);
            if (run?.GetValue(ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames) is not string command
                || string.IsNullOrWhiteSpace(command)) { return StartupState.Disabled; }
            return ReadApproval();
        }
        catch (Exception exception) when (IsAccessFailure(exception)) { return StartupState.Unavailable; }
    }

    public Task<StartupState> SetEnabledAsync(bool enabled)
    {
        try
        {
            if (IsBlockedByPolicy()) { return Task.FromResult(StartupState.DisabledByPolicy); }
            if (!ValidExecutable()) { return Task.FromResult(StartupState.Unavailable); }
            if (enabled && ReadApproval() != StartupState.Enabled) { return Task.FromResult(GetState()); }
            if (enabled)
            {
                using var run = root.CreateSubKey(RunKey, writable: true);
                run.SetValue(ValueName, Command, RegistryValueKind.String);
            }
            else
            {
                using var run = root.OpenSubKey(RunKey, writable: true);
                run?.DeleteValue(ValueName, throwOnMissingValue: false);
            }
        }
        catch (Exception exception) when (IsAccessFailure(exception)) { return Task.FromResult(StartupState.Unavailable); }
        return Task.FromResult(GetState());
    }

    public void RepairEnabledPath()
    {
        try
        {
            if (GetState() != StartupState.Enabled) { return; }
            using var run = root.OpenSubKey(RunKey, writable: true);
            if (run?.GetValue(ValueName) is string current && !string.Equals(current, Command, StringComparison.OrdinalIgnoreCase))
            {
                run.SetValue(ValueName, Command, RegistryValueKind.String);
            }
        }
        catch (Exception exception) when (IsAccessFailure(exception)) { }
    }

    public void OpenSystemSettings() => Process.Start(new ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true });

    private bool ValidExecutable() => Path.IsPathFullyQualified(executablePath)
        && string.Equals(Path.GetFileName(executablePath), "Drona.Wpf.exe", StringComparison.OrdinalIgnoreCase)
        && !executablePath.StartsWith(@"\\", StringComparison.Ordinal)
        && File.Exists(executablePath)
        && new DriveInfo(Path.GetPathRoot(executablePath)!).DriveType != DriveType.Network;

    private bool IsBlockedByPolicy() => DisabledRun(root) || (machineRoot is not null && DisabledRun(machineRoot));

    private static bool DisabledRun(RegistryKey policyRoot)
    {
        using var policy = policyRoot.OpenSubKey(PolicyKey);
        return policy?.GetValue("DisableCurrentUserRun") is int disabled && disabled != 0;
    }

    private StartupState ReadApproval()
    {
        using var approval = root.OpenSubKey(ApprovalKey);
        var value = approval?.GetValue(ValueName);
        if (value is null) { return StartupState.Enabled; }
        if (value is not byte[] bytes || bytes.Length < 12) { return StartupState.Unavailable; }
        return bytes[0] switch
        {
            2 or 6 => StartupState.Enabled,
            3 or 7 => StartupState.DisabledByUser,
            _ => StartupState.Unavailable
        };
    }

    private static bool IsAccessFailure(Exception exception) => exception is UnauthorizedAccessException
        or SecurityException or IOException or ArgumentException or NotSupportedException;
}