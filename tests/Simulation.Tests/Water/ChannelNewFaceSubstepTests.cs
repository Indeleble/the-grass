using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Tests.Guardado;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;
using Xunit;
using TestWorld = TheGrass.Simulation.Tests.Water.WaterProcessesTests.TestWorld;

namespace TheGrass.Simulation.Tests.Water;

/// <summary>
/// A new face of ditch counts in the substeps from the step that puts it, with the depth it can reach, until the
/// summary of R steps back brings it (obras hidráulicas 051; ADR-0020, note of 2026-12-30).
/// </summary>
public sealed class ChannelNewFaceSubstepTests
{
    private const int Delay = 3;
    private const int Side = 8;

    // A face of 1 m and a ditch 0.9 m deep.
    private const int FaceCm = 100;
    private const int BedUnits = 9_000;

    private static readonly GridShape Shape = new(Side, Side, 4);
    private static readonly WaterSolverParameters Parameters =
        WaterTestValley.Parameters with { ActivationPeriodSubsteps = 4 };

    // What the planner gives a ditch full to the brim.
    private static readonly int Full = WaterSubstepPlanner.Plan(Summary(channelDepth: BedUnits), Parameters, FaceCm);

    [Fact]
    public void ANewFace_CountsItsDepth_UntilTheSummaryBringsIt()
    {
        using var game = new Game();

        game.Run();
        game.Run(Edit(BedUnits));
        game.Run(times: Delay);

        var min = Parameters.MinSubsteps;
        Assert.Equal([min, Full, Full, Full, min], game.Solver.Substeps);
    }

    // The row of a mouth is negative: there is nothing to fill there.
    [Fact]
    public void ANewFaceWithItsBedAboveTheGround_AddsNothing()
    {
        using var game = new Game();

        game.Run(Edit(-BedUnits));

        Assert.Equal([Parameters.MinSubsteps], game.Solver.Substeps);
    }

    // An open end over a ravine has a bed far above it: with no water there, only the ditch counts.
    [Fact]
    public void ANewFaceOverADryRavine_CountsOnlyTheDepthOfTheDitch()
    {
        using var game = new Game();
        var ravine = new ChannelEdit(
            new FaceIndex(2 * ((5 * Side) + 3)), new ChannelFace(50, -100_000, FaceCm, 1_000, false));

        game.Run(ChannelTestSolver.Edits([.. Edit(BedUnits).ChannelEdits, ravine]));

        Assert.Equal([Full], game.Solver.Substeps);
    }

    [Fact]
    public void AFaceAlreadyThere_EditedAgain_DoesNotCountAsNew()
    {
        using var game = new Game();
        game.Run(Edit(BedUnits));
        game.Run(times: Delay);

        game.Run(Edit(BedUnits, openingPermille: 500));

        Assert.Equal(Parameters.MinSubsteps, game.Solver.Substeps[^1]);
    }

    [Fact]
    public void AStepTheSolverRejects_LeavesTheFaceAsNew()
    {
        using var game = new Game();
        game.Solver.RejectNextStep = true;
        Assert.Throws<NotSupportedException>(() => game.Run(Edit(BedUnits)));

        game.Run(Edit(BedUnits));

        Assert.Equal([Full], game.Solver.Substeps);
    }

