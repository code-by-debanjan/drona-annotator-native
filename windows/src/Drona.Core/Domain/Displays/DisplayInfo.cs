namespace Drona.Core.Domain.Displays;

// Spec 5.3. Ids are stable across reconnects (D15); Name falls back to "Display N" (C-DISP-4).
public sealed record DisplayInfo(string Id, string Name, PixelRect Bounds, double Scale, bool IsPrimary);
