using System.Linq;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story caminos 042c, CA-H042c-4: a road too short to come down from a footbridge says so.</summary>
public class PlanMarkShortAccessTextTests
{
    [Theory]
    [InlineData(3_733, "tools.reason.access_too_short")]
    [InlineData(0, "tools.reason.access_off_ground")]
    public void TheShortAccess_AsksForALongerRoad_OnlyIfALengthWouldDo(int neededMm, string expected)
    {
        var plan = new ToolPlan(100);
        plan.PlacePoint(0, 0);
        plan.PlacePoint(10, 0);
        plan.FinishStroke();
        var model = new PlanMarkModel(plan);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(
            PlanPartClass.NotBuildable, new PlanReason(RoadPlanReasons.AccessTooShort, 3_000, neededMm));

        model.Show(PreviewResult.Success("plan", plan.Version, 0, evaluation));

        Assert.Equal(expected, model.Marks[0].Texts[1].Value);
    }

    [Theory]
    [InlineData("en", "access_too_short", "The road is too short to join the footbridge to the ground: make it longer")]
    [InlineData(
        "es", "access_too_short", "El camino es demasiado corto para unir la pasarela con el suelo: alárgalo")]
    [InlineData("en", "access_off_ground", "The ground falls away too fast: the road cannot reach it this way")]
    [InlineData(
        "es", "access_off_ground", "El terreno baja demasiado deprisa: por aquí el camino no llega al suelo")]
    public void TheShortAccess_HasItsTexts(string language, string reason, string expected)
    {
        var entry = LocaleData.Base().Translated[language]
            .SingleOrDefault(entry => entry.Key == $"tools.reason.{reason}");

        Assert.Equal(expected, entry?.Text);
    }
}
