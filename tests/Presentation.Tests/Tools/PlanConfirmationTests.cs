using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Presentation.Tests.View;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 016: confirming a roads plan, revalidating it and sending its order.</summary>
public class PlanConfirmationTests
{
    private const int WidthMm = 3000;
    private const int DirtType = 0;
    private const string Work = "work";

    private readonly ToolPlan _plan = new(minPointSpacingMm: 1000);
    private readonly ScriptedEvaluator _evaluator = new();
    private readonly PreviewQuery<RoadPlan> _seen;
    private readonly PreviewQuery<RoadPlan> _revalidation;
    private readonly FakeInbox _inbox = new();
    private readonly OrderTracker _orders;
    private readonly PlanConfirmation _confirmation;

    public PlanConfirmationTests()
    {
        _seen = new PreviewQuery<RoadPlan>(_evaluator, new InlinePreviewExecutor());
        _revalidation = new PreviewQuery<RoadPlan>(_evaluator, new InlinePreviewExecutor());
        _orders = new OrderTracker(_inbox);
        var ports = new ConfirmationPorts(_seen, _revalidation, () => new PreviewCapture(new NoReaders(), 7));
        _confirmation = new PlanConfirmation(_plan, new RoadPlanAssembler(WidthMm, DirtType, TestStrokeLimits.Dirt), ports, _orders);
    }

    // CA-H016-1
    [Fact]
    public void TheStrokesBecomeADirtRoadSectionEachFollowingTheTerrain_InMillimetresAsPlaced()
    {
        var strokes = new[]
        {
            new PlanStroke([new Mm2(1235, 2001), new Mm2(5000, 2001)]),
            new PlanStroke([new Mm2(0, 0)]),
            new PlanStroke([new Mm2(0, 0), new Mm2(0, 4000), new Mm2(3000, 4000)]),
        };

        var assembled = new RoadPlanAssembler(WidthMm, DirtType, TestStrokeLimits.Dirt).Assemble(strokes);

        Assert.Equal(2, assembled.Plan.Sections.Length);
        var first = assembled.Plan.Sections[0];
        Assert.Equal([new Mm2(1235, 2001), new Mm2(5000, 2001)], first.Stroke.Points.ToArray().Select(p => p.Position));
        Assert.Equal((WidthMm, DirtType, RoadProfileMode.FollowTerrain, (int?)null),
            (first.WidthMm, first.TypeId, first.ProfileMode, first.SlopeLimitPpm));
        Assert.Equal([new Primitive(0)], first.Stroke.Primitives.ToArray());
        Assert.Equal([RoadPlanMode.Straight, RoadPlanMode.Straight], assembled.PlanModes);
        Assert.Equal([new Mm2(1235, 2001), new Mm2(0, 0)], assembled.SectionStarts);
    }

    // Story 039, CA-H039-5: each kink with room is rounded with the radius of the type, and the plan says which of
    // its parts were opened to it.
    [Fact]
    public void AKinkWithRoom_IsRoundedAndMarkedAsAdjusted_AndALineIsNot()
    {
        var strokes = new[]
        {
            new PlanStroke([new Mm2(0, 0), new Mm2(10_000, 0), new Mm2(10_000, 10_000)]),
            new PlanStroke([new Mm2(0, 20_000), new Mm2(10_000, 20_000)]),
        };

        var assembled = new RoadPlanAssembler(WidthMm, DirtType, TestStrokeLimits.Dirt).Assemble(strokes);

        // The line, the arc and the line of the kink, each in its section (story 079), and the other stroke.
        Assert.Equal([0, 1, 0, 0], assembled.Plan.Sections.Select(
            section => Assert.Single(section.Stroke.Primitives.ToArray()).SagittaMm != 0 ? 1 : 0));
        Assert.Equal([[false], [true], [false], [false]], assembled.AdjustedParts.Select(parts => parts.ToArray()));
        Assert.Equal((new Mm2(0, 0), new Mm2(0, 20_000)), (assembled.SectionStarts[0], assembled.SectionStarts[3]));
    }

