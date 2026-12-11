using System;
using System.Linq;
using TheGrass.Presentation.Text;
using Xunit;

namespace TheGrass.Presentation.Tests;

public class AssemblyLoadsTests
{
    [Fact]
    public void PresentationType_IsBuiltAndUsedWithoutLoadingGodot()
    {
        var season = new SeasonId("spring");

        Assert.Equal("spring", season.Value);
        Assert.DoesNotContain(
            AppDomain.CurrentDomain.GetAssemblies(),
            assembly => assembly.GetName().Name!.StartsWith("GodotSharp", StringComparison.Ordinal));
    }
}
