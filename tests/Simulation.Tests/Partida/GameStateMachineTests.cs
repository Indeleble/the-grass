using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.Guardado;
using Xunit;

namespace TheGrass.Simulation.Tests.Partida;

public class GameStateMachineTests
{
    // The table of «Estados y transiciones»; loading enters through the import, not through a transition.
    private static readonly (GameStatus From, GameStatus To)[] Table =
    [
        (GameStatus.NoGame, GameStatus.Creating),
        (GameStatus.Creating, GameStatus.InProgress),
        (GameStatus.Creating, GameStatus.NoGame),
        (GameStatus.InProgress, GameStatus.Finished),
        (GameStatus.InProgress, GameStatus.NoGame),
        (GameStatus.Finished, GameStatus.Creating),
        (GameStatus.Finished, GameStatus.NoGame),
    ];

    public static TheoryData<GameStatus, GameStatus> EveryPair()
    {
        var pairs = new TheoryData<GameStatus, GameStatus>();
        foreach (var from in Enum.GetValues<GameStatus>())
        {
            foreach (var to in Enum.GetValues<GameStatus>())
            {
                pairs.Add(from, to);
            }
        }

        return pairs;
    }

    [Fact]
    public void NewMachine_HasNoGame_WhichIsTheDefaultStatus()
    {
        Assert.Equal(GameStatus.NoGame, default);
        Assert.Equal(GameStatus.NoGame, new GameStateMachine().Status);
    }

    [Theory]
    [InlineData(GameStatus.Creating)]
    [InlineData(GameStatus.NoGame)]
    public void FinishedGame_LeavesForANewGameOrTheMenu(GameStatus next)
    {
        var machine = In(GameStatus.Finished);

        Assert.True(machine.TryChangeTo(next));
        Assert.Equal(next, machine.Status);
    }

    [Theory]
    [MemberData(nameof(EveryPair))]
    public void TryChangeTo_AcceptsOnlyTheTransitionsOfTheTable(GameStatus from, GameStatus to)
    {
        var machine = In(from);
        var before = SavableStateRoundTrip.Hashed(machine);
        var inTable = Table.Contains((from, to));

        Assert.Equal(inTable, Change(machine, to));

        Assert.Equal(inTable ? to : from, machine.Status);
        Assert.Equal(inTable, !before.SequenceEqual(SavableStateRoundTrip.Hashed(machine)));
    }

    [Fact]
    public void TryChangeTo_AValueOutsideTheEnum_IsRejected()
    {
        var machine = In(GameStatus.InProgress);

        Assert.False(machine.TryChangeTo((GameStatus)4));

        Assert.Equal(GameStatus.InProgress, machine.Status);
    }

    [Theory]
    [InlineData(GameStatus.NoGame)]
    [InlineData(GameStatus.Creating)]
    [InlineData(GameStatus.InProgress)]
    [InlineData(GameStatus.Finished)]
    public void ExportAndImport_GivesTheSameStatusAndHash(GameStatus status)
    {
        var original = In(status);
        var target = new GameStateMachine();

        SavableStateRoundTrip.Check(original, target, machine => ChangeToAnyOther(machine));

        Assert.Equal(status, target.Status);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(byte.MaxValue)]
    public void ImportState_AnUnknownStatus_ThrowsAndChangesNothing(byte saved)
    {
        var machine = In(GameStatus.InProgress);
        var writer = new CanonicalWriter();
        writer.Write(saved);
        var reader = new CanonicalReader(writer.WrittenBytes.ToArray());

        var error = Assert.Throws<InvalidDataException>(
            () => machine.ImportState(reader, machine.StateVersion, null!));

        Assert.Contains(machine.SystemId, error.Message, StringComparison.Ordinal);
        Assert.Equal(GameStatus.InProgress, machine.Status);
    }

    [Fact]
    public void SameTransitions_GiveTheSameBytes()
    {
        var first = In(GameStatus.Finished);
        var second = In(GameStatus.Finished);

        Assert.Equal("game.status", first.SystemId);
        Assert.Equal(SavableStateRoundTrip.Hashed(first), SavableStateRoundTrip.Hashed(second));
    }

    private static GameStateMachine In(GameStatus status)
    {
        var machine = new GameStateMachine();
        foreach (var step in PathTo(status))
        {
            Assert.True(Change(machine, step));
        }

        return machine;
    }

    // A game only ends with its summary (historia 006).
    private static bool Change(GameStateMachine machine, GameStatus to) =>
        to == GameStatus.Finished
            ? machine.TryFinish(FinishedGameStateTests.Sample())
            : machine.TryChangeTo(to);

    private static IEnumerable<GameStatus> PathTo(GameStatus status) => status switch
    {
        GameStatus.NoGame => [],
        GameStatus.Creating => [GameStatus.Creating],
        GameStatus.InProgress => [GameStatus.Creating, GameStatus.InProgress],
        _ => [GameStatus.Creating, GameStatus.InProgress, GameStatus.Finished],
    };

    private static void ChangeToAnyOther(GameStateMachine machine) =>
        Assert.True(Change(machine, Table.First(pair => pair.From == machine.Status).To));
}