    // CA-H039-5: what is confirmed carries the same arcs as what was seen.
    [Fact]
    public void TheOrderOfARoundedKink_CarriesTheArcsThatWereSeen()
    {
        _plan.PlacePoint(0, 0);
        _plan.PlacePoint(10, 0);
        _plan.PlacePoint(10, 10);
        _plan.FinishStroke();
        var seen = Assemble().Sections;
        Seen();

        _confirmation.Confirm();
        _confirmation.Poll();

        var command = Assert.IsType<BuildRoadCommand>(Assert.Single(_inbox.Submitted));
        Assert.Equal(3, command.Sections.Length);
        for (var i = 0; i < seen.Length; i++)
        {
            Assert.Equal(seen[i].Stroke.Primitives.ToArray(), command.Sections[i].Primitives);
            Assert.Equal(seen[i].Stroke.Points.ToArray(), command.Sections[i].Points);
        }

        Assert.Contains(command.Sections[1].Primitives, primitive => primitive.SagittaMm != 0);
    }

    [Fact]
    public void ThePointsOfThePlan_ArriveInMillimetresWithoutRoundingAgain()
    {
        _plan.PlacePoint(1.2345, 2.0005);
        _plan.PlacePoint(6.0, 2.0005);
        _plan.FinishStroke();

        var assembled = new RoadPlanAssembler(WidthMm, DirtType, TestStrokeLimits.Dirt).Assemble(_plan.Strokes);

        Assert.Equal(new Mm2(1235, 2001), assembled.Plan.Sections[0].Stroke.Points[0].Position);
    }

    // CA-H016-2
    [Fact]
    public void WithPartsThatCannotBeBuilt_NothingIsSent_ItCountsThemAndPointsAtTheFirst()
    {
        TwoStrokes();
        _evaluator.Script = (_, result) =>
        {
            result.AddPart(PlanPartClass.Buildable);
            result.AddPart(PlanPartClass.NotBuildable, new PlanReason("slope_too_steep"));
        };
        Seen();

        _confirmation.Confirm();

        Assert.Empty(_inbox.Submitted);
        Assert.False(_confirmation.IsConfirming);
        var outcome = _confirmation.Outcome!;
        Assert.Equal(ConfirmationResult.Problems, outcome.Result);
        Assert.Equal(1, outcome.ProblemCount);
        Assert.Equal(new Mm2(0, 5000), outcome.Position);
        Assert.Equal(2, _plan.Strokes.Count);
    }

    // CA-H016-2
    [Fact]
    public void TheNextProblem_GoesThroughThePartsInPlanOrderAndStartsAgain()
    {
        _plan.PlacePoint(0, 0);
        _plan.PlacePoint(5, 0);
        _plan.FinishStroke();
        _plan.PlacePoint(0, 5);
        _plan.PlacePoint(5, 5);
        _plan.FinishStroke();
        _plan.PlacePoint(0, 9);
        _plan.PlacePoint(5, 9);
        _plan.FinishStroke();
        _evaluator.Script = (_, result) =>
        {
            result.AddPart(PlanPartClass.NotBuildable, new PlanReason("a"));
            result.AddPart(PlanPartClass.Buildable);
            result.AddPart(PlanPartClass.NotBuildable, new PlanReason("b"));
        };
        Seen();

        var visited = new[] { _confirmation.NextProblem(), _confirmation.NextProblem(), _confirmation.NextProblem() };

        Assert.Equal([new Mm2(0, 0), new Mm2(0, 9000), new Mm2(0, 0)], visited);
    }

    // Debt of the review of 016: the cursor starts again when the plan changes.
    [Fact]
    public void TheNextProblem_StartsAtTheFirstPartAgainWhenThePlanChanges()
    {
        TwoStrokes();
        _evaluator.Script = (_, result) =>
        {
            result.AddPart(PlanPartClass.NotBuildable, new PlanReason("a"));
            result.AddPart(PlanPartClass.NotBuildable, new PlanReason("b"));
        };
        Seen();
        Assert.Equal(new Mm2(0, 0), _confirmation.NextProblem());

        _plan.PlacePoint(40, 40);
        Seen();
        _plan.FinishStroke();
        Seen();

        Assert.Equal(new Mm2(0, 0), _confirmation.NextProblem());
    }

