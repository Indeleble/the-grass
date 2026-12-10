using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>
/// Service of water, food and rest, and the scale k (story necesidades-006: CA-06, CA-07, CA-15, CA-16,
/// CA-17, CA-89, CA-90 and CA-96). The values are those of data/; resources are a double.
/// </summary>
public sealed class NeedServiceTests
{
    private const int Water = 0;
    private const int Food = 1;
    private const int Rest = 2;
    private const int StepsPerHour = 60;

    private static readonly SettlerId Settler = new(1);
    private static readonly ContentSet Content = DataFolderTests.LoadBaseGame();
    private static readonly NeedsDefinition Needs = Typed<NeedsDefinition>(NeedsDefinitionValidator.NeedsName);
    private static readonly Ratio NoScale = new(1, 1);

    // 6.0875: natural days of one day of the game with the 15 days per season of the base game.
    private static readonly Ratio CalendarFactor = new Calendar(60, 15, 6 * 3600).Factor;

    [Fact]
    public void Serve_AnAdultWithSixtyOfWater_DrinksOneAndAQuarterLitresAndEndsFull()
    {
        var supply = new RecordingSupply();
        var service = ServiceWith(supply, NoScale);

        service.Serve(Settler, Water, Number("60"));

        Assert.Equal([new NeedConsumption(Settler, Water, Number("1.25"))], supply.Consumed);
        Assert.Equal(Number("100"), service.Served(Water, Number("60"), supply.Consumed[0].Amount));
    }

    [Theory]
    [InlineData("70", "0.9375", "100")]
    [InlineData("40", "1", "72")]
    public void Serve_Food_ConsumesUpToTheCapAndRisesInProportion(string level, string kg, string after)
    {
        var supply = new RecordingSupply();
        var service = ServiceWith(supply, NoScale);

        service.Serve(Settler, Food, Number(level));

        Assert.Equal(Number(kg), Assert.Single(supply.Consumed).Amount);
        Assert.Equal(Number(after), service.Served(Food, Number(level), supply.Consumed[0].Amount));
    }

    [Theory]
    [InlineData("70", "5.70703125", "100")]
    [InlineData("40", "6.0875", "72")]
    public void Serve_FoodWithTheCalendarFactor_RetiresKTimesAndRisesAsWithoutIt(string level, string kg, string after)
    {
        var supply = new RecordingSupply();
        var service = ServiceWith(supply, CalendarFactor);

        service.Serve(Settler, Food, Number(level));

        Assert.Equal(Number(kg), Assert.Single(supply.Consumed).Amount);
        Assert.Equal(Number(after), service.Served(Food, Number(level), supply.Consumed[0].Amount));
    }

    [Fact]
    public void NaturalAmount_AtTheCapOfDrinking_IsTheCap()
    {
        var service = ServiceWith(new RecordingSupply(), NoScale);

        Assert.Equal(Number("1.5"), service.NaturalAmount(Water, Number("0")));
        Assert.Equal(Number("1.5"), service.NaturalAmount(Water, Number("52")));
    }

    [Theory]
    [InlineData(Water)]
    [InlineData(Food)]
    public void Serve_ALevelThatIsFull_SendsNothing(int need)
    {
        var supply = new RecordingSupply();

        ServiceWith(supply, CalendarFactor).Serve(Settler, need, Number("100"));

        Assert.Empty(supply.Consumed);
    }

    [Theory]
    [InlineData("0", "40")]
    [InlineData("0.5", "56")]
    [InlineData("100", "100")]
    public void Served_WithWhatTheScarcityLeft_RisesInProportionAndNeverAboveFull(string kg, string after)
    {
        var service = ServiceWith(new RecordingSupply(), NoScale);

        Assert.Equal(Number(after), service.Served(Food, Number("40"), Number(kg)));
    }

    [Fact]
    public void NaturalAmount_ForRest_IsRejectedBecauseItIsNotServed()
    {
        var service = ServiceWith(new RecordingSupply(), NoScale);

        Assert.Throws<ArgumentException>(() => service.NaturalAmount(Rest, Number("50")));
    }

    [Fact]
    public void Slept_EightHoursWithAPlace_FillsRestWithoutPassingAHundred()
    {
        Assert.Equal(Number("100"), AfterSleeping(Number("36"), 8, hasHousing: true));
    }

    [Fact]
    public void Slept_AfterArrivingFourHoursLate_EndsAtSeventy()
    {
        var wear = WearOfAnAdult();
        var level = Number("36");
        for (var step = 0; step < 4 * StepsPerHour; step++)
        {
            level = wear.Worn(Rest, level, Settler, asleep: false);
        }

        Assert.Equal(Number("70"), AfterSleeping(level, 4, hasHousing: true));
    }

    [Fact]
    public void Slept_EightHoursWithoutAPlace_RecoversSixTenths()
    {
        Assert.Equal(Number("96"), AfterSleeping(Number("36"), 8, hasHousing: false));
    }

    [Fact]
    public void FoodOfTwelveAdults_WithTheCalendarFactor_Lasts30DaysAndRunsOutAroundDay31()
    {
        var run = Feed(CalendarFactor, stockKg: "3287.25", days: 40);

        // 12 adults x 1.5 kg x 6.0875, once in regime (the first and last days are partial).
        foreach (var eaten in run.EatenByDay.Skip(1).Take(27))
        {
            Assert.InRange(ToDecimal(eaten), 109.575m * 0.99m, 109.575m * 1.01m);
        }

        Assert.InRange(run.DayTheFoodRanOut, 30, 31);
    }

