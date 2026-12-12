using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.MapGeneration;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>The channel, the wadis and the static water map (CA-03, CA-04, CA-07e and CA-12a to CA-12d, 12h).</summary>
internal static partial class ValleyGuarantees
{
    private static void CheckChannel(Checked map, Report report)
    {
        var river = map.Data.River;
        var line = map.Skeleton.Channel.Line;
        var (entry, exit) = (line[0], line[line.Count - 1]);
        double size = river.MapSizeM;
        bool OnBothEdges(double a, double b) =>
            Math.Min(a, b) <= 1e-9 && Math.Max(a, b) >= size - 1e-9;
        var alongX = OnBothEdges(entry.X, exit.X);

        report.Require(alongX ^ OnBothEdges(entry.Z, exit.Z), "CA-03a", () => $"{entry} -> {exit}");
        report.Require(line.DistanceTo(map.Middle) <= river.MaxChannelToCentreDistanceM + 1e-9, "CA-03b");
        foreach (var end in new[] { entry, exit })
        {
            var along = alongX ? end.Z : end.X;
            report.Require(
                Math.Min(along, size - along) >= river.MinRiverToCornerDistanceM - 1e-9, "CA-03c", () => $"{end}");
        }

        CheckStraightEnds(line, alongX, river.RiverStraightEdgeLengthM, report);
        report.Require(line.Length <= river.MaxSinuosity * entry.DistanceTo(exit), "CA-03d");
        CheckNoTouch(line, report);
        for (var i = 0; i + 1 < line.Count; i++)
        {
            var fall = map.Skeleton.ChannelElevationAt(i) - map.Skeleton.ChannelElevationAt(i + 1);
            report.Require(
                fall >= (river.MinChannelGradient * line[i].DistanceTo(line[i + 1])) - 1e-9,
                "CA-04a",
                () => $"vertex {i} falls {fall} m");
        }
    }

    private static void CheckStraightEnds(Polyline line, bool alongX, double length, Report report)
    {
        for (var i = 0; i < line.Count; i++)
        {
            var at = line.ArcLengthAt(i);
            if (at > length && at < line.Length - length)
            {
                continue;
            }

            var end = line[at <= length ? 0 : line.Count - 1];
            var aside = alongX ? line[i].Z - end.Z : line[i].X - end.X;
            report.Require(Math.Abs(aside) <= 1e-6, "CA-03c", () => $"point {i} is {aside} m aside");
        }
    }

    // CA-03d: parts of the channel more than 12 m apart along it never come within a cell diagonal.
    private static void CheckNoTouch(Polyline line, Report report)
    {
        const int window = 150;
        for (var i = 0; i < line.Count; i++)
        {
            for (var j = i + 1; j < Math.Min(line.Count, i + window); j++)
            {
                report.Require(
                    line.ArcLengthAt(j) - line.ArcLengthAt(i) <= 12
                        || line[i].DistanceTo(line[j]) > CellM * Math.Sqrt(2),
                    "CA-03d",
                    () => $"vertex {i} touches {j}");
            }
        }
    }

    private static void CheckWadis(Checked map, Report report)
    {
        var (data, streams) = (map.Data, map.Skeleton.Wadis.Streams);
        var half = data.Landforms.MaxWadiWidthM / 2;
        var keep = data.Start.StartFlatRadiusM + data.Start.FinishingBlendWidthM
            + data.Landforms.MinWadiToStartFlatDistanceM;

        report.Require(streams.Count == data.Landforms.SideWadis, "CA-12h", () => $"{streams.Count} wadis");
        foreach (var wadi in streams)
        {
            var line = wadi.Line;
            for (var i = 0; i < line.Count; i++)
            {
                var at = line[i];
                report.Require(
                    at.DistanceTo(map.Skeleton.Start.Centre) - half >= keep, "CA-12h", () => $"{at} near the flat");
                var form = map.CellAt(at) is { } cell ? map.Forms[cell] : ValleyForm.Wadi;
                report.Require(
                    form is ValleyForm.Wadi or ValleyForm.Channel, "CA-04c", () => $"{form} on the axis at {at}");
                if (i + 1 < line.Count)
                {
                    var fall = BedAt(map, wadi, i) - BedAt(map, wadi, i + 1);
                    report.Require(
                        fall >= Units(data.Landforms.MinWadiGradient * at.DistanceTo(line[i + 1])) - 1,
                        "CA-04c",
                        () => $"vertex {i} falls {fall}");
                }
            }

            report.Require(map.CellAt(line[line.Count - 1]) is { } last && map.Forms[last] == ValleyForm.Channel, "CA-04c");
            CheckWadiDepth(map, wadi, report);
        }
    }

