using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>A run of the faces of a trace that stays on land but for the face of each mouth.</summary>
public readonly record struct DitchStretch(int FirstFace, int FaceCount, bool OpensAtStart, bool OpensAtEnd);

/// <summary>A stretch as a stroke of its own.</summary>
/// <param name="FirstPrimitive">Of the trace it was cut from, as is <paramref name="LastPrimitive"/>.</param>
public sealed record DitchPiece(Stroke Stroke, int FirstPrimitive, int LastPrimitive);

/// <summary>Where a trace stops at the shore of a hole (rule 32 of the trace tools).</summary>
public static class DitchMouths
{
    // Technical values: how far past the shore a cut may go, and how far aside of the line, for the stroke to start
    // or end in the cell of the hole. The first that does is taken: 1 mm along the line but at a corner.
    private static readonly int[] IntoTheHoleMm = [1, 2, 4, 8];
    private static readonly int[] AsideMm = [0, -1, 1, -2, 2];

    /// <param name="chain">The cells of a trace from its start: one more than its faces.</param>
    /// <param name="candidates">Cells of water or of a trench. One is a hole only if it is lower than the land the
    /// chain passes to beside it, so one filled back is land.</param>
    /// <remarks>[PREGUNTA: applied the recommended: a chain with no land at all is in the hole, also along a bed
    /// that was filled back, as it has no land to be told against.]</remarks>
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

    /// <summary>The part of a trace that starts and ends in the same cells as a stretch of its faces: lines stay
    /// lines and arcs stay on their circle. An end that is no mouth is that of the trace.</summary>
    /// <remarks>Between them it may take a corner by the other cell, as the chords of a shorter arc are others.
    /// </remarks>
    /// <param name="faces">Those of the whole trace, which the stroke is inside the map for.</param>
    /// <returns>Null if no cut near the shores ends in those cells.</returns>
    public static DitchPiece? Cut(
        Stroke stroke, IReadOnlyList<FaceIndex> faces, DitchStretch stretch, GridShape shape, int minRadiusMm)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        ArgumentNullException.ThrowIfNull(faces);
        ArgumentNullException.ThrowIfNull(shape);
        var cells = CellsOf(stroke, faces, shape);
        var lastFace = stretch.FirstFace + stretch.FaceCount - 1;
        var (first, last) = (cells[stretch.FirstFace], cells[lastFace + 1]);
        var path = new Path(stroke, minRadiusMm);
        var start = stretch.OpensAtStart ? CutAtStart(path, faces[stretch.FirstFace], first, shape) : path.Start;
        var end = start is { } from && stretch.OpensAtEnd
            ? CutAtEnd(path, from, faces[lastFace], last, shape)
            : path.End;
        if (start is not { } begins || end is not { } ends)
        {
            return null;
        }

        var piece = path.Between(begins, ends);

