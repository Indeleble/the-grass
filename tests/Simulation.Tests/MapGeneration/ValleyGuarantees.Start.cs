using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.MapGeneration;

namespace TheGrass.Simulation.Tests.MapGeneration;

/// <summary>
/// Pond, meanders, outcrops, the start and the ground (CA-05e, CA-07, CA-08, CA-09, CA-10a and CA-12e to CA-12g).
/// </summary>
internal static partial class ValleyGuarantees
{
    // "pendiente_max_transitable_grados" of logistics (data/logistics/roads/limits.jsonc).
    private const double MaxWalkableSlopeDeg = 30;

    private static void CheckLandforms(Checked map, Report report)
    {
        CheckPond(map, report);
        CheckMeanders(map, report);
        CheckOutcrops(map, report);
    }

    private static void CheckPond(Checked map, Report report)
    {
        var data = map.Data;
        var start = map.Skeleton.Start.Centre;
        var pond = map.Cells(ValleyForm.Pond).ToList();
        report.Require(
            pond.Count > 0 && pond.Min(c => map.CentreOf(c).DistanceTo(start)) <= data.Start.MaxPondToStartDistanceM,
            "CA-07a",
            () => "out of reach");
        var floor = pond.Count == 0 ? 0 : pond.Min(c => map.Heights[c] - map.GroundAt(c));
        report.Require(Math.Abs(floor + Units(data.Landforms.PondDepthM)) <= 1, "CA-07b", () => $"floor {floor}");

        var banks = pond.SelectMany(c => Beside(map, c)).Select(c => map.Forms[c]).Distinct();
        report.Require(
            banks.All(f => f is ValleyForm.Pond or ValleyForm.PondConnection or ValleyForm.Channel
                or ValleyForm.DryBed or ValleyForm.Floodplain or ValleyForm.Scarp),
            "CA-07a",
            () => $"banks {string.Join(",", banks)}");

        var connection = map.Cells(ValleyForm.PondConnection).ToList();
        report.Require(
            connection.Exists(c => Beside(map, c).Any(n => map.Forms[n] == ValleyForm.Channel)),
            "CA-07b",
            () => "not joined to the channel");
        report.Require(
            connection.TrueForAll(c => Math.Abs(map.Heights[c] - map.GroundAt(c)) <= 1),
            "CA-07b",
            () => "the connection is not at the channel bed");
    }

    // CA-07c with the data and CA-07d, within half a cell diagonal.
    private static void CheckMeanders(Checked map, Report report)
    {
        var landforms = map.Data.Landforms;
        var arcs = map.Skeleton.Meanders.Arcs;
        var (radius, half) = (landforms.MeanderRadiusM, landforms.MeanderWidthM / 2);
        var slack = CellM / Math.Sqrt(2);
        report.Require(arcs.Count == landforms.AbandonedMeanders, "CA-07c", () => $"{arcs.Count} meanders");
        foreach (var arc in arcs)
        {
            for (var i = 0; i < arc.Line.Count; i++)
            {
                var at = arc.Line[i];
                report.Require(Math.Abs(at.DistanceTo(arc.Centre) - radius) <= slack, "CA-07d", () => $"axis {at}");
                report.Require(
                    map.CellAt(at) is { } cell && map.Forms[cell] == ValleyForm.AbandonedMeander,
                    "CA-07d",
                    () => $"axis out of the meander at {at}");
            }
        }

        foreach (var cell in map.Cells(ValleyForm.AbandonedMeander))
        {
            var at = map.CentreOf(cell);
            report.Require(
                arcs.Any(arc => Math.Abs(at.DistanceTo(arc.Centre) - radius) <= half + slack),
                "CA-07d",
                () => $"cell off the arcs at {at}");
            report.Require(
                Beside(map, cell).All(n => map.Forms[n] != ValleyForm.Channel), "CA-07c", () => $"channel at {at}");
        }
    }

