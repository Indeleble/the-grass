using System.Collections.Generic;
using TheGrass.Presentation.Input;
using TheGrass.Presentation.Tools;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

public partial class RoadToolFeedTests
{
    public enum Way
    {
        Button,
        Enter,
        SecondClick,
    }

    // CA-H085-3: the three ways of confirming a road end in the same outcome, and the view flies to its first section.
    [Theory]
    [InlineData(Way.Button)]
    [InlineData(Way.Enter)]
    [InlineData(Way.SecondClick)]
    public void ARoadInRed_ConfirmedEitherWay_FliesToItsFirstSection(Way way)
    {
        var selector = new ToolSelector(_plan, new ToolPlan(1000), RoadToolInputTests.Profiles());
        selector.Select(ToolKind.Roads);
        var input = new RoadToolInput(
            selector,
            _plan,
            _ => new(0, 0, 0),
            (_, _) => new MagnetResult(default, default, MagnetTarget.None) { OnLastPoint = true });
        input.ConfirmRequested += _feed.Confirm;
        var flights = new List<(double X, double Z)>();
        var view = new ProblemView((x, z) => flights.Add((x, z)));
        AnsweredPlan();

        switch (way)
        {
            case Way.Button:
                _feed.Confirm();
                break;
            case Way.Enter:
                input.Confirm();
                break;
            default:
                input.Click(new ScreenPoint(0, 0), doubleClick: false);
                break;
        }

        _feed.Frame(toolOpen: true);
        view.Frame(_feed.Outcome);

        var start = _plan.Strokes[0].Points[0];
        Assert.Equal([(start.X / 1000.0, start.Z / 1000.0)], flights);
    }
}
