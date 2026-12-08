using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Tests.Geometry;

// The junctions of the trazado catalogue (pruebas.md, matriz de uniones). Bearings are in degrees,
// anticlockwise on the map from east.
internal static class JunctionCatalog
{
    public const long NodeId = 100;
    public const int LengthMm = 20_000;

    public static readonly Mm2 Node = new(500_000, 500_000);

    // union_radio_esquina_m = 2, union_tangente_max_m = 3 and tolerancia_geometrica_m = 0.001, the initial
    // values of the specifications.
    public static readonly JunctionShape Shape = new(CornerRadiusMm: 2_000, MaxTangentMm: 3_000, ToleranceMm: 1);

    private static readonly Dictionary<string, JunctionBranch[]> Cases = new()
    {
        ["T"] = Branches(2_000, 0, 180, 90),
        ["X"] = Branches(2_000, 0, 90, 180, 270),
        ["X at 45"] = Branches(2_000, 0, 45, 180, 225),
        ["Y"] = Branches(2_000, 90, 210, 330),
        ["Y narrow"] = Branches(1_500, 0, 30, 180),
        ["star"] = Branches(2_000, 0, 72, 144, 216, 288),
        ["side road"] = [Straight(1, 0, 4_000), Straight(2, 180, 4_000), Straight(3, 290, 2_000)],
        ["different widths"] = [Straight(1, 0, 4_000), Straight(2, 180, 4_000), Straight(3, 90, 1_500)],
        ["wide and narrow at 120"] = [Straight(1, 0, 4_000), Straight(2, 120, 1_500), Straight(3, 240, 4_000)],
        ["width change in line"] = [Straight(1, 0, 4_000), Straight(2, 180, 1_500)],
        ["width change almost in line"] = [Straight(1, 0, 4_000), Straight(2, 175, 1_500)],
        ["line"] = Branches(2_000, 0, 180),
        ["corner"] = Branches(2_000, 0, 90),
        ["CU-03 radius 10 inside"] = OnCurve(radiusMm: 10_000, sideBearing: 90),
        ["CU-03 radius 10 outside"] = OnCurve(radiusMm: 10_000, sideBearing: 270),
        ["CU-03 radius 5.5 inside"] = OnCurve(radiusMm: 5_500, sideBearing: 90),
        ["CU-03 radius 5.5 outside"] = OnCurve(radiusMm: 5_500, sideBearing: 270),
        ["CU-03 wide curve"] = OnCurve(radiusMm: 5_500, sideBearing: 90, widthMm: 4_000),
        ["CU-04 five branches"] = Branches(2_000, 0, 90, 180, 270, 45),
    };

    public static IEnumerable<string> Names => Cases.Keys;

    public static JunctionBranch[] Get(string name) => [.. Cases[name]];

    public static JunctionPieces Build(string name) => Build(Get(name));

    public static JunctionPieces Build(JunctionBranch[] branches) =>
        JunctionBuilder.Build(NodeId, Node, branches, Shape)
        ?? throw new InvalidOperationException("The platform does not fit on its branches.");

    public static Mm2 At(double bearing, int lengthMm = LengthMm)
    {
        var radians = bearing * Math.PI / 180;

        return new(
            Node.X + (int)Math.Round(lengthMm * Math.Cos(radians)),
            Node.Z - (int)Math.Round(lengthMm * Math.Sin(radians)));
    }

    public static JunctionBranch Straight(long id, double bearing, int widthMm, int lengthMm = LengthMm) =>
        new(id, At(bearing, lengthMm), widthMm);

    private static JunctionBranch[] Branches(int widthMm, params double[] bearings) =>
        bearings.Select((bearing, index) => Straight(index + 1, bearing, widthMm)).ToArray();

    // A road along a circle that leaves the node eastwards and westwards, turning north a quarter of a
    // turn on each side, and a straight road across it.
    private static JunctionBranch[] OnCurve(int radiusMm, double sideBearing, int widthMm = 2_000)
    {
        var sagitta = (int)Math.Round(radiusMm * (1 - Math.Cos(Math.PI / 4)));

        return
        [
            new(1, new(Node.X + radiusMm, Node.Z - radiusMm), widthMm, -sagitta),
            new(2, new(Node.X - radiusMm, Node.Z - radiusMm), widthMm, sagitta),
            Straight(3, sideBearing, 2_000),
        ];
    }
}
