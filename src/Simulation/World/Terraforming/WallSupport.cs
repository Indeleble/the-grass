using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The section of a wall standing in a cell, built or about to be.</summary>
public readonly record struct StandingWall(CellIndex Cell, Elevation Base, Elevation Crown, StepDirection Facing)
{
    /// <summary>The order that built it; the default value for one still to be confirmed.</summary>
    public WorkOrderId Order { get; init; }

    /// <summary>The wall it is a section of; the default value for a face of rock or one still to be confirmed.
    /// </summary>
    public WallId Wall { get; init; }

    /// <summary>A face of rock rather than a built wall: cutting its own rock lowers or removes it, so only a cut
    /// beside it, under its base, takes its support away (rule 7).</summary>
    public bool IsRock { get; init; }

    /// <summary>The piece of the drawn line this section stands on; none for a wall that comes from no line.
    /// </summary>
    public WallStretch? Line { get; init; }

    /// <summary>The side of the face a cell is on: 1 or -1, or 0 along the line of the wall. Neither is
    /// particular, the wall holds both (rule 9).</summary>
    public int SideOf(GridCell wall, GridCell other)
    {
        var (dx, dz) = StepGeometry.Offset(Facing);
        return Math.Sign((dx * (other.X - wall.X)) + (dz * (other.Z - wall.Z)));
    }
}

/// <summary>The walls a piece of ground has to reckon with. A wall counts as ground in its cell up to its
/// crown, so the ground it holds is measured from there (terraforming, rule 9).</summary>
public sealed class StandingWalls
{
    private const double CellM = GridResolve.CellSizeMm / 1000.0;

    private readonly GridShape _shape;
    private readonly Dictionary<CellIndex, List<StandingWall>> _byCell = [];
    private readonly List<StandingWall> _all = [];

    public StandingWalls(GridShape shape, IEnumerable<StandingWall> walls)
    {
        _shape = shape;
        foreach (var wall in walls)
        {
            _all.Add(wall);
            if (!_byCell.TryGetValue(wall.Cell, out var here))
            {
                _byCell.Add(wall.Cell, here = []);
            }

            here.Add(wall);
        }
    }

    /// <summary>The sections whose segment is finished.</summary>
    public static IEnumerable<StandingWall> Finished(WorkOrders orders)
    {
        var segments = new List<SegmentId>();
        orders.AppendInServiceOrder(segments);
        var owners = segments.Select(id =>
        {
            orders.Segments.TryGet(id, out var segment);
            return segment.Order;
        }).Distinct();

        foreach (var order in owners)
        {
            foreach (var id in orders.Walls.Of(order).ToArray())
            {
                orders.Walls.TryGet(id, out var wall);
                var position = -1;
                foreach (var section in wall.Sections)
                {
                    // The sections go in the order of the line, so each is looked for past the one before.
                    position = wall.Cells.IndexOf(section.Cell, position + 1);
                    orders.Segments.TryGet(section.Segment, out var segment);
                    if (segment.State == SegmentState.Finished)
                    {
                        yield return new StandingWall(section.Cell, section.Base, section.Crown, wall.Facing)
                        {
                            Order = order,
                            Wall = id,
                            Line = wall.Line?.Share(position, wall.Cells.Length),
                        };
                    }
                }
            }
        }
    }

    /// <summary>The highest crown of the walls of a cell.</summary>
    public bool TryGetCrown(CellIndex cell, out Elevation crown)
    {
        var found = _byCell.TryGetValue(cell, out var here);
        crown = found ? new Elevation(here!.Max(wall => wall.Crown.Units)) : default;
        return found;
    }

    /// <summary>The level a cut bank starts from when it goes past a wall to the ground it holds: that of the
    /// cell as seen from one beside its face, up to the crown of its walls.</summary>
    public double CutBankFrom(GridCell from, GridCell to, double bank)
    {
        foreach (var wall in At(from))
        {
            if (wall.SideOf(from, to) != 0)
            {
                bank = Math.Max(bank, wall.Crown.Units);
            }
        }

        return bank;
    }

