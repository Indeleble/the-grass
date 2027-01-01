using System.Linq;
using TheGrass.Simulation.HydraulicWorks;
using Xunit;

namespace TheGrass.Simulation.Tests.Preview;

/// <summary>Story obras-hidraulicas 057: a plan confirmed and not applied yet counts as earlier traces do.</summary>
public sealed partial class DitchPlanEvaluatorTests
{
    [Fact]
    public void Evaluate_ContinuingAQueuedDitch_IsAsIfBothWereOnePlan()
    {
        var world = new World();
        var first = FlatTrace(Middle(), LevelDepth);
        var second = FlatTrace(EastOfTheMiddle(), DepthUnits);
        var together = world.EvaluatePlan(first, second);

        var after = world.EvaluateAfter(world.EvaluatePlan(first), second);

        var alone = Assert.Single(after.Traces);
        Assert.Equal(together.Traces[1].Levels, alone.Levels);
        Assert.Equal(OldBed, alone.Levels[0].Bed.Units);
        Assert.Equal(together.Traces[1].Order!.Value.Pins, alone.Order!.Value.Pins);
        Assert.Single(after.Command!.Value.Traces);
    }

    [Fact]
    public void Evaluate_OverAFaceOfAQueuedDitch_SaysItHasOne()
    {
        var world = new World();
        var queued = world.EvaluatePlan(FlatTrace(Middle(), LevelDepth));

        var preview = world.EvaluateAfter(queued, FlatTrace(LongEast(), DepthUnits) with { Stroke = Middle() });

        Assert.Equal(DitchReasons.FaceHasChannel, Assert.Single(Assert.Single(preview.Traces).Findings).Reason);
        Assert.Null(preview.Command);
    }
}
