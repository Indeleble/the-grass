using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.MapGeneration;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

/// <summary>The face of rock that stays in view is an entity that only the loss of its support rejects
/// (terraforming, rules 7 and 9; CA-86a and CA-86b).</summary>
public sealed class RockFaceTests
{
    private const int Side = 64;
    private const int Metre = Elevation.UnitsPerMetre;
    private const int Ground = 100 * Metre;
    private const byte RockId = 0;
    private const byte SiltId = 1;

    private static readonly GridShape Shape = new(Side, Side, chunkSideCells: 16);
    private static readonly CellIndex Plateau = Cell(30, 30);
    private static readonly CellIndex Beside = Cell(31, 30);

    private static readonly IReadOnlyList<Substrate> Substrates = [Make(SubstrateType.Rock, 90), Make(SubstrateType.Soil, 25)];

    [Fact]
    public void Standing_ARockCellOverAnotherStratumWithALowerNeighbour_IsAFaceFromTheStratumToTheTop()
    {
        var terrain = World();

        var face = Assert.Single(RockFaces.Standing(terrain, Substrates, [Plateau]));

        Assert.Equal((Plateau, new Elevation(Ground), new Elevation(Ground + Metre)), (face.Cell, face.Base, face.Crown));
        Assert.True(face.IsRock);
    }

    [Fact]
    public void Standing_LooksAtTheCellsAskedForAndTheOnesBesideThem()
    {
        var terrain = World();

        Assert.Single(RockFaces.Standing(terrain, Substrates, [Beside]));
        Assert.Empty(RockFaces.Standing(terrain, Substrates, [Cell(10, 10)]));
    }

    // The rock has no bottom (manifest): where it goes on below there is nothing to undermine.
    [Fact]
    public void Standing_RockAllTheWayDown_IsNoFace()
    {
        var terrain = World(bottom: RockId);

        Assert.Empty(RockFaces.Standing(terrain, Substrates, [Plateau]));
    }

    [Fact]
    public void Standing_WithoutALowerNeighbourOrUnderEarth_IsNoFace()
    {
        var flat = World(plateauRise: 0);
        var buried = World(top: SiltId);

        Assert.Empty(RockFaces.Standing(flat, Substrates, [Plateau]));
        Assert.Empty(RockFaces.Standing(buried, Substrates, [Plateau]));
    }

    // CA-86a: cutting the rock lowers the face, and it is worked out again from the ground.
    [Fact]
    public void Standing_AfterCuttingItsRock_IsLowerAndGoneAtTheLevelOfItsNeighbours()
    {
        var terrain = World();
        var editor = new TerrainEditor(terrain);

        editor.Apply(TerrainEdit.Excavation(new[] { new CellThickness(Plateau, Metre / 2) }));
        var lowered = Assert.Single(RockFaces.Standing(terrain, Substrates, [Plateau]));
        editor.Apply(TerrainEdit.Excavation(new[] { new CellThickness(Plateau, Metre / 2) }));

        Assert.Equal(new Elevation(Ground + (Metre / 2)), lowered.Crown);
        Assert.Empty(RockFaces.Standing(terrain, Substrates, [Plateau]));
    }

    // CA-86a
    [Fact]
    public void Evaluate_AnOrderThatOnlyCutsTheRockOfTheFace_IsBuildableAndLowersIt()
    {
        var validation = Validated(World());

        var evaluation = validation.Evaluate([new TargetCell(Plateau, new Elevation(Ground))]);

        Assert.True(evaluation.IsBuildable);
        Assert.Contains(evaluation.Segments, segment => segment.Task == SegmentTask.Cut);
    }

    // CA-86b
    [Fact]
    public void Evaluate_AnOrderThatFillsBesideTheFace_IsBuildable()
    {
        var validation = Validated(World());

        var evaluation = validation.Evaluate([new TargetCell(Beside, new Elevation(Ground + (Metre / 2)))]);

        Assert.True(evaluation.IsBuildable);
    }

    // CA-86b
    [Fact]
    public void Evaluate_AnOrderThatCutsTheStratumUnderTheBaseOfTheFace_HasNoSupport()
    {
        var validation = Validated(World());

        var evaluation = validation.Evaluate([new TargetCell(Beside, new Elevation(Ground - (Metre / 2)))]);

        Assert.Equal(WorkOrderRejections.WallWithoutSupport, evaluation.Reason);
    }

