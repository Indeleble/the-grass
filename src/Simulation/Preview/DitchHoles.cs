using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>Where the holes of a capture are and how a trace runs over them.</summary>
/// <remarks>A cell of water or of a trench is a hole while it is lower than its banks. Which ones those are is told by
/// the axis of the trench; a bed has none, and its banks are the closest ones.</remarks>
internal sealed class DitchHoles(WorldCapture capture, CaptureTerrainReader terrain)
{
    private const int Unknown = int.MaxValue;

    private readonly HashSet<CellIndex> _candidates = CandidatesOf(capture);
    private readonly HashSet<CellIndex> _openTrenches = OpenTrenchesOf(capture);
    private readonly HashSet<CellIndex> _levelled = LevelledOf(capture);
    private readonly Dictionary<CellIndex, Lazy<Mm2[][]>> _axes = AxesOf(capture);
    private readonly Dictionary<CellIndex, bool> _isBetweenBanks = [];

    public CaptureTerrainReader Terrain => terrain;

    /// <returns>Whether a cell is of water or of a trench, and neither was it filled back nor the ground beside it dug
    /// down to it.</returns>
    public bool MayBeHole(CellIndex cell) => _candidates.Contains(cell) && !IsLevelWithTheLand(cell);

    /// <returns>The faces of a stroke and the cells they join, from its start; null if the rules of the ditch
    /// have to refuse it whole.</returns>
    public (IReadOnlyList<FaceIndex> Faces, List<CellIndex> Cells)? ChainOf(Stroke stroke)
    {
        var (width, height) = (terrain.Shape.WidthCells, terrain.Shape.HeightCells);
        ChannelChain chain;
        try
        {
            chain = GridResolve.ResolveChannel(stroke, width, height, DitchMouths.FreeFaces.Instance);
        }
        catch (ArgumentException)
        {
            // An arc may bend past what a position can hold.
            return null;
        }

        if (chain.Fault != ChannelFault.None)
        {
            return null;
        }

        var faces = chain.Faces.Select(face => face.Face).ToArray();

        return (faces, DitchMouths.CellsOf(stroke, faces, terrain.Shape));
    }

    // The bed, the wadis, the pond and the dug trenches: what a road or a level area dug has no shape.
    private static HashSet<CellIndex> CandidatesOf(WorldCapture capture)
    {
        var candidates = new HashSet<CellIndex>(capture.Water);
        foreach (var excavation in capture.Earthworks.Excavations.Where(each => !each.Shapes.IsEmpty))
        {
            candidates.UnionWith(excavation.Cells);
        }

        return candidates;
    }

    // Those whose last trench has not been filled since. An order that also filled a cell it dug was cancelled, and
    // filled it back.
    private static HashSet<CellIndex> OpenTrenchesOf(WorldCapture capture)
    {
        var open = new HashSet<CellIndex>();
        foreach (var excavation in capture.Earthworks.Excavations)
        {
            if (!excavation.Shapes.IsEmpty)
            {
                open.UnionWith(excavation.Cells);
            }

            open.ExceptWith(excavation.Filled);
        }

        return open;
    }

    // What was dug without a shape: a level area, a terrace or a road.
    private static HashSet<CellIndex> LevelledOf(WorldCapture capture) =>
        [.. capture.Earthworks.Excavations.Where(each => each.Shapes.IsEmpty).SelectMany(each => each.Cells)];

    // The axes of the last trench that dug each cell.
    private static Dictionary<CellIndex, Lazy<Mm2[][]>> AxesOf(WorldCapture capture)
    {
        var axes = new Dictionary<CellIndex, Lazy<Mm2[][]>>();
        foreach (var excavation in capture.Earthworks.Excavations.Where(each => !each.Shapes.IsEmpty))
        {
            var ofOrder = new Lazy<Mm2[][]>(() => [.. excavation.Shapes.Select(AxisOf)]);
            foreach (var cell in excavation.Cells)
            {
                axes[cell] = ofOrder;
            }
        }

        return axes;
    }

    private static Mm2[] AxisOf(ExcavationShape shape) => shape.Pieces.IsDefaultOrEmpty
        ? [.. shape.Axis]
        : [.. GridResolve.PolylineOf(new Stroke([.. shape.Axis.Select(point => new StrokePoint(point))], shape.Pieces.AsSpan()))];

    // Whether a cell joins land without going up, by cells that are not between higher banks either: past one that is,
    // the land is at the way out of the hole. As generated or as dug a hole is told by the chain alone, so what tells
    // is what was changed since: any land beside a filled cell, and the land that was dug beside another.
    private bool IsLevelWithTheLand(CellIndex cell)
    {
        if (!capture.Holds(cell) || IsBetweenHigherBanks(cell))
        {
            return false;
        }

        var seen = new HashSet<CellIndex> { cell };
        var pending = new Queue<CellIndex>(seen);
        while (pending.TryDequeue(out var at))
        {
            foreach (var beside in Beside(at).Where(each => SurfaceOf(each) <= SurfaceOf(at)))
            {
                if (!_candidates.Contains(beside))
                {
                    if (IsFilled(at) || _levelled.Contains(beside))
                    {
                        return true;
                    }
                }
                else if (!IsBetweenHigherBanks(beside) && seen.Add(beside))
                {
                    pending.Enqueue(beside);
                }
            }
        }

        return false;
    }

