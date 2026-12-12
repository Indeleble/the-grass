using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>What the profile gives a cell: its height in metres, its form and its terrace level (0 outside).</summary>
/// <param name="Clearance">
/// On the ground that takes noise, how far the cell is from the nearest band that must stay exact.
/// </param>
/// <param name="CrossSlope">
/// On a scarp that runs askew to the axis, how much the ground rises per metre along it.
/// </param>
internal readonly record struct ProfileSample(
    double Height, ValleyForm Form, int Level, double Clearance = 0, double CrossSlope = 0);

/// <summary>
/// The cross-section of the valley, by bands of distance to its axis, over the height of the valley at that
/// point of the axis (rules 3 and 4; ADR-0009 D4). From the bed out: dry bed, floodplain, then a scarp and a
/// terrace per level, hillside and plateau.
/// </summary>
internal sealed class ValleyProfile
{
    // The largest slope of 10t^3 - 15t^4 + 6t^5, which shapes the hillside: a mathematical constant.
    private const double EaseSteepness = 1.875;

    private readonly MapSkeleton _skeleton;
    private readonly ValleyParameters _valley;
    private readonly double _channelDepth;
    private readonly double _transition;
    private readonly double _noiseRamp;
    private readonly double _scarpTangent;
    private readonly double _drainTangent;
    private readonly double _hillsideRise;
    private readonly bool _outerIsPositive;

    public ValleyProfile(MapSkeleton skeleton, MapGenerationData data)
    {
        _skeleton = skeleton;
        _valley = data.Valley;
        _channelDepth = data.River.ChannelDepthM;
        _transition = data.TechnicalShape.FloodplainTransitionM;
        _noiseRamp = data.TechnicalShape.NoiseMaskRampM;
        _scarpTangent = Tangent(data.TechnicalShape.TargetScarpSlopeDeg);
        _drainTangent = Tangent(data.Valley.MinDrainageSlopeDeg);
        _hillsideRise = data.Valley.MinHillsideWidthM * _scarpTangent / EaseSteepness;
        _outerIsPositive = !BendsToPositive(skeleton.Axis);
    }

    /// <summary>The side of the axis that is the outer bank of the start curve.</summary>
    public bool OuterIsPositive => _outerIsPositive;

    /// <summary>On the outer bank, how far from the axis the first scarp reaches its terrace.</summary>
    public double FirstScarpTop(double abscissa)
    {
        var bed = _valley.DryBedWidthM / 2;
        var floodplain = FloodplainWidth(new Projection(bed, abscissa, _outerIsPositive));
        var foot = Math.Min(_valley.FloodplainHeightAboveChannelM, _channelDepth + (floodplain * _scarpTangent));
        var top = _valley.FloodplainHeightAboveChannelM + _valley.TerraceStepHeightM;
        return bed + floodplain + ((top - foot) / _scarpTangent);
    }

    /// <summary>On the outer bank, how far from the axis the hillside begins.</summary>
    public double HillsideStart(double abscissa)
    {
        var distance = FirstScarpTop(abscissa);
        while (At(new Projection(distance, abscissa, _outerIsPositive)).Form < ValleyForm.Hillside)
        {
            distance += GridResolve.CellSizeMm / 1000.0;
        }

        return distance;
    }

    /// <summary>
    /// Whether the floodplain here is narrower than the noise needs to fade in from both of its edges, which only
    /// happens about the vertex of the start curve. There it takes no noise, so that the scarp behind it, a piece,
    /// keeps its way down to the dry bed (rule 5.2).
    /// </summary>
    public bool IsNarrowFloodplain(in Projection cell) => FloodplainWidth(cell) < 2 * _noiseRamp;

    public ProfileSample At(in Projection cell)
    {
        var ground = _skeleton.ElevationAt(cell.Abscissa);
        var bed = _valley.DryBedWidthM / 2;
        if (cell.Distance <= bed)
        {
            return new ProfileSample(ground + _channelDepth, ValleyForm.DryBed, 0);
        }

        var floodplain = FloodplainWidth(cell);
        var beyond = cell.Distance - bed;
        var rising = Math.Min(
            _valley.FloodplainHeightAboveChannelM, _channelDepth + (Math.Min(beyond, floodplain) * _scarpTangent));
        if (beyond <= floodplain)
        {
            var clearance = IsNarrowFloodplain(cell) ? 0 : Math.Min(beyond, floodplain - beyond);
            return new ProfileSample(ground + rising, ValleyForm.Floodplain, 0, clearance);
        }

        var above = Above(cell.Distance, bed + floodplain, rising);
        var askew = above.Form == ValleyForm.Scarp ? Math.Abs(FloodplainGrowth(cell)) * _scarpTangent : 0;
        return above with { Height = ground + above.Height, CrossSlope = askew };
    }

    // The terraces and what lies beyond them, as heights over the valley.
    private ProfileSample Above(double distance, double from, double foot)
    {
        for (var level = 1; level <= _valley.TerraceLevels; level++)
        {
            var top = _valley.FloodplainHeightAboveChannelM + (level * _valley.TerraceStepHeightM);
            var edge = from + ((top - foot) / _scarpTangent);
            if (distance <= edge)
            {
                return new ProfileSample(foot + ((distance - from) * _scarpTangent), ValleyForm.Scarp, level);
            }

            from = edge + _valley.TerraceWidthM;
            if (distance <= from)
            {
                return new ProfileSample(top + ((distance - edge) * _drainTangent), ValleyForm.Terrace, level);
            }

            foot = top + (_valley.TerraceWidthM * _drainTangent);
        }

        var t = (distance - from) / _valley.MinHillsideWidthM;
        if (t >= 1)
        {
            return new ProfileSample(foot + _hillsideRise, ValleyForm.Plateau, 0, distance - from);
        }

        var ease = t * t * t * (10 + (t * ((6 * t) - 15)));
        return new ProfileSample(foot + (_hillsideRise * ease), ValleyForm.Hillside, 0, distance - from);
    }

    // On the outer bank of the start curve the floodplain narrows to nothing (ADR-0009 D2).
    private double FloodplainWidth(in Projection cell)
    {
        var full = _valley.FloodplainWidthM;
        if (cell.Positive != _outerIsPositive)
        {
            return full;
        }

        var t = Transition(cell);
        return full * t * t * t * (10 + (t * ((6 * t) - 15)));
    }

    // How much the floodplain widens per metre along the axis: the derivative of its width. The scarps behind it
    // follow its edge, so they run askew to the axis by this much.
    private double FloodplainGrowth(in Projection cell)
    {
        var t = Transition(cell);
        return cell.Positive == _outerIsPositive
            ? _valley.FloodplainWidthM * 30 * t * t * (1 - t) * (1 - t) / _transition
            : 0;
    }

    // From 0 at the vertex of the start curve to 1 where the floodplain has its full width again.
    private double Transition(in Projection cell) =>
        Math.Min(Math.Abs(cell.Abscissa - _skeleton.Axis.ApexAbscissa) / _transition, 1);

    // The side the start curve turns to, which is the side of its centre of curvature.
    private static bool BendsToPositive(ValleyAxis axis)
    {
        var (apex, _) = axis.Line.Locate(axis.ApexAbscissa);
        var (a, b, c) = (axis.Line[apex - 1], axis.Line[apex], axis.Line[apex + 1]);
        return ((b.X - a.X) * (c.Z - b.Z)) - ((b.Z - a.Z) * (c.X - b.X)) > 0;
    }

    private static double Tangent(double degrees)
    {
        var radians = degrees * Math.PI / 180;
        return DetMath.Sin(radians) / DetMath.Cos(radians);
    }
}
