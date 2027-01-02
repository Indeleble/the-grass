using System;
using System.Linq;
using System.Threading;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Resources;
using TheGrass.Simulation.Session;
using TheGrass.Simulation.Tests.MapGeneration;
using Xunit;

namespace TheGrass.Simulation.Tests.Session;

/// <summary>A new game through the orchestrator and the root (montaje 023).</summary>
public sealed class SessionCreationTests
{
    private const string Seed = "valle-1";
    private const int ReadDelaySteps = 8;

    private static readonly int OfferedSizeM = MapTestData.Base.River.MapSizeM;

    private static readonly Lazy<NewGameResult> First = new(() => SessionCreation.Create(Request()));

    // CA-MON023-1: the pause at 1x is the host's to show; here the game is stopped at step 0.
    [Fact]
    public void OneCall_GivesAGameInProgressAtStepZeroWithAnEmptyQueue()
    {
        var result = First.Value;

        Assert.Equal(ReasonCode.None, result.Rejection);
        var session = result.Session!;
        Assert.Equal(0, session.World.StepCount);
        Assert.Equal(GameStatus.InProgress, session.Status.Status);
        Assert.False(session.Commands.HasPending);
        Assert.Equal(0, session.Settlers.Count);
    }

    // CA-MON023-1 and 3
    [Fact]
    public void Steps_AreOnePerPhaseInOrder_AndTheTwoWithNoSystemAreNeutrals()
    {
        var steps = SessionCreation.Steps(SessionFixture.Content, () => null!, river: true);

        Assert.Equal(Enum.GetValues<CreationPhase>(), steps.Select(step => step.Phase));
        Assert.Equal(
            [typeof(SettlementStep), typeof(AbsentCampsiteStep), typeof(AbsentFoundersStep)],
            steps.Skip(2).Select(step => step.GetType()));
    }

    // CA-MON023-2
    [Trait("Category", "Slow")]
    [Fact]
    public void TheWorld_IsMountedOnceOnTheGeneratedTerrain()
    {
        var mounted = 0;
        SessionRequest? seen = null;

        var result = SessionCreation.Create(Request(), request =>
        {
            mounted++;
            seen = request;
            return GameSession.Build(request);
        });

        Assert.NotNull(result.Session);
        Assert.Equal(1, mounted);
        var valley = SessionValley.Generate(
            new ValleyRequest(SessionFixture.Content, Seed, OfferedSizeM, GameSession.ValidatePurposes()),
            null,
            CancellationToken.None);
        Assert.Equal(valley.Terrain.Surface.ToArray(), seen!.Terrain.Surface.ToArray());
        Assert.Equal((Seed, 0L, false), (seen.Seed, seen.CompletedSteps, seen.LoadsASave));
    }

    // guardado-y-carga 021: a load has to know whether to bring the river back.
    [Trait("Category", "Slow")]
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheGame_SaysWhetherItsRiverBringsWater(bool river)
    {
        var session = SessionCreation.Create(Request() with { River = river }).Session!;

        Assert.Equal(river, session.River);
    }

    // CA-MON023-3: a neutral touches nothing of what it is given.
    [Fact]
    public void NeutralSteps_EndWellWithoutUsingTheContext()
    {
        var steps = SessionCreation.Steps(SessionFixture.Content, () => null!, river: true).Skip(3);

        Assert.All(steps, step => Assert.Equal(CreationStepResult.Done, step.Run(new UntouchableContext())));
    }

    // CA-MON023-3
    [Trait("Category", "Slow")]
    [Fact]
    public void AbsentSystems_ListsTheTwoStepsWithNoSystem()
    {
        var absent = First.Value.Session!.AbsentSystems;

        Assert.DoesNotContain("settlement", absent);
        Assert.Contains("campsite", absent);
        Assert.Contains("founders", absent);
    }

    // CA-MON023-4
    [Trait("Category", "Slow")]
    [Fact]
    public void SameRequest_SameHash_AndAnotherSeed_Another()
    {
        var hash = HashOf(First.Value);

        Assert.Equal(hash, HashOf(SessionCreation.Create(Request())));
        Assert.NotEqual(hash, HashOf(SessionCreation.Create(Request("valle-2"))));
    }

    // CA-MON023-5
    [Theory]
    [InlineData("", 0)]
    [InlineData("   ", 0)]
    public void ABlankSeed_IsRejectedAndNothingIsMounted(string seed, int sizeOffsetM) =>
        AssertRejected(Request(seed, OfferedSizeM + sizeOffsetM), CreationValidator.BlankSeed);

    // CA-MON023-5
    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void ASizeThatIsNotOffered_IsRejectedAndNothingIsMounted(int sizeOffsetM) =>
        AssertRejected(Request(Seed, OfferedSizeM + sizeOffsetM), CreationValidator.MapSizeNotOffered);

    // CA-MON023-6
    [Trait("Category", "Slow")]
    [Fact]
    public void ACreatedGame_RunsAStepWithoutViolationsOfTheAudit()
    {
        var session = SessionCreation.Create(Request()).Session!;

        SessionFixture.Run(session, 1);

        Assert.Equal(1, session.World.StepCount);
        Assert.Empty(session.Processes.OfType<ConservationCheck>().Single().Violations);
    }

    private static void AssertRejected(NewGameRequest request, ReasonCode reason)
    {
        var result = SessionCreation.Create(request, _ => throw new InvalidOperationException("mounted"));

        Assert.Null(result.Session);
        Assert.Equal(reason, result.Rejection);
    }

    private static NewGameRequest Request(string seed = Seed, int? mapSizeM = null) =>
        new(SessionFixture.Content, seed, mapSizeM ?? OfferedSizeM, ReadDelaySteps);

    private static ulong HashOf(NewGameResult result) => result.Session!.World.ComputeHash().Total;

    private sealed class UntouchableContext : ICreationContext
    {
        public CreationRequest Request => throw new InvalidOperationException("used");

        public ICommandSink Commands => throw new InvalidOperationException("used");

        public ICommandOutcomes Outcomes => throw new InvalidOperationException("used");

        public bool ApplyPendingCommands() => throw new InvalidOperationException("used");
    }
}
