using System.Linq;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story caminos 029g: the reasons of a footbridge have their own texts, in both languages.</summary>
public class FootbridgeReasonTextsTests
{
    // Named one by one: the class also has the ids of a cost and of a note, which are no reasons.
    public static TheoryData<string, string, string> Reasons => new()
    {
        {
            FootbridgePlan.DeckClearance,
            "There is not enough headroom between the road and the footbridge",
            "No queda altura para pasar entre el camino y la pasarela"
        },
        {
            FootbridgePlan.SpanOverRoad,
            "The road is too wide to span without a pillar",
            "El camino es demasiado ancho para salvarlo sin un pilar"
        },
        { FootbridgePlan.PierOnRoad, "A pillar would stand on a road", "Un pilar quedaría en medio de un camino" },
        {
            FootbridgePlan.CrossesPier,
            "The road runs through a footbridge pillar",
            "El camino pasa por un pilar de la pasarela"
        },
        {
            FootbridgePlan.DeckOverBuilding,
            "A footbridge cannot cross over a building",
            "Una pasarela no puede pasar sobre un edificio"
        },
        {
            FootbridgePlan.DeckOverStockpile,
            "A footbridge cannot cross over a stockpile",
            "Una pasarela no puede pasar sobre un acopio"
        },
        {
            FootbridgePlan.JunctionOnDeck,
            "A road can only join a footbridge at its ends",
            "Un camino solo puede unirse a una pasarela en sus extremos"
        },
        { FootbridgePlan.PillarTooTall, "A pillar would be too tall", "Un pilar sería demasiado alto" },
        { FootbridgePlan.DeckCutsTerrain, "The ground cuts through the deck", "El terreno atraviesa el tablero" },
    };

    [Theory]
    [MemberData(nameof(Reasons))]
    public void AFootbridgeReason_IsMarkedWithItsOwnKey(string code, string english, string spanish)
    {
        var plan = new ToolPlan(100);
        plan.PlacePoint(0, 0);
        plan.PlacePoint(10, 0);
        plan.FinishStroke();
        var model = new PlanMarkModel(plan);
        var evaluation = new PlanEvaluation();
        evaluation.AddPart(PlanPartClass.NotBuildable, new PlanReason(code));

        model.Show(PreviewResult.Success("plan", plan.Version, 0, evaluation));

        Assert.Equal($"tools.reason.{code}", model.Marks[0].Texts[1].Value);
        Assert.Equal(english, TextOf("en", code));
        Assert.Equal(spanish, TextOf("es", code));
    }

    private static string? TextOf(string language, string code) => LocaleData.Base().Translated[language]
        .SingleOrDefault(entry => entry.Key == $"tools.reason.{code}")?.Text;
}
