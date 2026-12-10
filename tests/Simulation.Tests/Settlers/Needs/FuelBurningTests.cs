using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Content;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Content;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Settlers.Lifecycle;
using TheGrass.Simulation.Settlers.Needs;
using TheGrass.Simulation.Tests.Content;
using TheGrass.Simulation.Time;
using Xunit;

namespace TheGrass.Simulation.Tests.Settlers.Needs;

/// <summary>
/// Burning of fuel, night fire and ash (story necesidades-007: CA-11, CA-32, CA-33, CA-47, CA-65, CA-72,
/// CA-73, CA-74, CA-76, CA-91 and CA-93). Values are those of data/; resources are a double.
/// </summary>
public sealed class FuelBurningTests
{
    private const int Warmth = 3;
    private const int SecondsPerHour = 3600;
    private const int StepSeconds = 60;
    private const int StepsPerDay = 24 * SecondsPerHour / StepSeconds;
    private const int StartSecond = 6 * SecondsPerHour;

    private static readonly SettlerId Settler = new(1);
    private static readonly Mm2 Pile = new(8000, 16000);
    private static readonly ContentSet Content = DataFolderTests.LoadBaseGame();
    private static readonly NeedsDefinition Needs = Typed<NeedsDefinition>(NeedsDefinitionValidator.NeedsName);
    private static readonly DaySchedule Schedule =
        DaySchedule.FromDefinition(Typed<ScheduleDefinition>(NeedsDefinitionValidator.ScheduleName));

    private static readonly Ratio NoScale = new(1, 1);
    private static readonly Ratio CalendarFactor = new Calendar(60, 15, 6 * 3600).Factor;

    private static FuelDefinition Firewood => Needs.Burning.Fuels.Single(fuel => fuel.ResourceId == "firewood");

    // CA-11
    [Theory]
    [InlineData("40", "100")]
    [InlineData("39.9", "99.9")]
    [InlineData("10", "70")]
    public void Burn_FromThisLevel_TakesTheCapAndLeavesItsAshInTheSameRequest(string level, string after)
    {
        var stock = new Woodshed();
        var burning = BurningWith(stock, NoScale);
        var warmth = new WarmthStatus(Number(level), Number("0"));

        burning.Burn(new BurnSite(Settler, Firewood, Pile), warmth);

        var burn = Assert.Single(stock.Burns);
        Assert.Equal(new FuelBurn(Settler, "firewood", Number("0.01"), "ash", Number("0.0002"), Pile), burn);
        Assert.Equal(new WarmthStatus(Number(after), Number("0")), burning.Burnt(Firewood, warmth, burn.Fuel));
    }

    [Fact]
    public void Burn_WithNothingToCover_SendsNothing()
    {
        var stock = new Woodshed();

        BurningWith(stock, CalendarFactor).Burn(
            new BurnSite(Settler, Firewood, Pile), new WarmthStatus(Number("100"), Number("0")));

        Assert.Empty(stock.Burns);
    }

    [Fact]
    public void Burn_WithTheCalendarFactor_RetiresKTimesAndRisesAsWithoutIt()
    {
        var stock = new Woodshed();
        var burning = BurningWith(stock, CalendarFactor);
        var warmth = new WarmthStatus(Number("40"), Number("0"));

        burning.Burn(new BurnSite(Settler, Firewood, Pile), warmth);

        var burn = Assert.Single(stock.Burns);
        Assert.Equal(Number("0.060875"), burn.Fuel);
        Assert.Equal(Number("0.0012175"), burn.Ash);
        Assert.Equal(Number("100"), burning.Burnt(Firewood, warmth, burn.Fuel).Level);
    }

