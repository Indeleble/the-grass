using System;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Time;

namespace TheGrass.Simulation.Water;

/// <summary>The time a step of the river stands for.</summary>
/// <param name="CalendarFactor">Natural days that one day of the game is worth; it scales the base flow only.</param>
/// <param name="WorldStepSeconds">Length of the step.</param>
public readonly record struct RiverClock(Ratio CalendarFactor, int WorldStepSeconds);

/// <summary>The water the river brings into the valley, step by step (hydrology F1 and rule 3).</summary>
public sealed class RiverInflow
{
    // Universal constant: a cubic metre is 10 000 tenths of a litre.
    private const long TenthsOfLitrePerM3 = 10_000;

    private static readonly Season[] Seasons = Enum.GetValues<Season>();
    private static readonly YearType[] YearTypes = Enum.GetValues<YearType>();

    private readonly FloodPeak _peak;
    private readonly IYearTypeSource _years;

    // Every amount of a step is a whole number of parts of this unit of 0.1 L, so that one remainder
    // serves all seasons and years.
    private readonly Ratio _part;
    private readonly long[] _baseParts;
    private readonly long[] _peakParts;
    private RationalAccumulator _accumulator;

    public RiverInflow(
        HydrologyInflowParameters inflow, FloodPeak peak, RiverClock clock, IYearTypeSource years)
    {
        ArgumentNullException.ThrowIfNull(inflow);
        ArgumentNullException.ThrowIfNull(peak);
        ArgumentNullException.ThrowIfNull(years);

        _peak = peak;
        _years = years;

        var baseUnits = (from season in Seasons
                         from year in YearTypes
                         select UnitsOfAStep(
                             FlowOf(inflow, season), FactorOf(inflow, season, year), clock.CalendarFactor, clock))
            .ToArray();

        // The peak is in real figures: the calendar factor does not scale it.
        var peakUnits = YearTypes
            .Select(year => UnitsOfAStep(
                inflow.SpringM3PerS, FactorOf(inflow, Season.Spring, year), peak.InflowFactor, clock))
            .ToArray();

        var parts = baseUnits.Concat(peakUnits).Aggregate(1L, (common, units) => Lcm(common, units.Denominator));
        _part = new Ratio(1, parts);
        _baseParts = [.. baseUnits.Select(units => InParts(units, parts))];
        _peakParts = [.. peakUnits.Select(units => InParts(units, parts))];
    }

    /// <summary>Fraction of a unit still owed. Part of the state of the water.</summary>
    public long Remainder => _accumulator.Remainder;

    /// <summary>Continues from a <see cref="Remainder"/> read before, with the same data.</summary>
    public void Restore(long remainder) => _accumulator = new RationalAccumulator(remainder, _part);

    /// <summary>The water of the step that starts at <paramref name="date"/>.</summary>
    public WaterVolume TakeStep(WorldDate date)
    {
        var year = (int)_years.CurrentYearType;
        var parts = _baseParts[((int)date.Season * YearTypes.Length) + year];
        if (_peak.Includes(date))
        {
            parts = checked(parts + _peakParts[year]);
        }

        return new WaterVolume(_accumulator.Take(parts, _part));
    }

    // flow (m3/s) x year factor x scale x length of the step, in tenths of a litre.
    private static Ratio UnitsOfAStep(Ratio flow, Ratio factor, Ratio scale, RiverClock clock) => new(
        checked(flow.Numerator * factor.Numerator * scale.Numerator * clock.WorldStepSeconds * TenthsOfLitrePerM3),
        checked(flow.Denominator * factor.Denominator * scale.Denominator));

    private static Ratio FlowOf(HydrologyInflowParameters inflow, Season season) => season switch
    {
        Season.Spring => inflow.SpringM3PerS,
        Season.Summer => inflow.SummerM3PerS,
        Season.Autumn => inflow.AutumnM3PerS,
        Season.Winter => inflow.WinterM3PerS,
        _ => throw new ArgumentOutOfRangeException(nameof(season), season, "Unknown season."),
    };

    // F1: a dry year also stops the river in summer.
    private static Ratio FactorOf(HydrologyInflowParameters inflow, Season season, YearType year) => year switch
    {
        YearType.Normal => new Ratio(1, 1),
        YearType.Dry => season == Season.Summer ? default : inflow.DryYearFactor,
        YearType.Wet => inflow.WetYearFactor,
        _ => throw new ArgumentOutOfRangeException(nameof(year), year, "Unknown year type."),
    };

    // The reduced a/b has for numerator a divided by the greatest common divisor of both.
    private static long Lcm(long first, long second) => checked(new Ratio(first, second).Numerator * second);

    private static long InParts(Ratio units, long parts) => checked(units.Numerator * (parts / units.Denominator));
}
