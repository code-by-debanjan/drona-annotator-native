namespace Drona.Core.Domain.Style;

// Spec 3.2 / 3.10: 8 fixed swatches, never user-editable. Values mirror shared/design/tokens.json "swatches".
public sealed record SwatchColor(string Name, string Hex, string CheckInk, string? DefaultKey, bool IsCustom = false);
