using System.Collections.Generic;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Lifecycle;

public class ConceptionChanceTests
{
    // Steps of 60 seconds from 06:00: the first day closes after 18 hours and each later one 24 hours after.
    private const long FirstDayClose = 1_080;
    private const long SecondDayClose = FirstDayClose + 1_440;

    private static readonly Calendar Calendar = new(60, 15, 6 * 3_600);

    // The tables of data/settlers/lifecycle, with a rate of 0.45 a year.
    private static readonly List<AgePoint> Female = Table((16, 0), (18, 1), (35, 1), (45, 0));
    private static readonly List<AgePoint> Male = Table((16, 0), (18, 1), (50, 1), (65, 0));

    // CA-25: 0.45 / 60 on a whole day, times the fertility of the woman.
    [Theory]
    [InlineData("25", 3, 400)] // 0.0075
    [InlineData("17", 3, 800)] // 0.00375
    [InlineData("36", 27, 4_000)] // 0.00675
    [InlineData("45", 0, 1)]
    [InlineData("50", 0, 1)]
    [InlineData("16", 0, 1)]
    [InlineData("10", 0, 1)]
    public void Daily_WithAFullyFertileMan_FollowsTheAgeOfTheWoman(string womanAge, long numerator, long denominator)
    {
        Assert.Equal(new Ratio(numerator, denominator), WholeDay(Woman(womanAge), Man("30")));
    }

    // CA-92: the fertility of the man scales the chance; 57.5 is half way down his table.
    [Theory]
    [InlineData("57.5", 3, 800)]
    [InlineData("17", 3, 800)] // F5 interpolates his table too: half fertile at 17, not zero
    [InlineData("16", 0, 1)]
    [InlineData("10", 0, 1)]
    [InlineData("65", 0, 1)]
    [InlineData("80", 0, 1)]
    public void Daily_WithAFullyFertileWoman_FollowsTheAgeOfTheMan(string manAge, long numerator, long denominator)
    {
        Assert.Equal(new Ratio(numerator, denominator), WholeDay(Woman("25"), Man(manAge)));
    }

    [Fact]
    public void Daily_WithBothPartlyFertile_MultipliesTheThreeFactors()
    {
        // 0.0075 × 0.9 × 0.5
        Assert.Equal(new Ratio(27, 8_000), WholeDay(Woman("36"), Man("57.5")));
    }

    // The pair is walked by its lower id, which may be the man.
    [Fact]
    public void Daily_DoesNotDependOnTheOrderOfThePair()
    {
        Assert.Equal(WholeDay(Woman("36"), Man("57.5")), WholeDay(Man("57.5"), Woman("36")));
    }

    // CA-29 (formula): only a woman and a man conceive.
    [Theory]
    [InlineData(Sex.Female)]
    [InlineData(Sex.Male)]
    public void Daily_WithTwoOfTheSameSex_IsZero(Sex sex)
    {
        Assert.Equal(new Ratio(0, 1), WholeDay(Aged(sex, "25"), Aged(sex, "30")));
    }

    // CA-50 (conception): the partial first day of a 06:00 start is worth three quarters of a day.
    [Theory]
    [InlineData(FirstDayClose, 9, 1_600)] // 0.005625
    [InlineData(SecondDayClose, 3, 400)]
    public void Daily_FollowsTheLengthOfTheDay(long completedSteps, long numerator, long denominator)
    {
        var day = ClosingDay.Of(Calendar, completedSteps);

        var chance = Chance(new Ratio(9, 20)).Daily(Woman("25"), Man("30"), new Ratio(0, 1), day.NaturalDays);

        Assert.Equal(new Ratio(numerator, denominator), chance);
    }

    [Fact]
    public void Daily_ReadsTheAgesAtTheGivenCounter()
    {
        // Born so that she is 16 at counter 0: one mean year later she is 17 and half fertile.
        var chance = Chance(new Ratio(9, 20))
            .Daily(Woman("16"), Man("30"), new Ratio(1_461, 4), Calendar.Factor);

        Assert.Equal(new Ratio(3, 800), chance);
    }

    [Fact]
    public void Daily_WithARateAboveOnePerDay_IsAtMostOne()
    {
        var chance = Chance(new Ratio(1_000, 1))
            .Daily(Woman("25"), Man("30"), new Ratio(0, 1), Calendar.Factor);

        Assert.Equal(new Ratio(1, 1), chance);
    }

    // F5 says zero outside the table, even if a mod's table does not end in zero.
    [Theory]
    [InlineData("19", 0, 1)]
    [InlineData("20", 1, 2)]
    [InlineData("30", 1, 1)]
    [InlineData("31", 0, 1)]
    public void At_OutsideATableThatDoesNotEndInZero_IsZero(string age, long numerator, long denominator)
    {
        IReadOnlyList<AgePoint> table = [new(new Ratio(20, 1), new Ratio(1, 2)), new(new Ratio(30, 1), new Ratio(1, 1))];

        Assert.Equal(new Ratio(numerator, denominator), FertilityTable.At(table, Ratio.ParseDecimal(age)));
    }

    private static Ratio WholeDay(SettlerRecord first, SettlerRecord second) =>
        Chance(new Ratio(9, 20)).Daily(first, second, new Ratio(0, 1), Calendar.Factor);

    private static ConceptionChance Chance(Ratio ratePerYear) => new(new LifecycleDefinition(
        [], default, default, [], null!, default, null!,
        new ConceptionRules(ratePerYear, new Ratio(274, 1), new Ratio(1, 2)), Female, Male, default, null!, null!, MortalityFreeUntilAgeYears: default));

    private static SettlerRecord Woman(string age) => Aged(Sex.Female, age);

    private static SettlerRecord Man(string age) => Aged(Sex.Male, age);

    // The age given is the one at counter 0: the birth lies that many mean years (1461 / 4 days) before it.
    private static SettlerRecord Aged(Sex sex, string ageYears)
    {
        var age = Ratio.ParseDecimal(ageYears);
        var birth = new Ratio(-age.Numerator * 1_461, age.Denominator * 4);
        return new SettlerRecord(
            new SettlerId(sex == Sex.Female ? 1 : 2),
            sex,
            Orientation.Heterosexual,
            default,
            birth,
            default,
            default,
            default,
            LifecycleState.Alive,
            default);
    }

    private static List<AgePoint> Table(params (long Age, long Fertility)[] points)
    {
        var table = new List<AgePoint>();
        foreach (var (age, fertility) in points)
        {
            table.Add(new AgePoint(new Ratio(age, 1), new Ratio(fertility, 1)));
        }

        return table;
    }
}
