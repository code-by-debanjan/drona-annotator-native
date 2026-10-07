using Drona.Wpf;
using Xunit;

namespace Drona.Wpf.Tests;

public class AppWiringTests
{
    [Fact]
    public void Wpf_assembly_is_referenced_and_loads()
    {
        Assert.NotNull(typeof(App).Assembly);
    }
}
