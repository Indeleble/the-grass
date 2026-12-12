using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.MapGeneration;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>The profile of the valley, the terraces and the strata (CA-05a to CA-05f and CA-06).</summary>
internal static partial class ValleyGuarantees
{
    // CA-05d and CA-09a, tolerance T4 of ADR-0009 D9: a lower cell within a window of 3 cells, and the cosine of
    // 22.5 degrees, which is the worst angle between the fall and the nearest of the eight directions of the grid.
    private const int DrainWindow = 3;
    private const double DrainAngleDeg = 22.5;

    // CA-05a, CA-05b, CA-05c and CA-05f, on perpendiculars at the start curve and along the valley.
    private static void CheckProfile(Checked map, Report report)
    {
        var axis = map.Skeleton.Axis;
        var apex = axis.ApexAbscissa;
        var (a, b, c) = (axis.PointAt(apex - 100), axis.PointAt(apex), axis.PointAt(apex + 100));
        var outerSide = Cross(a, b, c) > 0 ? -1 : 1;
        foreach (var abscissa in new[] { apex, apex - 1000, apex + 1300, 300, axis.Line.Length - 400 })
        {
            foreach (var side in new[] { 1, -1 })
            {
                var (cells, cut) = Cut(map, abscissa, side);
                var full = side != outerSide
                    || Math.Abs(abscissa - apex) > map.Data.TechnicalShape.FloodplainTransitionM + 5;
                CheckSection(map, cells, cut, full, $"t={abscissa:F0} side={side}", report);
                CheckTerraceLevels(map, ClearOfWadis(map, abscissa, side), side, report);
            }
        }

        var start = map.Axis.Of(map.Skeleton.Start.Centre);
        CheckTerraceLevels(map, start.Abscissa, start.Positive ? 1 : -1, report);
    }

    // CA-05b: every terrace level on a perpendicular that reaches its end inside the map.
    private static void CheckTerraceLevels(Checked map, double abscissa, int side, Report report)
    {
        var (cells, cut) = Cut(map, abscissa, side);
        if (cut)
        {
            return;
        }

        var levels = map.Valley.Relief.Levels;
        var found = cells.Where(cell => map.Forms[cell] == ValleyForm.Terrace).Select(cell => (int)levels[cell]).Distinct();
        report.Require(
            found.SequenceEqual(Enumerable.Range(1, map.Data.Valley.TerraceLevels)),
            "CA-05b",
            () => $"t={abscissa:F0} side={side}");
    }

    // A wadi runs square to the valley, as the perpendiculars do: one inside it sees the wadi and not the terraces.
    // The criterion speaks of the perpendicular of the start, which keeps away from them; the others step aside.
    private static double ClearOfWadis(Checked map, double abscissa, int side)
    {
        var reach = (map.Data.Landforms.MaxWadiWidthM / 2) + CellM;
        var wadis = map.Skeleton.Wadis.Streams
            .Select(wadi => map.Axis.Of(wadi.Line[0]))
            .Where(head => (head.Positive ? 1 : -1) == side)
            .Select(head => head.Abscissa)
            .ToList();
        for (var aside = 0.0; ; aside += CellM)
        {
            foreach (var candidate in new[] { abscissa + aside, abscissa - aside })
            {
                if (!wadis.Exists(wadi => Math.Abs(candidate - wadi) <= reach))
                {
                    return candidate;
                }
            }
        }
    }

    private static (List<int> Cells, bool Cut) Cut(Checked map, double abscissa, int side)
    {
        var cells = new List<int>();
        for (var aside = 0.0; aside <= 900; aside += CellM)
        {
            if (map.CellAt(map.Skeleton.Axis.PointAt(abscissa, side * aside)) is not { } cell)
            {
                return (cells, true);
            }

            if (cells.Count == 0 || cells[^1] != cell)
            {
                cells.Add(cell);
            }
        }

        return (cells, false);
    }

