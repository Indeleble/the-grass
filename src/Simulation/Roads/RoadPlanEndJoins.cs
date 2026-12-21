using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Simulation.Roads;

/// <summary>An end of a plan section moved onto the axis of another section of the plan, whose surface it touches.</summary>
/// <param name="Joining">The section whose end it is.</param>
/// <param name="Touched">The section it joins, which passes through the same new node at <paramref name="Foot"/>.</param>
internal readonly record struct PlanEndJoin(int Joining, int Touched, Mm2 Foot)
{
    public bool IsBetween(int section, int other) =>
        (Joining == section && Touched == other) || (Joining == other && Touched == section);
}

/// <summary>
/// The road an end anchored to nothing touches, and its foot there (tool rule 11, «Unión de extremos»; ADR-0016 D10,
/// note of 2026-12-21). Two surfaces touch when 4·d² ≤ (w₁ + w₂)², in whole millimetres: d from the end to its foot,
/// the closest point of the axis, w₁ the stored width of the road and w₂ that of the stroke. The equality touches.
/// </summary>
internal static class RoadPlanEndJoins
{
    /// <summary>The closest road of the network whose surface the end touches, with the foot of the end on it.</summary>
    public static (NearSection Road, Mm2 Foot)? OnTheNetwork(IEnumerable<NearSection> near, Mm2 end, int widthMm) =>
        Closest(near.Select(road => (road, RoadPlanTopology.ClosestOn(road.Axis, end), road.Section.WidthMm)), widthMm);

    /// <summary>
    /// The closest other section of the plan, on the same level, whose surface the end of section
    /// <paramref name="index"/> touches, with the foot of the end on it.
    /// </summary>
    public static (int Section, Mm2 Foot)? OnThePlan(RoadPlan plan, Mm2[][] axes, int index, IRoadRulesReader rules, Mm2 end)
    {
        var section = plan.Sections[index];
        var others = Enumerable.Range(0, axes.Length)
            .Where(other => other != index && !FootbridgePlan.AreOnTwoLevels(rules, section.TypeId, plan.Sections[other].TypeId))
            .Select(other => (other, RoadPlanTopology.ClosestOn(axes[other], end), plan.Sections[other].WidthMm));

        return Closest(others, section.WidthMm);
    }

    // The first of the closest wins a tie: the order of the network or of the plan.
    private static (T Road, Mm2 Foot)? Closest<T>(IEnumerable<(T Road, AxisPoint Foot, int WidthMm)> roads, int widthMm)
    {
        (T Road, AxisPoint Foot)? best = null;
        foreach (var (road, foot, roadWidthMm) in roads)
        {
            var isCloser = best is null || foot.SquaredDistanceMm2 < best.Value.Foot.SquaredDistanceMm2;
            if (isCloser && Touch(foot.SquaredDistanceMm2, roadWidthMm, widthMm))
            {
                best = (road, foot);
            }
        }

        return best is { } found ? (found.Road, found.Foot.Position) : null;
    }

    private static bool Touch(long squaredDistanceMm2, int widthMm, int otherWidthMm)
    {
        var widths = (Int128)widthMm + otherWidthMm;

        return 4 * (Int128)squaredDistanceMm2 <= widths * widths;
    }
}
