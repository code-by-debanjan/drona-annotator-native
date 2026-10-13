namespace Drona.Core.Application;

public enum BackgroundStrategy { Transparent, Frozen, Live, Board }

// Spec 3.8a: what sits behind the marks of one display. Identical in both apps (background-policy.json).
public static class BackgroundPolicy
{
    public static BackgroundStrategy Resolve(bool frozen, bool live, bool boardOpen, bool liveAvailable)
    {
        if (boardOpen) { return BackgroundStrategy.Board; }
        if (live && liveAvailable) { return BackgroundStrategy.Live; }
        return frozen ? BackgroundStrategy.Frozen : BackgroundStrategy.Transparent;
    }
}