    // CA-H016-2
    [Fact]
    public void WithNoProblem_TheNextProblemGoesThroughTheWarnings_AndWithNoneAtAllIsNull()
    {
        TwoStrokes();
        _evaluator.Script = (_, result) =>
        {
            result.AddPart(PlanPartClass.Buildable);
            result.AddPart(PlanPartClass.Buildable, new PlanReason("a_warning"));
        };
        Seen();
        Assert.Equal(new Mm2(0, 5000), _confirmation.NextProblem());

        // An adjusted part is not a warning (rule 3 of the spec): nothing to go to.
        _evaluator.Script = (_, result) =>
        {
            result.AddPart(PlanPartClass.Adjusted, new PlanReason("terrain_adjusted"));
            result.AddPart(PlanPartClass.Adjusted, new PlanReason("terrain_adjusted"));
        };
        _plan.PlacePoint(30, 30);
        Seen();
        Assert.Null(_confirmation.NextProblem());

        _evaluator.Script = (_, result) =>
        {
            result.AddPart(PlanPartClass.Buildable);
            result.AddPart(PlanPartClass.Buildable);
        };
        _plan.PlacePoint(40, 40);
        Seen();

        Assert.Null(_confirmation.NextProblem());
    }

    // CA-H016-3
    [Fact]
    public void Confirming_ChecksAgainstTheLatestPublication_AndStaysConfirmingUntilTheAnswerIsTaken()
    {
        TwoStrokes();
        Seen();

        _confirmation.Confirm();

        Assert.True(_confirmation.IsConfirming);
        Assert.Equal(2, _evaluator.Calls);
        Assert.True(_revalidation.IsCalculating);
        Assert.Empty(_inbox.Submitted);
    }

    // CA-H016-3
    [Fact]
    public void AClassThatDiffers_SendsNothing_ReturnsToPlanAndMarksTheFirstDifference()
    {
        TwoStrokes();
        Seen();
        _evaluator.Script = (_, result) =>
        {
            result.AddPart(PlanPartClass.Buildable);
            result.AddPart(PlanPartClass.Adjusted, new PlanReason("terrain_adjusted"));
            result.AddCost(Work, 5);
        };

        _confirmation.Confirm();
        _confirmation.Poll();

        Assert.Empty(_inbox.Submitted);
        Assert.False(_confirmation.IsConfirming);
        var outcome = _confirmation.Outcome!;
        Assert.Equal((ConfirmationResult.Differs, 1), (outcome.Result, outcome.PartIndex));
        Assert.Equal(new Mm2(0, 5000), outcome.Position);
        Assert.Equal(2, _plan.Strokes.Count);
    }

    // CA-H016-3
    [Fact]
    public void ADifferentCode_IsADifference()
    {
        TwoStrokes();
        Seen(partReason: "a");
        _evaluator.Script = Parts(partReason: "b");

        _confirmation.Confirm();
        _confirmation.Poll();

        Assert.Equal((ConfirmationResult.Differs, 0), (_confirmation.Outcome!.Result, _confirmation.Outcome.PartIndex));
    }

    // CA-H016-3
    [Fact]
    public void ADifferentCost_IsADifferenceWithNoPart()
    {
        TwoStrokes();
        Seen();
        _evaluator.Script = Parts(cost: 99);

        _confirmation.Confirm();
        _confirmation.Poll();

        var outcome = _confirmation.Outcome!;
        Assert.Equal(ConfirmationResult.Differs, outcome.Result);
        Assert.Null(outcome.PartIndex);
        Assert.Empty(_inbox.Submitted);
    }

    // CA-H016-3
    [Fact]
    public void AViewThatWasCalculating_SendsNothing()
    {
        TwoStrokes();

        _confirmation.Confirm();
        _confirmation.Poll();

        Assert.Empty(_inbox.Submitted);
        Assert.Equal(ConfirmationResult.NotSeen, _confirmation.Outcome!.Result);
        Assert.False(_confirmation.IsConfirming);
        Assert.Equal(2, _plan.Strokes.Count);
    }

