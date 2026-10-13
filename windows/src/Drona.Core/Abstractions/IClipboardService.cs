using Drona.Core.Application.Export;

namespace Drona.Core.Abstractions;

// Write-only: the app never reads the clipboard (Spec 3.12, C-PRIV-1).
public interface IClipboardService
{
    // Throws if the image cannot be placed on the clipboard after the service's own short retries.
    void SetImage(CapturedImage image, byte[] png);
}
