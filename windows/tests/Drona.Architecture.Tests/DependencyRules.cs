using Drona.Core;
using NetArchTest.Rules;
using Xunit;

namespace Drona.Architecture.Tests;

public class DependencyRules
{
    [Fact]
    public void Core_has_no_ui_or_os_dependencies()
    {
        var result = Types.InAssembly(typeof(AssemblyMarker).Assembly)
            .ShouldNot().HaveDependencyOnAny("System.Windows", "Drona.Wpf", "Drona.Windows.Interop", "System.Drawing")
            .GetResult();

        Assert.True(result.IsSuccessful, string.Join(", ", result.FailingTypeNames ?? []));
    }
}
