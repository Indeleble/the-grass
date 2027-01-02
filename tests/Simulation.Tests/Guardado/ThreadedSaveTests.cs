using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Saving;
using Xunit;

namespace TheGrass.Simulation.Tests.Guardado;

// montaje 005: saves asked for by a thread that is not the simulation's.
public class ThreadedSaveTests
{
    private const int Requests = 1_000;

    // CA-MON005-4.
    [Theory]
    [InlineData(SaveMode.Frozen)]
    [InlineData(SaveMode.Background)]
    public void SavesAskedBetweenSteps_AreAllCopiesOfAFinishedStep(SaveMode mode)
    {
        var world = new FakeWorld();
        var reference = new FakeWorld();
        using var runner = new ThreadedSimulationRunner(world.World);

        for (var step = 1; step <= Requests; step++)
        {
            runner.Authorize(step);
            var save = world.Coordinator.TakeBetweenSteps(runner, mode);

            Assert.InRange(save.Step, reference.World.StepCount, step);
            reference.RunTo(save.Step);
            Assert.Equal(Flat(reference.Save()), Flat(save));
        }
    }

    // CA-MON005-6: only the copy runs on the simulation thread.
    [Fact]
    public void BackgroundSave_CopiesOnTheSimulationThreadAndSerialisesOnTheCaller()
    {
        var recorder = new ThreadRecorder();
        var world = new FakeWorld(recorder);
        using var runner = new ThreadedSimulationRunner(world.World);

        world.Coordinator.TakeBetweenSteps(runner, SaveMode.Background);

        // Two writes of the copy: one for its hash and one for its section.
        Assert.Equal(["copy:simulation", "write:caller", "write:caller"], recorder.Log);
    }

    // The live state is only read with the world standing still.
    [Fact]
    public void FrozenSave_SerialisesOnTheSimulationThread()
    {
        var recorder = new ThreadRecorder();
        var world = new FakeWorld(recorder);
        using var runner = new ThreadedSimulationRunner(world.World);

        world.Coordinator.TakeBetweenSteps(runner, SaveMode.Frozen);

        Assert.Equal(["write:simulation"], recorder.Log);
    }

    [Theory]
    [InlineData(SaveMode.Frozen)]
    [InlineData(SaveMode.Background)]
    public void InlineRunner_GivesTheSaveOfTheSimulationThread(SaveMode mode)
    {
        var world = new FakeWorld();
        world.RunTo(3);

        var save = world.Coordinator.TakeBetweenSteps(world.Runner, mode);

        Assert.Equal(Flat(world.Save()), Flat(save));
    }

    // guardado-y-carga 020: the world may move on before the copy is serialised.
    [Fact]
    public void BackgroundSave_SerialisedAfterAStep_LoadsWithTheHashOfItsCopy()
    {
        var world = new FakeWorld();
        world.RunTo(3);
        var serialise = StateSectionSet.Capture(
            world.World.SavableStates(), world.World.StepCount, SaveMode.Background, finished: false);
        var copied = world.World.ComputeHash();

        world.RunTo(4);
        var save = serialise();
        var result = WorldLoader.Load(
            SavedGame.Stream(SaveFiles.Written(SavedGame.Content(save))),
            _ => new FakeWorld().World,
            new ContentIdResolver(new ContentAliasTable([])));

        Assert.Equal(copied.Total, save.Hash.Total);
        Assert.Equal(LoadStatus.Loaded, result.Status);
    }

    private static List<string> Flat(StateSectionSet save) => save.Sections
        .Select(s => $"{save.Step}/{s.SystemId}/{s.StateVersion}/{Convert.ToHexString(s.State.Span)}")
        .ToList();

    // Writes down which thread copies it and which serialises it.
    private sealed class ThreadRecorder : ISavableState
    {
        private readonly int _caller = Environment.CurrentManagedThreadId;

        public List<string> Log { get; } = [];

        public string SystemId => "thread.recorder";

        public int StateVersion => 1;

        public void WriteState(ICanonicalWriter writer) => writer.Write(1);

        public void ExportState(ICanonicalWriter writer) => Note("write");

        public ISaveSnapshot CaptureForSave(ISnapshotArena arena)
        {
            Note("copy");
            return new Snapshot(this);
        }

        public void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context)
        {
        }

        public void RebuildDerived(ILoadContext context)
        {
        }

        private void Note(string what)
        {
            var thread = Environment.CurrentManagedThreadId == _caller ? "caller" : Thread.CurrentThread.Name;
            Log.Add($"{what}:{thread}");
        }

        private sealed class Snapshot(ThreadRecorder owner) : ISaveSnapshot
        {
            public void WriteState(ICanonicalWriter writer) => owner.Note("write");
        }
    }
}