    // CA-47
    [Fact]
    public void Burn_AModFuelOfTwiceThePoints_TakesHalfTheVolume()
    {
        var modFuel = new FuelDefinition("mod_coal", Number("12000"));
        var stock = new Woodshed();
        var burning = BurningWith(stock, NoScale);
        var warmth = new WarmthStatus(Number("40"), Number("0"));

        burning.Burn(new BurnSite(Settler, modFuel, Pile), warmth);

        Assert.Equal(Number("0.005"), Assert.Single(stock.Burns).Fuel);
        Assert.Equal(Number("100"), burning.Burnt(modFuel, warmth, stock.Burns[0].Fuel).Level);
    }

    [Fact]
    public void Burnt_WithLessThanAsked_RisesInProportionAndKeepsThePending()
    {
        var burning = BurningWith(new Woodshed(), NoScale);
        var warmth = new WarmthStatus(Number("40"), Number("33.6"));

        Assert.Equal(
            new WarmthStatus(Number("70"), Number("33.6")), burning.Burnt(Firewood, warmth, Number("0.005")));
    }

    // CA-72 and CA-73
    [Theory]
    [InlineData("3", "100", "33.6", "0.0056")]
    [InlineData("-10", "40", "96", "0.01 0.01 0.006")]
    public void NightFire_InTheEvening_IsPaidBeforeSleeping(string celsius, string level, string pending, string burns)
    {
        var fire = FireWith(celsius);
        var stock = new Woodshed();
        var burning = BurningWith(stock, NoScale);
        var warmth = new WarmthStatus(
            Number(level), fire.PendingAtStartOf(Slot("evening"), Settler, hasPlace: true));
        Assert.Equal(Number(pending), warmth.Pending);

        // The wear of the evening is off: the level only moves with what is burnt.
        for (var burnt = 0; burnt < 10 && fire.ServesAt(20 * SecondsPerHour, warmth); burnt++)
        {
            burning.Burn(new BurnSite(Settler, Firewood, Pile), warmth);
            warmth = burning.Burnt(Firewood, warmth, stock.Burns[^1].Fuel);
        }

        Assert.Equal(burns.Split(' ').Select(Number), stock.Burns.Select(burn => burn.Fuel));
        Assert.Equal(new WarmthStatus(Number("100"), Number("0")), warmth);
    }

    [Theory]
    [InlineData("morning")]
    [InlineData("midday")]
    [InlineData("night")]
    public void PendingAtStartOf_ASlotThatIsNotTheLastWarmOneBeforeSleep_IsZero(string slot)
    {
        Assert.Equal(Number("0"), FireWith("3").PendingAtStartOf(Slot(slot), Settler, hasPlace: true));
    }

    // A mod schedule may let the sleep cover warmth too: the slot before it is still the last one awake.
    [Fact]
    public void PendingAtStartOf_BeforeASleepThatCoversWarmthToo_IsStillPaid()
    {
        var slots = Schedule.Slots
            .Select(slot => slot.TextId == "night" ? slot with { Covers = ["rest", "warmth"] } : slot)
            .ToList();
        var fire = new NightFire(Needs, Warmth, new DaySchedule(slots), new SameCold(Number("3")));

        Assert.Equal(Number("33.6"), fire.PendingAtStartOf(Slot("evening"), Settler, hasPlace: true));
    }

    [Fact]
    public void PendingAtStartOf_TheEveningWithoutAPlace_IsHalfAsMuchAgain()
    {
        Assert.Equal(Number("50.4"), FireWith("3").PendingAtStartOf(Slot("evening"), Settler, hasPlace: false));
    }

    // CA-72: asleep the warmth does not go down, with or without fuel.
    [Fact]
    public void Colony_AsleepWithoutFuel_KeepsItsWarmth()
    {
        var colony = new Colony(1, "3", NoScale, stockM3: "0");
        colony.Run(16 * SecondsPerHour / StepSeconds);
        var atBedtime = colony.Levels.Single();

        colony.Run(8 * SecondsPerHour / StepSeconds);

        Assert.Equal(atBedtime, colony.Levels.Single());
    }

