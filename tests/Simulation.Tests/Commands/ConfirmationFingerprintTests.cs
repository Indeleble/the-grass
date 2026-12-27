using System;
using System.Linq;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Hashing;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Tests.Geometry;
using Xunit;

namespace TheGrass.Simulation.Tests.Commands;

// Story comandos 012: what a player command confirmed with a fingerprint gives (ADR-0003 D7). The fingerprint
// itself (what changes it, what does not) is covered by PlanEvaluationTests, whose fake road is reused here.
public class ConfirmationFingerprintTests
{
    private const long AnyStep = 40;

    private static readonly FakePlan Plan = new(FirstCell: 1, Cells: 3);

    // CA-C012-2: the id is written in the log of player orders, so it cannot move.
    [Fact]
    public void ResultChanged_IsAStableIdOutsideTheRangeOfTheOwners()
    {
        Assert.Equal(new ReasonCode(-1), RejectionReasons.ResultChanged);
    }

    // CA-C012-2
    [Fact]
    public void PlayerCommand_WhenTheStateChangedSinceThePreview_IsRejectedWholeAsResultChanged()
    {
        var game = new ConfirmationGame();
        var seen = game.Preview(Plan);
        game.State.Block(2);
        var before = game.StateHash();

        var outcome = game.Confirm(Plan, seen);

        Assert.Equal(new CommandOutcome(outcome.Ticket, false, RejectionReasons.ResultChanged, 0), outcome);
        Assert.Equal(before, game.StateHash());
    }

    // CA-C012-2
    [Fact]
    public void PlayerCommand_WhenTheStateDidNotChange_IsApplied()
    {
        var game = new ConfirmationGame();

        var outcome = game.Confirm(Plan, game.Preview(Plan));

        Assert.Equal(new CommandOutcome(outcome.Ticket, true, ReasonCode.None, Plan.Cells), outcome);
        Assert.Equal([1, 2, 3], game.State.BuiltCells);
    }

    // CA-C012-3: whatever the evaluation says, the empty one included.
    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(3, 1, 2, 3)]
    public void PlayerCommand_WithTheDefaultFingerprint_IsRejectedWholeAsResultChanged(
        int cells, params int[] blockedCells)
    {
        var game = new ConfirmationGame();
        foreach (var cell in blockedCells)
        {
            game.State.Block(cell);
        }

        var before = game.StateHash();

        var outcome = game.Confirm(Plan with { Cells = cells }, default);

        Assert.Equal(new CommandOutcome(outcome.Ticket, false, RejectionReasons.ResultChanged, 0), outcome);
        Assert.Equal(before, game.StateHash());
    }

    // CA-C012-3: golden vector. A different value means that old confirmations no longer match.
    [Fact]
    public void Fingerprint_OfAFixedEvaluation_IsTheGoldenValue()
    {
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.Adjusted, new PlanReason("steep_slope", 12), new PlanReason("radius_opened"));
        evaluation.AddPart(PlanPartClass.NotBuildable, new PlanReason("occupied", 5));
        evaluation.AddCost("work", 40);
        evaluation.AddCost("wood", 7);

        Assert.Equal(8048028231574864636UL, evaluation.Fingerprint().Value);
    }

    // CA-H021-3: after a first call that sizes its buffers, computing it again leaves no garbage (TD-229).
    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public void Fingerprint_ComputedAgain_DoesNotAllocate(int parts)
    {
        var evaluation = WithParts(parts);
        var first = evaluation.Fingerprint();

        var before = GC.GetAllocatedBytesForCurrentThread();
        var again = evaluation.Fingerprint();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(first, again);
        Assert.Equal(0, allocated);
    }

    // CA-H021-3: sorting for the fingerprint leaves the reasons of a part as they arrived.
    [Fact]
    public void Reasons_OfAPart_KeepTheOrderTheyArrivedIn()
    {
        var evaluation = WithParts(1);

        evaluation.Fingerprint();

        Assert.Equal(["steep_slope", "occupied", "radius_opened"], evaluation.Parts[0].Reasons.Select(reason => reason.Code));
    }

    private static PlanEvaluation WithParts(int parts)
    {
        var evaluation = new PlanEvaluation();
        for (var i = 0; i < parts; i++)
        {
            evaluation.AddPart(
                PlanPartClass.Adjusted,
                new PlanReason("steep_slope"),
                new PlanReason("occupied"),
                new PlanReason("radius_opened"));
            evaluation.AddCost("work", 40, 4);
            evaluation.AddCost("wood", 7);
        }

        return evaluation;
    }

    // Performance: only the confirmation itself. Computing an evaluation's fingerprint is PlanEvaluation's.
    [Fact]
    public void Confirming_AComputedFingerprint_DoesNotAllocate()
    {
        const int Repetitions = 1000;
        var seen = new ConfirmationGame().Preview(Plan);
        var current = new PlanFingerprint(seen.Value);
        var matches = seen.Matches(current);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < Repetitions; i++)
        {
            matches &= seen.Matches(current);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(matches);
        Assert.Equal(0, allocated);
    }

    private sealed class ConfirmingHandler(FakeRoadState state) : ICommandHandler<BuildFakeRoad>
    {
        public CommandResult Validate(in BuildFakeRoad command, in CommandContext context) =>
            command.Seen.Matches(Evaluate(command.Plan, state).Fingerprint())
                ? new CommandResult(true, ReasonCode.None)
                : new CommandResult(false, RejectionReasons.ResultChanged);

        public long Apply(in BuildFakeRoad command, in CommandContext context)
        {
            state.BuiltCells.AddRange(Enumerable.Range(command.Plan.FirstCell, command.Plan.Cells));
            return command.Plan.Cells;
        }
    }

    private static PlanEvaluation Evaluate(FakePlan plan, IWorldReaders world)
    {
        var evaluation = new PlanEvaluation();
        new FakeRoadEvaluator().Evaluate(in plan, world, evaluation);
        return evaluation;
    }

    private sealed class ConfirmationGame
    {
        private readonly CommandQueue _queue;

        public ConfirmationGame()
        {
            var types = new CommandTypeRegistry();
            types.Register<BuildFakeRoad, FakeRoadState>(
                new CommandDeclaration("roads.build_fake", 1, ApplyStage.General, [CommandOrigin.Player]),
                (in BuildFakeRoad _) => null);
            types.Close();
            _queue = new CommandQueue(types, new EmitterTable([], []));
            _queue.RegisterHandler(new ConfirmingHandler(State));
        }

        public FakeRoadState State { get; } = new([]);

        public PlanFingerprint Preview(FakePlan plan) => Evaluate(plan, State.Capture()).Fingerprint();

        public ulong StateHash() => new StateHasher([State]).Compute().Total;

        // Straight into the queue, because the player's inbox belongs to comandos 007.
        public CommandOutcome Confirm(FakePlan plan, PlanFingerprint seen)
        {
            var ticket = new CommandTicket(CommandOrigin.Player, new EmitterId(0), 1);
            _queue.Enqueue(ticket, new BuildFakeRoad(plan, seen));
            _queue.ApplyPending(AnyStep);

            Assert.True(_queue.Outcomes.TryGet(ticket, out var outcome));
            return outcome;
        }
    }
}
