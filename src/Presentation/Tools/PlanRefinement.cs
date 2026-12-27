using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;

namespace TheGrass.Presentation.Tools;

/// <summary>The triangles of a ring as they are drawn: its ears, or its inside refined.</summary>
/// <param name="MaxEdgeMm">The step of the contour it was made for.</param>
/// <param name="Triangles">Three positions each: of the ring, and from its length on of <paramref name="Added"/>.</param>
/// <param name="Added">The points inside the piece.</param>
/// <param name="Failure">What happened to a piece that is not drawn as it should, or null.</param>
internal sealed record PlanFill(
    int MaxEdgeMm, ImmutableArray<int> Triangles, ImmutableArray<PlanPointMm> Added, string? Failure)
{
    // Technical values: a part of a split edge may pass the step by the rounding of its ends to the millimetre, and no
    // side that long is halved. A piece is given at most about this many triangles, for what it costs to build in the
    // worker and to upload in the frame; a square of the longest side takes up to five.
    private const int RoundingMm = 2;
    private const int TrianglesPerPiece = 10_000;
    private const int TrianglesPerSquare = 5;

    public static PlanFill OfEars(PlanEars ears, int maxEdgeMm) => new(
        maxEdgeMm, ears.Triangles, [], ears.Complete ? null : "is not a simple polygon and was only partly cut into triangles");

    public static PlanFill Refined(
        ImmutableArray<PlanPointMm> ring, PlanEars ears, int maxEdgeMm, CancellationToken cancel)
    {
        // A piece not cut whole has faces that overlap or are missing, and halving their sides may never end.
        if (!ears.Complete)
        {
            return OfEars(ears, maxEdgeMm);
        }

        // A large piece takes a longer step inside; its contour keeps that of its neighbours, so no crack opens.
        var forItsSize = (long)Math.Ceiling(
            Math.Sqrt(PlanRefinement.AreaOf(ring, ears.Triangles) * TrianglesPerSquare / TrianglesPerPiece));
        var vertices = new List<PlanPointMm>(ring);
        var triangles = new List<int>();
        var refinement = new PlanRefinement(vertices, Math.Max((long)maxEdgeMm + RoundingMm, forItsSize));
        return refinement.Refine(ears.Triangles, triangles, cancel: cancel)
            ? new(maxEdgeMm, [.. triangles], [.. vertices.Skip(ring.Length)], null)
            : new(maxEdgeMm, ears.Triangles, [], "reached the cap of its inside and was left as its ears");
    }
}

/// <summary>
/// The ears of a piece cross the whole of it, and the ground hides them where it bulges (story 101b). This halves
/// their long sides inside the piece, turning sides as it goes so that the triangles stay well shaped (Delaunay),
/// which keeps a few of them per square metre however large the piece is. The contour is never halved nor turned, so
/// neighbour pieces still share their points.
/// </summary>
internal sealed class PlanRefinement
{
    // Technical value: nothing proves that halving ends, so a piece has a cap of new points per square of the longest
    // side and per vertex of its contour. Some 9,300 pieces tried never passed 2.5 (review of story 101b).
    private const int CapPerSquareAndVertex = 8;

    private readonly List<PlanPointMm> _vertices;
    private readonly long _longestSideSquared;

    // Each face under its three directed sides, so the face across a side is the one under the side reversed.
    private readonly Dictionary<(int From, int To), int> _faceOf = [];
    private readonly List<(int A, int B, int C)> _faces = [];
    private readonly Stack<int> _freeFaces = new();
    private readonly PriorityQueue<(int From, int To), long> _long = new();
    private readonly Stack<(int From, int To)> _doubtful = new();

    /// <param name="vertices">The vertices of the mesh, to which the new points are added.</param>
    /// <param name="longestSide">No side inside a piece is left longer than this, in millimetres.</param>
    public PlanRefinement(List<PlanPointMm> vertices, long longestSide) =>
        (_vertices, _longestSideSquared) = (vertices, longestSide * longestSide);

    /// <param name="ears">The triangles of one piece, three vertices each, anticlockwise.</param>
    /// <param name="triangles">Where the triangles of the refined piece are added.</param>
    /// <param name="mostNewPoints">The cap of points added to the piece; its own if not given.</param>
    /// <returns>False when the cap was reached: nothing is added and the piece is left as its ears.</returns>
    public bool Refine(
        IReadOnlyList<int> ears, List<int> triangles, int? mostNewPoints = null, CancellationToken cancel = default)
    {
        _faceOf.Clear();
        _faces.Clear();
        _freeFaces.Clear();
        _long.Clear();
        for (var at = 0; at < ears.Count; at += 3)
        {
            Add(ears[at], ears[at + 1], ears[at + 2]);
        }

        foreach (var (a, b, c) in _faces)
        {
            Doubt(a, b, c);
        }

        TurnDoubtfulSides();
        var (before, cap) = (_vertices.Count, mostNewPoints ?? CapOf(ears));
        while (_long.TryDequeue(out var side, out _))
        {
            cancel.ThrowIfCancellationRequested();
            Halve(side.From, side.To);
            if (_vertices.Count - before > cap)
            {
                _vertices.RemoveRange(before, _vertices.Count - before);
                triangles.AddRange(ears);
                return false;
            }

            TurnDoubtfulSides();
        }

        foreach (var (a, b, c) in _faces)
        {
            if (a >= 0)
            {
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
            }
        }

        return true;
    }