    // CA-H016-3
    [Fact]
    public void AViewInError_SendsNothing()
    {
        TwoStrokes();
        _evaluator.FailWith = new InvalidOperationException("broken");
        Seen();
        _evaluator.FailWith = null;

        _confirmation.Confirm();
        _confirmation.Poll();

        Assert.Empty(_inbox.Submitted);
        Assert.Equal(ConfirmationResult.NotSeen, _confirmation.Outcome!.Result);
    }

    // CA-H016-3
    [Fact]
    public void ARevalidationThatFails_SendsNothing()
    {
        TwoStrokes();
        Seen();
        _evaluator.FailWith = new InvalidOperationException("broken");

        _confirmation.Confirm();
        _confirmation.Poll();

        Assert.Empty(_inbox.Submitted);
        Assert.Equal(ConfirmationResult.QueryFailed, _confirmation.Outcome!.Result);
        Assert.False(_confirmation.IsConfirming);
    }

    // The deuda of 012: the same plan and version asked again with a new capture must not keep the old answer.
    [Fact]
    public void TheRevalidationIsAskedAgainEvenForTheSamePlanAndVersion()
    {
        TwoStrokes();
        Seen();
        _evaluator.Script = Parts(cost: 99);
        _confirmation.Confirm();
        _confirmation.Poll();
        Assert.Equal(ConfirmationResult.Differs, _confirmation.Outcome!.Result);
        _evaluator.Script = Parts();

        _confirmation.Confirm();
        _confirmation.Poll();

        Assert.Equal(ConfirmationResult.Sent, _confirmation.Outcome!.Result);
        Assert.Single(_inbox.Submitted);
    }

    // The player changes the plan while it is being checked.
    [Fact]
    public void APlanChangedWhileConfirming_IsNotSent()
    {
        TwoStrokes();
        Seen();
        _confirmation.Confirm();

        _plan.PlacePoint(30, 30);
        _confirmation.Poll();

        Assert.Empty(_inbox.Submitted);
        Assert.False(_confirmation.IsConfirming);
        Assert.Null(_confirmation.Outcome);
    }

    // CA-H016-4
    [Fact]
    public void WhenTheyCoincide_TheOrderIsSentWithTheFingerprint_AndThePlanLeavesTheTool()
    {
        TwoStrokes();
        Seen();

        _confirmation.Confirm();
        _confirmation.Poll();

        var command = Assert.IsType<BuildRoadCommand>(Assert.Single(_inbox.Submitted));
        Assert.Equal(2, command.Sections.Length);
        Assert.Equal((WidthMm, DirtType, RoadPlanMode.Straight, RoadProfileMode.FollowTerrain),
            (command.Sections[0].WidthMm, command.Sections[0].TypeId, command.Sections[0].PlanMode, command.Sections[0].ProfileMode));
        Assert.True(command.Fingerprint.Matches(_revalidation.Current!.Fingerprint));
        Assert.False(_plan.HasContent);
        Assert.False(_confirmation.IsConfirming);
        Assert.Equal(ConfirmationResult.Sent, _confirmation.Outcome!.Result);
        var queued = Assert.Single(_orders.Queued);
        Assert.Equal(PlanConfirmation.ToolId, queued.Label.ToolId);
        Assert.Equal(OrderState.Queued, queued.State);
    }

    // CA-H016-4: numbers inside a reason and notes are not part of what the player saw.
    [Fact]
    public void TheNumbersOfAReasonAndTheNotes_DoNotStopTheOrder()
    {
        TwoStrokes();
        _evaluator.Script = Parts(partReason: "earth_missing", reasonParameter: 3);
        Seen();
        _evaluator.Script = (plan, result) =>
        {
            Parts(partReason: "earth_missing", reasonParameter: 9)(plan, result);
            result.AddNote(new PlanReason("impassable_now", 0, 400));
        };

        _confirmation.Confirm();
        _confirmation.Poll();

        Assert.Single(_inbox.Submitted);
    }

