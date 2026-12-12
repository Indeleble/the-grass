using System;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.MapGeneration;

/// <summary>The cross-section of the wadis: the cells they take and how their walls climb.</summary>
internal readonly record struct WadiSection(double Footprint, double HalfFloor, double WallSlope, double LeastCutSlope)
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;

    // Half a diagonal of a cell: every cell the axis crosses has its centre this near.
    public static readonly double AxisReachM = CellM * DetMath.Sqrt(2) / 2;

    // The least of its depth a wadi keeps down an askew scarp: deeper, its walls pass the natural slope across a
    // corner of the grid, turn to rock and leave the cells of the scarp beside them without a steep neighbour
    // (CA-05d on the steepest channel). Technical.
    private const double LeastScarpDepthShare = 0.38;

    // How much steeper the ground falls across a wadi than the growth of the floodplain says: the curve of the axis
    // draws the scarps closer on its inner side. Measured, technical.
    private const double CrossSlopeMargin = 1.1;

    // Room under the steepest wall for the rounding of the heights to whole units. Technical.
    private const double WallRoundingShare = 0.99;

    /// <summary>
    /// How far from its axis a wadi takes a cell of the flats: every cell whose centre is within half a diagonal,
    /// and so every cell the axis crosses, or there would be holes along it (CA-04c); farther if the steepest floor
    /// is wider.
    /// </summary>
    public static double BedReach(MapGenerationData data) =>
        Math.Max(HalfFloorOf(data, Tangent(data.Valley.MaxNaturalSlopeDeg)), AxisReachM);

    public static WadiSection Of(MapGenerationData data, double valleyFall)
    {
        var halfWidth = data.Landforms.MaxWadiWidthM / 2;

        // A cell taken reaches half a diagonal past its centre, and a width may be one cell over the maximum
        // (CA-12c): the centres taken stay that much inside, yet never leave out a cell the axis crosses.
        var footprint = Math.Max(halfWidth + (CellM / 2) - AxisReachM, AxisReachM);

        // Down a scarp the bed falls as the scarp does, square to the wall, and the valley falls along it: the
        // wall takes what those two leave of the slope the ground may have (CA-05d and CA-12f).
        var steepest = Tangent(data.Valley.MaxNaturalSlopeDeg);
        var scarp = Tangent(data.TechnicalShape.TargetScarpSlopeDeg);
        var spare = DetMath.Sqrt(Math.Max((steepest * steepest) - (scarp * scarp), 0));
        var floor = HalfFloorOf(data, Math.Max((WallRoundingShare * spare) - valleyFall, 0));
        var leastCut = LeastScarpDepthShare * data.Landforms.WadiDepthM / (footprint - floor);
        return new WadiSection(footprint, floor, data.Landforms.WadiDepthM / (halfWidth - floor), leastCut);
    }

    // Down a scarp the wadi is cut into the ground of each cell and not down to the bed of its axis: on a scarp
    // askew to the valley that bed leaves a step on the high side. The cut dies at the edge of the footprint,
    // and its walls give up what the ground already falls across the wadi, down to the least depth.
    public double ScarpCut(double distance, double crossSlope) =>
        Math.Max(Footprint - Math.Max(distance, HalfFloor), 0) * Math.Max(WallSlope - (CrossSlopeMargin * crossSlope), LeastCutSlope);

    // Half the flat floor: what is left of the width once the walls climb so much per metre.
    private static double HalfFloorOf(MapGenerationData data, double wallTangent)
    {
        var run = data.Landforms.WadiDepthM / wallTangent;
        return Math.Max((data.Landforms.MaxWadiWidthM / 2) - run, 0);
    }

    public static double Tangent(double degrees)
    {
        var radians = degrees * Math.PI / 180;
        return DetMath.Sin(radians) / DetMath.Cos(radians);
    }
}
