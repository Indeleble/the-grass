using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.MapGeneration;
using TheGrass.Simulation.Vegetation;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>The grass of the valley of valle-1 before its first step (vegetacion 021b).</summary>
[Trait("Category", "Slow")]
public sealed class VegetationStartCreationTests(CreatedGames games, ITestOutputHelper output)
    : IClassFixture<CreatedGames>
{
    private const int ReadDelaySteps = 8;

    // 12 m from centre to centre, in cells.
    private const int FarCells = 6;

    [Fact]
    public void ACreatedGame_IsGreenByTheWaterAndBareFromTwelveMetresOnAtStep0()
    {
        var session = games.WithRiver;
        var (grass, water) = (session.Vegetation.Grass, session.Water.CellStates);

        var green = CellsOf(session).Where(cell => grass.CoverAt(cell) > 0).ToArray();

        output.WriteLine($"green cells: {green.Length}");
        Assert.Equal(0, session.World.StepCount);
        Assert.NotEmpty(green);
        Assert.All(green, cell => Assert.True(HasWaterWithin(water, session.Terrain.Shape, cell)));
        Assert.Equal(0, CellsOf(session).Count(cell => grass.DryAt(cell) != 0));
    }

    [Fact]
    public void ACreatedGameWithoutItsRiver_FeelsDryGroundAndHasNoGrassAtStep0()
    {
        var session = games.WithoutRiver;

        var dryPct = SessionBase.TableOf<VegetationParameters>(SessionFixture.Content).Get(0)
            .ProvisionalMoisture.DryGroundPct;
        var states = CellsOf(session).Select(cell => StateOf(session.Vegetation.Grass, cell));
        Assert.Equal([(0, 0, dryPct)], states.Distinct());
    }

    // The settled water is worked out by the CPU: a card that has not handed over a sheet yet does not matter.
    [Fact]
    public void ACreatedGame_WithASolverThatHasHandedNothingOver_StartsWithTheSameGrass()
    {
        var request = new NewGameRequest(
            SessionFixture.Content, SettledValley.Seed, MapTestData.Base.River.MapSizeM, ReadDelaySteps)
        {
            WaterSolver = (_, _, _) => new SilentSolver(),
        };

        var session = SessionCreation.Create(request).Session!;

        var (own, twin) = (session.Vegetation.Grass, games.WithRiver.Vegetation.Grass);
        Assert.Contains(CellsOf(session), cell => own.CoverAt(cell) > 0);
        Assert.Equal(0, CellsOf(session).Count(cell => StateOf(own, cell) != StateOf(twin, cell)));
    }

    private static (int Cover, int Dry, double Felt) StateOf(HerbaceousLayer grass, CellIndex cell) =>
        (grass.CoverAt(cell), grass.DryAt(cell), grass.EffectiveMoisturePctAt(cell));

    private static IEnumerable<CellIndex> CellsOf(GameSession session) =>
        Enumerable.Range(0, session.Terrain.Shape.CellCount).Select(cell => new CellIndex(cell));

    // Nearer than 12 m, not at them.
    private static bool HasWaterWithin(CellWaterStates water, GridShape shape, CellIndex cell)
    {
        var (x, z) = (cell.Value % shape.WidthCells, cell.Value / shape.WidthCells);
        var around = Enumerable.Range(-FarCells, (2 * FarCells) + 1).ToArray();

        return around.Any(dz => around.Any(dx =>
            (dx * dx) + (dz * dz) < FarCells * FarCells
            && x + dx >= 0 && x + dx < shape.WidthCells
            && z + dz >= 0 && z + dz < shape.HeightCells
            && water.At(new CellIndex(((z + dz) * shape.WidthCells) + x + dx)) >= CellWaterState.Wet));
    }

    /// <summary>A solver that only keeps the water it was given: a game at step 0 asks for nothing worked out.</summary>
    private sealed class SilentSolver : IWaterSolver
    {
        private WaterState? _given;

        public void Load(WaterState state) => _given = state;

        public void BeginStep(long worldStep, WaterStepInput input, int substeps) => throw new NotSupportedException();

        public int Advance(int maxSubsteps) => throw new NotSupportedException();

        public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) => throw new NotSupportedException();

        public WaterChunkSummary WaitSummary(long worldStep) => throw new NotSupportedException();

        public void RequestSheet(long worldStep) => throw new NotSupportedException();

        public bool TryTakeSheet(out WaterSheet sheet) => throw new NotSupportedException();

        public WaterSheet WaitSheet(long worldStep) => throw new NotSupportedException();

        public WaterState ExportState() => _given!;

        public void Dispose()
        {
        }
    }
}
