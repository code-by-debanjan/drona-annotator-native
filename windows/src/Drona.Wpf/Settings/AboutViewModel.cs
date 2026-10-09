using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Drona.Core.Diagnostics;

namespace Drona.Wpf.Settings;

public sealed partial class AboutViewModel : ObservableObject
{
    private readonly Func<string> _createReport;

    public AboutViewModel(Func<string>? createReport = null)
    {
        _createReport = createReport ?? (() => DiagnosticsExporter.Build(AppIdentity.InformationalVersion, Environment.OSVersion, [], [],
            new Dictionary<DiagnosticCheck, bool> { [DiagnosticCheck.NoticesAvailable] = !string.IsNullOrWhiteSpace(Notices) }));
        using var stream = Application.GetResourceStream(new Uri("/Drona.Wpf;component/Assets/Licenses/ThirdPartyNotices.txt", UriKind.Relative))?.Stream;
        using var reader = stream is null ? null : new StreamReader(stream);
        Notices = reader?.ReadToEnd() ?? "Open-source notices could not be loaded.";
    }

    public string Name => AppIdentity.Name;
    public string Copyright => AppIdentity.Copyright;
    public string Version => "Version " + AppIdentity.Version;
    public string Build => "Build " + AppIdentity.Build;
    public string Notices { get; }
    [ObservableProperty] public partial string DiagnosticsPreview { get; set; } = string.Empty;
    [ObservableProperty] public partial bool IsPreviewVisible { get; set; }
    [ObservableProperty] public partial string Status { get; set; } = string.Empty;
    public event Action<string>? SaveRequested;

    [RelayCommand]
    private void PreviewDiagnostics()
    {
        try
        {
            DiagnosticsPreview = _createReport();
            IsPreviewVisible = true;
            Status = string.Empty;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            Status = "Diagnostics could not be prepared.";
        }
    }

    [RelayCommand] private void ClosePreview() => IsPreviewVisible = false;
    [RelayCommand] private void SaveDiagnostics() => SaveRequested?.Invoke(DiagnosticsPreview);
}