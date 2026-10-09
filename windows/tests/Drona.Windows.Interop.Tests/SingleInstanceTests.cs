using Drona.Windows.Interop.Tray;
using Xunit;

namespace Drona.Windows.Interop.Tests;

public class SingleInstanceTests
{
    [Fact]
    public void Releasing_primary_ownership_allows_takeover_even_with_a_duplicate_handle_alive()
    {
        var name = "DronaInstanceTest-" + Guid.NewGuid();
        var primary = new SingleInstance(name);
        using var duplicate = new SingleInstance(name);
        Assert.False(duplicate.IsPrimary);
        primary.Dispose();
        using var next = new SingleInstance(name);
        Assert.True(next.IsPrimary);
    }

    // contract: C-TRY-3
    [Fact]
    public void A_duplicate_instance_signals_primary_and_does_not_become_primary()
    {
        var name = "DronaInstanceTest-" + Guid.NewGuid();
        using var activated = new ManualResetEventSlim();
        using var primary = new SingleInstance(name);
        Assert.True(primary.IsPrimary);
        primary.StartListening(activated.Set);
        using var duplicate = new SingleInstance(name);
        Assert.False(duplicate.IsPrimary);
        duplicate.NotifyPrimary();
        Assert.True(activated.Wait(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void Early_activation_is_retained_until_primary_finishes_startup()
    {
        var name = "DronaInstanceTest-" + Guid.NewGuid();
        using var activated = new ManualResetEventSlim();
        using var primary = new SingleInstance(name);
        using (var duplicate = new SingleInstance(name)) { duplicate.NotifyPrimary(); }
        primary.StartListening(activated.Set);
        Assert.True(activated.Wait(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void Quitting_releases_named_handles_so_a_later_launch_can_be_primary()
    {
        var name = "DronaInstanceTest-" + Guid.NewGuid();
        var first = new SingleInstance(name);
        first.StartListening(() => { });
        first.Dispose();
        first.Dispose();
        using var next = new SingleInstance(name);
        Assert.True(next.IsPrimary);
    }
}