    // CA-H016-4: finishing the stroke being drawn comes first.
    [Fact]
    public void ConfirmingWithAStrokeInProgress_FinishesItFirst()
    {
        _plan.PlacePoint(0, 0);
        _plan.PlacePoint(5, 0);
        Seen();

        _confirmation.Confirm();
        _confirmation.Poll();

        Assert.Single(_inbox.Submitted);
    }

    // CA-H016-5
    [Fact]
    public void ARejectedOrder_ReturnsItsPlanToTheToolWithTheReason()
    {
        TwoStrokes();
        Seen();
        _confirmation.Confirm();
        _confirmation.Poll();
        var ticket = Assert.Single(_orders.Queued).Ticket;

        Publish(new CommandOutcome(ticket, false, new ReasonCode(3), 0));
        _confirmation.Poll();

        Assert.Equal(2, _plan.Strokes.Count);
        Assert.Equal([new Mm2(0, 0), new Mm2(5000, 0)], _plan.Strokes[0].Points);
        var outcome = _confirmation.Outcome!;
        Assert.Equal((ConfirmationResult.Returned, new ReasonCode(3)), (outcome.Result, outcome.Reason));
    }

    // CA-H016-5
    [Fact]
    public void AWithdrawnOrder_ReturnsItsPlan()
    {
        TwoStrokes();
        Seen();
        _confirmation.Confirm();
        _confirmation.Poll();
        Assert.True(_orders.TryWithdraw(Assert.Single(_orders.Queued).Ticket));

        _confirmation.Poll();

        Assert.Equal(2, _plan.Strokes.Count);
        Assert.Equal(ConfirmationResult.Returned, _confirmation.Outcome!.Result);
    }

    // CA-H016-5
    [Fact]
    public void AnAppliedOrder_KeepsItsPlanOut_AndAnotherToolsOrderIsNotTaken()
    {
        TwoStrokes();
        Seen();
        _confirmation.Confirm();
        _confirmation.Poll();
        var ticket = Assert.Single(_orders.Queued).Ticket;
        _orders.Submit(new Order(1), new OrderLabel("wall", 1));

        Publish(new CommandOutcome(ticket, true, ReasonCode.None, 5));
        _confirmation.Poll();

        Assert.False(_plan.HasContent);
        Assert.Equal(ConfirmationResult.Sent, _confirmation.Outcome!.Result);
        Assert.Single(_orders.Queued);
    }

    // CA-H018b2b1-1: the queue holds the strokes of each order given, in order, until it leaves.
    [Fact]
    public void TheQueue_HoldsTheStrokesOfEachOrderSent_InOrder_UntilEachLeaves()
    {
        var first = ConfirmedStroke(0);
        var second = ConfirmedStroke(10);
        var tickets = _orders.Queued.Select(order => order.Ticket).ToArray();

        Assert.Equal(2, _confirmation.Queued.Count);
        Assert.Equal([first, second], _confirmation.Queued.Select(strokes => strokes[0].Points));

        Publish(new CommandOutcome(tickets[0], true, ReasonCode.None, 5));
        _confirmation.Poll();
        Assert.Equal(second, Assert.Single(_confirmation.Queued)[0].Points);

        Publish(new CommandOutcome(tickets[1], false, BuildRoadRejections.NotBuildable, 0));
        _confirmation.Poll();
        Assert.Empty(_confirmation.Queued);
        Assert.Equal(second, Assert.Single(_plan.Strokes).Points);
    }

    // CA-H018b2b1-1: the version tells the view the queue changed, and only then.
    [Fact]
    public void TheQueueVersion_ChangesWhenAnOrderJoinsOrLeaves_AndOnlyThen()
    {
        var empty = _confirmation.QueuedVersion;
        ConfirmedStroke(0);
        var joined = _confirmation.QueuedVersion;
        _confirmation.Poll();
        _plan.PlacePoint(30, 30);
        var unchanged = _confirmation.QueuedVersion;

        Publish(new CommandOutcome(Assert.Single(_orders.Queued).Ticket, true, ReasonCode.None, 5));
        _confirmation.Poll();

        Assert.NotEqual(empty, joined);
        Assert.Equal(joined, unchanged);
        Assert.NotEqual(joined, _confirmation.QueuedVersion);
    }

