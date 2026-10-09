using System.IO;
using System.Security;
using System.Windows;
using Microsoft.Win32;

namespace Drona.Wpf.Themes;

public sealed class WindowsSystemThemeSource : ISystemThemeSource
{
    public WindowsSystemThemeSource() => SystemEvents.UserPreferenceChanged += OnPreferenceChanged;

    public bool IsLight
    {
        get
        {
            try
            {
                return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                    "AppsUseLightTheme", 1) is not int value || value != 0;
            }
            catch (Exception exception) when (exception is SecurityException or UnauthorizedAccessException or IOException)
            {
                return true;
            }
        }
    }

    public bool IsHighContrast => SystemParameters.HighContrast;
    public event EventHandler? Changed;
    private void OnPreferenceChanged(object sender, UserPreferenceChangedEventArgs e) => Changed?.Invoke(this, EventArgs.Empty);
    public void Dispose() => SystemEvents.UserPreferenceChanged -= OnPreferenceChanged;
}