    /// <summary>Whether a fill bank is held back by a face: none goes against it below the crown.</summary>
    public bool Stops(GridCell from, int fromLevel, GridCell to, int toLevel) =>
        At(to).Any(wall => wall.SideOf(to, from) != 0 && toLevel <= wall.Crown.Units)
        || At(from).Any(wall => wall.SideOf(from, to) != 0 && fromLevel <= wall.Crown.Units);

    /// <summary>Whether cutting down to these levels leaves a wall without its support: below its base in its
    /// cell or in one beside it (rule 9).</summary>
    /// <param name="counts">The walls that may not lose it.</param>
    public bool LosesSupport(IEnumerable<PlannedCell> cells, Func<StandingWall, bool> counts)
    {
        var cuts = cells.Where(cell => cell.Target.Units < cell.Current.Units)
            .ToDictionary(cell => cell.Cell, cell => cell.Target.Units);

        return cuts.Count > 0 && _all.Any(wall => counts(wall) && IsUndermined(wall, cuts));
    }

    /// <summary>
    /// Lowers the fills that stand over the crown of a wall to the bank that climbs from it, at the angle of a
    /// fill, inside the area (rule 9 and F5).
    /// </summary>
    /// <returns>The cells of the walls whose bank does not fit in the area or is too wide.</returns>
    public IReadOnlyList<CellIndex> Bank(
        ITerrainReader terrain, IDictionary<CellIndex, PlannedCell> area, double risePerM, double maxWidthM)
    {
        var drawn = area.ToDictionary(entry => entry.Key, entry => entry.Value.Target);
        var limits = new Dictionary<CellIndex, int>();
        var unfit = new SortedSet<int>();
        foreach (var wall in _all)
        {
            if (!IsBuried(terrain, drawn, wall)
                && !TryBank(terrain, drawn, wall, new BankShape(risePerM, maxWidthM), limits))
            {
                unfit.Add(wall.Cell.Value);
            }
        }

        foreach (var (cell, limit) in limits)
        {
            var planned = area[cell];
            var level = Math.Max(planned.Current.Units, Math.Min(planned.Target.Units, limit));
            area[cell] = planned with { Target = new Elevation(level) };
        }

        return [.. unfit.Select(value => new CellIndex(value))];
    }

    private List<StandingWall> At(GridCell cell) =>
        _byCell.TryGetValue(_shape.IndexOf(cell), out var here) ? here : [];

    private bool IsUndermined(StandingWall wall, Dictionary<CellIndex, int> cuts)
    {
        var at = _shape.CellAt(wall.Cell);
        foreach (var next in wall.IsRock ? Around(at) : Around(at).Append(at))
        {
            if (cuts.TryGetValue(_shape.IndexOf(next), out var level) && level < wall.Base.Units)
            {
                return true;
            }
        }

        return false;
    }

    // A wall the order fills over its crown on both sides holds no bank. Ground already there does not count.
    private bool IsBuried(ITerrainReader terrain, Dictionary<CellIndex, Elevation> drawn, StandingWall wall)
    {
        var at = _shape.CellAt(wall.Cell);
        var (dx, dz) = StepGeometry.Offset(wall.Facing);

        bool IsFilledOverTheCrown(GridCell beside) =>
            IsOnTheMap(beside)
            && drawn.TryGetValue(_shape.IndexOf(beside), out var target)
            && target.Units > wall.Crown.Units
            && target.Units > terrain.Surface(_shape.IndexOf(beside)).Units;

        return IsFilledOverTheCrown(new GridCell(at.X + dx, at.Z + dz))
            && IsFilledOverTheCrown(new GridCell(at.X - dx, at.Z - dz));
    }

