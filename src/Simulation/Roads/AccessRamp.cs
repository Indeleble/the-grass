using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>Where a ramp starts in the samples of a profile.</summary>
/// <param name="From">The sample at the end of the deck.</param>
/// <param name="To">The last sample the ramp may reach, which it never moves: a node.</param>
/// <param name="Height">The height of the deck, in the fine units of the ground.</param>
internal readonly record struct RampStart(int From, int To, long Height);

/// <summary>The part of a profile on the ramp of a deck, from and to along its axis: up to its foot.</summary>
internal readonly record struct DeckRamp(long FromMm, long ToMm);

/// <summary>A deck as a road that leaves it at one of its ends sees it.</summary>
/// <param name="Axis">The axis of the deck, from that end.</param>
/// <param name="HeightTenthMm">Its height at that end.</param>
/// <param name="FarHeightTenthMm">Its height at the other end.</param>
/// <param name="WidthMm">Its width.</param>
internal readonly record struct DeckEnd(
    ReadOnlyMemory<Mm2> Axis, int HeightTenthMm, int FarHeightTenthMm, int WidthMm)
{
    private const int CellMm = GridResolve.CellSizeMm;

    // Where the width of an end is looked at: a technical value, an eighth of a cell.
    private const int SpacingMm = CellMm / 8;

    // How many cells past those that bear an end its banks, or what the profile of its road reads, may go: a technical
    // value, measured on slopes of up to 20 % each way, where with three the price still changed.
    private const int ReachCells = 4;

    /// <summary>Whether the earth bears the end all across its width, or only the cells next to its node.</summary>
    public bool IsBorneAcross { get; init; } = true;

    /// <summary>Whether the height of the ground under the deck is read from a cell centre: whether some point of the
    /// deck, its ends too, is less than a cell from it each way.</summary>
    public bool IsOver(Mm2 centre)
    {
        var closest = RoadPlanTopology.ClosestOn(Axis, centre);
        var distance = (long)Exact.Root((UInt128)closest.SquaredDistanceMm2);
        var bothWays = Math.Abs((long)centre.X - closest.Position.X) + Math.Abs((long)centre.Z - closest.Position.Z);

        // The square of a cell each way reaches that much towards the deck by its corner.
        return distance <= WidthMm / 2 || distance * (distance - (WidthMm / 2)) < CellMm * bothWays;
    }

    /// <summary>How far past the other end a point is, along the way the deck goes there; less than zero before it.
    /// </summary>
    public long PastTheFarEnd(Mm2 point) => Past(Axis.Span[^2], Axis.Span[^1], point);

    /// <summary>The height of the deck beside a point, rounded down: that of the deck had it gone on for one past the
    /// other end, or behind this one if it rises from it; that of this end for one behind it if it falls.</summary>
    public int HeightBeside(Mm2 point)
    {
        var behind = Behind(point);

        return behind > 0 && HeightTenthMm > FarHeightTenthMm ? HeightTenthMm : LineBeside(point, behind);
    }

    /// <summary>The height of the deck beside a point as if it went on past both its ends, rounded down.</summary>
    public int LineBeside(Mm2 point) => LineBeside(point, Behind(point));

    /// <summary>Whether a cell bears this end: its centre is less than a cell from it each way.</summary>
    public bool Bears(Mm2 centre) =>
        Math.Abs(centre.X - Axis.Span[0].X) < CellMm && Math.Abs(centre.Z - Axis.Span[0].Z) < CellMm;

    private long Behind(Mm2 point) => Past(Axis.Span[1], Axis.Span[0], point);

    private static long Past(Mm2 from, Mm2 to, Mm2 point)
    {
        var (x, z) = ((long)to.X - from.X, (long)to.Z - from.Z);
        var along = ((Int128)((long)point.X - to.X) * x) + ((Int128)((long)point.Z - to.Z) * z);

        return (long)Exact.Rounded(along, Exact.Root((UInt128)((x * x) + (z * z))));
    }

    private int LineBeside(Mm2 point, long behind)
    {
        var length = TerrainFollowingProfile.LengthsOf(Axis.Span)[^1];
        var closest = RoadPlanTopology.ClosestOn(Axis, point);
        var along = behind > 0 ? -behind
            : closest.Position == Axis.Span[^1] ? length + Math.Max(0, PastTheFarEnd(point))
            : closest.LengthAlongMm;
        var fall = (Int128)((long)HeightTenthMm - FarHeightTenthMm) * along;

        // The fall is rounded up, so that the height is never over the deck.
        return HeightTenthMm - (int)(fall > 0 ? (fall + length - 1) / length : fall / length);
    }

    /// <summary>
    /// The cells the height of the ground is read from at the end, all across its width: the earth of the ramp reaches
    /// the deck, its borders too, and never passes it (roads rule 9). The ground at a point is their mean, so that those
    /// on the higher side make up for the lower ones. They follow the line of the deck, continued behind its end, where
    /// the ground behind does; where it is flat, all are at the height of the end, or of the deck if lower. It does not
    /// depend on the road, so that all those of an end ask the same of a cell. Where the earth does not bear the whole
    /// width, the cells beside those next to its node are only dug, where they are over that line.
    /// </summary>
    public IEnumerable<TargetCell> Bearing(ITerrainReader terrain)
    {
        var deck = this;
        var cells = CellsAtTheEnd(terrain.Shape).ToArray();
        var targets = HeightTenthMm >= FarHeightTenthMm
            ? cells.Select(cell => deck.HeightAtAHigherEnd(cell, terrain))
            : HeightsAtALowerEnd(cells, terrain);

        return cells
            .Zip(targets, (cell, height) => (Cell: cell, Height: height))
            .Where(at => deck.IsBorneAcross || at.Cell.Bears || at.Height < terrain.Surface(at.Cell.Index).Units)
            .Select(at => new TargetCell(at.Cell.Index, new Elevation(at.Height)));
    }

    // Behind the end the ground that rises is taken to the line of the deck: one that also falls across it is under that
    // line at one side. Under an end raised over the ground it rises from the end as the ground does, up to that line: as
    // the ground on the axis at least, or the lower side of one that also falls across would be left under the deck.
    private int HeightAtAHigherEnd(EndCell cell, ITerrainReader terrain)
    {
        var ground = terrain.Surface(cell.Index).Units;
        var line = LineBeside(cell.Centre, cell.Behind);
        if (cell.Behind <= 0)
        {
            return Math.Max(Math.Min(HeightTenthMm, HeightBeside(cell.Centre)), Math.Min(ground, line));
        }

        return ground > HeightTenthMm
            ? line
            : Math.Clamp(
                HeightTenthMm + Math.Max(ground, GroundOnTheAxis(cell.Behind, terrain)) - GroundOnTheAxis(0, terrain),
                HeightTenthMm,
                line);
    }

    // As far behind the end, along the axis continued.
    private int GroundOnTheAxis(long behindMm, ITerrainReader terrain)
    {
        var (end, next) = (Axis.Span[0], Axis.Span[1]);
        var (x, z) = ((long)end.X - next.X, (long)end.Z - next.Z);
        var length = Exact.Root((UInt128)((x * x) + (z * z)));
        var point = new Mm2(
            (int)(end.X + (long)Exact.Rounded((Int128)x * behindMm, length)),
            (int)(end.Z + (long)Exact.Rounded((Int128)z * behindMm, length)));

        return (int)(new GroundSurface(terrain).FineAt(point) / GroundSurface.FinePerTenthMm);
    }

    // The cells ahead rise with the deck only by what those behind, which are not dug, are under the end: as much as the
    // point of its width that lets them rise least.
    private int[] HeightsAtALowerEnd(EndCell[] cells, ITerrainReader terrain)
    {
        var end = HeightTenthMm;
        var heights = new int[cells.Length];
        for (var i = 0; i < cells.Length; i++)
        {
            var line = LineBeside(cells[i].Centre, cells[i].Behind);
            heights[i] = Math.Max(line, Math.Min(end, terrain.Surface(cells[i].Index).Units));
        }

        var (under, over) = (1L, 1L);
        foreach (var point in AcrossTheEnd(Axis.Span[1], Axis.Span[0], WidthMm))
        {
            var (room, rise) = RoomAt(point, cells, heights, terrain);
            if (rise > 0 && (Int128)room * over < (Int128)under * rise)
            {
                (under, over) = (Math.Max(0, room), rise);
            }
        }

        return [.. cells.Zip(heights, (cell, height) =>
            cell.Bears && height > end ? end + (int)((Int128)(height - end) * under / over) : height)];
    }

    // What the ground at a point of the end is under it but for the cells ahead, and what these rise it, each cell by
    // its share. Those that do not bear the end may be filled up to the line of the deck.
    private (long Room, long Rise) RoomAt(Mm2 point, EndCell[] cells, int[] heights, ITerrainReader terrain)
    {
        var (room, rise) = (0L, 0L);
        foreach (var (cell, part) in GroundShares.At(terrain.Shape, point))
        {
            var at = Array.FindIndex(cells, near => near.Index == cell);
            var bears = cells[at].Bears;
            var height = bears
                ? heights[at]
                : Math.Max(
                    Math.Min(terrain.Surface(cell).Units, heights[at]), LineBeside(cells[at].Centre, cells[at].Behind));
            var over = part * ((long)height - HeightTenthMm);
            if (bears && over > 0)
            {
                rise += over;
            }
            else
            {
                room -= over;
            }
        }

        return (room, rise);
    }

    /// <summary>Points across the whole width of the deck all along it, both ends too.</summary>
    public IEnumerable<Mm2> Across()
    {
        for (var i = 1; i < Axis.Length; i++)
        {
            var (from, to) = (Axis.Span[i - 1], Axis.Span[i]);
            var (x, z) = ((long)to.X - from.X, (long)to.Z - from.Z);
            var steps = (int)(((long)Exact.Root((UInt128)((x * x) + (z * z))) + SpacingMm - 1) / SpacingMm);
            for (var step = 0; step <= steps; step++)
            {
                var tip = new Mm2((int)(from.X + (x * step / steps)), (int)(from.Z + (z * step / steps)));
                foreach (var point in AcrossAt(tip, x, z, WidthMm))
                {
                    yield return point;
                }
            }
        }
    }

    /// <summary>Points across the width of a deck at the tip of its axis, both borders too.</summary>
    public static IEnumerable<Mm2> AcrossTheEnd(Mm2 from, Mm2 tip, int widthMm) =>
        AcrossAt(tip, (long)tip.X - from.X, (long)tip.Z - from.Z, widthMm);

    private static IEnumerable<Mm2> AcrossAt(Mm2 tip, long x, long z, int widthMm)
    {
        var length = Exact.Root((UInt128)((x * x) + (z * z)));
        var steps = (widthMm + SpacingMm - 1) / SpacingMm;
        for (var step = 0; step <= steps; step++)
        {
            var across = ((long)widthMm * step / steps) - (widthMm / 2);
            yield return new(
                (int)(tip.X - (long)Exact.Rounded((Int128)z * across, length)),
                (int)(tip.Z + (long)Exact.Rounded((Int128)x * across, length)));
        }
    }

    /// <summary>The cells of a deck that the earth of the roads at both its ends may reach, in ascending order; none if it
    /// is long. They do not depend on the ground nor on the roads, so that they are the same once one of them is there.
    /// </summary>
    public static ImmutableArray<CellIndex> BetweenTheEnds(GridShape shape, ReadOnlySpan<Mm2> axis, int widthMm)
    {
        var atOne = ReachOf(shape, AcrossTheEnd(axis[1], axis[0], widthMm));
        var atTheOther = ReachOf(shape, AcrossTheEnd(axis[^2], axis[^1], widthMm));

        return [.. atOne.Intersect(atTheOther).OrderBy(cell => cell.Value)];
    }

    private static IEnumerable<CellIndex> ReachOf(GridShape shape, IEnumerable<Mm2> end) => end
        .SelectMany(point => GroundShares.At(shape, point))
        .Select(share => share.Cell)
        .Distinct()
        .SelectMany(cell => GroundShares.Around(shape, cell, ReachCells));

    /// <param name="Bears">Whether it is less than a cell from the end each way.</param>
    private readonly record struct EndCell(CellIndex Index, Mm2 Centre, long Behind, bool Bears);

    // Those the ground is read from at the width of the end: the ones that bear it, less than a cell from it each way,
    // and the ones beside them.
    private IEnumerable<EndCell> CellsAtTheEnd(GridShape shape)
    {
        var deck = this;
        var end = Axis.Span[0];

        return AcrossTheEnd(Axis.Span[1], end, WidthMm)
            .Append(end)
            .SelectMany(point => GroundShares.At(shape, point))
            .Select(share => share.Cell)
            .Distinct()
            .OrderBy(cell => cell.Value)
            .Select(cell =>
            {
                var centre = RoadPlanSurface.CentreOf(shape, cell);

                return new EndCell(cell, centre, deck.Behind(centre), deck.Bears(centre));
            });
    }
}

