using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TheGrass.Presentation.Tests.Text;
using TheGrass.Simulation.Roads;
using Xunit;

namespace TheGrass.Presentation.Tests.Tools;

/// <summary>CA-H018a-4: the roads tool says why a part is what it is, in text, in both languages.</summary>
public class RoadToolInputReasonTextsTests
{
    private static readonly string[] Languages = ["en", "es"];

    public static TheoryData<string> ReasonCodes
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var code in CodesOfTheEvaluator())
            {
                data.Add(code);
            }

            return data;
        }
    }

    public static TheoryData<string> PartClasses => ["buildable", "adjusted", "not_buildable"];

    [Fact]
    public void TheEvaluator_HasReasonCodesToCover()
    {
        Assert.NotEmpty(CodesOfTheEvaluator());
    }

    [Theory]
    [MemberData(nameof(ReasonCodes))]
    public void EveryReasonCodeOfTheEvaluator_HasATextInEachLanguage(string code)
    {
        AssertHasText($"tools.reason.{code}");
    }

    [Theory]
    [MemberData(nameof(PartClasses))]
    public void EveryClassOfAPart_HasATextInEachLanguage(string partClass)
    {
        AssertHasText($"tools.class.{partClass}");
    }

    private static IEnumerable<string> CodesOfTheEvaluator() =>
        typeof(RoadPlanReasons)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!);

    private static void AssertHasText(string key)
    {
        var data = LocaleData.Base();

        foreach (var language in Languages)
        {
            var text = data.Translated[language].SingleOrDefault(entry => entry.Key == key)?.Text;

            Assert.False(string.IsNullOrWhiteSpace(text), $"'{key}' has no text in '{language}'.");
        }
    }
}
