using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;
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

    private const int ShallowUnits = 4_000;

    // The section of two channels and two steps with new faces: each block is its marker, its count and its entries.
    private const int EntriesOffset = (2 * (sizeof(long) + sizeof(int))) + (2 * (sizeof(int) + sizeof(double) + sizeof(int)));
    private const int EntryBytes = sizeof(long) + sizeof(int) + sizeof(int);
    private const int DepthOffset = EntriesOffset + sizeof(long);
    private const int HollowOffset = DepthOffset + sizeof(int);
    private const int SavedAfter = 4;

    private static readonly FaceIndex Face = new(2 * ((3 * Side) + 3));
    private static readonly FaceIndex Mouth = new(2 * ((3 * Side) + 2));
    private static readonly FaceIndex Apart = new(2 * ((5 * Side) + 3));

    private static readonly GridShape Shape = new(Side, Side, 4);
    private static readonly WaterSolverParameters Parameters =
        WaterTestValley.Parameters with { ActivationPeriodSubsteps = 4 };

    private static readonly int Full = FullOf(BedUnits);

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

    // The dry ditch is not new any more, but it is what the water of the mouth fills.
    [Theory]
    [InlineData(-1_000, 0, 10_000)]
    [InlineData(0, 0, BedUnits)]
    [InlineData(1_000, 1_000, BedUnits)]
    public void AMouthAddedToADitchAlreadyThere_CountsTheDepthOfTheWholeDitch(int row, int depth, int hollow)
    {
        using var uncut = new Game();
        uncut.Run(Edit(BedUnits));
        uncut.Run(times: Delay);
        using var loaded = new Game(uncut.Water.Export());

        uncut.Run(ChannelTestSolver.Edits([Row(Mouth, row)]));
        loaded.Run(ChannelTestSolver.Edits([Row(Face, BedUnits), Row(Mouth, row)]));

        NewDitchDepth[] expected = [new(Delay + 1, depth, hollow)];
        Assert.Equal(expected, uncut.Water.Export().NewDitchDepths);
        Assert.Equal(expected, loaded.Water.Export().NewDitchDepths);
    }

    [Fact]
    public void FacesAddedInTwoSteps_StopCountingEachInItsOwn()
    {
        using var game = new Game();
        game.Run(Edit(BedUnits));
        game.Run(ChannelTestSolver.Edits([Row(Apart, ShallowUnits)]));
        game.Run(times: Delay);

        Assert.Equal([Full, Full, Full, FullOf(ShallowUnits), Parameters.MinSubsteps], game.Solver.Substeps);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void SavedWithFacesOfTwoSteps_LoadedAndContinued_PlansAsWithoutSaving(int afterTheSecond)
    {
        using var uncut = new Game();
        uncut.Run(Edit(BedUnits));
        uncut.Run(ChannelTestSolver.Edits([Row(Apart, ShallowUnits)]));
        uncut.Run(times: afterTheSecond - 1);
        var cut = uncut.Solver.Substeps.Count;

        using var loaded = new Game(uncut.Water.Export());
        uncut.Run(times: Delay);
        loaded.Run(ChannelTestSolver.Edits([Row(Face, BedUnits), Row(Apart, ShallowUnits)]));
        loaded.Run(times: Delay - 1);

        Assert.Equal(uncut.Solver.Substeps.Skip(cut), loaded.Solver.Substeps);
    }

    // Substeps to spare for the rest of the delay, and no state more.
    [Fact]
    public void ANewFaceRemoved_GoesOnCountingUntilItsDelayEnds()
    {
        using var game = new Game();
        game.Run(ChannelTestSolver.Edits([Row(Apart, 0)]));
        game.Run(Edit(BedUnits));
        game.Run(ChannelTestSolver.Edits([ChannelEdit.Removal(Face)]));
        game.Run(times: 2);

        var min = Parameters.MinSubsteps;
        Assert.Equal([min, Full, Full, Full, min], game.Solver.Substeps);
    }

    // The row went between the last step and the save: the loaded game gets a table without it, and no removal.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AFaceGoneBeforeSaving_BuiltAgainAfterLoading_CountsAsNew(bool withAnother)
    {
        ChannelEdit[] others = withAnother ? [Row(Apart, ShallowUnits)] : [];
        using var uncut = new Game();
        uncut.Run(ChannelTestSolver.Edits([Row(Face, BedUnits), .. others]));
        uncut.Run(times: Delay);
        using var loaded = new Game(uncut.Water.Export());
        var cut = uncut.Solver.Substeps.Count;

        uncut.Run(ChannelTestSolver.Edits([ChannelEdit.Removal(Face)]));
        loaded.Run(ChannelTestSolver.Edits(others));
        foreach (var game in new[] { uncut, loaded })
        {
            game.Run(Edit(BedUnits));
            game.Run(times: Delay);
        }

        var min = Parameters.MinSubsteps;
        Assert.Equal([min, Full, Full, Full, min], uncut.Solver.Substeps.Skip(cut));
        Assert.Equal([min, Full, Full, Full, min], loaded.Solver.Substeps);
    }

    // Saved before step 5 with a delay of 3: only the steps 2 to 4 can still have new faces.
    [Theory]
    [InlineData(EntriesOffset - sizeof(int), 0, "new ditch steps")]
    [InlineData(EntriesOffset, 1, "new ditch step")] // Its summary has been used.
    [InlineData(EntriesOffset, 4, "new ditch step")] // Repeated by the second.
    [InlineData(EntriesOffset + EntryBytes, 5, "new ditch step")] // Not run yet.
    [InlineData(EntriesOffset + EntryBytes, 2, "new ditch step")] // Out of order.
    [InlineData(DepthOffset, -1, "new ditch depth")]
    [InlineData(HollowOffset, -1, "new ditch hollow")]
    [InlineData(HollowOffset, BedUnits - 1, "new ditch hollow")] // Less than its own faces.
    public void CorruptNewDitchDepth_FailsNamingIt(int offset, int value, string field)
    {
        var section = SectionWithTwoSteps();
        BinaryPrimitives.WriteInt32LittleEndian(section.AsSpan(offset), value);

        AssertRejected(section, $"a {field} of");
    }

    [Fact]
    public void NewDitchDepthWithoutAnyDepth_Fails()
    {
        var section = SectionWithTwoSteps();
        section.AsSpan(DepthOffset, 2 * sizeof(int)).Clear();

        AssertRejected(section, "a new ditch hollow of 0");
    }

    [Fact]
    public void SectionCutWithinTheNewDitchDepths_Fails()
    {
        var section = SectionWithTwoSteps();
        using var target = new TestWorld();

        for (var length = EntriesOffset - sizeof(int) - sizeof(long); length <= EntriesOffset + (2 * EntryBytes); length++)
        {
            var cut = section[..length];
            Assert.Throws<InvalidDataException>(() => Import(target, cut));
        }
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
        [Row(Face, bedUnits, openingPermille)]);

    private static ChannelEdit Row(FaceIndex face, int bedUnits, ushort openingPermille = 1_000) =>
        new(face, new ChannelFace(50, bedUnits, FaceCm, openingPermille, false));

    // What the planner gives a ditch of that depth full to the brim.
    private static int FullOf(int bedUnits) =>
        WaterSubstepPlanner.Plan(Summary(channelDepth: bedUnits), Parameters, FaceCm);

    // A face of 0.9 m at step 3 and one of 0.4 m at step 4, still new at step 5.
    private static byte[] SectionWithTwoSteps()
    {
        using var world = new TestWorld();
        world.Run(SavedAfter - 2);
        world.PlaceChannels(new FaceChannelRow(Face, 50, BedUnits, 1_000, 1_000, false));
        world.Run(1);
        world.PlaceChannels(new FaceChannelRow(Apart, 50, ShallowUnits, 1_000, 1_000, false));
        world.Run(1);
        var section = SavableStateRoundTrip.Exported(world.Water.State);

        // The offsets are those of the block, or the corrupt cases would prove nothing.
        Assert.Equal([3L, 4L], new[] { 0, EntryBytes }.Select(
            entry => BinaryPrimitives.ReadInt64LittleEndian(section.AsSpan(EntriesOffset + entry))));
        Assert.Equal(BedUnits, BinaryPrimitives.ReadInt32LittleEndian(section.AsSpan(DepthOffset)));

        return section;
    }

    private static void AssertRejected(byte[] section, string message)
    {
        using var target = new TestWorld();
        var before = SavableStateRoundTrip.Exported(target.Water.State);

        var error = Assert.Throws<InvalidDataException>(() => Import(target, section));

        Assert.Contains(message, error.Message, StringComparison.Ordinal);
        Assert.Equal(before, SavableStateRoundTrip.Exported(target.Water.State));
    }

    private static void Import(TestWorld target, byte[] section) => target.Water.State.ImportState(
        new CanonicalReader(section), target.Water.State.StateVersion, new WaterSavingTests.NoContent());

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
