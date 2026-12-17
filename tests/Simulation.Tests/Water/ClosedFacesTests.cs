using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Water;

// Which faces let no lateral moisture through (hydrology story 021, CA-12, ADR-0013 D7).
public sealed class ClosedFacesTests
{
    private const int Side = 8;
    private const int Reference = 100_000;
    private const int Threshold = 2 * Elevation.UnitsPerMetre;

    private static readonly GridShape Shape = new(Side, Side, Side);
    private static readonly CellIndex Centre = At(3, 3);

    private static CellIndex At(int x, int z) => Shape.IndexOf(new GridCell(x, z));

    private static FaceIndex[] FacesAround(int x, int z) =>
        [Shape.EastFace(At(x, z)), Shape.SouthFace(At(x, z)), Shape.EastFace(At(x - 1, z)), Shape.SouthFace(At(x, z - 1))];

    private static ClosedFaces Derive(IEnumerable<StandingWall> walls, params (CellIndex Cell, int Surface)[] levels)
    {
        static T[] Filled<T>(T value) => [.. Enumerable.Repeat(value, Shape.CellCount)];

        var surface = Filled(Reference);
        foreach (var (cell, level) in levels)
        {
            surface[cell.Value] = level;
        }

        var terrain = new TerrainGrid(new InitialTerrain
        {
            Shape = Shape,
            SubstrateIds = ["soil"],
            Surface = surface,
            ReferenceSurface = (int[])surface.Clone(),
            TopLayerSubstrate = Filled((byte)0),
            BottomSubstrate = Filled((byte)0),
            BottomTop = Filled(Reference - (10 * Elevation.UnitsPerMetre)),
            Occupancy = Filled((byte)0),
        });

        return ClosedFaces.Derive(terrain, walls, Threshold);
    }

    private static FaceIndex[] ClosedOf(ClosedFaces closed) => [.. Enumerable.Range(0, Shape.FaceCount)
        .Select(value => new FaceIndex(value))
        .Where(closed.IsClosed)];

    [Fact]
    public void FlatGround_WithNoWalls_HasNoClosedFace()
    {
        Assert.Empty(ClosedOf(Derive([])));
    }

    [Theory]
    [InlineData(StepDirection.West)]
    [InlineData(StepDirection.North)]
    [InlineData(StepDirection.NorthWest)]
    public void AWall_ClosesTheFourFacesOfItsCell(StepDirection facing)
    {
        var wall = new StandingWall(Centre, new Elevation(Reference), new Elevation(Reference + 100), facing);

        var closed = Derive([wall]);

        Assert.Equal(FacesAround(3, 3).OrderBy(face => face.Value), ClosedOf(closed));
    }

    [Fact]
    public void AWallInACorner_ClosesOnlyTheFacesInsideTheMap()
    {
        var wall = new StandingWall(At(0, 0), new Elevation(Reference), new Elevation(Reference + 100), StepDirection.West);

        var closed = Derive([wall]);

        Assert.Equal([Shape.EastFace(At(0, 0)), Shape.SouthFace(At(0, 0))], ClosedOf(closed));
    }

    [Fact]
    public void AFaceOfRock_ClosesOnlyTowardsItsLowerNeighbours()
    {
        var crown = Reference + 1000;
        var rock = new StandingWall(Centre, new Elevation(Reference), new Elevation(crown), StepDirection.East)
        {
            IsRock = true,
        };

        var closed = Derive([rock], (Centre, crown), (At(2, 3), crown), (At(3, 2), crown));

        Assert.Equal(
            new[] { Shape.EastFace(Centre), Shape.SouthFace(Centre) }.OrderBy(face => face.Value), ClosedOf(closed));
    }

    [Theory]
    [InlineData(Threshold)]
    [InlineData(-Threshold)]
    public void AStepAsHighAsTheThreshold_ClosesItsFaces(int rise)
    {
        var closed = Derive([], (Centre, Reference + rise));

        Assert.Equal(FacesAround(3, 3).OrderBy(face => face.Value), ClosedOf(closed));
    }

    [Fact]
    public void AStepUnderTheThreshold_ClosesNothing()
    {
        Assert.Empty(ClosedOf(Derive([], (Centre, Reference + Threshold - 1))));
    }
}
