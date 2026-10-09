using System.Reflection;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Drona.Wpf.Settings;

public static class AppIdentity
{
    public const string Name = "Drona Annotator";
    public const string Copyright = "Copyright \u00A9 2026 Debanjan Bhattacharya. All rights reserved.";
    public static string InformationalVersion => typeof(AppIdentity).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? typeof(AppIdentity).Assembly.GetName().Version?.ToString() ?? "1.0.0";
    public static string Version => InformationalVersion.Split('+')[0];
    public static string Build => InformationalVersion.Contains('+') ? InformationalVersion[(InformationalVersion.IndexOf('+') + 1)..] : "Local";

    public static BitmapFrame LoadIcon()
    {
        using var stream = Application.GetResourceStream(new Uri("/Drona.Wpf;component/Assets/Icons/Drona.png", UriKind.Relative))!.Stream;
        return BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
    }
}