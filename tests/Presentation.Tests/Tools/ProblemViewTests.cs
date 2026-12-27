using System;
using System.Collections.Generic;
using TheGrass.Presentation.Camera;
using TheGrass.Presentation.Tests.Camera;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 085: a confirmation turned down takes the view to the problem.</summary>
public sealed class ProblemViewTests
{
    private readonly List<(double X, double Z)> _flights = [];
    private readonly ProblemView _view;

    public ProblemViewTests() => _view = new ProblemView((x, z) => _flights.Add((x, z)));

    private static ConfirmationOutcome InRed(Mm2? position) =>
        new(ConfirmationResult.Problems, 3) { ProblemCount = 1, Position = position };

    // CA-H085-1
    [Fact]
    public void AProblemWithAPosition_FliesThere_InMetresOfTheMap()
    {
        _view.Frame(InRed(new Mm2(40_000, 41_500)));

        Assert.Equal([(40.0, 41.5)], _flights);
    }

    // CA-H085-1: the flight is the camera's own.
    [Fact]
    public void WithARig_ThePivotEndsOnTheProblem()
    {
        var rig = new CameraRig(
            CameraFixtures.Initial,
            new CameraConstraints(
                CameraFixtures.Initial, CameraFixtures.Relief(1000, (_, _) => 0), new DryGround(), 1000),
            viewAspect: 16.0 / 9,
            CameraRig.NewGame(CameraFixtures.Initial, 500, 500));
        var view = new ProblemView((x, z) => rig.FlyTo(x, z, reduceMotion: false));

        view.Frame(InRed(new Mm2(40_000, 41_000)));
        for (var frame = 0; frame < 120; frame++)
        {
            rig.Update(CameraMoves.None, 0, TimeSpan.FromMilliseconds(16));
        }

        Assert.Equal(40, rig.Desired.PivotX, 3);
        Assert.Equal(41, rig.Desired.PivotZ, 3);
    }

    // CA-H085-2
    [Fact]
    public void TheSameOutcomeInLaterFrames_DoesNotFlyAgain()
    {
        var outcome = InRed(new Mm2(40_000, 41_000));

        _view.Frame(outcome);
        _view.Frame(outcome);
        _view.Frame(outcome);

        Assert.Single(_flights);
    }

    // CA-H085-2: closing the tool hides the outcome; opening it again is not a new confirmation.
    [Fact]
    public void AnOutcomeHiddenAndShownAgain_DoesNotFlyAgain()
    {
        var outcome = InRed(new Mm2(40_000, 41_000));

        _view.Frame(outcome);
        _view.Frame(null);
        _view.Frame(outcome);

        Assert.Single(_flights);
    }

    // CA-H085-2: a second confirmation of the same plan gives an equal outcome, and it flies.
    [Fact]
    public void ConfirmingAgain_FliesAgain()
    {
        _view.Frame(InRed(new Mm2(40_000, 41_000)));
        _view.Frame(InRed(new Mm2(40_000, 41_000)));

        Assert.Equal(2, _flights.Count);
    }

    // CA-H085-4: tools rule 4, "Revalidation" (CA-15 and CA-17b): the view goes to the first difference.
    [Fact]
    public void APlanThatDiffers_FliesToTheFirstDifference()
    {
        _view.Frame(new ConfirmationOutcome(ConfirmationResult.Differs, 3) { Position = new Mm2(40_000, 41_500) });

        Assert.Equal([(40.0, 41.5)], _flights);
    }

    // CA-H085-4
    [Theory]
    [InlineData(ConfirmationResult.Sent)]
    [InlineData(ConfirmationResult.NotSeen)]
    [InlineData(ConfirmationResult.QueryFailed)]
    [InlineData(ConfirmationResult.Returned)]
    public void AnotherResult_DoesNotMoveTheView(ConfirmationResult result)
    {
        _view.Frame(new ConfirmationOutcome(result, 3) { Position = new Mm2(40_000, 41_000) });

        Assert.Empty(_flights);
    }

    // CA-H085-4
    [Fact]
    public void WithNoPositionOrNoOutcome_TheViewDoesNotMove()
    {
        _view.Frame(null);
        _view.Frame(InRed(position: null));

        Assert.Empty(_flights);
    }

    // CA-H085-3: the trench, with the button and with Enter.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ATrenchInRed_FliesToItsStroke(bool withEnter)
    {
        var game = new TerrainHarness { Order = TerrainHarness.Answer(WorkOrderRejections.OverlapsWorkOrder) };
        var feed = new TerrainToolFeed(game.View, game.Controller);
        var input = new RoadToolInput(
            game.Selector, game.Plan, _ => null, target: new DrawingTarget(ToolKind.Terrain, [SubTool.Excavate]));
        input.ConfirmRequested += feed.Confirm;
        game.Publish();
        game.Draw();
        game.Controller.Frame();
        feed.Frame(toolOpen: true);

        if (withEnter)
        {
            input.Confirm();
        }
        else
        {
            feed.Confirm();
        }

        feed.Frame(toolOpen: true);
        _view.Frame(feed.Outcome);

        Assert.Equal([(40.0, 41.0)], _flights);
    }
}