    private static void CheckSection(
        Checked map, List<int> cells, bool cut, bool full, string name, Report report)
    {
        var levels = map.Valley.Relief.Levels;
        var ranks = cells.Where(cell => !IsFeature(map.Forms[cell]))
            .Select(cell => Rank(map.Forms[cell], levels[cell])).ToList();
        report.Require(ranks.SequenceEqual(ranks.Order()), "CA-05a", () => name);

        var terraces = cells.Where(cell => map.Forms[cell] == ValleyForm.Terrace)
            .GroupBy(cell => (int)levels[cell]).ToList();
        if (!full)
        {
            return;
        }

        foreach (var terrace in terraces)
        {
            var (first, last) = (terrace.First(), terrace.Last());
            CheckTerraceHeight(map, first, terrace.Key, "CA-05c", report);
            if (!cut)
            {
                CheckTerraceFall(map, first, last, name, report);
            }
        }
    }

    // The profile of the terraces at full floodplain, at the centre of the cell (rules 3 and 4; C-c).
    private static void CheckTerraceHeight(Checked map, int cell, int level, string id, Report report)
    {
        if (map.Corrected.Contains(cell))
        {
            return;
        }

        var valley = map.Data.Valley;
        var scarp = Tangent(map.Data.TechnicalShape.TargetScarpSlopeDeg);
        var drain = Tangent(valley.MinDrainageSlopeDeg);
        var foot = valley.FloodplainHeightAboveChannelM;
        var scarpFrom = (valley.DryBedWidthM / 2) + valley.FloodplainWidthM;
        var (top, scarpTop) = (0.0, 0.0);
        for (var k = 1; k <= level; k++)
        {
            top = valley.FloodplainHeightAboveChannelM + (k * valley.TerraceStepHeightM);
            scarpTop = scarpFrom + ((top - foot) / scarp);
            foot = top + (valley.TerraceWidthM * drain);
            scarpFrom = scarpTop + valley.TerraceWidthM;
        }

        var projected = map.Axis.Of(map.CentreOf(cell));
        var expected = Units(
            map.Skeleton.ElevationAt(projected.Abscissa) + top + ((projected.Distance - scarpTop) * drain));
        report.Require(
            Math.Abs(map.Heights[cell] - expected) <= 1, id, () => $"height {map.Heights[cell]} not {expected}");
    }

    // CA-05f: both ends on the specified profile, and a fall smaller than the step.
    private static void CheckTerraceFall(Checked map, int first, int last, string name, Report report)
    {
        if (map.Corrected.Contains(first) || map.Corrected.Contains(last))
        {
            return;
        }

        var level = map.Valley.Relief.Levels[first];
        CheckTerraceHeight(map, first, level, "CA-05f", report);
        CheckTerraceHeight(map, last, level, "CA-05f", report);
        var fall = (map.Heights[last] - map.Heights[first]) / UnitsPerMetre;
        report.Require(fall < map.Data.Valley.TerraceStepHeightM, "CA-05f", () => $"{name}: falls {fall} m");
    }

    // CA-05d, over every cell of terrace and scarp out of the correction log.
    private static void CheckTerraces(Checked map, Report report)
    {
        var valley = map.Data.Valley;
        var (flat, steep) = (Tangent(valley.MaxTerraceSlopeDeg), Tangent(valley.MaxNaturalSlopeDeg));
        var scarp = Tangent(valley.MinScarpSlopeDeg);
        var levels = map.Valley.Relief.Levels;
        for (var cell = 0; cell < map.Heights.Length; cell++)
        {
            var form = map.Forms[cell];
            if (form is not (ValleyForm.Terrace or ValleyForm.Scarp) || map.Corrected.Contains(cell))
            {
                continue;
            }

            var (same, most) = (0.0, 0.0);
            foreach (var next in map.Around(cell, 1).Where(next => !map.Corrected.Contains(next)))
            {
                var slope = map.Slope(cell, next);
                most = Math.Max(most, slope);
                same = map.Forms[next] == form && levels[next] == levels[cell] ? Math.Max(same, slope) : same;
            }

            var at = cell;
            if (form == ValleyForm.Terrace)
            {
                report.Require(same <= flat, "CA-05d", () => $"steep terrace at {map.CentreOf(at)}");
                report.Require(Drains(map, cell), "CA-05d", () => $"no way down at {map.CentreOf(at)}");
            }
            else
            {
                report.Require(most >= scarp, "CA-05d", () => $"soft scarp {most:F2} at {map.CentreOf(at)}");
                report.Require(same <= steep, "CA-05d", () => $"scarp {same:F2} at {map.CentreOf(at)}");
            }
        }
    }

