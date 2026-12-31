using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Water;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>A run of the faces of a trace that stays on land but for the face of each mouth.</summary>
public readonly record struct DitchStretch(int FirstFace, int FaceCount, bool OpensAtStart, bool OpensAtEnd);

/// <summary>A stretch as a stroke of its own.</summary>
/// <param name="FirstPrimitive">Of the trace it was cut from, as is <paramref name="LastPrimitive"/>.</param>
public sealed record DitchPiece(Stroke Stroke, int FirstPrimitive, int LastPrimitive);

/// <summary>A stretch and the stroke that gives it; none if no cut near its shores does.</summary>
public readonly record struct DitchCut(DitchStretch Stretch, DitchPiece? Piece);

/// <summary>Where a trace stops at the shore of a hole (rule 32 of the trace tools).</summary>
public static class DitchMouths
{
    // How many cuts further than the first the two ends of a stretch may go between them.
    private const int MaxTries = 200;

    /// <param name="chain">The cells of a trace from its start: one more than its faces.</param>
    /// <param name="candidates">Cells of water or of a trench. One is a hole only if it is lower than the land the
    /// chain passes to beside it. Those of <see cref="IsFilledBack"/> are not to be given: a chain with no land at all
    /// is in the hole.</param>
    public static IReadOnlyList<DitchStretch> Split(
        IReadOnlyList<CellIndex> chain, IReadOnlySet<CellIndex> candidates, Func<CellIndex, int> surface)
    {
        ArgumentNullException.ThrowIfNull(chain);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(surface);
        var isHole = HolesOf(chain, candidates, surface);
        var stretches = new List<DitchStretch>();
        for (var from = 0; from < chain.Count; from++)
        {
            if (isHole[from])
            {
                continue;
            }

            var to = from;
            while (to + 1 < chain.Count && !isHole[to + 1])
            {
                to++;
            }

            // Its mouths are the faces to the cells of the holes beside it.
            var (first, last) = (Math.Max(0, from - 1), Math.Min(chain.Count - 1, to + 1));
            if (last > first)
            {
                stretches.Add(new(first, last - first, from > 0, to < chain.Count - 1));
            }

            from = to;
        }

        return stretches;
    }

    /// <returns>The cells of a stroke from its start: the first one and the one across each of its faces.</returns>
    /// <param name="faces">Those of the stroke, which is inside the map.</param>
    internal static List<CellIndex> CellsOf(Stroke stroke, IReadOnlyList<FaceIndex> faces, GridShape shape)
    {
        var grid = new FaceChannels(shape);
        var cells = new List<CellIndex> { GridResolve.StartCellOf(GridResolve.PolylineOf(stroke), shape.WidthCells) };
        foreach (var face in faces)
        {
            var (owner, neighbour) = grid.CellsOf(face);
            cells.Add(cells[^1] == owner ? neighbour : owner);
        }

        return cells;
    }

