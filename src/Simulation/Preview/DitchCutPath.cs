using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Preview;

/// <summary>A point of a stroke: how far along it, on which primitive, and which end of a part it is.</summary>
internal readonly record struct DitchPlace(double Along, int Primitive, Mm2 Position, bool IsStart = false);

/// <summary>The side of a cell that a face is: a line of the grid between two of its crossings.</summary>
internal readonly record struct CellSide(bool IsSouth, long Line, long Low)
{
    public static CellSide Of(FaceIndex face, GridShape shape)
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

/// <summary>A stroke walked by its length, over the chords its faces are told by.</summary>
internal sealed class DitchCutPath
{
    // Technical values: how far past the shore a cut may go, and how far aside of the line. The nearest that gives the
    // stretch is taken: 1 mm along the line but at a corner, or where the line grazes the shore. A chord strays from
    // its arc as far as the tolerance, and a cut arc has other chords.
    private static readonly int[] IntoTheHoleMm = [1, 2, 4, 8, 16, 32, 64, 128, 256];
    private static readonly int[] AsideMm = [0, 1, 2, 4, 8, ArcSampling.ToleranceMm + 2];

    // To go aside bends the trace and to go on does not, so this many millimetres on are preferred to one aside.
    private const int IntoPerAside = 64;

    // A point on the chord of an arc is off its circle, which at the end of a long arc adds more than it is off to
    // the length: it comes after those on the circle, as if it were a millimetre aside.
    private static readonly (int Aside, int Past, bool IsOnTheChord)[] Offsets =
    [
        .. from aside in AsideMm
           from past in IntoTheHoleMm
           from isOnTheChord in (bool[])[false, true]
           orderby past + ((aside + (isOnTheChord ? 1 : 0)) * IntoPerAside)
           select (aside, past, isOnTheChord),
    ];

    private readonly Stroke _stroke;
    private readonly int _minRadiusMm;
    private readonly List<(Mm2 From, Mm2 To, double Start, double Length, int Primitive)> _chords = [];

    public DitchCutPath(Stroke stroke, int minRadiusMm)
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

    public DitchPlace Start { get; }

    public DitchPlace End { get; }

    /// <param name="isOnTheChord">Whether a point of an arc is left on its chord and not taken out to its circle.
    /// </param>
    public DitchPlace At(double along, bool isOnTheChord)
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
        var edge = CellSide.Of(face, shape);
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

    /// <returns>The points of the cell of a hole around where the path goes into it, the nearest first.</returns>
    /// <param name="way">1 if the hole is further on, -1 if it comes before.</param>
    public List<DitchPlace> CutsNear(double shore, int way, GridCell hole)
    {
        var cuts = new List<DitchPlace>();
        foreach (var (aside, past, isOnTheChord) in Offsets)
        {
            var place = At(shore + (way * past), isOnTheChord);
            var around = Around(aside).Select(offset => place with
            {
                Position = new Mm2(place.Position.X + offset.X, place.Position.Z + offset.Z),
                IsStart = way < 0,
            });
            cuts.AddRange(around.Where(cut => IsIn(hole, cut.Position)));
        }

        return [.. cuts.DistinctBy(cut => (cut.Primitive, cut.Position))];
    }

    /// <returns>Whether a part of the path strays from the line of a side no more than a chord from its arc.</returns>
    public bool IsAlong(CellSide side, double from, double to) => _chords
        .Where(chord => chord.Start > from && chord.Start < to)
        .Select(chord => chord.From)
        .Append(At(from, isOnTheChord: true).Position)
        .Append(At(to, isOnTheChord: true).Position)
        .All(point => side.DistanceTo(point) <= ArcSampling.ToleranceMm);

    public DitchPiece? Between(DitchPlace start, DitchPlace end)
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
    private StrokePoint PointAt(int point, DitchPlace cut)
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

    private static double Distance(Mm2 from, Mm2 to) =>
        DetMath.Sqrt(Square((double)to.X - from.X) + Square((double)to.Z - from.Z));

    private static double Square(double value) => value * value;
}