    // The first input after a load brings the whole table: only the faces that were new still count.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(Delay)]
    [InlineData(Delay + 2)]
    public void SavedWhileTheFaceIsNew_LoadedAndContinued_PlansAsWithoutSaving(int cut)
    {
        using var uncut = new Game();
        uncut.Run(Edit(BedUnits));
        uncut.Run(times: cut - 1);

        using var loaded = new Game(uncut.Water.Export());
        uncut.Run(times: Delay);
        loaded.Run(Edit(BedUnits));
        loaded.Run(times: Delay - 1);

        Assert.Equal(uncut.Solver.Substeps.Skip(cut), loaded.Solver.Substeps);
        ChannelTestSolver.AssertSameState(uncut.Water.Export().State, loaded.Water.Export().State);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void SectionSavedWhileTheFaceIsNew_HashesAsWithoutSaving(int cut)
    {
        var ditch = new FaceChannelRow(new FaceIndex(2 * ((3 * Side) + 3)), 50, BedUnits, 1_000, 1_000, false);
        using var uncut = new TestWorld();
        uncut.Run(1);
        uncut.PlaceChannels(ditch);
        uncut.Run(cut - 1);
        using var loaded = new TestWorld();

        SavableStateRoundTrip.Load(
            loaded.Terrain,
            SavableStateRoundTrip.Exported(uncut.Terrain),
            loaded.Terrain.StateVersion,
            new OneSubstrate());
        loaded.Load(SavableStateRoundTrip.Exported(uncut.Water.State), uncut.CompletedSteps);

        Assert.Equal(uncut.Hash(), loaded.Hash());
        for (var step = 0; step < 2 * WaterProcessesTests.Delay; step++)
        {
            uncut.Run(1);
            loaded.Run(1);
            Assert.Equal(uncut.Hash(), loaded.Hash());
        }
    }

    private static WaterStepInput Edit(int bedUnits, ushort openingPermille = 1_000) => ChannelTestSolver.Edits(
        [new ChannelEdit(new FaceIndex(2 * ((3 * Side) + 3)), new ChannelFace(
            50, bedUnits, FaceCm, openingPermille, false))]);

    private static WaterChunkSummary Summary(int channelDepth) => new(
        0, Enumerable.Repeat(new ChunkWater(0, 0, 0, new Elevation(0), channelDepth), Shape.ChunkCount).ToArray());

    // The CPU twin on a dry flat map, so that no summary ever brings any depth.
    private sealed class Game : IDisposable
    {
        public Game(WaterSnapshot? saved = null)
        {
            var bed = WaterTestValley.Bed(Shape, (_, _) => 10);
            Solver = new PlanRecorder(new CpuWaterSolver(Shape, bed, Parameters, WaterTestValley.Runner));
            Water = new WaterSimulation(
                Solver, Parameters, saved ?? WaterSnapshot.Initial(new WaterState(Shape), Summary(0), Delay));
        }

        public PlanRecorder Solver { get; }

        public WaterSimulation Water { get; }

        public void Run(WaterStepInput? input = null, int times = 1)
        {
            for (var i = 0; i < times; i++)
            {
                Water.BeginStep(input ?? new WaterStepInput());
                while (Water.Advance(int.MaxValue) > 0)
                {
                }
            }
        }

        public void Dispose() => Solver.Dispose();
    }

    private sealed class PlanRecorder(CpuWaterSolver inner) : IWaterSolver
    {
        public List<int> Substeps { get; } = [];

        public bool RejectNextStep { get; set; }

        public void Load(WaterState state) => inner.Load(state);

        public void BeginStep(long worldStep, WaterStepInput input, int substeps)
        {
            if (RejectNextStep)
            {
                RejectNextStep = false;
                throw new NotSupportedException();
            }

            inner.BeginStep(worldStep, input, substeps);
            Substeps.Add(substeps);
        }

        public int Advance(int maxSubsteps) => inner.Advance(maxSubsteps);

        public bool TryTakeSummary(long worldStep, out WaterChunkSummary summary) =>
            inner.TryTakeSummary(worldStep, out summary);

        public WaterChunkSummary WaitSummary(long worldStep) => inner.WaitSummary(worldStep);

        public void RequestSheet(long worldStep) => inner.RequestSheet(worldStep);

        public bool TryTakeSheet(out WaterSheet sheet) => inner.TryTakeSheet(out sheet);

        public WaterSheet WaitSheet(long worldStep) => inner.WaitSheet(worldStep);

        public WaterState ExportState() => inner.ExportState();

        public void Dispose() => inner.Dispose();
    }

    // The test world has one substrate, which keeps its number.
    private sealed class OneSubstrate : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException("The grid does not read the header.");

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            [.. savedTextIds.Select(_ => 0)];
    }
}