    // Once the order is done no face is left to hold up.
    [Fact]
    public void Evaluate_AnOrderThatTakesTheWholeFaceAwayAndCutsBesideItUnderItsBase_IsBuildable()
    {
        var validation = Validated(World());
        var under = new Elevation(Ground - (Metre / 2));

        var evaluation = validation.Evaluate([new TargetCell(Plateau, under), new TargetCell(Beside, under)]);

        Assert.True(evaluation.IsBuildable, $"Rejected with {evaluation.Reason}.");
    }

    // The generation hands the rock of an outcrop over as a stratum of the pile (TerrainHandOff).
    [Fact]
    public void Evaluate_ACutUnderTheBaseOfRockHandedOverInThePile_HasNoSupport()
    {
        var validation = Validated(WithRockInThePile(under: SiltId));

        var evaluation = validation.Evaluate([new TargetCell(Beside, new Elevation(Ground - (Metre / 2)))]);

        Assert.Equal(WorkOrderRejections.WallWithoutSupport, evaluation.Reason);
    }

    // What the generation lays under an outcrop today: rock all the way down, so there is nothing to undermine.
    [Fact]
    public void Standing_RockInThePileOverRockAllTheWayDown_IsNoFace()
    {
        var terrain = WithRockInThePile(under: RockId);

        Assert.Empty(RockFaces.Standing(terrain, Substrates, [Plateau]));
    }

    private static TerrainGrid WithRockInThePile(byte under)
    {
        var count = Side * Side;
        var reference = Enumerable.Repeat(Ground, count).ToArray();
        var surface = reference.ToArray();
        surface[Plateau.Value] = Ground + Metre;
        var strata = Enumerable.Repeat(SiltId, count).ToArray();
        strata[Plateau.Value] = under;
        var bottomTop = Enumerable.Repeat(Ground - Metre, count).ToArray();
        bottomTop[Plateau.Value] = under == RockId ? Ground : Ground - Metre;

        return new TerrainGrid(new InitialTerrain
        {
            Shape = Shape,
            SubstrateIds = ["rock", "silt"],
            Surface = surface,
            ReferenceSurface = reference,
            TopLayerSubstrate = strata,
            BottomSubstrate = strata,
            BottomTop = bottomTop,
            Occupancy = new byte[count],
            FillStrata = [new FillStratumRow(Plateau, RockId, Metre, HasSoil: false)],
        });
    }

    private static WorkOrderValidation Validated(TerrainGrid terrain)
    {
        var orders = new WorkOrders();
        var surplus = SurplusDoubles.Surplus(
            terrain,
            orders,
            SurplusDoubles.Empty(new ResourceState(SurplusDoubles.Catalogue)),
            ["rock", "silt"],
            Substrates,
            Side);

        return new WorkOrderValidation(terrain, Substrates, TerraformingSamples.Parameters, orders, surplus);
    }

    // Silt everywhere at the ground, except a cell of rock a metre high over silt.
    private static TerrainGrid World(byte top = RockId, byte bottom = SiltId, int plateauRise = Metre)
    {
        var count = Side * Side;
        var surface = Enumerable.Repeat(Ground, count).ToArray();
        var topLayer = Enumerable.Repeat(SiltId, count).ToArray();
        var bottomSubstrate = Enumerable.Repeat(SiltId, count).ToArray();
        var bottomTop = Enumerable.Repeat(Ground - Metre, count).ToArray();
        surface[Plateau.Value] = Ground + plateauRise;
        topLayer[Plateau.Value] = top;
        bottomSubstrate[Plateau.Value] = bottom;
        bottomTop[Plateau.Value] = Ground;

        return new TerrainGrid(new InitialTerrain
        {
            Shape = Shape,
            SubstrateIds = ["rock", "silt"],
            Surface = surface,
            ReferenceSurface = surface,
            TopLayerSubstrate = topLayer,
            BottomSubstrate = bottomSubstrate,
            BottomTop = bottomTop,
            Occupancy = new byte[count],
        });
    }

    private static CellIndex Cell(int x, int z) => new((z * Side) + x);

    private static Substrate Make(SubstrateType type, int angle) => new()
    {
        Type = type,
        InfiltrationMmPerDay = new Ratio(1, 1),
        RetentionMmPerM = new Ratio(1, 1),
        PercolationMmPerDay = new Ratio(1, 1),
        LateralMmPerDay = new Ratio(1, 1),
        FieldCapacityPct = new Ratio(1, 1),
        MaxBatterAngleDeg = angle,
    };
}