    private static int BedAt(Checked map, DryStream wadi, int vertex) =>
        Units(map.Skeleton.ElevationAt(map.Axis.Of(wadi.Line[vertex]).Abscissa) + wadi.Beds[vertex]);

    // CA-07e: on a terrace, away from its edges, the bed lies the depth under the two sides.
    private static void CheckWadiDepth(Checked map, DryStream wadi, Report report)
    {
        var line = wadi.Line;
        for (var i = 3; i + 3 < line.Count; i++)
        {
            var around = new[] { i - 2, i, i + 2 }.SelectMany(v => WadiSides(map, line, v)).ToList();
            if (around.Exists(cell => map.Forms[cell] != ValleyForm.Terrace || map.Corrected.Contains(cell)))
            {
                continue;
            }

            var sides = WadiSides(map, line, i).ToList();
            var depth = ((map.Heights[sides[0]] + map.Heights[sides[1]]) / 2) - BedAt(map, wadi, i);
            var wanted = map.Data.Landforms.WadiDepthM;
            report.Require(
                depth >= Units(wanted - 0.03) && depth <= Units(wanted + 0.03), "CA-07e", () => $"depth {depth}");
        }
    }

    private static IEnumerable<int> WadiSides(Checked map, Polyline line, int vertex)
    {
        var (a, b, at) = (line[vertex - 1], line[vertex + 1], line[vertex]);
        var (x, z) = ((b.X - a.X) / a.DistanceTo(b), (b.Z - a.Z) / a.DistanceTo(b));
        var aside = (map.Data.Landforms.MaxWadiWidthM / 2) + CellM;
        foreach (var side in new[] { aside, -aside })
        {
            if (map.CellAt(new MapPoint(at.X - (z * side), at.Z + (x * side))) is { } cell)
            {
                yield return cell;
            }
        }
    }

    private static void CheckWater(Checked map, Report report)
    {
        var water = map.Valley.Water;
        report.Require(map.Cells(ValleyForm.Channel).SequenceEqual(water.Channel), "CA-12a", () => "channel");
        report.Require(map.Cells(ValleyForm.Wadi).SequenceEqual(water.Wadis), "CA-12a", () => "wadis");
        report.Require(
            map.Cells(ValleyForm.AbandonedMeander).SequenceEqual(water.Meanders), "CA-12a", () => "meanders");
        report.Require(
            map.Cells(ValleyForm.Pond, ValleyForm.PondConnection).SequenceEqual(water.Pond), "CA-12a", () => "pond");
        CheckEdges(map, report);
        CheckChannelSections(map, report);
        CheckBankSection(map, report);
        foreach (var wadi in map.Skeleton.Wadis.Streams)
        {
            CheckWadiSections(map, wadi.Line, report);
        }
    }

    private static void CheckEdges(Checked map, Report report)
    {
        var (water, side, line) = (map.Valley.Water, map.Side, map.Skeleton.Channel.Line);
        var onEdge = water.Channel.Where(cell =>
            cell % side == 0 || cell % side == side - 1 || cell / side == 0 || cell / side == side - 1);
        var ends = water.Entries.Concat(water.Exits).Order();

        report.Require(water.Entries.Length > 0 && water.Exits.Length > 0, "CA-12b");
        report.Require(onEdge.SequenceEqual(ends), "CA-12b");
        report.Require(
            water.Entries.All(c => map.CentreOf(c).DistanceTo(line[0]) < map.CentreOf(c).DistanceTo(line[line.Count - 1])),
            "CA-12b",
            () => "an entry nearer to the exit");
    }

