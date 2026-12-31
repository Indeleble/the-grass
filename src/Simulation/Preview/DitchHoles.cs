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

    // Whether a cell of water or of a trench was filled up to the land beside it, or beside the other filled cells it
    // joins without going up. Only what was filled is walked: a bed as generated is told by the chain alone.
    private bool IsFilledBack(CellIndex cell)
    {
        if (!capture.Holds(cell) || !IsFilled(cell))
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

    private bool IsFilled(CellIndex cell) => _candidates.Contains(cell) && terrain.Column(cell).FillCount > 0;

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
}