/// <summary>
/// How high the earthworks of a road may leave each cell for the ground not to pass the deck it leaves (roads rule 9).
/// The ground goes straight from one cell centre to the next, so that the last ones before the far end give way to those
/// past it, which the deck does not cover. No cell has to go under the ground there is.
/// </summary>
internal sealed class DeckUnderside
{
    private const int CellMm = GridResolve.CellSizeMm;

    // The millimetre that distances along an axis are rounded to: the ground is not over a deck by less.
    private const int Rounding = GroundSurface.TenthMmPerMm;

    private readonly DeckEnd _deck;
    private readonly ITerrainReader _terrain;

    // The cells the height of the ground under the deck is read from, and how much they stay under it. Only looked up,
    // never walked.
    private readonly Dictionary<CellIndex, long> _givenWay = [];

    // What the road asks of the cells at the end it leaves, which digs those over the deck. Only looked up.
    private readonly Dictionary<CellIndex, int> _atTheNearEnd;

    public DeckUnderside(DeckEnd deck, ITerrainReader terrain)
    {
        _deck = deck;
        _terrain = terrain;
        _atTheNearEnd = deck.Bearing(terrain).ToDictionary(cell => cell.Cell, cell => cell.Target.Units);
        foreach (var point in deck.Across())
        {
            GiveWayAt(point);
        }
    }