    // CA-65
    [Theory]
    [InlineData(7 * SecondsPerHour + (20 * StepSeconds), true)]
    [InlineData(7 * SecondsPerHour + (30 * StepSeconds), false)]
    public void ServesAt_AfterAServiceThatLeftTheLevelLow_OnlyWhileTheSlotIsOpen(int second, bool repeats)
    {
        var fire = FireWith("3");
        var burning = BurningWith(new Woodshed(), NoScale);
        var afterFirst = burning.Burnt(Firewood, new WarmthStatus(Number("10"), Number("0")), Number("0.01"));

        Assert.Equal(Number("70"), afterFirst.Level);
        Assert.Equal(repeats, fire.ServesAt(second, afterFirst));
        Assert.Equal(Number("0.005"), burning.NaturalAmount(Firewood, afterFirst));
    }

    // CA-74
    [Theory]
    [InlineData("10")]
    [InlineData("12")]
    public void Colony_WithoutCold_BurnsNothingInADay(string celsius)
    {
        var colony = new Colony(1, celsius, NoScale);

        colony.Run(StepsPerDay);

        Assert.Empty(colony.Stock.Burns);
        Assert.Equal(Number("100"), colony.Levels.Single());
    }

    // CA-32 and CA-33
    [Theory]
    [InlineData(true, "3.024")]
    [InlineData(false, "4.536")]
    public void Colony_TwelveSettlersFifteenNights_BurnTheWarmthOfEveryHour(bool hasPlace, string expected)
    {
        var colony = new Colony(12, "3", NoScale, hasPlace);

        colony.Run(15 * StepsPerDay);

        Assert.Equal(Number(expected), Add(colony.Stock.FuelOut, colony.DeficitAsFuel(Firewood)));
        Assert.Equal(Multiply(colony.Stock.FuelOut, Number("0.02")), colony.Stock.AshInPiles);
    }

    // CA-91
    [Fact]
    public void Colony_OneDayWithTheCalendarFactor_RetiresKTimesAndKeepsTheSameLevels()
    {
        var scaled = new Colony(1, "3", CalendarFactor);
        var natural = new Colony(1, "3", NoScale);
        scaled.Run(StepsPerDay);
        natural.Run(StepsPerDay);
        var before = scaled.Stock.FuelOut;

        scaled.Run(StepsPerDay);
        natural.Run(StepsPerDay);

        var day = Subtract(scaled.Stock.FuelOut, before);
        Assert.Equal(Multiply(Number("0.0168"), CalendarFactor), day);
        Assert.Equal(Multiply(scaled.Stock.FuelOut, Number("0.02")), scaled.Stock.AshInPiles);
        Assert.Equal(natural.Levels, scaled.Levels);
    }

    // CA-93: the masses belong to the catalogue of resources, which does not exist yet: 600 kg/m³ for both.
    [Fact]
    public void Burn_OneCubicMetreInBurns_ConservesTheMass()
    {
        var stock = new Woodshed();
        var burning = BurningWith(stock, NoScale);

        for (var burn = 0; burn < 100; burn++)
        {
            burning.Burn(new BurnSite(Settler, Firewood, Pile), new WarmthStatus(Number("0"), Number("0")));
        }

        var massPerCubicMetre = Number("600");
        var ashKg = Multiply(stock.AshInPiles, massPerCubicMetre);
        var fuelKg = Multiply(stock.FuelOut, massPerCubicMetre);
        Assert.Equal(Number("1"), stock.FuelOut);
        Assert.Equal(Number("0.02"), stock.AshInPiles);
        Assert.Equal(Number("12"), ashKg);
        Assert.Equal(Number("588"), Subtract(fuelKg, ashKg));
    }

    // CA-76
    [Fact]
    public void Colony_TwelveWithoutAPlaceWithACubicMetre_NeverRunsOutOfWarmthInFiveDays()
    {
        var colony = new Colony(12, "6.2", NoScale, hasPlace: false, stockM3: "1");

        colony.Run(5 * StepsPerDay);

        Assert.Equal(Number("0.8208"), Add(colony.Stock.FuelOut, colony.DeficitAsFuel(Firewood)));
        Assert.Equal(0, colony.FirstStepAtZero);
    }

