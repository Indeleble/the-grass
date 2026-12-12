using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Loop;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Settlers;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>A save restored into a world mounted by the root (story montaje-024).</summary>
public sealed class SessionLoadTests
{
    private const int StepsPerDay = 1_440;
    private const int SecondsPerHour = 3_600;

    // CA-MON024-1
    [Fact]
    public void Restore_IntoAWorldBuiltToLoad_GivesTheHashOfTheSavedGame()
    {
        var saved = PlayedGame();

        var loaded = Load(saved);

        Assert.Equal(saved.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    // CA-MON024-2: a death, a birth and a workday after the load write what the save and the hash read.
    [Fact]
    public void ADeathABirthAndAWorkdayAfterLoading_GiveTheHashOfTheGameThatWasNeverSaved()
    {
        var saved = PlayedGame();
        var loaded = Load(saved);

        LiveADayWithEvents(saved);
        LiveADayWithEvents(loaded);

        Assert.Equal(7, loaded.Settlers.Count);
        Assert.Equal(6, loaded.Settlers.AliveCount);
        Assert.Equal(saved.World.ComputeHash().Total, loaded.World.ComputeHash().Total);
    }

    // CA-MON024-3
    [Fact]
    public void Health_AfterLoading_ReadsTheDeprivationOfTheLoadedNeeds()
    {
        var saved = PlayedGame();

        var loaded = Load(saved);

        Assert.True(saved.Health.IsInDeprivation(new SettlerId(2)));
        Assert.True(loaded.Health.IsInDeprivation(new SettlerId(2)));
    }

    // CA-MON024-4
    [Fact]
    public void Build_WithoutTheMark_StartsANewGameOfNeeds()
    {
        var session = GameSession.Build(SessionFixture.Request());

        Assert.NotNull(session.Needs.Parts);
    }

    private static GameSession PlayedGame()
    {
        var session = GameSession.Build(SessionFixture.Request());
        SessionFixture.CreateSettlers(session, 6);
        SessionFixture.Run(session, StepsPerDay);
        return session;
    }

    private static GameSession Load(GameSession saved)
    {
        var sections = saved.Saves.RequestSave(SaveMode.Frozen).Sections!;
        var loaded = GameSession.Build(
            SessionFixture.Request() with { LoadsASave = true, CompletedSteps = saved.World.StepCount });
        SaveCoordinator.Restore(sections, loaded.World, new SameContent());
        return loaded;
    }

    private static void LiveADayWithEvents(GameSession session)
    {
        var living = session.Settlers.LivingIds.ToArray();
        var dead = living[0];
        var mother = living.Skip(1).First(id => session.Settlers.Get(id).Sex == Sex.Female);
        var father = living.Skip(1).First(id => id != mother);
        var system = session.Commands.SinkForSystem(SessionFixture.Creation);

        system.Emit(new DieCommand(dead, DeathCauses.CodeOf(DeathCauses.NaturalCauses)));
        system.Emit(new GiveBirthCommand(mother, father, new(1, 1)));
        session.Commands.PlayerInbox.Submit(new SetWorkdayCommand(1, 8 * SecondsPerHour, 16 * SecondsPerHour));
        SessionFixture.Run(session, StepsPerDay);
    }

    // The save and the load share their content, so every id keeps its place; causes of death load as codes.
    private sealed class SameContent : ILoadContext
    {
        public SaveHeader Header => throw new NotSupportedException();

        public int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds) =>
            table == "death_causes"
                ? [.. savedTextIds.Select(DeathCauses.CodeOf)]
                : [.. Enumerable.Range(0, savedTextIds.Count)];
    }
}