    /// <summary>The cells the height of the ground under the deck is read from, with the height none may pass, in
    /// ascending order.</summary>
    public IEnumerable<TargetCell> Limits() => RoadPlanSurface
        .CellsUnder(_terrain.Shape, _deck.Axis, _deck.WidthMm + (4 * CellMm))
        .Union(_givenWay.Keys)
        .Union(CellsReadAtTheNearEnd())
        .OrderBy(cell => cell.Value)
        .Select(cell => (Cell: cell, Limit: LimitOf(cell)))
        .Where(under => under.Limit is not null)
        .Select(under => new TargetCell(under.Cell, new Elevation(under.Limit!.Value)));

    // Some are behind the end, where the deck does not go.
    private IEnumerable<CellIndex> CellsReadAtTheNearEnd() => DeckEnd
        .AcrossTheEnd(_deck.Axis.Span[1], _deck.Axis.Span[0], _deck.WidthMm)
        .SelectMany(point => GroundShares.At(_terrain.Shape, point))
        .Select(share => share.Cell);

    /// <summary>The height a cell may not pass, or null if the deck has nothing to do with it.</summary>
    public int? LimitOf(CellIndex cell)
    {
        var centre = RoadPlanSurface.CentreOf(_terrain.Shape, cell);
        if (!_givenWay.TryGetValue(cell, out var way) && !_deck.IsOver(centre))
        {
            return null;
        }

        return (int)Math.Max(_terrain.Surface(cell).Units, HighestAt(cell, centre) - way);
    }

