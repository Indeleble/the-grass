using System;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>
/// How much noise each cell takes (rule 4; ADR-0009 D4). Only the free ground does: floodplain, hillsides and
/// plateaus. Pieces, terraces, scarps, meanders and wadis keep their exact shape, and the noise fades in from
/// them over the ramp of the data.
/// </summary>
internal sealed class NoiseMask(MapSkeleton skeleton, MapGenerationData data, IReliefNoise noise)
{
    // Heights of the noise on each ground, as measured in spike SP-1b; same pending as in GradientNoise.
    private const double FloodplainM = 0.25;
    private const double HillsideFootM = 3;
    private const double PlateauM = 15;
    private const double FineM = 0.08;

    private readonly double _ramp = data.TechnicalShape.NoiseMaskRampM;
    private readonly double _hillsideWidth = data.Valley.MinHillsideWidthM;
    private readonly double _meanderRadius = data.Landforms.MeanderRadiusM;
    private readonly double _halfMeander = data.Landforms.MeanderWidthM / 2;
    private readonly double _halfWadi = data.Landforms.MaxWadiWidthM / 2;

    /// <summary>The metres the noise adds to a cell.</summary>
    public double OffsetAt(in ProfileSample surface, MapPoint at, int cellX, int cellY)
    {
        if (surface.Form is not (ValleyForm.Floodplain or ValleyForm.Hillside or ValleyForm.Plateau))
        {
            return 0;
        }

        var weight = Ramp(surface.Clearance);
        if (weight > 0)
        {
            weight *= Ramp(ClearanceOfCarvedShapes(at));
        }

        if (weight <= 0)
        {
            return 0;
        }

        var sample = noise.Sample(cellX, cellY);
        if (surface.Form == ValleyForm.Floodplain)
        {
            return weight * FloodplainM * sample.Coarse;
        }

        // The hillside grows from its foot into the plateau.
        var up = surface.Form == ValleyForm.Plateau ? 1 : Ease(surface.Clearance / _hillsideWidth);
        var coarse = HillsideFootM + ((PlateauM - HillsideFootM) * up);
        return weight * ((coarse * sample.Coarse) + (FineM * sample.Fine));
    }

    // How far the cell is from the nearest meander or wadi; as much as the ramp when none is near.
    private double ClearanceOfCarvedShapes(MapPoint at)
    {
        var least = _ramp;
        foreach (var arc in skeleton.Meanders.Arcs)
        {
            if (at.DistanceTo(arc.Centre) < _meanderRadius + _halfMeander + _ramp)
            {
                least = Math.Min(least, arc.Line.DistanceTo(at) - _halfMeander);
            }
        }

        foreach (var wadi in skeleton.Wadis.Streams)
        {
            var (distance, _) = Polyline.ToSegment(at, wadi.Line[0], wadi.Line[wadi.Line.Count - 1]);
            least = Math.Min(least, distance - _halfWadi);
        }

        return least;
    }

    private double Ramp(double clearance) => Ease(clearance / _ramp);

    private static double Ease(double t)
    {
        var x = Math.Clamp(t, 0, 1);
        return x * x * x * (10 + (x * ((6 * x) - 15)));
    }
}
