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
    // Technical values: how far past the shore a cut may go, and how far aside of the line. The nearest that gives the
    // stretch is taken: 1 mm along the line but at a corner, or where the line grazes the shore. A chord strays from
    // its arc as far as the tolerance, and a cut arc has other chords.
    private static readonly int[] IntoTheHoleMm = [1, 2, 4, 8, 16, 32, 64, 128, 256];
    private static readonly int[] AsideMm = [0, 1, 2, 4, 8, ArcSampling.ToleranceMm + 2];

    // To go aside bends the trace and to go on does not, so this many millimetres on are preferred to one aside.
    private const int IntoPerAside = 64;

    private static readonly (int Aside, int Into)[] Offsets =
    [
        .. AsideMm.SelectMany(_ => IntoTheHoleMm, (aside, into) => (aside, into))
            .OrderBy(each => each.into + (each.aside * IntoPerAside)),
    ];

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
        var trace = new Trace(new Path(stroke, minRadiusMm), faces, CellsOf(stroke, faces, shape), shape, isHole);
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

    // The points of the cell of a hole around where the path goes into it.
    private static List<Place> CutsNear(Path path, double shore, int way, GridCell hole)
    {
        var cuts = new List<Place>();
        foreach (var (aside, past) in Offsets)
        {
            var along = shore + (way * past);
            Place[] onTheLine = [path.At(along, isOnTheChord: false), path.At(along, isOnTheChord: true)];
            var around =
                from place in onTheLine
                from offset in Around(aside)
                select place with
                {
                    Position = new Mm2(place.Position.X + offset.X, place.Position.Z + offset.Z),
                    IsStart = way < 0,
                };
            cuts.AddRange(around.Where(cut => IsIn(hole, cut.Position)));
        }

        return [.. cuts.DistinctBy(cut => (cut.Primitive, cut.Position))];
    }

    private static (int X, int Z)[] Around(int aside) => aside == 0
        ? [(0, 0)]
        :
        [
            (-aside, 0), (aside, 0), (0, -aside), (0, aside),
            (-aside, -aside), (-aside, aside), (aside, -aside), (aside, aside),
        ];

    // Its sides count: which cell a point of one is in depends on where the line goes.
    private static bool IsIn(GridCell cell, Mm2 position) =>
        position.X >= (long)cell.X * GridResolve.CellSizeMm && position.X <= (cell.X + 1L) * GridResolve.CellSizeMm
        && position.Z >= (long)cell.Z * GridResolve.CellSizeMm && position.Z <= (cell.Z + 1L) * GridResolve.CellSizeMm;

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
        Path Path, IReadOnlyList<FaceIndex> Faces, List<CellIndex> Cells, GridShape Shape,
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

            var mouth = Edge.Of(stretch.OpensAtStart ? FirstFaceOf(stretch) : LastFaceOf(stretch), Shape);

            return ShoresOf(stretch).All(shores =>
                shores.To - shores.From < stretch.FaceCount * ChannelQuantisation.MinLengthMm
                || Path.IsAlong(mouth, shores.From, shores.To));
        }

        // Both ends are looked for together, as each changes the chords of the arc they share: the cuts nearest to
        // the shores first.
        private DitchPiece? PieceOf(DitchStretch stretch, double from, double to)
        {
            List<Place> starts = stretch.OpensAtStart
                ? CutsNear(Path, from, -1, Shape.CellAt(FirstCellOf(stretch)))
                : [Path.Start];
            List<Place> ends = stretch.OpensAtEnd
                ? CutsNear(Path, to, 1, Shape.CellAt(LastCellOf(stretch)))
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

        public long DistanceTo(Mm2 position) => Math.Abs((IsSouth ? position.Z : position.X) - Line);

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

        /// <param name="isOnTheChord">Whether a point of an arc is left on its chord and not taken out to its circle.
        /// </param>
        public Place At(double along, bool isOnTheChord)
        {
            var clamped = Math.Clamp(along, 0, End.Along);
            var chord = _chords.Find(each => each.Start + each.Length >= clamped);
            var part = chord.Length > 0 ? (clamped - chord.Start) / chord.Length : 0;
            var x = chord.From.X + ((chord.To.X - chord.From.X) * part);
            var z = chord.From.Z + ((chord.To.Z - chord.From.Z) * part);
            if (_stroke.Primitives[chord.Primitive].SagittaMm != 0 && !isOnTheChord)
            {
                // From the chord out to the circle of the arc.
                var (centreX, centreZ, radius) = CircleOf(chord.Primitive);
                var scale = radius / DetMath.Sqrt(Square(x - centreX) + Square(z - centreZ));
                (x, z) = (centreX + ((x - centreX) * scale), centreZ + ((z - centreZ) * scale));
            }

            return new(clamped, chord.Primitive, new Mm2(GeoRound.ToInt32(x), GeoRound.ToInt32(z)));
        }

        /// <returns>How far along the path it goes through a face of the grid each time.</returns>
        public List<double> Crossings(FaceIndex face, GridShape shape)
        {
            var edge = Edge.Of(face, shape);
            var found = new List<double>();
            foreach (var chord in _chords)
            {
                if (edge.CrossedAt(chord.From, chord.To) is { } part)
                {
                    found.Add(chord.Start + (chord.Length * part));
                }
            }

            return found;
        }

        /// <returns>Whether a part of the path strays from the line of a side no more than a chord from its arc.</returns>
        public bool IsAlong(Edge side, double from, double to) => _chords
            .Where(chord => chord.Start > from && chord.Start < to)
            .Select(chord => chord.From)
            .Append(At(from, isOnTheChord: true).Position)
            .Append(At(to, isOnTheChord: true).Position)
            .All(point => side.DistanceTo(point) <= ArcSampling.ToleranceMm);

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