    // That of the deck, or of what bears its near end if higher.
    private int HighestAt(CellIndex cell, Mm2 centre) =>
        Math.Max(_deck.HeightBeside(centre), _atTheNearEnd.GetValueOrDefault(cell, int.MinValue));

    /// <param name="Part">Its share in the height of the ground.</param>
    /// <param name="Room">How much it may give way: down to the ground there is.</param>
    /// <param name="Bears">Whether it bears the end the road leaves.</param>
    private readonly record struct GivingCell(CellIndex Cell, long Part, long Room, bool Bears);

    // At a point of the deck the ground is the mean of the four cells around it, each by its share: what those the ground
    // already leaves over the deck have over it, the rest have to make up for. Those that bear the end the road
    // leaves do it last, as they are what leaves it without a step.
    private void GiveWayAt(Mm2 point)
    {
        var giving = new List<GivingCell>(4);
        var over = 0L;
        foreach (var (cell, part) in GroundShares.At(_terrain.Shape, point))
        {
            var centre = RoadPlanSurface.CentreOf(_terrain.Shape, cell);
            _givenWay.TryAdd(cell, 0);
            var ground = _terrain.Surface(cell).Units;
            var left = Math.Min(ground, _atTheNearEnd.GetValueOrDefault(cell, ground));
            var limit = HighestAt(cell, centre);
            var room = (long)limit - left;
            over += part * ((long)Math.Max(left, limit) - _deck.LineBeside(centre));
            if (room > 0 && _deck.PastTheFarEnd(centre) < 0)
            {
                giving.Add(new(cell, part, room, _deck.Bears(centre)));
            }
        }

        if (over <= (long)Rounding * CellMm * CellMm)
        {
            return;
        }

        foreach (var alike in giving.GroupBy(cell => cell.Bears).OrderBy(alike => alike.Key))
        {
            over = Share(over, alike);
        }
    }