    // The fills under an open trench are of the ground it was dug in.
    private bool IsFilled(CellIndex cell) => !_openTrenches.Contains(cell) && terrain.Column(cell).FillCount > 0;

    private bool IsBetweenHigherBanks(CellIndex cell)
    {
        if (!_isBetweenBanks.TryGetValue(cell, out var isBetween))
        {
            isBetween = _axes.TryGetValue(cell, out var axes)
                ? BanksOfTrench(cell, axes.Value).Lower > SurfaceOf(cell)
                : IsBetweenBanksOfBed(cell);
            _isBetweenBanks.Add(cell, isBetween);
        }

        return isBetween;
    }

    // Across the bed is the way its banks are closest: the other may run along it. One higher bank is enough for a bed
    // nobody filled, which goes on giving water beside a pit. In a filled one, the closest may be a closed end and a
    // way out; then the other way tells.
    private bool IsBetweenBanksOfBed(CellIndex cell)
    {
        var surface = SurfaceOf(cell);
        Banks[] both = [BanksAlong(cell, new(1, 0), null), BanksAlong(cell, new(0, 1), null)];
        var closest = Array.FindAll(both, each => each.Width == both.Min(other => other.Width));
        if (!IsFilled(cell))
        {
            return Array.Exists(closest, each => each.Higher > surface);
        }

        return Array.TrueForAll(closest, each => each.Lower > surface)
            || (Array.Exists(closest, each => each.Lower < surface && each.Higher > surface)
                && Array.Exists(both, each => each.Lower > surface && each.Higher < Unknown));
    }

    private Banks BanksOfTrench(CellIndex cell, Mm2[][] axes)
    {
        var centre = CentreOf(terrain.Shape.CellAt(cell));
        var chord = axes.SelectMany(axis => Enumerable.Range(0, axis.Length - 1).Select(k => (
                Chord: new Chord(axis[k], axis[k + 1], k == 0, k == axis.Length - 2),
                Away: AxisQueries.ClosestPointOnAxis(centre, [new(0, axis.AsMemory(k, 2))], int.MaxValue)!.Value)))
            .MinBy(each => each.Away.SquaredDistanceMm2).Chord;

        return BanksAlong(cell, chord.Across, chord);
    }

    private Banks BanksAlong(CellIndex cell, Step step, Chord? chord)
    {
        var (before, after) = (BankTowards(cell, new(-step.X, -step.Z), chord), BankTowards(cell, step, chord));

        return new(
            before.Steps + after.Steps, Math.Min(before.Surface, after.Surface),
            Math.Max(before.Surface, after.Surface));
    }

    // The first land that way, or where the capture ends, as high as can be. Land past the end of a trench is no bank
    // of it: the cells there are ragged if the trench is askew.
    private (int Steps, int Surface) BankTowards(CellIndex from, Step step, Chord? chord)
    {
        const double Half = 0.5;
        var start = terrain.Shape.CellAt(from);
        for (var steps = 1; ; steps++)
        {
            var at = new GridCell(
                (int)Math.Floor(start.X + Half + (step.X * steps)), (int)Math.Floor(start.Z + Half + (step.Z * steps)));
            if (!IsCaptured(at))
            {
                return (steps, Unknown);
            }

            var bank = terrain.Shape.IndexOf(at);
            if (!_candidates.Contains(bank) && chord?.IsPastAnEnd(CentreOf(at), CentreOf(start)) != true)
            {
                return (steps, SurfaceOf(bank));
            }
        }
    }

    private static Mm2 CentreOf(GridCell cell) => new(
        (cell.X * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2),
        (cell.Z * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2));

    private int SurfaceOf(CellIndex cell) => terrain.Surface(cell).Units;

    private IEnumerable<CellIndex> Beside(CellIndex cell)
    {
        var at = terrain.Shape.CellAt(cell);
        GridCell[] around = [new(at.X, at.Z - 1), new(at.X - 1, at.Z), new(at.X + 1, at.Z), new(at.X, at.Z + 1)];

        return around.Where(IsCaptured).Select(terrain.Shape.IndexOf);
    }

    private bool IsCaptured(GridCell cell) =>
        cell.X >= 0 && cell.X < terrain.Shape.WidthCells && cell.Z >= 0 && cell.Z < terrain.Shape.HeightCells
        && capture.Holds(terrain.Shape.IndexOf(cell));

    // How far apart the land on both sides of a cell is, and its surfaces.
    private readonly record struct Banks(int Width, int Lower, int Higher);

    // From a cell to the next, one at most each way.
    private readonly record struct Step(double X, double Z);

    // A part of the axis of a trench, and whether the trench ends with it.
    private readonly record struct Chord(Mm2 From, Mm2 To, bool IsFirst, bool IsLast)
    {
        private long X => To.X - From.X;

        private long Z => To.Z - From.Z;

        public Step Across => Math.Max(Math.Abs(X), Math.Abs(Z)) is var longest and > 0
            ? new(-Z / (double)longest, X / (double)longest)
            : new(1, 0);

        // Further than the cell it is a bank of, which may stand out itself.
        public bool IsPastAnEnd(Mm2 land, Mm2 cell)
        {
            var (at, own, length) = (Along(land), Along(cell), Along(To));

            return (IsFirst && at < Math.Min(0, own)) || (IsLast && at > Math.Max(length, own));
        }

        private long Along(Mm2 point) => ((point.X - From.X) * X) + ((point.Z - From.Z) * Z);
    }
}