    // Spreads out from the wall over the area for as long as the fill stands over the bank. The cell of the
    // wall is crossed even if nothing is filled over it: the bank may start beside it.
    private bool TryBank(
        ITerrainReader terrain,
        Dictionary<CellIndex, Elevation> drawn,
        StandingWall wall,
        BankShape shape,
        Dictionary<CellIndex, int> limits)
    {
        var from = _shape.CellAt(wall.Cell);
        var seen = new HashSet<GridCell> { from };
        var open = new Queue<GridCell>([from]);
        var fits = true;
        while (open.TryDequeue(out var at))
        {
            var cell = _shape.IndexOf(at);
            var isOver = drawn.TryGetValue(cell, out var target) && IsOver(terrain, wall, shape, at, target);
            if (isOver)
            {
                var limit = LimitAt(wall, shape, from, at);
                limits[cell] = limits.TryGetValue(cell, out var other) ? Math.Min(other, limit) : limit;
                fits &= target.Units - wall.Crown.Units <= shape.RisePerM * shape.MaxWidthM
                    && HasRoomBeyond(terrain, drawn, wall, shape, at);
            }

            if (isOver || at == from)
            {
                Spread(wall, at, seen, open);
            }
        }

        return fits;
    }

    private void Spread(StandingWall wall, GridCell at, HashSet<GridCell> seen, Queue<GridCell> open)
    {
        var from = _shape.CellAt(wall.Cell);
        foreach (var next in Around(at))
        {
            if (wall.SideOf(from, next) != 0 && !_byCell.ContainsKey(_shape.IndexOf(next)) && seen.Add(next))
            {
                open.Enqueue(next);
            }
        }
    }

    private bool IsOver(
        ITerrainReader terrain, StandingWall wall, BankShape shape, GridCell at, Elevation target) =>
        target.Units > terrain.Surface(_shape.IndexOf(at)).Units
        && target.Units > LimitAt(wall, shape, _shape.CellAt(wall.Cell), at);

    // Past a capped cell, going away from the wall, the area has to go on or the ground has to be there.
    private bool HasRoomBeyond(
        ITerrainReader terrain,
        Dictionary<CellIndex, Elevation> drawn,
        StandingWall wall,
        BankShape shape,
        GridCell at)
    {
        var from = _shape.CellAt(wall.Cell);
        var (dx, dz) = StepGeometry.Offset(wall.Facing);

        bool GoesOn(int away)
        {
            var beyond = new GridCell(at.X + (away * dx), at.Z + (away * dz));
            if (!IsOnTheMap(beyond))
            {
                return false;
            }

            var cell = _shape.IndexOf(beyond);
            return drawn.ContainsKey(cell) || terrain.Surface(cell).Units >= LimitAt(wall, shape, from, beyond);
        }

        // From the cell of the wall itself the bank may go down either side.
        var side = wall.SideOf(from, at);
        return side == 0 ? GoesOn(1) || GoesOn(-1) : GoesOn(side);
    }

    // The face is at the border of the cell of the wall, half a cell from its centre.
    private static int LimitAt(StandingWall wall, BankShape shape, GridCell from, GridCell at)
    {
        double x = at.X - from.X;
        double z = at.Z - from.Z;
        var runM = Math.Max(0, (Math.Sqrt((x * x) + (z * z)) - 0.5) * CellM);

        return (int)Math.Min(int.MaxValue, wall.Crown.Units + Math.Floor(shape.RisePerM * runM));
    }

    private bool IsOnTheMap(GridCell cell) =>
        cell.X >= 0 && cell.X < _shape.WidthCells && cell.Z >= 0 && cell.Z < _shape.HeightCells;

    private IEnumerable<GridCell> Around(GridCell at)
    {
        for (var z = at.Z - 1; z <= at.Z + 1; z++)
        {
            for (var x = at.X - 1; x <= at.X + 1; x++)
            {
                var next = new GridCell(x, z);
                if (next != at && IsOnTheMap(next))
                {
                    yield return next;
                }
            }
        }
    }

    private readonly record struct BankShape(double RisePerM, double MaxWidthM);
}