    // They all give way alike, but for those that reach the ground there is, whose part falls to the rest.
    private long Share(long over, IEnumerable<GivingCell> giving)
    {
        var cells = giving.OrderBy(cell => cell.Room).ToList();
        var share = cells.Sum(cell => cell.Part);
        foreach (var (cell, part, room, _) in cells)
        {
            var way = Math.Min(room, (Math.Max(0, over) + share - 1) / share);
            _givenWay[cell] = Math.Max(_givenWay.GetValueOrDefault(cell), way);
            over -= part * way;
            share -= part;
        }

        return over;
    }
}

/// <summary>The cells the height of the ground at a point is read from, as GroundSurface does.</summary>
internal static class GroundShares
{
    private const int CellMm = GridResolve.CellSizeMm;

    /// <summary>Each cell, and its share in the height.</summary>
    public static IEnumerable<(CellIndex Cell, long Part)> At(GridShape shape, Mm2 point)
    {
        foreach (var (row, south) in Along(point.Z, shape.HeightCells))
        {
            foreach (var (column, east) in Along(point.X, shape.WidthCells))
            {
                yield return (shape.IndexOf(new(column, row)), south * east);
            }
        }
    }

    /// <summary>A cell and those around it, as many each way.</summary>
    public static IEnumerable<CellIndex> Around(GridShape shape, CellIndex cell, int cells)
    {
        var at = shape.CellAt(cell);
        for (var z = Math.Max(0, at.Z - cells); z <= Math.Min(shape.HeightCells - 1, at.Z + cells); z++)
        {
            for (var x = Math.Max(0, at.X - cells); x <= Math.Min(shape.WidthCells - 1, at.X + cells); x++)
            {
                yield return shape.IndexOf(new(x, z));
            }
        }
    }

    private static IEnumerable<(int At, long Part)> Along(int position, int cells)
    {
        var fromFirst = Math.Clamp(position - (CellMm / 2), 0, (cells - 1) * CellMm);
        var (low, part) = (fromFirst / CellMm, fromFirst % CellMm);
        yield return (low, CellMm - part);
        if (part > 0)
        {
            yield return (low + 1, part);
        }
    }
}

/// <summary>The banks of the earth that bears the decks a road leaves: they fit under them (roads rule 9).</summary>
internal sealed class DeckBanks
{
    private const double CellM = GridResolve.CellSizeMm / 1_000.0;

    // Heights are whole units: a difference of two can be one over what was meant.
    private const int RoundingUnits = 2;

    private readonly ITerrainReader _terrain;

    // What a bank of new earth falls in a metre, in units of elevation; none if the strip measured lays no earth.
    private readonly double? _fallPerM;

    /// <param name="measured">The strip whose banks are measured.</param>
    /// <param name="earthworks">Its works.</param>
    public DeckBanks(ITerrainReader terrain, ImmutableArray<TargetCell> measured, WorkOrderEvaluation earthworks)
    {
        _terrain = terrain;
        var laid = measured.Select(cell => cell.Cell).ToHashSet();
        var raised = Raised(measured);
        var banks = earthworks.Segments.SelectMany(segment => segment.Cells)
            .Where(cell => !laid.Contains(cell.Cell) && IsRaised(cell));

        // A bank is the highest of those that reach its cell, so none falls less than any of them would say.
        _fallPerM = banks
            .SelectMany(bank => raised.Select(from => (from.Target.Units - bank.Target.Units) / RunM(from.Cell, bank.Cell)))
            .Where(fall => fall > 0)
            .Select(fall => (double?)fall)
            .Max();
    }

    /// <summary>Whether the strip had a bank to measure: if not, no strip is lowered.</summary>
    public bool AreMeasured => _fallPerM is not null;