    private static bool Drains(Checked map, int cell)
    {
        var least = Tangent(map.Data.Valley.MinDrainageSlopeDeg) * Math.Cos(DrainAngleDeg * Math.PI / 180);
        foreach (var next in map.Around(cell, DrainWindow))
        {
            if (map.Heights[next] < map.Heights[cell] && map.Slope(cell, next) >= least)
            {
                return true;
            }
        }

        return false;
    }

    // CA-06a, CA-06b, CA-06d and CA-06e.
    private static void CheckStrata(Checked map, Report report)
    {
        var column = map.Valley.Column;
        var axis = new ValleyProjection(map.Skeleton.Axis.Line);
        var rockMarked = RockMarked(map);
        var layer = Units(ValleySeeds.LayerM);
        for (var cell = 0; cell < map.Heights.Length; cell++)
        {
            var (top, bottom) = (column.TopLayer[cell], column.Bottom[cell]);
            report.Require(top < column.SubstrateIds.Count && bottom < column.SubstrateIds.Count, "CA-06a");
            var pair = (column.SubstrateIds[top], column.SubstrateIds[bottom]);
            var form = map.Forms[cell];
            var at = cell;
            if (rockMarked.Contains(cell) || form != ValleyForm.Floodplain)
            {
                var expected = rockMarked.Contains(cell) ? ("rock", "rock") : Table(form);
                report.Require(pair == expected, "CA-06b", () => $"{pair} on {form} at {map.CentreOf(at)}");
            }
            else if (cell % 97 == 0)
            {
                // A sample of the floodplain: projecting every cell would take minutes.
                var centre = map.CentreOf(cell);
                var beyond = axis.Over(centre, 0).Of(centre).Distance - (map.Data.Valley.DryBedWidthM / 2);
                var expected = (beyond <= map.Data.Valley.SandStripWidthM ? "sand" : "silt", "gravel");
                report.Require(pair == expected, "CA-06b", () => $"{pair} on the floodplain at {centre}");
            }

            CheckColumn(map, cell, pair.Item1 == "rock", layer, report);
        }
    }

    // CA-06d and CA-06e: a layer with soil over the bottom, or rock alone.
    private static void CheckColumn(Checked map, int cell, bool rock, int layer, Report report)
    {
        var column = map.Valley.Column;
        if (rock)
        {
            report.Require(
                column.TopLayer[cell] == column.Bottom[cell] && column.Reference[cell] == column.BottomTop[cell],
                "CA-06e");
        }
        else
        {
            report.Require(
                column.Reference[cell] - column.BottomTop[cell] == layer && column.Reference[cell] == map.Heights[cell],
                "CA-06d",
                () => $"layer at {map.CentreOf(cell)}");
        }
    }

    private static HashSet<int> RockMarked(Checked map) =>
        [.. map.Valley.Relief.Corrections.Where(r => r.Kind == CorrectionKind.RockMark).Select(r => r.Cell)];

    private static (string, string) Table(ValleyForm form) => form switch
    {
        ValleyForm.Channel or ValleyForm.PondConnection or ValleyForm.DryBed or ValleyForm.Wadi =>
            ("gravel", "gravel"),
        ValleyForm.Terrace or ValleyForm.Scarp => ("silt", "gravel"),
        ValleyForm.AbandonedMeander or ValleyForm.Pond => ("clay", "silt"),
        ValleyForm.Hillside => ("gravel", "rock"),
        _ => ("rock", "rock"),
    };

    private static bool IsFeature(ValleyForm form) => form is ValleyForm.PondConnection or ValleyForm.Pond
        or ValleyForm.AbandonedMeander or ValleyForm.Wadi or ValleyForm.Outcrop;

    private static int Rank(ValleyForm form, int level) => form switch
    {
        ValleyForm.Channel or ValleyForm.DryBed => 0,
        ValleyForm.Floodplain => 1,
        ValleyForm.Scarp or ValleyForm.Terrace => 1 + level,
        ValleyForm.Hillside => 10,
        _ => 11,
    };

    private static double Cross(MapPoint a, MapPoint b, MapPoint c) =>
        ((b.X - a.X) * (c.Z - b.Z)) - ((b.Z - a.Z) * (c.X - b.X));
}
