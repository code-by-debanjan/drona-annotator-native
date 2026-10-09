using Drona.Core.Application;

namespace Drona.Core.Abstractions;

public enum TrayAction { QuickAnnotate, ShowToolbar, Settings, About, Quit }
public sealed record TrayMenuItem(TrayAction Action, string Label, bool Enabled = true, bool Checked = false);

public interface ITrayHost : IDisposable
{
    void SetMenu(IReadOnlyList<TrayMenuItem> items);
    void SetIconState(AppMode mode);
    event EventHandler? Clicked;
    event EventHandler<TrayAction>? CommandInvoked;
}