    // CA-12c and CA-12d (1): width and banks, square to the channel; the mouth of the pond is left out (rule 2).
    private static void CheckChannelSections(Checked map, Report report)
    {
        var width = map.Data.River.ChannelWidthM;
        var slope = map.Data.River.MaxCrossingBankSlopeDeg;
        var step = 0;
        foreach (var (at, normal) in Sections(map.Skeleton.Channel.Line, CellM))
        {
            var sides = new[] { normal, normal.Reverse() };
            var edges = sides.Select(d => map.Banks.Run(at, d, ValleyForm.Channel)).ToArray();
            for (var i = 0; i < 2; i++)
            {
                report.Require(
                    !map.Banks.IsSteepBank(at, sides[i], edges[i], slope), "CA-12d", () => $"steep bank at {at}");
            }

            if (step++ % 10 == 0 && !map.Banks.TouchesPond(at, sides[0], edges[0])
                && !map.Banks.TouchesPond(at, sides[1], edges[1]))
            {
                var found = edges[0] + edges[1];
                report.Require(
                    found >= width - CellM && found <= width + (CellM * Math.Sqrt(2)),
                    "CA-12c",
                    () => $"{found} m wide at {at}");
            }
        }
    }

    // CA-12c (width of the wadi) and CA-12d (2): a reach with both banks flat.
    private static void CheckWadiSections(Checked map, Polyline line, Report report)
    {
        var most = map.Data.Landforms.MaxWadiWidthM + CellM;
        var (longest, current, step) = (0.0, 0.0, 0);
        foreach (var (at, normal) in Sections(line, CellM))
        {
            var sides = new[] { normal, normal.Reverse() };
            var edges = sides.Select(d => map.Banks.Run(at, d, ValleyForm.Wadi)).ToArray();
            if (step++ % 5 == 0)
            {
                var wide = edges.Sum();
                report.Require(wide <= most, "CA-12c", () => $"wadi {wide} m at {at}");
            }

            var slope = map.Data.River.MaxCrossingBankSlopeDeg;
            var flat = map.Banks.IsFlatBank(at, sides[0], edges[0], slope)
                && map.Banks.IsFlatBank(at, sides[1], edges[1], slope)
                && map.CellAt(at) is { } cell && map.Forms[cell] == ValleyForm.Wadi;
            current = flat ? current + CellM : 0;
            longest = Math.Max(longest, current);
        }

        report.Require(
            longest >= map.Data.River.MinCrossingReachM, "CA-12d", () => $"longest flat reach {longest} m");
    }

    // CA-27 (rule 2, section of the banks): no step out of the channel, the connection or into the mouth of a wadi is
    // higher than a wall of one cell, and over it the bank goes out to the dry bed no steeper than a crossing.
    private static void CheckBankSection(Checked map, Report report)
    {
        var wall = Units(CellM * Tangent(map.Data.Valley.MaxNaturalSlopeDeg));
        var talus = Units(CellM * Tangent(map.Data.River.MaxCrossingBankSlopeDeg));
        var deep = Units(map.Data.River.ChannelDepthM) > wall;
        foreach (var cell in map.Cells(ValleyForm.Channel, ValleyForm.PondConnection))
        {
            foreach (var next in Beside(map, cell))
            {
                if (map.Forms[next] is ValleyForm.DryBed or ValleyForm.Wadi)
                {
                    var rise = map.Heights[next] - map.Heights[cell];
                    report.Require(rise <= wall, "CA-27", () => $"step of {rise} at {map.CentreOf(next)}");
                }
            }
        }

        foreach (var cell in deep ? map.Cells(ValleyForm.DryBed) : [])
        {
            foreach (var next in Beside(map, cell).Where(next => map.Forms[next] == ValleyForm.DryBed))
            {
                var rise = Math.Abs(map.Heights[next] - map.Heights[cell]);
                report.Require(rise <= talus, "CA-27", () => $"talus of {rise} at {map.CentreOf(cell)}");
            }
        }
    }

    private static IEnumerable<(MapPoint At, Direction Normal)> Sections(Polyline line, double every)
    {
        for (var distance = every; distance < line.Length - every; distance += every)
        {
            var (segment, fraction) = line.Locate(distance);
            var (a, b) = (line[segment], line[segment + 1]);
            var length = a.DistanceTo(b);
            yield return (
                new MapPoint(a.X + ((b.X - a.X) * fraction), a.Z + ((b.Z - a.Z) * fraction)),
                new Direction((a.Z - b.Z) / length, (b.X - a.X) / length));
        }
    }
}
