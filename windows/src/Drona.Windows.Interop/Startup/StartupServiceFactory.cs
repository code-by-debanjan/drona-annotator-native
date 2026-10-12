using System.Runtime.InteropServices;
using Drona.Core.Abstractions;
using Microsoft.Win32;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;

namespace Drona.Windows.Interop.Startup;

public static class StartupServiceFactory
{
    public static bool IsPackaged
    {
        get
        {
            uint length = 0;
            return GetCurrentPackageFullName(ref length, nint.Zero) == 122;
        }
    }

    public static IStartupService Create()
    {
        if (IsPackaged) { return new PackagedStartupService(); }
        var service = new RegistryStartupService(Registry.CurrentUser, Environment.ProcessPath ?? string.Empty, Registry.LocalMachine);
        service.RepairEnabledPath();
        return service;
    }

    // contract: C-LOGIN-3
    public static bool IsStartupLaunch(IEnumerable<string> arguments)
    {
        if (arguments.Any(argument => string.Equals(argument, "--startup", StringComparison.OrdinalIgnoreCase))) { return true; }
        if (!IsPackaged) { return false; }
        try { return AppInstance.GetActivatedEventArgs()?.Kind == ActivationKind.StartupTask; }
        catch (Exception) { return false; }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref uint packageFullNameLength, nint packageFullName);
}