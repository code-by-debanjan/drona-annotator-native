using Drona.Core.Application.Export;
using Drona.Core.Domain.Displays;

namespace Drona.Core.Abstractions;

public interface IScreenCaptureService
{
    Task<CapturedImage> CaptureAsync(DisplayInfo display, CancellationToken cancellationToken = default);
}