using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CoreStyle = Drona.Core.Domain.Style.Style;

namespace Drona.Wpf.Overlay;

// Spec 3.2/Roadmap Scenario 6: click to place, type, commit on Enter or focus loss; empty commits
// nothing; Esc cancels. Commit()/Cancel() are public so tests can drive this without real focus or
// keyboard routing (same pattern as AnnotationCanvas's BeginDrag/UpdateDrag/CommitDrag).
public sealed class TextEntryBox : TextBox
{
    private bool _resolved;

    public TextEntryBox(CoreStyle style)
    {
        FontSize = style.FontSize;
        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(style.Color.Hex));
        Background = Brushes.Transparent;
        BorderThickness = new Thickness(0);
        Padding = new Thickness(0);
        AcceptsReturn = false;
        MinWidth = 10;

        Loaded += (_, _) => Focus();
        PreviewKeyDown += OnPreviewKeyDown;
        LostFocus += (_, _) => Commit();
    }

    public event Action<string>? Committed;

    public event Action? Cancelled;

    public void Commit()
    {
        if (_resolved)
        {
            return;
        }

        _resolved = true;
        if (string.IsNullOrEmpty(Text))
        {
            Cancelled?.Invoke();
        }
        else
        {
            Committed?.Invoke(Text);
        }
    }

    public void Cancel()
    {
        if (_resolved)
        {
            return;
        }

        _resolved = true;
        Cancelled?.Invoke();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter:
                Commit();
                e.Handled = true;
                break;
            case Key.Escape:
                Cancel();
                e.Handled = true;
                break;
        }
    }
}
