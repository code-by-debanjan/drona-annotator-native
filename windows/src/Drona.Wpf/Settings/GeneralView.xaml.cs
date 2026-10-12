using System.Windows;
using System.Windows.Controls;
using Drona.Core.Application.Settings;

namespace Drona.Wpf.Settings;

public partial class GeneralView : UserControl
{
    public GeneralView()
    {
        InitializeComponent();
        Loaded += (_, _) => (DataContext as GeneralSettingsViewModel)?.Refresh();
    }

    private async void OnLaunchAtLoginClicked(object sender, RoutedEventArgs e)
    {
        if (DataContext is GeneralSettingsViewModel model && sender is CheckBox checkBox)
        {
            await model.SetEnabledAsync(checkBox.IsChecked == true);
        }
    }

    private void OnOpenSystemSettingsClicked(object sender, RoutedEventArgs e) =>
        (DataContext as GeneralSettingsViewModel)?.OpenSystemSettings();
}