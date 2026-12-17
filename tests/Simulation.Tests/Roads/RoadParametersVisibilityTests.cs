using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story montaje 019p: the composition root lives in Simulation, so the road parameters must be declared there.
// No using of TheGrass.Content on purpose: the types have to resolve from Simulation alone.
public sealed class RoadParametersVisibilityTests
{
    [Fact]
    public void TableOf_RoadType_IsFoundInTheBaseGame() => AssertHasEntries<RoadType>();

    [Fact]
    public void TableOf_RoadJunctionParameters_IsFoundInTheBaseGame() => AssertHasEntries<RoadJunctionParameters>();

    [Fact]
    public void TableOf_RoadMovementParameters_IsFoundInTheBaseGame() => AssertHasEntries<RoadMovementParameters>();

    private static void AssertHasEntries<T>()
    {
        var content = DataFolderTests.LoadBaseGame();

        var exception = Record.Exception(() => SessionBase.TableOf<T>(content));

        Assert.Null(exception);
    }
}