    // CA-08a and CA-08b. The forms before the outcrops are asked to the relief of the skeleton.
    private static void CheckOutcrops(Checked map, Report report)
    {
        var data = map.Data.Outcrops;
        var outcrops = map.Skeleton.Outcrops;
        var hillsKm2 = map.Forms.Count(f => IsHill(f) || f == ValleyForm.Outcrop) * CellM * CellM / 1e6;
        var expected = (int)Math.Round(data.OutcropsPerKm2 * hillsKm2, MidpointRounding.AwayFromZero);
        report.Require(outcrops.Count == expected, "CA-08b", () => $"{outcrops.Count} outcrops, not {expected}");

        var relief = new ChunkRelief(map.Skeleton, map.Data);
        var chunks = new Dictionary<int, ReliefCells>();
        ValleyForm Before(int cell)
        {
            var chunk = ChunkRelief.ChunkOf(cell % map.Side, cell / map.Side, map.Side);
            if (!chunks.TryGetValue(chunk, out var cells))
            {
                chunks[chunk] = cells = relief.Compute(chunk);
            }

            return cells.Forms[ChunkRelief.IndexInChunk(cell % map.Side, cell / map.Side)];
        }

        foreach (var outcrop in outcrops)
        {
            var volume = outcrop.Volume.CubicCentimetres;
            report.Require(
                volume >= data.MinOutcropVolume.CubicCentimetres && volume <= data.MaxOutcropVolume.CubicCentimetres,
                "CA-08b",
                () => $"volume {volume}");
            report.Require(outcrop.Cells.All(c => IsHill(Before(c.Cell))), "CA-08b", () => "out of the hills");
        }

        var first = outcrops.Count > 0 ? outcrops[0] : null;
        var start = map.Skeleton.Start.Centre;
        report.Require(
            first is not null
                && first.Volume.CubicCentimetres >= data.MinStartOutcropVolume.CubicCentimetres
                && first.Cells.Any(c => map.CentreOf(c.Cell).DistanceTo(start) <= data.MaxOutcropToStartDistanceM),
            "CA-08a");
    }

    // CA-05e, CA-09a, CA-09b and CA-10a.
    private static void CheckStart(Checked map, Report report)
    {
        var data = map.Data;
        var start = map.Skeleton.Start.Centre;
        var flat = map.Disc(start, data.Start.StartFlatRadiusM).ToList();
        var steepest = Tangent(data.Start.MaxStartSlopeDeg);
        foreach (var cell in flat)
        {
            report.Require(
                map.Around(cell, 1).Where(n => map.CentreOf(n).DistanceTo(start) <= data.Start.StartFlatRadiusM)
                    .All(n => map.Slope(cell, n) <= steepest),
                "CA-09a",
                () => $"steep flat at {map.CentreOf(cell)}");
            report.Require(Drains(map, cell), "CA-09a", () => $"no way down at {map.CentreOf(cell)}");
        }

        var levels = map.Valley.Relief.Levels;
        var fit = data.Start.StartFlatRadiusM + data.Start.FinishingBlendWidthM;
        report.Require(
            map.Disc(start, fit).All(c => map.Forms[c] == ValleyForm.Terrace && levels[c] == 1),
            "CA-09a",
            () => "the flat and its blend leave the first terrace");
        report.Require(start.DistanceTo(map.Middle) <= data.Start.MaxStartToCentreDistanceM, "CA-09b");

        var channel = Units(map.Skeleton.ElevationAt(map.Axis.Of(start).Abscissa));
        report.Require(
            StartBench.IsDry(flat.Min(c => map.Heights[c]), channel, data.Start.MinStartTerraceHeightM), "CA-10a");
        CheckStartCurve(map, report);
    }

    private static void CheckStartCurve(Checked map, Report report)
    {
        var (valley, data) = (map.Data.Valley, map.Data);
        var line = map.Skeleton.Axis.Line;
        var nearest = Enumerable.Range(1, line.Count - 2).MinBy(i => line[i].DistanceTo(map.Middle));
        var (a, b, c) = (line[nearest - 1], line[nearest], line[nearest + 1]);
        var cross = Cross(a, b, c);
        var radius = a.DistanceTo(b) * b.DistanceTo(c) * c.DistanceTo(a) / (2 * Math.Abs(cross));
        var start = map.Axis.Of(map.Skeleton.Start.Centre);
        report.Require(radius <= 1.02 * data.TechnicalShape.MaxStartCurveRadiusM, "CA-05e", () => $"radius {radius}");
        report.Require(start.Positive != cross > 0, "CA-05e", () => "start on the inner bank");

        var scarps = new List<double>();
        var floodplain = false;
        for (var d = (valley.DryBedWidthM / 2) + CellM; d < start.Distance; d += CellM)
        {
            var point = map.Skeleton.Axis.PointAt(start.Abscissa, start.Positive ? d : -d);
            var form = map.Forms[map.CellAt(point)!.Value];
            floodplain |= form == ValleyForm.Floodplain;
            if (form == ValleyForm.Scarp)
            {
                scarps.Add(d);
            }
        }

        var lip = valley.FloodplainHeightAboveChannelM + valley.TerraceStepHeightM - data.River.ChannelDepthM;
        var widest = lip / Tangent(valley.MinScarpSlopeDeg);
        report.Require(!floodplain, "CA-05e", () => "floodplain before the first scarp");
        report.Require(scarps.Count > 0 && scarps[^1] - scarps[0] <= widest + CellM, "CA-05e", () => "scarp width");

        var fit = data.Start.StartFlatRadiusM + data.Start.FinishingBlendWidthM;
        var bed = (valley.DryBedWidthM / 2) + widest;
        var centreSide = map.Axis.Of(map.Middle).Positive == start.Positive;
        var most = centreSide ? bed + valley.TerraceWidthM - fit : bed + fit;
        report.Require(
            start.Distance <= most + (CellM / Math.Sqrt(2)), "CA-05e", () => $"start {start.Distance} from the axis");
    }

