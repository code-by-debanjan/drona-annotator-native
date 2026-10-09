using Drona.Core.Application.Export;
using Drona.Core.Domain.Shapes;

namespace Drona.Core.Abstractions;

public interface IExportCompositor
{
    Task<byte[]> ComposeAsync(CapturedImage capture, IReadOnlyList<Shape> shapes, CancellationToken cancellationToken = default);
}