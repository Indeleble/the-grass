using System.Collections.Immutable;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using Xunit;

namespace TheGrass.Simulation.Tests.World.Terraforming;

// Stories herramientas-de-trazado 086 and 099: the plan of the terrain tool is a value, with a size per stroke.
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
    public void Equals_PlansThatDifferInAStrokePointOrInTheNumberOfStrokes_AreNotEqual()
    {
        var plan = Dig(new Mm2(0, 0), new Mm2(10_000, 0));

        Assert.NotEqual(plan, Dig(new Mm2(0, 0), new Mm2(10_000, 1)));
        Assert.NotEqual(plan, plan with { Strokes = plan.Strokes.Add(new([new Mm2(0, 0)], 2_000, 500)) });
    }

    // CA-H099-1
    [Theory]
    [InlineData(4_000, 500)]
    [InlineData(2_000, 501)]
    public void Equals_PlansThatDifferInTheWidthOrTheLevelOfOneStroke_AreNotEqualNorIsTheirHash(int widthMm, int level)
    {
        var plan = TwoStrokes(2_000, 500);

        Assert.NotEqual(plan, TwoStrokes(widthMm, level));
        Assert.NotEqual(plan.GetHashCode(), TwoStrokes(widthMm, level).GetHashCode());
    }

    // CA-H099-1
    [Fact]
    public void Equals_PlansEqualStrokeByStroke_AreEqualAndSoIsTheirHash()
    {
        Assert.Equal(TwoStrokes(4_000, 1_000), TwoStrokes(4_000, 1_000));
        Assert.Equal(TwoStrokes(4_000, 1_000).GetHashCode(), TwoStrokes(4_000, 1_000).GetHashCode());
    }

    [Fact]
    public void Equals_AFreeWallDiffersByMaterialAndHeight()
    {
        var wall = new TerraformingPlan(
            TerraformingAction.FreeWall, TerraformingForm.Line, [new([new Mm2(0, 0), new Mm2(4_000, 0)], 0, 0)], 2, 3000);

        Assert.NotEqual(wall, wall with { WallMaterial = 1 });
        Assert.NotEqual(wall, wall with { WallHeight = 1 });
        Assert.Equal(TerraformingForm.Line, wall.Form);
    }

    private static TerraformingPlan Dig(Mm2 from, Mm2 to) => new(
        TerraformingAction.Excavate, TerraformingForm.Line, [new([from, to], 2_000, 500)]);

    // The first stroke is always the same; the size is that of the second.
    private static TerraformingPlan TwoStrokes(int widthMm, int level) => new(
        TerraformingAction.Excavate,
        TerraformingForm.Line,
        [
            new([new Mm2(0, 0), new Mm2(10_000, 0)], 2_000, 500),
            new([new Mm2(0, 20_000), new Mm2(10_000, 20_000)], widthMm, level),
        ]);
}