    private static void CheckGround(Checked map, Report report)
    {
        CheckSinks(map, report);
        CheckSteepEarth(map, report);
        CheckRoutes(map, report);
    }

    // CA-12e: a flood without rise from the outlets; a cell it would have to raise has no way down to one.
    private static void CheckSinks(Checked map, Report report)
    {
        var seen = new bool[map.Heights.Length];
        var open = new PriorityQueue<int, int>();
        for (var cell = 0; cell < map.Heights.Length; cell++)
        {
            if (Drainage.IsOutlet(map.Forms[cell]))
            {
                seen[cell] = true;
                open.Enqueue(cell, map.Heights[cell]);
            }
        }

        while (open.TryDequeue(out var cell, out var level))
        {
            foreach (var next in map.Around(cell, 1))
            {
                if (!seen[next])
                {
                    seen[next] = true;
                    report.Require(map.Heights[next] >= level, "CA-12e", () => $"sink at {map.CentreOf(next)}");
                    open.Enqueue(next, Math.Max(level, map.Heights[next]));
                }
            }
        }
    }

    // CA-12f, between two cells of earth that touch by a side (F1).
    private static void CheckSteepEarth(Checked map, Report report)
    {
        var rock = RockMarked(map);
        var most = Tangent(map.Data.Valley.MaxNaturalSlopeDeg) * CellM * UnitsPerMetre;
        bool Earth(int cell) => !RockMarking.IsRock(map.Forms[cell]) && !rock.Contains(cell);
        for (var cell = 0; cell < map.Heights.Length; cell++)
        {
            if (Earth(cell))
            {
                var at = cell;
                report.Require(
                    Beside(map, cell).All(n => !Earth(n) || Math.Abs(map.Heights[n] - map.Heights[at]) <= most),
                    "CA-12f",
                    () => $"steep earth at {map.CentreOf(at)}");
            }
        }
    }

    // CA-12g: on foot from the start to the channel, the shore of the pond and the foot of the start outcrop.
    private static void CheckRoutes(Checked map, Report report)
    {
        var walkable = Tangent(MaxWalkableSlopeDeg);
        var seen = new bool[map.Heights.Length];
        var open = new Stack<int>();
        var from = (map.Skeleton.Start.Row * map.Side) + map.Skeleton.Start.Column;
        seen[from] = true;
        open.Push(from);
        while (open.TryPop(out var cell))
        {
            foreach (var next in map.Around(cell, 1))
            {
                if (!seen[next] && map.Slope(cell, next) <= walkable)
                {
                    seen[next] = true;
                    open.Push(next);
                }
            }
        }

        bool Reached(int cell) => seen[cell] || Beside(map, cell).Any(n => seen[n]);
        report.Require(map.Cells(ValleyForm.Channel).Any(c => seen[c]), "CA-12g", () => "no way to the channel");
        report.Require(map.Cells(ValleyForm.Pond).Any(Reached), "CA-12g", () => "no way to the pond");
        report.Require(
            map.Skeleton.Outcrops.Count > 0 && map.Skeleton.Outcrops[0].Cells.Any(c => Reached(c.Cell)),
            "CA-12g",
            () => "no way to the outcrop");
    }

    private static IEnumerable<int> Beside(Checked map, int cell) =>
        map.Around(cell, 1).Where(next => next % map.Side == cell % map.Side || next / map.Side == cell / map.Side);

    private static bool IsHill(ValleyForm form) => form is ValleyForm.Hillside or ValleyForm.Plateau;
}
