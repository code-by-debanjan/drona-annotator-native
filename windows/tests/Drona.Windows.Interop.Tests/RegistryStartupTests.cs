using Drona.Core.Abstractions;
using Drona.Windows.Interop.Startup;
using Microsoft.Win32;
using Xunit;

namespace Drona.Windows.Interop.Tests;

public sealed class RegistryStartupTests : IDisposable
{
    private readonly string _key = @"Software\DronaStartupTests\" + Guid.NewGuid().ToString("N");
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "DronaStartupTests", Guid.NewGuid().ToString("N"));
    private readonly RegistryKey _root;
    private readonly string _exe;

    public RegistryStartupTests()
    {
        _root = Registry.CurrentUser.CreateSubKey(_key);
        Directory.CreateDirectory(_directory);
        _exe = Path.Combine(_directory, "Drona.Wpf.exe");
        File.WriteAllBytes(_exe, [0]);
    }

    // contract: C-LOGIN-1
    [Fact]
    public async Task Fresh_state_never_registers_and_explicit_enable_disable_owns_only_Run_value()
    {
        var service = new RegistryStartupService(_root, _exe);
        Assert.Equal(StartupState.Disabled, service.GetState());
        service.RepairEnabledPath();
        Assert.Null(_root.OpenSubKey(RegistryStartupService.RunKey));
        Assert.Equal(StartupState.Enabled, await service.SetEnabledAsync(true));
        using var run = _root.OpenSubKey(RegistryStartupService.RunKey);
        Assert.Equal($"\"{_exe}\" --startup", run!.GetValue(RegistryStartupService.ValueName));
        Assert.Null(_root.OpenSubKey(RegistryStartupService.ApprovalKey));
        Assert.Equal(StartupState.Disabled, await service.SetEnabledAsync(false));
        Assert.Null(run.GetValue(RegistryStartupService.ValueName));
    }

    // contract: C-LOGIN-2
    [Theory]
    [InlineData(3)]
    [InlineData(7)]
    public async Task User_disabled_entry_is_not_reenabled_or_repaired_and_approval_bytes_are_untouched(int marker)
    {
        using var run = _root.CreateSubKey(RegistryStartupService.RunKey);
        run.SetValue(RegistryStartupService.ValueName, "old command");
        using var approval = _root.CreateSubKey(RegistryStartupService.ApprovalKey);
        var bytes = new byte[12];
        bytes[0] = (byte)marker;
        approval.SetValue(RegistryStartupService.ValueName, bytes, RegistryValueKind.Binary);
        var service = new RegistryStartupService(_root, _exe);
        Assert.Equal(StartupState.DisabledByUser, service.GetState());
        service.RepairEnabledPath();
        Assert.Equal(StartupState.DisabledByUser, await service.SetEnabledAsync(true));
        Assert.Equal("old command", run.GetValue(RegistryStartupService.ValueName));
        Assert.Equal(bytes, (byte[])approval.GetValue(RegistryStartupService.ValueName)!);
        Assert.Equal(StartupState.Disabled, await service.SetEnabledAsync(false));
        Assert.Equal(bytes, (byte[])approval.GetValue(RegistryStartupService.ValueName)!);
    }

    [Fact]
    public async Task Enabled_entry_is_repaired_to_new_path_but_policy_prevents_writes()
    {
        using var run = _root.CreateSubKey(RegistryStartupService.RunKey);
        run.SetValue(RegistryStartupService.ValueName, "old command");
        var service = new RegistryStartupService(_root, _exe);
        service.RepairEnabledPath();
        Assert.Equal($"\"{_exe}\" --startup", run.GetValue(RegistryStartupService.ValueName));
        using var policy = _root.CreateSubKey(RegistryStartupService.PolicyKey);
        policy.SetValue("DisableCurrentUserRun", 1);
        Assert.Equal(StartupState.DisabledByPolicy, await service.SetEnabledAsync(false));
        Assert.NotNull(run.GetValue(RegistryStartupService.ValueName));
    }

    [Fact]
    public async Task Invalid_executable_and_unknown_approval_are_unavailable_without_changes()
    {
        var invalid = new RegistryStartupService(_root, Path.Combine(_directory, "dotnet.exe"));
        Assert.Equal(StartupState.Unavailable, await invalid.SetEnabledAsync(true));
        using var run = _root.CreateSubKey(RegistryStartupService.RunKey);
        run.SetValue(RegistryStartupService.ValueName, "old command");
        using var approval = _root.CreateSubKey(RegistryStartupService.ApprovalKey);
        approval.SetValue(RegistryStartupService.ValueName, new byte[1], RegistryValueKind.Binary);
        var service = new RegistryStartupService(_root, _exe);
        Assert.Equal(StartupState.Unavailable, await service.SetEnabledAsync(true));
        Assert.Equal("old command", run.GetValue(RegistryStartupService.ValueName));
    }

    public void Dispose()
    {
        _root.Dispose();
        Registry.CurrentUser.DeleteSubKeyTree(_key, throwOnMissingSubKey: false);
        Directory.Delete(_directory, recursive: true);
    }
}