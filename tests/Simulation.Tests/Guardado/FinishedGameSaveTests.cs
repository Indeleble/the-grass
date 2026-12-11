using System.IO;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Saving;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Time;
using Xunit;
using static TheGrass.Simulation.Tests.Guardado.FakeWorld;

namespace TheGrass.Simulation.Tests.Guardado;

// guardado-y-carga 013: the header says whether the game is finished, and a finished game loads as such.
public class FinishedGameSaveTests
{
    private static readonly GameSummary Summary = new()
    {
        Seed = "valley",
        MapSizeM = 4_096,
        ExtinctionDate = new WorldDate(2, Season.Summer, 3, 3_600),
        DaysLived = 63,
        PeakPopulation = 15,
        Born = 4,
        Dead = 16,
        LastSettlerName = "Ana",
        LastSettlerAgeYears = 52,
    };

    // CA-30 of inicio-y-fin.
    [Fact]
    public void FinishedGame_LoadsPausedAndFinishedWithItsSummary()
    {
        var (played, machine) = Game(finished: true);
        var loadedMachine = new GameStateMachine();

        var result = WorldLoader.Load(
            SavedGame.Stream(Saved(played)),
            () => new FakeWorld(loadedMachine).World,
            new ContentIdResolver(new ContentAliasTable([])));

        Assert.Equal(LoadStatus.Loaded, result.Status);
        Assert.True(result.EntersPaused);
        Assert.Equal(GameStatus.Finished, loadedMachine.Status);
        Assert.Equal(machine.Summary, loadedMachine.Summary);
        Assert.Equal(played.World.ComputeHash().Total, result.World!.ComputeHash().Total);
    }

    // CA-GUA013-1.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheHeaderReadAlone_SaysWhetherTheGameIsFinished(bool finished)
    {
        var bytes = Saved(Game(finished).World);

        var header = SaveHeaderCodec.ReadHeader(new MemoryStream(bytes));

        Assert.Equal(finished, header.Finished);
        Assert.Equal(ClosingStep, header.Step);
    }

    [Theory]
    [InlineData(SaveMode.Frozen)]
    [InlineData(SaveMode.Background)]
    public void TheMarkIsTakenWithTheState_AtTheSameBoundary(SaveMode mode)
    {
        var (world, machine) = Game(finished: false);
        var before = world.Save(mode);

        machine.TryFinish(Summary);

        Assert.False(before.Finished);
        Assert.True(world.Save(mode).Finished);
    }

    private static (FakeWorld World, GameStateMachine Machine) Game(bool finished)
    {
        var machine = new GameStateMachine();
        var world = new FakeWorld(machine);
        machine.TryChangeTo(GameStatus.Creating);
        machine.TryChangeTo(GameStatus.InProgress);
        world.RunTo(ClosingStep);
        if (finished)
        {
            machine.TryFinish(Summary);
        }

        return (world, machine);
    }

    // The header a host writes: its own parameters, stamped with what the state says.
    private static byte[] Saved(FakeWorld world)
    {
        var state = world.Save();
        var content = SaveFiles.Content();
        return SaveFiles.Written(content with
        {
            Header = content.Header.StampedWith(state),
            StateSections = state.Sections,
            Hash = world.World.ComputeHash(),
        });
    }
}
