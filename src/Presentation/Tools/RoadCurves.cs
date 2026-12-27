using System;
using System.Linq;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>The map a curve may not leave: from the origin to its far corner, both edges included.</summary>
public sealed record CurveArea(Mm2 FarCorner)
{
    /// <summary>
    /// Whether every vertex of the arcs of the fit, which leaves the start, is on the map. The reach of the curve limits
    /// only bounds where an arc is split, so an arc may bulge off the map with its ends on it (story geometry 025).
    /// </summary>
    public bool Holds(Mm2 start, CurveFit fit)
    {
        for (var i = 0; i < fit.Count; i++)
        {
            var part = fit[i];
            var vertices = new Mm2[ArcSampling.ChordCount(start, part.End, part.Primitive.SagittaMm) + 1];
            ArcSampling.WriteVertices(start, part.End, part.Primitive.SagittaMm, vertices);
            if (!vertices.All(Holds))
            {
                return false;
            }

            start = part.End;
        }

        return true;
    }

    private bool Holds(Mm2 point) =>
        point.X >= 0 && point.Z >= 0 && point.X <= FarCorner.X && point.Z <= FarCorner.Z;
}

/// <summary>What the curve mode of the roads tool needs of the game (story tools 048).</summary>
public sealed record RoadCurves(CurveLimits Limits, CurveArea Area)
{
    // Universal: the plan is in the millimetres of ADR-0016 D2.
    private const double MillimetresPerMetre = 1000;

    /// <summary>
    /// Those of the road the tool draws, the only type for now. No split on the map is farther from its start than the
    /// diagonal, which is therefore the reach.
    /// </summary>
    public static RoadCurves Of(IRoadRulesReader rules, TerrainHeightLayout layout)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var (width, height) = (MillimetresOf(layout.WidthCells, layout), MillimetresOf(layout.HeightCells, layout));
        var diagonal = Math.Sqrt(((double)width * width) + ((double)height * height));
        var limits = rules.StrokeLimitsOf(0).Curve with { MaxReachMm = checked((int)Math.Ceiling(diagonal)) };

        return new(limits, new CurveArea(new Mm2(width, height)));
    }

    private static int MillimetresOf(int cells, TerrainHeightLayout layout) =>
        checked((int)Math.Round(cells * (double)layout.CellSideMetres * MillimetresPerMetre));
}
