namespace Drona.Core.Application.Export;

public sealed record CapturedImage(byte[] Bgra, int Width, int Height, int Stride, double Scale)
{
    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Bgra);
        if (Width <= 0 || Height <= 0 || !double.IsFinite(Scale) || Scale <= 0 || Stride < checked(Width * 4)
            || Bgra.LongLength < checked((long)Stride * Height))
        {
            throw new ArgumentException("Invalid captured image dimensions, stride, pixels or scale.");
        }
    }
}