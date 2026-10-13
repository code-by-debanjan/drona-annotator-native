using Drona.Core.Domain.Displays;

namespace Drona.Core.Abstractions;

// Pixels are straight BGRA rows in a buffer the source reuses, so a handler must copy the Changed region before it returns.
public sealed record LiveFrame(int Width, int Height, int Stride, byte[] Pixels, PixelRect Changed);

// Spec 3.8a. The caller excludes Drona's own windows from capture before StartAsync and keeps them excluded until Stop.
public interface ILiveBackgroundSource
{
    // Completes once the first full picture has been delivered; throws if the display cannot be mirrored.
    Task StartAsync(DisplayInfo display, CancellationToken cancellationToken);

    event EventHandler<LiveFrame>? FrameReady;

    // Raised once, on a worker thread, when a running feed can no longer continue.
    event Action<Exception>? Failed;

    // Returns at once; the source frees its GPU and memory resources on its own thread.
    void Stop();
}
