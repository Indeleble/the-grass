using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using TheGrass.ModApi;
using TheGrass.Simulation.Mods;
using TheGrass.TestMods;
using Xunit;
using FakeGame = TheGrass.Simulation.Tests.Mods.ModHostTests.FakeGame;
using Order = TheGrass.Simulation.Tests.Mods.ModHostTests.Order;

namespace TheGrass.Simulation.Tests.Mods;

/// <summary>Test mods against ModApi and what happens when one throws (story bucle-y-hash-024).</summary>
public sealed class ModFailureTests
{
    private const int StepsPerDay = 1_440;

    // CA-B024-1: what the compiled mods use and what their project is allowed to use.
    [Fact]
    public void TheTestMods_ReferenceOnlyModApiAndTheBaseLibrary()
    {
        var used = typeof(ProbeMod).Assembly.GetReferencedAssemblies()
            .Select(assembly => assembly.Name!)
            .Where(name => !name.StartsWith("System.", StringComparison.Ordinal) && name != "netstandard");
        var declared = XDocument.Load(TestModsProject()).Descendants()
            .Where(element => element.Name.LocalName is "ProjectReference" or "PackageReference" or "Reference")
            .Select(element => Path.GetFileName(element.Attribute("Include")!.Value.Replace('\\', '/')));

        Assert.Equal(["TheGrass.ModApi"], used);
        Assert.Equal(["ModApi.csproj"], declared);
    }

    // CA-B024-2
    [Fact]
    public void Run_AModEmitsAndThrows_DropsItsCommandsKeepsTheOthersAndTellsTheFailure()
    {
        var game = GameWithAFailingMod(_ => true);

        game.Step.Run();
        game.Step.Run();

        Assert.Equal(1, game.System.Total);
        Assert.Equal(("bad", 1L), game.Failures.Received[0]);
    }

    // CA-B024-3
    [Fact]
    public void Run_TheAnnouncementAfterAFailure_CallsTheModAsUsual()
    {
        var game = GameWithAFailingMod(info => info.Step == 1);

        game.Step.Run();
        game.Step.Run();
        game.Step.Run();

        // Step 1 failed and was dropped; the command of step 2 applied in step 3, after that of "good".
        Assert.Equal([("bad", 1L)], game.Failures.Received);
        Assert.Equal((((1L * 31) + 100) * 31) + 1, game.System.Total);
    }

    [Fact]
    public void Run_AFailureOnTheSecondDay_TellsThatDay()
    {
        var game = GameWithAFailingMod(info => info.Step == StepsPerDay + 1, completedSteps: StepsPerDay);

        game.Step.Run();

        Assert.Equal([("bad", 2L)], game.Failures.Received);
    }

    // CA-B024-4
    [Fact]
    public void Initialize_AModThrows_DoesNotStartTheGameAndNamesTheMod()
    {
        var game = new FakeGame(0, new LoadedMod("broken", "1.0.0", new ThrowingInitializeMod()));

        var failure = Assert.Throws<ModStartException>(() => game.Host.Initialize(0));

        Assert.Equal("broken", failure.ModId);
        Assert.Contains("broken", failure.Message);
        Assert.IsType<NotSupportedException>(failure.InnerException);
        Assert.Throws<InvalidOperationException>(game.Step.Run);
    }

    [Fact]
    public void Run_WithAFailingMod_TwiceGivesTheSameHashInEveryStep()
    {
        Assert.Equal(HashesOfSomeSteps(), HashesOfSomeSteps());
    }

    private static string TestModsProject()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "TheGrass.sln")))
        {
            folder = folder.Parent ?? throw new InvalidOperationException("TheGrass.sln was not found.");
        }

        return Path.Combine(folder.FullName, "tests", "TestMods", "TestMods.csproj");
    }

    private static List<ulong> HashesOfSomeSteps()
    {
        var game = GameWithAFailingMod(info => info.Step % 3 == 0);
        var hashes = new List<ulong>();
        for (var step = 0; step < 12; step++)
        {
            game.Step.Run();
            hashes.Add(game.World.ComputeHash().Total);
        }

        return hashes;
    }

    // "bad" sends 100 and then throws when told to; "good" sends 1 on the first step.
    private static FakeGame GameWithAFailingMod(Func<AnnouncementInfo, bool> fails, long completedSteps = 0)
    {
        FakeGame? game = null;
        var bad = new ThrowingStepMod(_ => game!.Host.BridgeOf("bad").Emit(new Order(100)), fails);
        var sent = false;
        var good = new ProbeMod(_ =>
        {
            if (!sent)
            {
                sent = true;
                game!.Host.BridgeOf("good").Emit(new Order(1));
            }
        });
        game = new FakeGame(
            completedSteps, new LoadedMod("bad", "1.0.0", bad), new LoadedMod("good", "1.0.0", good));
        game.Host.Initialize(completedSteps);
        return game;
    }
}