    [Fact]
    public void Colony_TwelveWithoutAPlaceAndNoFuel_ReachZeroOnTheSecondEvening()
    {
        var colony = new Colony(12, "6.2", NoScale, hasPlace: false, stockM3: "0");

        colony.Run(2 * StepsPerDay);

        Assert.Equal(2235, colony.FirstStepAtZero);
        Assert.All(colony.Levels, level => Assert.Equal(Number("0"), level));
    }

    [Fact]
    public void Colony_TwiceTheSame_BurnsExactlyTheSame()
    {
        var first = new Colony(3, "-2", CalendarFactor);
        var second = new Colony(3, "-2", CalendarFactor);

        first.Run(3 * StepsPerDay);
        second.Run(3 * StepsPerDay);

        Assert.Equal(first.Stock.Burns, second.Stock.Burns);
        Assert.Equal(first.Levels, second.Levels);
    }

    // ParseDecimal takes no sign.
    private static Ratio Number(string text) =>
        text.StartsWith('-')
            ? Subtract(new Ratio(0, 1), Ratio.ParseDecimal(text.AsSpan(1)))
            : Ratio.ParseDecimal(text);

    private static Ratio Add(Ratio first, Ratio second) => Reduced(
        ((Int128)first.Numerator * second.Denominator) + ((Int128)second.Numerator * first.Denominator),
        (Int128)first.Denominator * second.Denominator);

    private static Ratio Subtract(Ratio first, Ratio second) =>
        Add(first, new Ratio(-second.Numerator, second.Denominator));

    private static Ratio Multiply(Ratio first, Ratio second) => Reduced(
        (Int128)first.Numerator * second.Numerator, (Int128)first.Denominator * second.Denominator);

    private static Ratio Reduced(Int128 numerator, Int128 denominator)
    {
        var (a, b) = (Int128.Abs(numerator), denominator);
        while (b != 0)
        {
            (a, b) = (b, a % b);
        }

        return new Ratio(checked((long)(numerator / a)), checked((long)(denominator / a)));
    }

    private static T Typed<T>(string name) => ((IContentTable<T>)Content.Tables[name]).Get(0);

    private static ScheduleSlot Slot(string id) => Schedule.Slots.Single(slot => slot.TextId == id);

    private static NightFire FireWith(string celsius) => new(Needs, Warmth, Schedule, new SameCold(Number(celsius)));

    private static FuelBurning BurningWith(IFuelBurnSupply supply, Ratio factor) =>
        new(Needs, new FlowScale(factor), supply);

    private sealed class SameCold(Ratio celsius) : IHomeColdSource
    {
        public Ratio HomeMinimumCelsiusOf(SettlerId settler) => celsius;
    }

    // The owner of the stock: fuel leaves it, ash goes to a loose pile and never counts as stock.
    private sealed class Woodshed(Ratio? stock = null) : IFuelBurnSupply
    {
        private Ratio? _left = stock;

        public List<FuelBurn> Burns { get; } = [];

        public Ratio FuelOut { get; private set; } = new(0, 1);

        public Ratio AshInPiles { get; private set; } = new(0, 1);

        // What the last burn really took: less than asked when the stock was scarce.
        public Ratio Granted { get; private set; }

        public void Burn(in FuelBurn burn)
        {
            Granted = _left is { } left && left < burn.Fuel ? left : burn.Fuel;
            if (_left is { } before)
            {
                _left = Subtract(before, Granted);
            }

            Burns.Add(burn);
            FuelOut = Add(FuelOut, Granted);
            // The ash of the request, in proportion to what was granted.
            var share = Multiply(Granted, new Ratio(burn.Fuel.Denominator, burn.Fuel.Numerator));
            AshInPiles = Add(AshInPiles, Multiply(burn.Ash, share));
        }
    }

