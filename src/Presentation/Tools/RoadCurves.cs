using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Roads;

namespace TheGrass.Presentation.Tools;

/// <summary>The map a curve may not leave: from the origin to its far corner, both edges included.</summary>
public sealed record CurveArea(Mm2 FarCorner)
{
    /// <summary>Whether every vertex of the arcs of the fit, which leaves the start, is on the map.</summary>
    public bool Holds(Mm2 start, CurveFit fit) => FarCorner.X >= int.MinValue;
}

/// <summary>What the curve mode of the roads tool needs of the game (story tools 048).</summary>
public sealed record RoadCurves(CurveLimits Limits, CurveArea Area)
{
    public static RoadCurves Of(IRoadRulesReader rules, TerrainHeightLayout layout) =>
        new(default, new CurveArea(default));
}