    /// <summary>The strip with its earth low enough for its banks to stay under the decks, and no steeper itself than
    /// a bank. No cell goes under the ground there is.</summary>
    public ImmutableArray<TargetCell> Fitted(ImmutableArray<TargetCell> strip, IReadOnlyList<DeckUnderside> decks)
    {
        if (_fallPerM is not { } fall)
        {
            return strip;
        }

        var laid = strip.Select(cell => cell.Cell).ToHashSet();
        var limits = decks.SelectMany(deck => deck.Limits()).Where(limit => !laid.Contains(limit.Cell)).ToList();
        var heights = strip.ToDictionary(cell => cell.Cell, cell => cell.Target.Units);
        var raised = Raised(strip);
        foreach (var (cell, target) in raised)
        {
            var lowest = limits
                .Select(limit => limit.Target.Units + (int)Math.Floor(fall * RunM(cell, limit.Cell)))
                .DefaultIfEmpty(target.Units)
                .Min();
            LowerTo(heights, cell, lowest);
        }

        // Every turn lowers a cell at least a unit, and none goes under its ground, which ends it.
        while (raised.Aggregate(false, (isLowered, cell) => Ease(heights, cell.Cell, fall) || isLowered))
        {
        }

        return [.. strip.Select(cell => cell with { Target = new Elevation(heights[cell.Cell]) })];
    }

    private TargetCell[] Raised(ImmutableArray<TargetCell> strip) => [.. strip.Where(IsRaised)];

    private bool IsRaised(TargetCell cell) => cell.Target.Units > _terrain.Surface(cell.Cell).Units;

    private bool LowerTo(Dictionary<CellIndex, int> heights, CellIndex cell, int height)
    {
        var lowered = Math.Max(height, _terrain.Surface(cell).Units);
        if (lowered >= heights[cell])
        {
            return false;
        }

        heights[cell] = lowered;

        return true;
    }

    // Terraforming reads the slope on the triangles of a cell and its neighbours each way: the highest of each gives
    // way until the triangle is no steeper than a bank.
    private bool Ease(Dictionary<CellIndex, int> heights, CellIndex cell, double fallPerM)
    {
        var steepest = (fallPerM * CellM) - RoundingUnits;
        var at = _terrain.Shape.CellAt(cell);
        var isLowered = false;
        for (var i = 0; i < 4; i++)
        {
            var (x, z) = ((i & 1) == 0 ? 1 : -1, (i & 2) == 0 ? 1 : -1);
            if (HeightAt(heights, at.X + x, at.Z) is { } besideX)
            {
                // As the corner of the triangle, and as the cell beside the corner.
                if (HeightAt(heights, at.X, at.Z + z) is { } besideZ)
                {
                    isLowered |= LowerTo(heights, cell, OverBoth(besideX, besideZ, steepest));
                }

                if (HeightAt(heights, at.X + x, at.Z + z) is { } pastX)
                {
                    isLowered |= LowerTo(heights, cell, OverTheCorner(besideX, pastX, steepest));
                }
            }

            if (HeightAt(heights, at.X, at.Z + z) is { } corner && HeightAt(heights, at.X + x, at.Z + z) is { } pastZ)
            {
                isLowered |= LowerTo(heights, cell, OverTheCorner(corner, pastZ, steepest));
            }
        }

        return isLowered;
    }

    private int? HeightAt(Dictionary<CellIndex, int> heights, int x, int z) =>
        x >= 0 && z >= 0 && x < _terrain.Shape.WidthCells && z < _terrain.Shape.HeightCells
            && heights.TryGetValue(_terrain.Shape.IndexOf(new(x, z)), out var height)
            ? height
            : null;

    // The highest a corner may be with its two neighbours at those heights: the rises to it, one across the other, make
    // the steepest slope.
    private static int OverBoth(int one, int other, double steepest)
    {
        double apart = one - other;
        var left = (2 * steepest * steepest) - (apart * apart);

        return left <= steepest * steepest
            ? Math.Max(one, other)
            : (int)Math.Floor((one + (double)other + Math.Sqrt(left)) / 2);
    }

    // The highest a neighbour of a corner may be, for the slope the other neighbour already gives it.
    private static int OverTheCorner(int corner, int other, double steepest)
    {
        double apart = corner - other;

        return corner + (int)Math.Floor(Math.Sqrt(Math.Max(0, (steepest * steepest) - (apart * apart))));
    }

