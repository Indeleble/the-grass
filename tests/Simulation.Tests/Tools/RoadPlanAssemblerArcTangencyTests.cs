using System.Linq;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using TheGrass.Simulation.Tests.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Tools;

/// <summary>Story tools 051b: an oblique leg between a fillet and a tangent arc stays tangent to the arc.</summary>
public class RoadPlanAssemblerArcTangencyTests
{
    private const int Width = 2_000;

    // What is left of the leg after the fillet: a few millimetres, or metres. The leg goes (3, 4)/5 and the arc leaves
    // along it, a quarter of a turn of 10 m of radius.
    [Theory]
    [InlineData(1_505, 3)]
    [InlineData(5_000, 4)]
    public void AnObliqueLegBeforeATangentArc_IsNotRejectedByTheMinimumRadius(int legMm, int sections)
    {
        var limits = ((IRoadRulesReader)RoadRulesOfData.Rules).StrokeLimitsOf(0);
        var click = new Mm2(20_000 + (legMm * 3 / 5), legMm * 4 / 5);
        var stroke = new PlanStroke(
            [new(0, 0), new(20_000, 0), click, new(click.X + 14_000, click.Z + 2_000)],
            new Anchor[4],
            [default, default, new PlanSpan(new Primitive(2_929))]);

        var plan = new RoadPlanAssembler(Width, 0, limits).Assemble([stroke]).Plan;

        // Short of the spacing of nodes, what is left of the leg goes in the section of the fillet.
        Assert.Equal(sections, plan.Sections.Length);
        var reasons = Enumerable.Range(0, plan.Sections.Length)
            .SelectMany(i => RoadPlanLimits.ReasonsOf(plan, plan, i, RoadRulesOfData.Rules));
        Assert.DoesNotContain(reasons, reason => reason.Reason.Code == RoadPlanReasons.MinRadius);
    }
}