    [Fact]
    public void FoodOfTwelveAdults_WithoutTheCalendarFactor_RunsOutTheSameDay()
    {
        var scaled = Feed(CalendarFactor, stockKg: "3287.25", days: 40);
        var natural = Feed(NoScale, stockKg: "540", days: 40);

        Assert.Equal(scaled.DayTheFoodRanOut, natural.DayTheFoodRanOut);
    }

    [Fact]
    public void Feed_TwiceTheSameColony_EatsExactlyTheSame()
    {
        Assert.Equal(
            Feed(CalendarFactor, stockKg: "3287.25", days: 10).EatenByDay,
            Feed(CalendarFactor, stockKg: "3287.25", days: 10).EatenByDay);
    }

    [Fact]
    public void InitialStocks_ApplyTheCalendarFactorOnce()
    {
        var scale = new FlowScale(CalendarFactor);
        var food = Needs.Needs[Food];

        // 30 days x 12 settlers x 24 h x wear per hour / points per kg: 540 natural kg.
        var naturalKg = new Ratio(
            30 * 12 * 24 * food.WearPerHour.Numerator * food.PointsPerUnit.Denominator,
            food.WearPerHour.Denominator * food.PointsPerUnit.Numerator);

        Assert.Equal(Number("540"), naturalKg);
        Assert.Equal(Number("3287.25"), scale.ToWorldFlow(naturalKg));
        Assert.Equal(Number("6.0875"), scale.ToWorldFlow(Number("1")));
        Assert.Equal(Number("540"), scale.ToNatural(Number("3287.25")));
    }

    private static Ratio Number(string text) => Ratio.ParseDecimal(text);

    private static decimal ToDecimal(Ratio value) => value.Numerator / (decimal)value.Denominator;

    private static NeedService ServiceWith(IServiceSupply supply, Ratio factor) =>
        new(Needs, new FlowScale(factor), supply, new Ratio(1, StepsPerHour));

    private static Ratio AfterSleeping(Ratio level, int hours, bool hasHousing)
    {
        var service = ServiceWith(new RecordingSupply(), NoScale);
        for (var step = 0; step < hours * StepsPerHour; step++)
        {
            level = service.Slept(level, hasHousing);
        }

        return level;
    }

    // A colony of 12 adults that eats at 07:00, 13:00 and 20:00 from a single stock, in steps of one hour.
    // The hours of the loop count from 06:00, the start of a game, so those are the hours 1, 7 and 14.
    private static (List<Ratio> EatenByDay, int DayTheFoodRanOut) Feed(Ratio factor, string stockKg, int days)
    {
        var granary = new Granary(Number(stockKg));
        var service = new NeedService(Needs, new FlowScale(factor), granary, new Ratio(1, 1));
        var wear = WearOfAnAdult(new Ratio(1, 1));
        var levels = Enumerable.Repeat(Needs.InitialLevel, 12).ToArray();
        var eatenByDay = new List<Ratio>();
        var ranOut = 0;
        for (var day = 1; day <= days; day++)
        {
            var before = granary.Stock;
            for (var hour = 0; hour < 24; hour++)
            {
                Live(levels, hour, service, wear, granary);
            }

            eatenByDay.Add(Subtract(before, granary.Stock));
            if (ranOut == 0 && granary.Stock.Numerator == 0)
            {
                ranOut = day;
            }
        }

        return (eatenByDay, ranOut);
    }

    private static void Live(Ratio[] levels, int hour, NeedService service, NeedsWear wear, Granary granary)
    {
        for (var settler = 0; settler < levels.Length; settler++)
        {
            var id = new SettlerId(settler + 1);
            levels[settler] = wear.Worn(Food, levels[settler], id, asleep: false);
            if (hour is 1 or 7 or 14 && levels[settler] <= Needs.Needs[Food].ServiceThreshold)
            {
                service.Serve(id, Food, levels[settler]);
                levels[settler] = service.Served(Food, levels[settler], granary.TakeGranted());
            }
        }
    }

    private static Ratio Subtract(Ratio first, Ratio second) => new(
        checked((first.Numerator * second.Denominator) - (second.Numerator * first.Denominator)),
        checked(first.Denominator * second.Denominator));

    private static T Typed<T>(string name) => ((IContentTable<T>)Content.Tables[name]).Get(0);

    private static NeedsWear WearOfAnAdult(Ratio? stepHours = null) => new(
        Needs,
        new LifeStageResolver(Typed<LifecycleDefinition>(LifecycleBinding.Name), new NoDecline()),
        new Adults(),
        stepHours ?? new Ratio(1, StepsPerHour));

    private sealed class RecordingSupply : IServiceSupply
    {
        public List<NeedConsumption> Consumed { get; } = [];

        public void Consume(in NeedConsumption consumption) => Consumed.Add(consumption);
    }

    // Grants what is left when there is not enough (rule 29: partial service).
    private sealed class Granary(Ratio stock) : IServiceSupply
    {
        private Ratio _granted;

        public Ratio Stock { get; private set; } = stock;

        public void Consume(in NeedConsumption consumption)
        {
            _granted = consumption.Amount < Stock ? consumption.Amount : Stock;
            Stock = Subtract(Stock, _granted);
        }

        public Ratio TakeGranted()
        {
            var granted = _granted;
            _granted = default;
            return granted;
        }
    }

    private sealed class Adults : ISettlerAgeSource
    {
        public Ratio AgeYearsOf(SettlerId settler) => Number("30");
    }

    private sealed class NoDecline : IDeclineAges
    {
        public Ratio DeclineStartAgeYears { get; } = Number("46");

        public Ratio StrongDeclineAgeYears { get; } = Number("56");
    }
}
