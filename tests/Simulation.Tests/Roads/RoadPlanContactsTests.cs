using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Simulation.Tests.Roads;

// The check of the plans of story herramientas-de-trazado 079, on plans whose contacts are plain to see.
public sealed class RoadPlanContactsTests
{
    private static RoadPlanRules Rules => RoadRulesOfData.Rules;

    private static int Path => Rules.Types[0].MinWidthMm;

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(100, 0)]
    public void StrokesSideBySide_TouchUnderTheirWidth(int moreThanTheWidthMm, int contacts)
    {
        var apart = Path + moreThanTheWidthMm;

        Assert.Equal(contacts, ContactsOf([0, 1], Line(new(0, 0), new(20_000, 0)), Line(new(0, apart), new(20_000, apart))));
    }

    [Fact]
    public void StrokesThatCross_ShareTheirNode() =>
        Assert.Equal(0, ContactsOf([0, 1], Line(new(0, 0), new(20_000, 0)), Line(new(10_000, -10_000), new(10_000, 10_000))));

    // They cross at the end of the first, and part more slowly than any junction lets them.
    [Fact]
    public void StrokesThatCrossAndGoOnSideBySide_Touch() =>
        Assert.Equal(1, ContactsOf([0, 1], Line(new(0, 0), new(20_000, 0)), Line(new(0, 0), new(20_000, 1_000))));

    [Fact]
    public void StrokeThatComesBackBesideItself_TouchesItself() =>
        Assert.Equal(1, ContactsOf([0], Hook));

    // It passes 1 m from its own start, in one section, and so without a node there.
    private static RoadPlanSection Hook => new(
        new Stroke(
            [new(new Mm2(0, 0)), new(new Mm2(20_000, 0)), new(new Mm2(20_000, 9_000)), new(new Mm2(10_000, 1_000)), new(new Mm2(0, 9_000))],
            [default, default, default, default]),
        Path);

    private static int ContactsOf(int[] strokeOf, params RoadPlanSection[] sections) =>
        RoadPlanContacts.AwayFromANode(new([.. sections]), strokeOf, new RoadTestNetwork(), Rules).Count;

    private static RoadPlanSection Line(Mm2 from, Mm2 to) => new(new Stroke([new(from), new(to)], [new Primitive(0)]), Path);
}
