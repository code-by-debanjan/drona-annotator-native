namespace Drona.Core.Application.ToolOptions;

// Tool options popup spec §12: persistence boundary for ToolStyleStore. Implemented directly in
// Core (System.Text.Json + File I/O only, no WPF/Win32) rather than split behind Drona.Windows.
// Interop, since nothing here is platform-specific.
public interface IToolStyleRepository
{
    IReadOnlyDictionary<Tool, ToolStyleValues> Load();

    void Save(IReadOnlyDictionary<Tool, ToolStyleValues> styles);
}
