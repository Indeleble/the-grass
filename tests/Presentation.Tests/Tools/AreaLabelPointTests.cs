using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story tools 089b: the reason of an area is written over the area, not on one of its sides.</summary>
public class AreaLabelPointTests
{
    private readonly TrenchMarks _marks = new(new GridShape(64, 64, 32));

    [Fact]
    public void ARectangle_IsLabelledAtItsCentre()
    {
        var mark = MarkOfArea(At(10, 10), At(30, 10), At(30, 20), At(10, 20));

        Assert.Equal(new Vector2(20, 15), mark.LabelMetres);
    }

    [Fact]
    public void AConcaveArea_IsLabelledInsideIt()
    {
        Mm2[] u = [At(10, 10), At(16, 10), At(16, 30), At(24, 30), At(24, 10), At(30, 10), At(30, 36), At(10, 36)];

        AssertLabelledInside(u);
    }

    [Fact]
    public void ACrossedArea_IsLabelledInsideOneOfItsParts()
    {
        AssertLabelledInside([At(10, 10), At(30, 30), At(30, 10), At(10, 30)]);
    }

    // The sides walk a square and then a square within it: by the even-odd rule the inner one is a hole.
    [Fact]
    public void AnAreaWithAHole_IsLabelledOutsideTheHole()
    {
        Mm2[] holed =
        [
            At(10, 10), At(40, 10), At(40, 40), At(10, 40), At(10, 10),
            At(20, 20), At(30, 20), At(30, 30), At(20, 30), At(20, 20),
        ];

        AssertLabelledInside(holed);
    }

    [Fact]
    public void TheAreaTheGhostHides_KeepsItsLabelPoint()
    {
        var plan = AreaPlan(At(10, 10), At(30, 10), At(30, 20), At(10, 20));

        var mark = Assert.Single(_marks.Of(plan, null, withoutPiecesOf: 0).Marks);

        Assert.Equal(new Vector2(20, 15), mark.LabelMetres);
    }

    // A trench is labelled on its middle line, which the drawing already knows.
    [Fact]
    public void ATrench_HasNoLabelPointOfItsOwn()
    {
        var plan = AreaPlan(At(10, 10), At(30, 10)) with { Form = TerraformingForm.Line };

        Assert.Null(Assert.Single(_marks.Of(plan, null).Marks).LabelMetres);
    }

    private void AssertLabelledInside(Mm2[] area)
    {
        var point = MarkOfArea(area).LabelMetres;

        Assert.NotNull(point);
        Assert.True(IsCovered(area, point.Value), $"{point} is not inside the area");
    }

    private PlanMark MarkOfArea(params Mm2[] area) => Assert.Single(_marks.Of(AreaPlan(area), null).Marks);

    private static TerraformingPlan AreaPlan(params Mm2[] points) =>
        new(TerraformingAction.Fill, TerraformingForm.Area, [new TerraformingStroke([.. points], 0, 0)]);

    private static Mm2 At(int x, int z) => new(x * 1_000, z * 1_000);

    // The even-odd rule on the traced sides, apart from the code under test.
    private static bool IsCovered(Mm2[] area, Vector2 point)
    {
        var sides = area.Select((from, at) => (From: from, To: area[(at + 1) % area.Length]));
        return sides.Count(side =>
        {
            var (ax, az, bx, bz) = (side.From.X / 1000f, side.From.Z / 1000f, side.To.X / 1000f, side.To.Z / 1000f);
            return (az > point.Y) != (bz > point.Y) && point.X < ax + ((point.Y - az) * (bx - ax) / (bz - az));
        }) % 2 == 1;
    }
}
