using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Mods;
using TheGrass.Simulation.Saving;
using TheGrass.TestMods;
using Xunit;
using FakeGame = TheGrass.Simulation.Tests.Mods.ModHostTests.FakeGame;

namespace TheGrass.Simulation.Tests.Mods;

/// <summary>The state of a mod in the hash and the save (story guardado-y-carga-016).</summary>
public sealed class ModSaveHookTests
{
    // CA-GUA016-1
    [Fact]
    public void Restore_ASavedGameWithAModWithState_GivesTheSameHashAndTheSavedVersion()
    {
        var saved = Play(new CounterMod { StateVersion = 3 }, steps: 3);
        var sections = Save(saved);

        var loaded = new CounterMod { StateVersion = 3 };
        var target = Start(loaded);
        SaveCoordinator.Restore(sections, target.World, new LoadContext());

        Assert.Equal(3, loaded.Count);
        Assert.Equal(3, loaded.LoadedVersion);
        Assert.Equal(saved.World.ComputeHash().Total, target.World.ComputeHash().Total);
    }

    // A newer mod is given the version the state was saved with, to migrate from it (ADR-0021 D9).
    [Fact]
    public void Restore_WithANewerMod_GivesItTheOlderStateVersion()
    {
        var sections = Save(Play(new CounterMod { StateVersion = 3 }, steps: 2));
        var newer = new CounterMod { StateVersion = 4 };

        SaveCoordinator.Restore(sections, Start(newer).World, new LoadContext());

        Assert.Equal((3, 2L), (newer.LoadedVersion, newer.Count));
    }

    // CA-GUA016-1
    [Fact]
    public void SaveSections_OfAModWithoutAHook_AreNone()
    {
        var game = Start(("plain", new ProbeMod(_ => { })), ("counter", new CounterMod()));

        Assert.Equal(["mod:counter"], game.Game.Host.SaveSections.Select(section => section.SystemId));
    }

    // CA-GUA016-2
    [Fact]
    public void ComputeHash_AfterTheStateOfAModChanges_IsDifferent()
    {
        var mod = new CounterMod();
        var game = Play(mod, steps: 1);
        var before = game.World.ComputeHash().Total;

        mod.Count++;

        Assert.NotEqual(before, game.World.ComputeHash().Total);
    }

    // CA-GUA016-3
    [Fact]
    public void Restore_AStateVersionTheModDoesNotKnow_IsRefusedAndTheGameBeingPlayedDoesNotChange()
    {
        var playing = Play(new CounterMod { StateVersion = 2 }, steps: 2);
        var sections = Save(playing);
        var hash = playing.World.ComputeHash().Total;
        var older = Start(new CounterMod { StateVersion = 1 });

        var failure = Assert.Throws<InvalidDataException>(
            () => SaveCoordinator.Restore(sections, older.World, new LoadContext()));

        Assert.Contains("counter", failure.Message);
        Assert.Equal(hash, playing.World.ComputeHash().Total);
    }

    // CA-GUA016-4
    [Theory]
    [InlineData(SaveMode.Frozen)]
    [InlineData(SaveMode.Background)]
    public void RequestSave_AModThrowsInSave_CancelsTheSaveAndKeepsThePreviousOne(SaveMode mode)
    {
        var mod = new CounterMod();
        var game = Play(mod, steps: 2);
        var coordinator = new SaveCoordinator(game.World);
        var previous = coordinator.RequestSave(mode).Sections!;
        var kept = previous.Sections.Select(section => section.State.ToArray()).ToArray();
        mod.FailsToSave = true;

        var failure = Assert.Throws<ModSaveFailedException>(() => coordinator.RequestSave(mode));

        Assert.Equal("counter", failure.ModId);
        Assert.Equal([("counter", 1L)], game.Game.Failures.Received);
        Assert.Equal(kept, previous.Sections.Select(section => section.State.ToArray()));
    }

    // The hash is asked for while the game runs, which goes on.
    [Fact]
    public void ComputeHash_AModThrowsInSave_TellsTheFailureAndDoesNotThrow()
    {
        var mod = new CounterMod();
        var game = Play(mod, steps: 1);
        var before = game.World.ComputeHash().Total;
        mod.FailsToSave = true;

        var after = game.World.ComputeHash().Total;

        Assert.NotEqual(before, after);
        Assert.Equal([("counter", 1L)], game.Game.Failures.Received);
    }

    // CA-GUA016-5
    [Fact]
    public void Restore_InitialisesEveryModBeforeLoadingTheirStates_InTheOrderOfTheirIds()
    {
        var calls = new List<string>();
        var saved = Start(("b", new CounterMod()), ("a", new CounterMod()));
        var sections = Save(saved);

        var target = Start(("b", new CounterMod(calls.Add, "b")), ("a", new CounterMod(calls.Add, "a")));
        SaveCoordinator.Restore(sections, target.World, new LoadContext());

        Assert.Equal(["a Initialize", "b Initialize", "a Load", "b Load"], calls);
    }

    [Fact]
    public void RequestSave_TwiceTheSameState_GivesTheSameBytes()
    {
        var game = Play(new CounterMod(), steps: 3);

        Assert.Equal(
            Save(game).Sections.Select(section => section.State.ToArray()),
            Save(game).Sections.Select(section => section.State.ToArray()));
    }

    [Fact]
    public void Initialize_AModRegistersTwoHooks_DoesNotStart()
    {
        var failure = Assert.Throws<ModStartException>(() => Start(("twice", new TwoHooksMod())));

        Assert.IsType<InvalidOperationException>(failure.InnerException);
    }

    private static Running Start(CounterMod mod) => Start(("counter", mod));

    private static Running Start(params (string Id, ModApi.IMod Mod)[] mods)
    {
        var game = new FakeGame(0, [.. mods.Select(mod => new LoadedMod(mod.Id, "1.2.0", mod.Mod))]);
        game.Host.Initialize(0);
        return new Running(game, game.WorldWithMods());
    }

    private static Running Play(CounterMod mod, int steps)
    {
        var running = Start(mod);
        for (var step = 0; step < steps; step++)
        {
            running.Game.Step.Run();
        }

        return running;
    }

    private static StateSectionSet Save(Running game) =>
        new SaveCoordinator(game.World).RequestSave(SaveMode.Frozen).Sections!;

    private sealed record Running(FakeGame Game, SimulationWorld World);

    private sealed class LoadContext : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException();

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            throw new NotSupportedException();
    }
}
