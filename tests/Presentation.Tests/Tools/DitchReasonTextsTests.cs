using System.Linq;
using System.Reflection;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Presentation.Tools;
using TheGrass.Simulation.HydraulicWorks;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>Story obras-hidraulicas 015c: the texts of the ditch tool, in both languages.</summary>
public class DitchReasonTextsTests
{
    // Read from the class, so a reason added later cannot be left without a text.
    public static TheoryData<string, string> ReasonsAndLanguages
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var code in Codes)
            {
                data.Add(code, "en");
                data.Add(code, "es");
            }

            return data;
        }
    }

    private static string[] Codes =>
    [
        .. typeof(DitchReasons).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!),
    ];

    [Fact]
    public void TheReasonsAreTwenty() => Assert.Equal(20, Codes.Length);

    [Theory]
    [MemberData(nameof(ReasonsAndLanguages))]
    public void EveryDitchReason_HasItsText(string code, string language) =>
        Assert.False(string.IsNullOrWhiteSpace(TextOf(language, $"tools.ditch_reason.{code}")));

    [Theory]
    [InlineData("en", "Draw the line a little differently")]
    [InlineData("es", "Mueve un poco el trazo")]
    public void TheMismatchOfFaces_SaysToMoveTheStrokeALittle(string language, string advice) =>
        Assert.Contains(advice, TextOf(language, $"tools.ditch_reason.{DitchReasons.FacesMismatch}") ?? string.Empty);

    // Stockpiles are not drawn: the text is all that says what is in the way and what to do.
    [Theory]
    [InlineData("en", "stockpile of dug earth", "Draw the ditch beside it")]
    [InlineData("es", "acopio de tierra excavada", "Traza la acequia por al lado")]
    public void TheStockpileInTheWay_SaysWhatItIsAndWhatToDo(string language, string what, string advice)
    {
        var text = DitchRejectionTexts.Of(DitchReasons.FaceInStockpile);

        Assert.Equal("tools.ditch_reason.ditch_face_in_stockpile", text.Value);
        Assert.Contains(what, TextOf(language, text.Value) ?? string.Empty);
        Assert.Contains(advice, TextOf(language, text.Value) ?? string.Empty);
    }

    [Theory]
    [InlineData("en", "stockpile")]
    [InlineData("es", "acopio")]
    public void TheRoadOrBuildingInTheWay_DoesNotNameTheStockpile(string language, string stockpile) =>
        Assert.DoesNotContain(stockpile, TextOf(language, $"tools.ditch_reason.{DitchReasons.FaceOccupied}"));

    // Not a reason of the owner: an order that changes nothing is never sent.
    [Theory]
    [InlineData("en", "The plan digs no new ditch")]
    [InlineData("es", "El plano no excava ninguna acequia nueva")]
    public void ThePlanThatChangesNothing_HasItsText(string language, string text) =>
        Assert.Equal(text, TextOf(language, "tools.ditch_reason.plan_changes_nothing"));

    [Theory]
    [InlineData("en", "Ditch")]
    [InlineData("es", "Acequia")]
    public void TheSubToolOfDitches_HasItsName(string language, string name) =>
        Assert.Equal(name, TextOf(language, "tools.sub.ditch"));

    private static string? TextOf(string language, string key) =>
        LocaleData.Base().Translated[language].SingleOrDefault(entry => entry.Key == key)?.Text;
}