    // The way a bank goes from one cell to another, which starts at the border of the first (terraforming, F1).
    private double RunM(CellIndex from, CellIndex to)
    {
        var (at, end) = (_terrain.Shape.CellAt(from), _terrain.Shape.CellAt(to));
        double x = end.X - at.X;
        double z = end.Z - at.Z;

        return Math.Sqrt((x * x) + (z * z)) * CellM * (1 - (0.5 / Math.Max(Math.Abs(x), Math.Abs(z))));
    }
}

/// <summary>A piece of a plan over the earth that bears the decks it leaves (roads rule 9). Pure.</summary>
internal static class DeckBearings
{
    /// <summary>The piece between a stop of a section and the next one, its earth not yet laid.</summary>
    public static PlannedPiece BarePiece(
        RoadSectionTopology topology, int stop, StripSource source, (long[] Lengths, Func<long, int> At) heights) => new(
        topology.Stops[stop],
        topology.Stops[stop + 1],
        source.Pieces[0],
        heights.At(heights.Lengths[topology.StopVertices[stop]]),
        heights.At(heights.Lengths[topology.StopVertices[stop + 1]]),
        new([], []),
        source.BuiltLengthMm * source.WidthMm,
        []);

    /// <summary>The piece with its earth, and the platforms it reaches.</summary>
    public static PlannedPiece WithEarth(
        PlannedPiece bare, ImmutableArray<TargetCell> strip, IReadOnlyList<PlatformOverNodes> platforms)
    {
        var cells = strip.Select(cell => cell.Cell).ToHashSet();
        var reached = platforms.Where(over => over.Platform.Cells.Any(cells.Contains)).ToList();

        return bare with
        {
            Surface = new(strip, [.. reached.Select(over => over.Platform)]),
            Under = [.. reached.SelectMany(over => over.Nodes)],
        };
    }

    /// <summary>The earth all across the width of the decks, unless terraforming cannot do it: then only next to their
    /// nodes, so that no footbridge is left without its road for its borders.</summary>
    public static PlannedPiece AsFarAsItCan(
        DeckEnd[] decks, Func<DeckEnd[], PlannedPiece> over, Func<PlannedPiece, bool> isRefused)
    {
        var across = over(decks);

        return decks.Length == 0 || !isRefused(across)
            ? across
            : over(ByTheirEndOnly(decks)) with { IsBorneByItsEndOnly = true };
    }

    /// <summary>The nodes at the other ends of the footbridges of the network a piece leaves, with the cells where its earth
    /// may lie over that of the roads there. Those of the plan need none: the roads at both their ends go together already.
    /// </summary>
    public static ImmutableArray<RoadNodeCells> FarEndsOf(
        PlannedPiece piece, IRoadNetworkReader roads, IRoadRulesReader rules, GridShape shape) =>
    [
        .. from stop in new[] { piece.From, piece.To }
           where stop.Kind == RoadStopKind.ExistingNode
           let node = new RoadNodeId(stop.EntityId)
           from road in RoadTerraformingRequest.SectionsEndingAt(roads, node)
           where road.TypeId == rules.Footbridge?.TypeId
           let cells = DeckEnd.BetweenTheEnds(shape, roads.Axis(road.Id).Span, road.WidthMm)
           where !cells.IsEmpty
           select new RoadNodeCells((road.Start == node ? road.End : road.Start).Value, cells) { IsOnlyBeside = true },
    ];

    /// <summary>The decks of a section as its pieces bear them, for what is drawn of the whole of it.</summary>
    public static DeckEnd[] AsBorneBy(DeckEnd[] decks, IEnumerable<PlannedPiece> pieces) =>
        decks.Length > 0 && pieces.Any(piece => piece.IsBorneByItsEndOnly) ? ByTheirEndOnly(decks) : decks;

    private static DeckEnd[] ByTheirEndOnly(DeckEnd[] decks) =>
        [.. decks.Select(deck => deck with { IsBorneAcross = false })];
}

/// <summary>The ramp a road that follows the terrain leaves a deck with (roads rule 9). Pure.</summary>
internal static class AccessRamp
{
    // Millionths: a unit conversion.
    private const int PpmPerOne = 1_000_000;