    // Settlers that stay by the fuel and serve their warmth as the schedule lets them, in steps of a minute.
    private sealed class Colony
    {
        private readonly FuelBurning _burning;
        private readonly NightFire _fire;
        private readonly WarmthWear _wear;
        private readonly Ratio _cold;
        private readonly bool _hasPlace;
        private readonly WarmthStatus[] _warmth;
        private readonly int[] _serviceStepsLeft;
        private readonly int _serviceSteps;
        private int _step;

        public Colony(int settlers, string celsius, Ratio factor, bool hasPlace = true, string? stockM3 = null)
        {
            var source = new SameCold(Number(celsius));
            Stock = new Woodshed(stockM3 is null ? null : Number(stockM3));
            _burning = BurningWith(Stock, factor);
            _fire = new NightFire(Needs, Warmth, Schedule, source);
            _wear = new WarmthWear(Needs, source, new Ratio(StepSeconds, SecondsPerHour));
            _cold = _wear.ColdOfTheDay(Settler);
            _hasPlace = hasPlace;
            _warmth = [.. Enumerable.Repeat(new WarmthStatus(Needs.InitialLevel, Number("0")), settlers)];
            _serviceStepsLeft = new int[settlers];
            var hours = Needs.Needs[Warmth].ServiceDurationHours;
            _serviceSteps = (int)(hours.Numerator * SecondsPerHour / (hours.Denominator * StepSeconds));
        }

        public Woodshed Stock { get; }

        public IEnumerable<Ratio> Levels => _warmth.Select(warmth => warmth.Level);

        public int FirstStepAtZero { get; private set; }

        public Ratio DeficitAsFuel(FuelDefinition fuel) => Levels.Aggregate(
            new Ratio(0, 1),
            (sum, level) => Add(sum, Multiply(
                Subtract(Needs.InitialLevel, level),
                new Ratio(fuel.WarmthPointsPerUnit.Denominator, fuel.WarmthPointsPerUnit.Numerator))));

        public void Run(int steps)
        {
            for (var done = 0; done < steps; done++)
            {
                var start = (StartSecond + (_step * StepSeconds)) % DaySchedule.DaySeconds;
                _step++;
                for (var settler = 0; settler < _warmth.Length; settler++)
                {
                    Live(settler, start);
                }
            }
        }

        private void Live(int settler, int start)
        {
            var id = new SettlerId(settler + 1);
            var slot = Schedule.SlotAt(start);
            var warmth = _warmth[settler];
            if (start == slot.StartSecond)
            {
                warmth = warmth with { Pending = _fire.PendingAtStartOf(slot, id, _hasPlace) };
            }

            var asleep = slot.Activity == SlotActivity.Sleep;
            warmth = warmth with { Level = _wear.Worn(warmth.Level, _cold, _hasPlace, asleep) };
            if (_serviceStepsLeft[settler] == 0 && _fire.ServesAt(start, warmth))
            {
                _serviceStepsLeft[settler] = _serviceSteps;
            }

            if (_serviceStepsLeft[settler] > 0 && --_serviceStepsLeft[settler] == 0)
            {
                warmth = Burn(id, warmth);
                var end = (start + StepSeconds) % DaySchedule.DaySeconds;
                _serviceStepsLeft[settler] = _fire.ServesAt(end, warmth) ? _serviceSteps : 0;
            }

            _warmth[settler] = warmth;
            if (FirstStepAtZero == 0 && warmth.Level.Numerator == 0)
            {
                FirstStepAtZero = _step;
            }
        }

        private WarmthStatus Burn(SettlerId settler, WarmthStatus warmth)
        {
            var burns = Stock.Burns.Count;
            _burning.Burn(new BurnSite(settler, Firewood, Pile), warmth);
            return Stock.Burns.Count == burns ? warmth : _burning.Burnt(Firewood, warmth, Stock.Granted);
        }
    }
}