    /// <returns>The area of the triangles, in square millimetres.</returns>
    public static double AreaOf(IReadOnlyList<PlanPointMm> vertices, IReadOnlyList<int> triangles)
    {
        var doubleArea = 0.0;
        for (var at = 0; at < triangles.Count; at += 3)
        {
            doubleArea += Math.Abs(
                EarCutting.Cross(vertices[triangles[at]], vertices[triangles[at + 1]], vertices[triangles[at + 2]]));
        }

        return doubleArea / 2;
    }

    private int CapOf(IReadOnlyList<int> ears)
    {
        var squares = AreaOf(_vertices, ears) / _longestSideSquared;
        var contour = (ears.Count / 3) + 2;
        return (int)Math.Min(int.MaxValue, CapPerSquareAndVertex * (squares + contour));
    }

    private void Add(int a, int b, int c)
    {
        var face = _freeFaces.TryPop(out var free) ? free : _faces.Count;
        if (face == _faces.Count)
        {
            _faces.Add((a, b, c));
        }
        else
        {
            _faces[face] = (a, b, c);
        }

        AddSide(a, b, face);
        AddSide(b, c, face);
        AddSide(c, a, face);
    }

    private void AddSide(int from, int to, int face)
    {
        _faceOf[(from, to)] = face;
        var squared = EarCutting.SquaredDistance(_vertices[from], _vertices[to]);
        if (squared > _longestSideSquared)
        {
            _long.Enqueue((from, to), -squared);
        }
    }

    /// <returns>The corner across the side of the face that has it in that direction, which is removed, or -1.</returns>
    private int Remove(int from, int to)
    {
        if (!_faceOf.TryGetValue((from, to), out var face))
        {
            return -1;
        }

        var (a, b, c) = _faces[face];
        _faceOf.Remove((a, b));
        _faceOf.Remove((b, c));
        _faceOf.Remove((c, a));
        _faces[face] = (-1, -1, -1);
        _freeFaces.Push(face);
        return Third((a, b, c), from, to);
    }

    private void Halve(int from, int to)
    {
        // A side turned or halved since it was queued is no longer there.
        if (!_faceOf.ContainsKey((from, to)))
        {
            return;
        }

        // A side of the contour has a face on one side only: it is a part of an edge already split, never halved.
        if (!_faceOf.ContainsKey((to, from)))
        {
            return;
        }

        var (left, right) = (Remove(from, to), Remove(to, from));
        var middle = _vertices.Count;
        var (start, end) = (_vertices[from], _vertices[to]);
        _vertices.Add(new PlanPointMm((int)(((long)start.X + end.X) / 2), (int)(((long)start.Z + end.Z) / 2)));
        AddHalves(from, to, middle, left);
        AddHalves(to, from, middle, right);
    }

    private void AddHalves(int from, int to, int middle, int apex)
    {
        Add(from, middle, apex);
        Add(middle, to, apex);
        _doubtful.Push((to, apex));
        _doubtful.Push((apex, from));
    }

    private void Doubt(int a, int b, int c)
    {
        _doubtful.Push((a, b));
        _doubtful.Push((b, c));
        _doubtful.Push((c, a));
    }

    // Lawson: a side whose far corner lies inside the circle of the near face is turned to join the two corners.
    private void TurnDoubtfulSides()
    {
        while (_doubtful.TryPop(out var side))
        {
            var (from, to) = side;
            if (!_faceOf.TryGetValue((from, to), out var near) || !_faceOf.TryGetValue((to, from), out var far))
            {
                continue;
            }

            var (apex, across) = (Third(_faces[near], from, to), Third(_faces[far], from, to));
            if (!ShouldTurn(_vertices[from], _vertices[to], _vertices[apex], _vertices[across]))
            {
                continue;
            }

            Remove(from, to);
            Remove(to, from);
            Add(from, across, apex);
            Add(across, to, apex);
            _doubtful.Push((from, across));
            _doubtful.Push((across, to));
            _doubtful.Push((to, apex));
            _doubtful.Push((apex, from));
        }
    }

    private static int Third((int A, int B, int C) face, int one, int other) =>
        face.A != one && face.A != other ? face.A : face.B != one && face.B != other ? face.B : face.C;

    // Only when neither old face turns backwards (a sliver can, by the rounding of a new point) and both new faces
    // turn as they should: the circle is only meaningful then, and so the turning of sides comes to an end.
    private static bool ShouldTurn(PlanPointMm from, PlanPointMm to, PlanPointMm apex, PlanPointMm across) =>
        EarCutting.Cross(from, to, apex) >= 0 && EarCutting.Cross(to, from, across) >= 0
        && EarCutting.Cross(from, across, apex) > 0 && EarCutting.Cross(across, to, apex) > 0
        && IsInsideCircle(from, to, apex, across);

    // Exact in whole millimetres: 128 bits hold the products for any map.
    private static bool IsInsideCircle(PlanPointMm a, PlanPointMm b, PlanPointMm c, PlanPointMm point)
    {
        var (ax, az) = ((long)a.X - point.X, (long)a.Z - point.Z);
        var (bx, bz) = ((long)b.X - point.X, (long)b.Z - point.Z);
        var (cx, cz) = ((long)c.X - point.X, (long)c.Z - point.Z);
        var determinant = ((Int128)((ax * ax) + (az * az)) * ((bx * cz) - (cx * bz)))
            - ((Int128)((bx * bx) + (bz * bz)) * ((ax * cz) - (cx * az)))
            + ((Int128)((cx * cx) + (cz * cz)) * ((ax * bz) - (bx * az)));
        return determinant > 0;
    }
}
