using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>Where the holes of a capture are and how a trace runs over them.</summary>
internal sealed class DitchHoles(WorldCapture capture, CaptureTerrainReader terrain)
{
    private readonly HashSet<CellIndex> _candidates = CandidatesOf(capture);
    private readonly HashSet<CellIndex> _openTrenches = OpenTrenchesOf(capture);

    public CaptureTerrainReader Terrain => terrain;

    /// <returns>Whether a cell is of water or of a trench and has not been filled back.</returns>
    public bool MayBeHole(CellIndex cell) => _candidates.Contains(cell) && !IsFilledBack(cell);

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

    // Whether a cell of water or of a trench was filled up to the land beside it, or beside the other filled cells it
    // joins without going up. Only what was filled is walked: a bed as generated is told by the chain alone. One still
    // lower than both its banks was not filled back, wherever its bed comes out.
    private bool IsFilledBack(CellIndex cell)
    {
        if (!capture.Holds(cell) || !IsFilled(cell) || IsBetweenHigherBanks(cell))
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
                    return true;
                }

                if (IsFilled(beside) && seen.Add(beside))
                {
                    pending.Enqueue(beside);
                }
            }
        }

        return false;
    }

    // The fills under an open trench are of the ground it was dug in.
    private bool IsFilled(CellIndex cell) =>
        _candidates.Contains(cell) && !_openTrenches.Contains(cell) && terrain.Column(cell).FillCount > 0;

    // Across the bed is the way its banks are closest: the other may run along it.
    private bool IsBetweenHigherBanks(CellIndex cell)
    {
        var banks = new[] { BanksAlong(cell, 1, 0), BanksAlong(cell, 0, 1) }.OfType<Banks>().ToList();

        return banks.Count > 0
            && banks.Where(each => each.Width == banks.Min(other => other.Width))
                .All(each => each.Lower > SurfaceOf(cell));
    }

    private Banks? BanksAlong(CellIndex cell, int stepX, int stepZ) =>
        BankTowards(cell, -stepX, -stepZ) is { } before && BankTowards(cell, stepX, stepZ) is { } after
            ? new(before.Steps + after.Steps, Math.Min(SurfaceOf(before.Cell), SurfaceOf(after.Cell)))
            : null;

    // The first land that way; null if the capture ends before.
    private (int Steps, CellIndex Cell)? BankTowards(CellIndex from, int stepX, int stepZ)
    {
        var start = terrain.Shape.CellAt(from);
        for (var steps = 1; ; steps++)
        {
            var at = new GridCell(start.X + (stepX * steps), start.Z + (stepZ * steps));
            if (!IsCaptured(at))
            {
                return null;
            }

            var bank = terrain.Shape.IndexOf(at);
            if (!_candidates.Contains(bank))
            {
                return (steps, bank);
            }
        }
    }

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

    // How far apart the land on both sides of a cell is, and the lower of the two.
    private readonly record struct Banks(int Width, int Lower);
}