    /// <summary>Whether a cell of water or of a trench was filled up to the land beside it, or beside the other filled
    /// cells it joins without going up.</summary>
    /// <remarks>Only what was filled is walked: a bed as generated is told by the chain alone.</remarks>
    /// <param name="isKnown">Whether the terrain can be asked for a cell.</param>
    internal static bool IsFilledBack(
        CellIndex cell, IReadOnlySet<CellIndex> candidates, ITerrainReader terrain, Func<CellIndex, bool> isKnown)
    {
        bool IsFilled(CellIndex each) => candidates.Contains(each) && terrain.Column(each).FillCount > 0;
        if (!isKnown(cell) || !IsFilled(cell))
        {
            return false;
        }

        var seen = new HashSet<CellIndex> { cell };
        var pending = new Queue<CellIndex>(seen);
        while (pending.TryDequeue(out var at))
        {
            foreach (var beside in Beside(at, terrain.Shape).Where(isKnown))
            {
                if (terrain.Surface(beside).Units > terrain.Surface(at).Units)
                {
                    continue;
                }

                if (!candidates.Contains(beside))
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

    private static IEnumerable<CellIndex> Beside(CellIndex cell, GridShape shape)
    {
        var at = shape.CellAt(cell);
        GridCell[] around = [new(at.X, at.Z - 1), new(at.X - 1, at.Z), new(at.X + 1, at.Z), new(at.X, at.Z + 1)];

        return around
            .Where(each => each.X >= 0 && each.X < shape.WidthCells && each.Z >= 0 && each.Z < shape.HeightCells)
            .Select(shape.IndexOf);
    }

    /// <summary>The parts of a trace that go through the mouths of each stretch of its faces: lines stay lines and
    /// arcs stay on their circle. An end that is no mouth is that of the trace.</summary>
    /// <remarks>Between its ends a part may take a corner by the other cell, as the chords of a shorter arc are
    /// others, but never by one of a hole.
    /// [PREGUNTA: applied the recommended: a stretch with a mouth and too short for the water to see its faces, as
    /// where the trace grazes the corner of a cell of land, is left out as if it were hole.]</remarks>
    /// <param name="faces">Those of the whole trace, which the stroke is inside the map for.</param>
    /// <param name="isHole">Told of any cell of the map.</param>
    public static IReadOnlyList<DitchCut> Cut(
        Stroke stroke, IReadOnlyList<FaceIndex> faces, IEnumerable<DitchStretch> stretches, GridShape shape,
        int minRadiusMm, Func<CellIndex, bool> isHole)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        ArgumentNullException.ThrowIfNull(faces);
        ArgumentNullException.ThrowIfNull(stretches);
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(isHole);
        var trace = new Trace(new DitchCutPath(stroke, minRadiusMm), faces, CellsOf(stroke, faces, shape), shape, isHole);
        var cuts = new List<DitchCut>();
        foreach (var stretch in stretches)
        {
            var piece = trace.PieceOf(stretch);
            if (!trace.IsSliver(stretch, piece))
            {
                cuts.Add(new(stretch, piece));
            }
        }

        return cuts;
    }

    private static IReadOnlyList<ResolvedFace> FacesOf(DitchPiece piece, GridShape shape) =>
        GridResolve.ResolveChannel(piece.Stroke, shape.WidthCells, shape.HeightCells, FreeFaces.Instance).Faces;

    private static bool[] HolesOf(
        IReadOnlyList<CellIndex> chain, IReadOnlySet<CellIndex> candidates, Func<CellIndex, int> surface)
    {
        var isHole = chain.Select(candidates.Contains).ToArray();
        bool IsLandNoHigher(int land, int cell) =>
            land >= 0 && land < chain.Count && !isHole[land] && surface(chain[cell]) >= surface(chain[land]);

        // What turns out to be land is land for its neighbour in the chain too.
        var changed = true;
        while (changed)
        {
            changed = false;
            for (var i = 0; i < chain.Count; i++)
            {
                if (isHole[i] && (IsLandNoHigher(i - 1, i) || IsLandNoHigher(i + 1, i)))
                {
                    (isHole[i], changed) = (false, true);
                }
            }
        }

        return isHole;
    }

    // A whole trace, with what it is cut by.
    private sealed record Trace(
        DitchCutPath Path, IReadOnlyList<FaceIndex> Faces, List<CellIndex> Cells, GridShape Shape,
        Func<CellIndex, bool> IsHole)
    {
        // How far along the path the mouths of a stretch may be, or its ends where it has none. A path may dip into a
        // hole and come back by the same face, or touch its line without going through, so there may be several
        // pairs: the closest ones first.
        private IEnumerable<(double From, double To)> ShoresOf(DitchStretch stretch)
        {
            var starts = stretch.OpensAtStart ? Path.Crossings(FirstFaceOf(stretch), Shape) : [Path.Start.Along];
            var ends = stretch.OpensAtEnd ? Path.Crossings(LastFaceOf(stretch), Shape) : [Path.End.Along];

            return starts.SelectMany(_ => ends, (from, to) => (from, to))
                .Where(pair => pair.from < pair.to)
                .OrderBy(pair => pair.to - pair.from);
        }

        public DitchPiece? PieceOf(DitchStretch stretch) =>
            ShoresOf(stretch).Select(shores => PieceOf(stretch, shores.From, shores.To))
                .FirstOrDefault(piece => piece is not null);

        // Too short for its faces to have a length, or, if no cut gives it, so near the shore that an arc along it
        // is a line. One with no mouth is what the player drew.
        public bool IsSliver(DitchStretch stretch, DitchPiece? piece)
        {
            if (!stretch.OpensAtStart && !stretch.OpensAtEnd)
            {
                return false;
            }

            if (piece is not null)
            {
                return FacesOf(piece, Shape).Any(face => face.LengthMm < ChannelQuantisation.MinLengthMm);
            }

            var mouth = CellSide.Of(stretch.OpensAtStart ? FirstFaceOf(stretch) : LastFaceOf(stretch), Shape);

            return ShoresOf(stretch).All(shores =>
                shores.To - shores.From < stretch.FaceCount * ChannelQuantisation.MinLengthMm
                || Path.IsAlong(mouth, shores.From, shores.To));
        }

        // Both ends are looked for together, as each changes the chords of the arc they share: the cuts nearest to
        // the shores first.
        private DitchPiece? PieceOf(DitchStretch stretch, double from, double to)
        {
            List<DitchPlace> starts = stretch.OpensAtStart
                ? Path.CutsNear(from, -1, Shape.CellAt(FirstCellOf(stretch)))
                : [Path.Start];
            List<DitchPlace> ends = stretch.OpensAtEnd
                ? Path.CutsNear(to, 1, Shape.CellAt(LastCellOf(stretch)))
                : [Path.End];
            for (var tries = 0; tries <= MaxTries; tries++)
            {
                for (var i = Math.Max(0, tries - ends.Count + 1); i <= Math.Min(tries, starts.Count - 1); i++)
                {
                    if (Path.Between(starts[i], ends[tries - i]) is { } piece && Gives(piece, stretch))
                    {
                        return piece;
                    }
                }
            }

            return null;
        }

        private bool Gives(DitchPiece piece, DitchStretch stretch)
        {
            FaceIndex[] given = [.. FacesOf(piece, Shape).Select(face => face.Face)];
            if (given.Length == 0)
            {
                return false;
            }

            var run = CellsOf(piece.Stroke, given, Shape);

            // An end of the trace on a line of the grid is in the cell its first chord leaves by, which may be another.
            return (stretch.OpensAtStart
                    ? run[0] == FirstCellOf(stretch) && given[0] == FirstFaceOf(stretch)
                    : !IsHole(run[0]))
                && (stretch.OpensAtEnd
                    ? run[^1] == LastCellOf(stretch) && given[^1] == LastFaceOf(stretch)
                    : !IsHole(run[^1]))
                && !run[1..^1].Exists(cell => IsHole(cell));
        }

        private FaceIndex FirstFaceOf(DitchStretch stretch) => Faces[stretch.FirstFace];

        private FaceIndex LastFaceOf(DitchStretch stretch) => Faces[stretch.FirstFace + stretch.FaceCount - 1];

        private CellIndex FirstCellOf(DitchStretch stretch) => Cells[stretch.FirstFace];

        private CellIndex LastCellOf(DitchStretch stretch) => Cells[stretch.FirstFace + stretch.FaceCount];
    }

    /// <summary>Every face is free: only where a trace runs is asked, not what is in its way.</summary>
    internal sealed class FreeFaces : IFaceReader
    {
        public static readonly FreeFaces Instance = new();

        public FaceUse UseOf(FaceIndex face) => FaceUse.Free;
    }
}
