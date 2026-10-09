using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;

namespace Drona.Windows.Interop.Capture;

public interface IDisplayCapture
{
    CapturedImage Capture(DisplayInfo display, CancellationToken cancellationToken);
}

public enum CaptureFailure { AccessLost, PermissionDenied, OutputBusy, WrongAdapter, ProtectedContent, Timeout, Unsupported }

public sealed class ScreenCaptureException(CaptureFailure failure, string message, Exception? inner = null) : Exception(message, inner)
{
    public CaptureFailure Failure { get; } = failure;
}