    /// <summary>
    /// Takes a profile down, or up, from the ends of the decks it starts or ends at. Two that do not both fit in it
    /// are one uniform ramp from deck to deck.
    /// </summary>
    /// <param name="starts">The one at the start of the profile first.</param>
    /// <returns>The samples on a ramp, which rule 4 governs and not the adjustment to the terrain.</returns>
    public static bool[] LayAll(
        long[] heights, ReadOnlySpan<long> distancesMm, IReadOnlyList<RampStart> starts, int maxRisePpm)
    {
        var isRamp = new bool[heights.Length];
        if (starts is [var first, var second] && first.To == second.From && second.To == first.From)
        {
            LayBetween(heights, distancesMm, (first, second), maxRisePpm, isRamp);

            return isRamp;
        }

        foreach (var start in starts)
        {
            var isOffProfile = IsOffProfile(heights, start);
            Mark(isRamp, start, Lay(heights, distancesMm, start, maxRisePpm), isOffProfile);
        }

        return isRamp;
    }

    /// <summary>
    /// Takes the samples from the end of the deck at the limit until the profile is within reach or crosses the ramp.
    /// </summary>
    /// <returns>The first sample left on the profile; null when the ramp does not reach it.</returns>
    public static int? Lay(Span<long> heights, ReadOnlySpan<long> distancesMm, RampStart start, int maxRisePpm)
    {
        var direction = Math.Sign(start.To - start.From);
        var fromDeck = heights[start.From] - start.Height;
        var side = 0;
        heights[start.From] = start.Height;
        for (var i = start.From + direction; ; i += direction)
        {
            var run = Math.Abs(distancesMm[i] - distancesMm[i - direction]);
            // Rounded down, so that no step of the ramp is over the limit.
            var reach = (long)((Int128)maxRisePpm * GroundSurface.FineOfMm(run) / PpmPerOne);
            var rise = heights[i] - heights[i - direction];

            // An end within a step of the profile already touches it, and is on neither side.
            if (i == start.From + direction && Math.Abs(fromDeck) > reach)
            {
                side = Math.Sign(fromDeck);
            }

            if (Math.Abs(rise) <= reach || side * Math.Sign(rise) < 0)
            {
                return i;
            }

            if (i == start.To)
            {
                return null;
            }

            side = Math.Sign(rise);
            heights[i] = heights[i - direction] + (side * reach);
        }
    }

    private static void LayBetween(
        long[] heights, ReadOnlySpan<long> distancesMm, (RampStart First, RampStart Second) decks, int maxRisePpm,
        bool[] isRamp)
    {
        var (first, second) = decks;
        var (forwards, backwards) = ((long[])heights.Clone(), (long[])heights.Clone());
        var firstFoot = Lay(forwards, distancesMm, first, maxRisePpm);
        var secondFoot = Lay(backwards, distancesMm, second, maxRisePpm);
        if (firstFoot <= secondFoot)
        {
            Mark(isRamp, first, firstFoot, IsOffProfile(heights, first));
            Mark(isRamp, second, secondFoot, IsOffProfile(heights, second));
            forwards.AsSpan(0, firstFoot.Value).CopyTo(heights);
            var after = secondFoot.Value + 1;
            backwards.AsSpan(after).CopyTo(heights.AsSpan(after));

            return;
        }

        var (length, rise) = (distancesMm[^1], (Int128)(second.Height - first.Height));
        for (var i = 0; i < heights.Length; i++)
        {
            heights[i] = first.Height + (long)Exact.Rounded(rise * distancesMm[i], length);
            isRamp[i] = true;
        }
    }

    // Less than a tenth of a millimetre is the rounding of the height of the deck.
    private static bool IsOffProfile(long[] heights, RampStart start) =>
        Math.Abs(heights[start.From] - start.Height) >= GroundSurface.FinePerTenthMm;

    // From a deck flush with the profile to a foot next to it there is no ramp.
    private static void Mark(bool[] isRamp, RampStart start, int? foot, bool isOffProfile)
    {
        var end = foot ?? start.To;
        if (!isOffProfile && Math.Abs(end - start.From) <= 1)
        {
            return;
        }

        var direction = Math.Sign(end - start.From);
        for (var i = start.From; i != end; i += direction)
        {
            isRamp[i] = true;
        }
    }
}