        return EndsOf(piece, shape) == (first, last) ? piece : null;
    }

    private static Place? CutAtStart(Path path, FaceIndex mouth, CellIndex hole, GridShape shape) =>
        path.Crossing(mouth, shape, from: 0, takesLast: true) is { } shore
            ? Near(path.At(shore), path, -1, isStart: true,
                cut => EndsOf(path.Between(cut, path.End), shape)?.First == hole)
            : null;

    private static Place? CutAtEnd(Path path, Place start, FaceIndex mouth, CellIndex hole, GridShape shape) =>
        path.Crossing(mouth, shape, start.Along, takesLast: false) is { } shore
            ? Near(path.At(shore), path, 1, isStart: false,
                cut => EndsOf(path.Between(start, cut), shape)?.Last == hole)
            : null;

    // The cells a part starts and ends in; null if it has no face.
    private static (CellIndex First, CellIndex Last)? EndsOf(DitchPiece? piece, GridShape shape)
    {
        if (piece is null)
        {
            return null;
        }

        var faces = GridResolve.ResolveChannel(piece.Stroke, shape.WidthCells, shape.HeightCells, FreeFaces.Instance)
            .Faces.Select(face => face.Face).ToArray();
        if (faces.Length == 0)
        {
            return null;
        }

        var cells = CellsOf(piece.Stroke, faces, shape);

        return (cells[0], cells[^1]);
    }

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

    private static Place? Near(Place shore, Path path, int way, bool isStart, Func<Place, bool> gives)
    {
        foreach (var into in IntoTheHoleMm)
        {
            var onTheLine = path.At(shore.Along + (way * into));
            foreach (var x in AsideMm)
            {
                foreach (var z in AsideMm)
                {
                    var cut = onTheLine with
                    {
                        Position = new Mm2(onTheLine.Position.X + x, onTheLine.Position.Z + z),
                        IsStart = isStart,
                    };
                    if (gives(cut))
                    {
                        return cut;
                    }
                }
            }
        }

        return null;
    }

    /// <summary>Every face is free: only where a trace runs is asked, not what is in its way.</summary>
    internal sealed class FreeFaces : IFaceReader
    {
        public static readonly FreeFaces Instance = new();

        public FaceUse UseOf(FaceIndex face) => FaceUse.Free;
    }

    // A point of a stroke: how far along it, on which primitive, and which end of a part it is.
    private readonly record struct Place(double Along, int Primitive, Mm2 Position, bool IsStart = false);

    // The side of a cell that a face is: a line of the grid between two of its crossings.
    private readonly record struct Edge(bool IsSouth, long Line, long Low)
    {
        public static Edge Of(FaceIndex face, GridShape shape)
        {
            var cell = shape.CellAt(new CellIndex(face.Value / 2));
            var isSouth = face.Value % 2 == 1;

            return new(
                isSouth,
                (long)((isSouth ? cell.Z : cell.X) + 1) * GridResolve.CellSizeMm,
                (long)(isSouth ? cell.X : cell.Z) * GridResolve.CellSizeMm);
        }

        /// <returns>The part of a segment at which it goes through the side; null if it does not.</returns>
        public double? CrossedAt(Mm2 from, Mm2 to)
        {
            var (a, b) = IsSouth ? (from.Z, to.Z) : (from.X, to.X);
            if (a == b)
            {
                return null;
            }

            var part = (double)(Line - a) / (b - a);
            var (c, d) = IsSouth ? (from.X, to.X) : (from.Z, to.Z);
            var across = c + ((d - c) * part);

            return part is >= 0 and <= 1 && across >= Low - 1 && across <= Low + GridResolve.CellSizeMm + 1
                ? part
                : null;
        }
    }

    // A stroke walked by its length, over the chords its faces are told by.
    private sealed class Path
    {
        private readonly Stroke _stroke;
        private readonly int _minRadiusMm;
        private readonly List<(Mm2 From, Mm2 To, double Start, double Length, int Primitive)> _chords = [];

        public Path(Stroke stroke, int minRadiusMm)
        {
            (_stroke, _minRadiusMm) = (stroke, minRadiusMm);
            var along = 0.0;
            for (var i = 0; i < stroke.Primitives.Length; i++)
            {
                var (start, end) = (stroke.Points[i].Position, stroke.Points[i + 1].Position);
                var sagitta = stroke.Primitives[i].SagittaMm;
                var vertices = new Mm2[ArcSampling.ChordCount(start, end, sagitta) + 1];
                ArcSampling.WriteVertices(start, end, sagitta, vertices);
                for (var j = 1; j < vertices.Length; j++)
                {
                    var length = Distance(vertices[j - 1], vertices[j]);
                    _chords.Add((vertices[j - 1], vertices[j], along, length, i));
                    along += length;
                }
            }

            Start = new(0, 0, stroke.Points[0].Position, IsStart: true);
            End = new(along, stroke.Primitives.Length - 1, stroke.Points[^1].Position);
        }

        public Place Start { get; }

        public Place End { get; }

        public Place At(double along)
        {
            var clamped = Math.Clamp(along, 0, End.Along);
            var chord = _chords.Find(each => each.Start + each.Length >= clamped);
            var part = chord.Length > 0 ? (clamped - chord.Start) / chord.Length : 0;
            var x = chord.From.X + ((chord.To.X - chord.From.X) * part);
            var z = chord.From.Z + ((chord.To.Z - chord.From.Z) * part);
            if (_stroke.Primitives[chord.Primitive].SagittaMm != 0)
            {
                // From the chord out to the circle of the arc.
                var (centreX, centreZ, radius) = CircleOf(chord.Primitive);
                var scale = radius / DetMath.Sqrt(Square(x - centreX) + Square(z - centreZ));
                (x, z) = (centreX + ((x - centreX) * scale), centreZ + ((z - centreZ) * scale));
            }

            return new(clamped, chord.Primitive, new Mm2(GeoRound.ToInt32(x), GeoRound.ToInt32(z)));
        }

        // How far along the path it goes through the face of the grid, at or after a distance.
        public double? Crossing(FaceIndex face, GridShape shape, double from, bool takesLast)
        {
            var edge = Edge.Of(face, shape);
            double? found = null;
            foreach (var chord in _chords)
            {
                if (edge.CrossedAt(chord.From, chord.To) is not { } part
                    || chord.Start + (chord.Length * part) is var along && along < from)
                {
                    continue;
                }

                found = along;
                if (!takesLast)
                {
                    break;
                }
            }

            return found;
        }

        public DitchPiece? Between(Place start, Place end)
        {
            var points = new List<StrokePoint>();
            var primitives = new List<Primitive>();
            var (first, last) = (0, 0);
            for (var i = start.Primitive; i <= end.Primitive; i++)
            {
                var from = PointAt(i, start);
                var to = PointAt(i + 1, end);
                if (from.Position == to.Position)
                {
                    continue;
                }

                if (points.Count == 0)
                {
                    points.Add(from);
                    first = i;
                }

                var isWhole = from == _stroke.Points[i] && to == _stroke.Points[i + 1];
                points.Add(to);
                primitives.Add(isWhole ? _stroke.Primitives[i] : Part(i, from.Position, to.Position));
                last = i;
            }

            return primitives.Count == 0
                ? null
                : new(new Stroke(points.ToArray(), primitives.ToArray()), first, last);
        }

        // A control point of the stroke, or the cut that takes its place: a start cut replaces the point its
        // primitive leaves from, an end cut the one it arrives at.
        private StrokePoint PointAt(int point, Place cut)
        {
            var isReplaced = point == (cut.IsStart ? cut.Primitive : cut.Primitive + 1);

            return isReplaced && cut.Position != _stroke.Points[point].Position
                ? new StrokePoint(cut.Position)
                : _stroke.Points[point];
        }

        // The arc of the same circle between two of its points; towards the line while tighter than the radius.
        private Primitive Part(int primitive, Mm2 start, Mm2 end)
        {
            var sagitta = _stroke.Primitives[primitive].SagittaMm;
            if (sagitta == 0)
            {
                return default;
            }

            var radius = CircleOf(primitive).Radius;
            var half = Distance(start, end) / 2;
            var size = GeoRound.ToInt32(radius - DetMath.Sqrt(Math.Max(0, Square(radius) - Square(half))));
            var signed = Math.Sign(sagitta) * size;
            var keepsTheRadius = ArcRadius.IsAtLeast(
                _stroke.Points[primitive].Position, _stroke.Points[primitive + 1].Position, sagitta, _minRadiusMm);
            while (signed != 0 && (!ArcSampling.FitsItsChord(start, end, signed)
                || (keepsTheRadius && !ArcRadius.IsAtLeast(start, end, signed, _minRadiusMm))))
            {
                signed -= Math.Sign(signed);
            }

            return new(signed);
        }

        // Its sagitta is to the left of the way, its centre on the other side of the chord unless over half a turn.
        private (double X, double Z, double Radius) CircleOf(int primitive)
        {
            var (from, to) = (_stroke.Points[primitive].Position, _stroke.Points[primitive + 1].Position);
            double sagitta = _stroke.Primitives[primitive].SagittaMm;
            var chord = Distance(from, to);
            var radius = (Square(chord / 2) + Square(sagitta)) / (2 * Math.Abs(sagitta));
            var back = (sagitta - (Math.Sign(sagitta) * radius)) / chord;

            return (
                ((from.X + to.X) / 2.0) + ((to.Z - from.Z) * back),
                ((from.Z + to.Z) / 2.0) - ((to.X - from.X) * back),
                radius);
        }

        private static double Distance(Mm2 from, Mm2 to) =>
            DetMath.Sqrt(Square((double)to.X - from.X) + Square((double)to.Z - from.Z));

        private static double Square(double value) => value * value;
    }
}
