using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Roads;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Vegetation;

/// <summary>Grass and the roads of a real network (vegetacion 026), none of them with a terraforming order.</summary>
public sealed class FreeCellsRoadTests
{
    private const int Side = 128;
    private const int ChunkSide = 32;
    private const int Row = 49;
    private const int CellMm = 2_000;
    private const int RoadWidthMm = 4_000;

    // The axis runs along the upper edge of the row, so the road takes that row and the one above it.
    private static readonly CellIndex OnTheRoad = Cell(30, Row);
    private static readonly CellIndex FartherAlong = Cell(36, Row);
    private static readonly CellIndex Beside = Cell(30, Row + 3);

    private readonly RoadNetwork _network = new(4, 4, 64_000);

    [Theory]
    [InlineData(new RoadSectionState[0], true)]
    [InlineData(new[] { RoadSectionState.Blocked }, true)]
    [InlineData(new[] { RoadSectionState.Cancelled }, true)]
    [InlineData(new[] { RoadSectionState.UnderConstruction }, false)]
    [InlineData(new[] { RoadSectionState.UnderConstruction, RoadSectionState.Blocked }, false)]
    [InlineData(new[] { RoadSectionState.UnderConstruction, RoadSectionState.Built }, false)]
    [InlineData(new[] { RoadSectionState.UnderConstruction, RoadSectionState.Built, RoadSectionState.Cut }, false)]
    [InlineData(
        new[] { RoadSectionState.UnderConstruction, RoadSectionState.Built, RoadSectionState.BeingReplaced }, false)]
    [InlineData(
        new[] { RoadSectionState.UnderConstruction, RoadSectionState.Built, RoadSectionState.Dismantled }, true)]
    public void IsFree_UnderTheWidthOfASection_FollowsWhetherItsWorksStarted(RoadSectionState[] path, bool expected)
    {
        var id = AddRoad();
        var free = Free();

        foreach (var state in path)
        {
            _network.Transition(id, state);
        }

        Assert.Equal(expected, free.IsFree(OnTheRoad));
        Assert.True(free.IsFree(Beside));
    }

    [Fact]
    public void IsFree_OnBothPartsOfASplitRoad_IsFalse()
    {
        var id = Build(AddRoad());
        var free = Free();
        Assert.False(free.IsFree(OnTheRoad));
        var section = _network.Section(id);
        var middle = At(66_000);
        var node = _network.AddNode(middle, 0);

        _network.Split(id, [
            Draft(section.Road, section.Start, node, At(40_000), middle),
            Draft(section.Road, node, section.End, middle, At(80_000)),
        ]);

        Assert.False(free.IsFree(OnTheRoad));
        Assert.False(free.IsFree(FartherAlong));
    }

    [Fact]
    public void CoveredCells_AreThoseThatAnswerOneByOne()
    {
        var shape = new GridShape(Side, Side, ChunkSide);
        var roads = new RoadSurfaceCells(_network, shape);
        Assert.Empty(roads.CoveredCells);

        Build(AddRoad());

        var oneByOne = Enumerable.Range(0, shape.CellCount).Select(cell => new CellIndex(cell)).Where(roads.CoversGround);
        Assert.Equal(oneByOne, roads.CoveredCells.OrderBy(cell => cell.Value));
        Assert.Contains(OnTheRoad, roads.CoveredCells);
    }

    // User decision of 2026-12-24: grass grows below a footbridge.
    [Fact]
    public void IsFree_BelowAFootbridge_IsTrue()
    {
        var id = Build(AddRoad());

        var free = Free(new OneDeck(id));

        Assert.True(free.IsFree(OnTheRoad));
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static Mm2 At(int x) => new(x, (Row * CellMm) + CellMm);

    private static RoadSectionDraft Draft(RoadId road, RoadNodeId start, RoadNodeId end, Mm2 from, Mm2 to) => new(
        road, start, end, 0, RoadWidthMm, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain,
        new Stroke([new(from), new(to)], [default(Primitive)]));

    private RoadSectionId AddRoad()
    {
        var (from, to) = (At(40_000), At(80_000));

        return _network.AddSection(
            Draft(_network.AddRoad(), _network.AddNode(from, 0), _network.AddNode(to, 0), from, to));
    }

    private RoadSectionId Build(RoadSectionId id)
    {
        _network.Transition(id, RoadSectionState.UnderConstruction);
        _network.Transition(id, RoadSectionState.Built);

        return id;
    }

    private FreeCells Free(IRoadDecks? decks = null)
    {
        var shape = new GridShape(Side, Side, ChunkSide);

        return new FreeCells(new FreeCellSources(TestTerrain.Flat, [FreeCellsTests.Soil])
        {
            Roads = new RoadSurfaceCells(_network, shape, decks),
        });
    }

    private sealed class OneDeck(RoadSectionId deck) : IRoadDecks
    {
        public bool IsFootbridge(RoadSectionId id) => id == deck;
    }
}
