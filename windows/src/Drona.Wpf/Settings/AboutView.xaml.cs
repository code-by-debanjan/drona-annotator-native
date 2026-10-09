using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Drona.Wpf.Toolbar;
using Drona.Core.Diagnostics;

namespace Drona.Wpf.Settings;

public partial class AboutView : UserControl
{
    private AboutViewModel? _model;

    public AboutView()
    {
        InitializeComponent();
        ExportIcon.Content = ToolbarIcons.Save();
        SaveIcon.Content = ToolbarIcons.Save();
        DataContextChanged += (_, _) =>
        {
            if (_model is not null) { _model.SaveRequested -= SaveReport; }
            _model = DataContext as AboutViewModel;
            if (_model is not null && IsLoaded) { _model.SaveRequested += SaveReport; }
        };
        Loaded += (_, _) => { if (_model is not null) { _model.SaveRequested += SaveReport; } };
        Unloaded += (_, _) => { if (_model is not null) { _model.SaveRequested -= SaveReport; } };
    }

    private void SaveReport(string report)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Save Drona Diagnostics", Filter = "Text report (*.txt)|*.txt", DefaultExt = ".txt",
            FileName = $"Drona-diagnostics-{DateTime.Now:yyyyMMdd-HHmmss}.txt",
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) { return; }
        try
        {
            DiagnosticsExporter.SaveLocal(dialog.FileName, report);
            if (_model is not null) { _model.Status = "Diagnostics report saved."; _model.IsPreviewVisible = false; }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            if (_model is not null) { _model.Status = "The report could not be saved. Choose a local, writable location."; }
        }
    }
}