    // CA-H018b2b1-1: an order given while another is queued, after the first left, is a new version too.
    [Fact]
    public void TheQueueVersion_DoesNotRepeat_WhenTheQueueHasTheSameCountAgain()
    {
        ConfirmedStroke(0);
        var withFirst = _confirmation.QueuedVersion;
        Publish(new CommandOutcome(Assert.Single(_orders.Queued).Ticket, true, ReasonCode.None, 5));
        _confirmation.Poll();

        ConfirmedStroke(10);

        Assert.Single(_confirmation.Queued);
        Assert.NotEqual(withFirst, _confirmation.QueuedVersion);
    }

    // Confirms one stroke that starts at x metres; returns its points as the queue keeps them.
    private IReadOnlyList<Mm2> ConfirmedStroke(double x)
    {
        _plan.PlacePoint(x, 0);
        _plan.PlacePoint(x + 5, 0);
        _plan.FinishStroke();
        var points = _plan.Strokes[0].Points;
        Seen();
        _confirmation.Confirm();
        _confirmation.Poll();
        Assert.False(_plan.HasContent);
        return points;
    }

    private void TwoStrokes()
    {
        _plan.PlacePoint(0, 0);
        _plan.PlacePoint(5, 0);
        _plan.FinishStroke();
        _plan.PlacePoint(0, 5);
        _plan.PlacePoint(5, 5);
        _plan.FinishStroke();
    }

    // What the player sees: the preview answered for the plan and version now.
    private void Seen(string? partReason = null)
    {
        if (partReason is not null)
        {
            _evaluator.Script = Parts(partReason);
        }

        _seen.Request(PlanConfirmation.ToolId, _plan.Version, Assemble(), new PreviewCapture(new NoReaders(), 6));
        _seen.Collect();
    }

    private RoadPlan Assemble() => new RoadPlanAssembler(WidthMm, DirtType, TestStrokeLimits.Dirt).Assemble(_plan.Strokes).Plan;

    private static Action<RoadPlan, PlanEvaluation> Parts(
        string? partReason = null, int cost = 5, int reasonParameter = 0) => (_, result) =>
    {
        var reasons = partReason is null ? [] : new[] { new PlanReason(partReason, reasonParameter) };
        result.AddPart(PlanPartClass.Buildable, reasons);
        result.AddPart(PlanPartClass.Buildable);
        result.AddCost(Work, cost);
    };

    private void Publish(params CommandOutcome[] outcomes)
    {
        var registry = ViewFakes.Registry((in PublishContext _, PublicationWriter writer) =>
        {
            foreach (var outcome in outcomes)
            {
                writer.AddEvent(in outcome);
            }
        });
        registry.Publish(ViewFakes.ContextOf(1));
        var publication = ViewFakes.Take(registry.View);
        _orders.Read(publication);
        registry.View.Release(publication);
    }

    private readonly record struct Order(int Value);

    private sealed class ScriptedEvaluator : IPlanEvaluator<RoadPlan>
    {
        public int Calls { get; private set; }

        public Exception? FailWith { get; set; }

        public Action<RoadPlan, PlanEvaluation> Script { get; set; } = Parts();

        public void Evaluate(in RoadPlan plan, IWorldReaders world, PlanEvaluation result)
        {
            Calls++;
            if (FailWith is not null)
            {
                throw FailWith;
            }

            Script(plan, result);
        }
    }

    private sealed class FakeInbox : IPlayerCommandInbox
    {
        public List<object> Submitted { get; } = [];

        public int QueuedCount => Submitted.Count;

        public CommandTicket Submit<TCommand>(in TCommand command)
            where TCommand : struct
        {
            Submitted.Add(command);
            return new CommandTicket(CommandOrigin.Player, default, Submitted.Count);
        }

        public IPlayerCommandBatch BeginBatch() => throw new NotSupportedException();

        public bool TryWithdraw(CommandTicket ticket) => true;
    }

    private sealed class NoReaders : IWorldReaders
    {
        public IRoadNetworkReader Roads => throw new NotSupportedException();

        public ITerrainReader Terrain => throw new NotSupportedException();
    }
}
