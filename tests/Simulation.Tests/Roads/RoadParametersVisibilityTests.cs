using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Content;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// Story montaje 019p: the composition root lives in Simulation, so the road parameters must be declared there.
// No using of TheGrass.Content on purpose: the types have to resolve from Simulation alone.
public sealed class RoadParametersVisibilityTests
{
    // Hash of the three tables of the base game, taken on main (bc0bd140) before the types moved.
    private const string HashBeforeTheMove = "141ebac57109f9b82a27bd15ce6ec2f850cae979796e15344d83b038053eed67";

    private static readonly string[] MovedTables = ["road_types", "road_junctions", "road_movement"];

    [Fact]
    public void TableOf_RoadType_IsFoundInTheBaseGame() => AssertHasEntries<RoadType>();

    [Fact]
    public void TableOf_RoadJunctionParameters_IsFoundInTheBaseGame() => AssertHasEntries<RoadJunctionParameters>();

    [Fact]
    public void TableOf_RoadMovementParameters_IsFoundInTheBaseGame() => AssertHasEntries<RoadMovementParameters>();

    // Only the moved tables: a hash of the whole base game would break with any later change of data/.
    [Fact]
    public void Hash_OfTheMovedTables_IsTheOneFromBeforeTheMove()
    {
        var tables = DataFolderTests.LoadBaseGame().Tables;
        var moved = MovedTables.ToDictionary(name => name, name => tables[name]);

        Assert.Equal(HashBeforeTheMove, ContentSet.Create((IReadOnlyDictionary<string, object>)moved).Hash);
    }

    private static void AssertHasEntries<T>()
    {
        var content = DataFolderTests.LoadBaseGame();

        var exception = Record.Exception(() => SessionBase.TableOf<T>(content));

        Assert.Null(exception);
    }
}
