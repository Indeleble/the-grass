using System.Collections.Immutable;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Story herramientas-de-trazado 086: the plan of the terrain tool is a value.
public sealed class TerraformingPlanTests
{
    // CA-H086-1
    [Fact]
    public void Equals_TwoPlansWithTheSameValuesInDifferentArrays_AreEqual()
    {
        var plan = Dig(new Mm2(0, 0), new Mm2(10_000, 0));
        var copy = Dig(new Mm2(0, 0), new Mm2(10_000, 0));

        Assert.Equal(plan, copy);
        Assert.Equal(plan.GetHashCode(), copy.GetHashCode());
    }

    [Fact]
    public void Equals_PlansThatDifferInAStrokePointOrInTheLevel_AreNotEqual()
    {
        var plan = Dig(new Mm2(0, 0), new Mm2(10_000, 0));

        Assert.NotEqual(plan, Dig(new Mm2(0, 0), new Mm2(10_000, 1)));
        Assert.NotEqual(plan, plan with { Level = plan.Level + 1 });
        Assert.NotEqual(plan, plan with { Strokes = plan.Strokes.Add([new Mm2(0, 0)]) });
    }

    [Fact]
    public void Equals_AFreeWallDiffersByMaterialAndHeight()
    {
        var wall = new TerraformingPlan(
            TerraformingAction.FreeWall, TerraformingForm.Line, [[new Mm2(0, 0), new Mm2(4_000, 0)]], 0, 0, 2, 3000);

        Assert.NotEqual(wall, wall with { WallMaterial = 1 });
        Assert.NotEqual(wall, wall with { WallHeight = 1 });
        Assert.Equal(TerraformingForm.Line, wall.Form);
    }

    private static TerraformingPlan Dig(Mm2 from, Mm2 to) => new(
        TerraformingAction.Excavate, TerraformingForm.Line, [[from, to]], 2_000, 500);
}
