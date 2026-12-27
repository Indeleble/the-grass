using System;
using System.Collections.Generic;
using System.Linq;

namespace TheGrass.Simulation.Geometry;

/// <summary>What a closed stroke covers by the even-odd rule, cut into simple rings. Pure.</summary>
/// <remarks>
/// The sides are split wherever they meet, those walked an even number of times are dropped, and the faces left
/// inside are cut where one ring would pass twice through a point or has a hole. Cost: quadratic in the sides to
/// find where they meet, and about as much for each cut (cubic at worst, tying a part that stands apart); the
/// sides come from the clicks of the player, so they are few.
/// </remarks>
public static class SimplePieces
{
    /// <summary>
    /// Rings that cover the area without overlapping, each with a positive cross product as those of
    /// <see cref="StrokeBand.Outline"/>. Two of them only meet at points or share whole sides, walked opposite ways.
    /// Crossings are rounded to the millimetre. A trace that covers nothing gives no ring.
    /// </summary>
    public static Mm2[][] Of(ReadOnlySpan<Mm2> polygon)
    {
        var boundary = WalkedAnOddNumberOfTimes(SplitWhereTheyMeet(SidesOf(polygon)));

        return boundary.Count == 0 ? [] : new Plane(boundary).Pieces();
    }

    /// <summary>The area covered, in square millimetres, rounded down.</summary>
    public static long AreaSquareMm(ReadOnlySpan<Mm2> polygon) => Of(polygon).Sum(StrokeBand.DoubleArea) / 2;

    private static List<(Mm2 From, Mm2 To)> SidesOf(ReadOnlySpan<Mm2> polygon)
    {
        var sides = new List<(Mm2 From, Mm2 To)>(polygon.Length);
        for (var i = 0; i < polygon.Length; i++)
        {
            var (from, to) = (polygon[i], polygon[(i + 1) % polygon.Length]);
            if (from != to)
            {
                sides.Add((from, to));
            }
        }

        return sides;
    }

    // Again and again until no two sides cross or end inside one another: rounding a crossing to the millimetre
    // bends its sides, which may then meet a third one.
    private static List<(Mm2 From, Mm2 To)> SplitWhereTheyMeet(List<(Mm2 From, Mm2 To)> sides)
    {
        while (true)
        {
            var cuts = sides.Select(_ => new List<Mm2>()).ToArray();
            for (var i = 0; i < sides.Count; i++)
            {
                for (var j = i + 1; j < sides.Count; j++)
                {
                    AddMeetings(sides[i], cuts[i], sides[j], cuts[j]);
                }
            }

            if (cuts.All(points => points.Count == 0))
            {
                return sides;
            }

            sides = [.. sides.SelectMany((side, i) => Split(side, cuts[i]))];
        }
    }

    private static void AddMeetings(
        (Mm2 From, Mm2 To) first, List<Mm2> firstCuts, (Mm2 From, Mm2 To) second, List<Mm2> secondCuts)
    {
        if (JunctionOverlap.Crossing(first.From, first.To, second.From, second.To))
        {
            var crossing = CrossingPoint(first, second);
            AddUnlessAnEnd(first, firstCuts, crossing);
            AddUnlessAnEnd(second, secondCuts, crossing);
            return;
        }

        AddEndsInside(first, firstCuts, second);
        AddEndsInside(second, secondCuts, first);
    }

    private static void AddUnlessAnEnd((Mm2 From, Mm2 To) side, List<Mm2> cuts, Mm2 point)
    {
        if (point != side.From && point != side.To)
        {
            cuts.Add(point);
        }
    }

    private static void AddEndsInside((Mm2 From, Mm2 To) side, List<Mm2> cuts, (Mm2 From, Mm2 To) other)
    {
        foreach (var end in (ReadOnlySpan<Mm2>)[other.From, other.To])
        {
            if (JunctionOverlap.IsInside(end, side.From, side.To))
            {
                cuts.Add(end);
            }
        }
    }

    private static Mm2 CrossingPoint((Mm2 From, Mm2 To) first, (Mm2 From, Mm2 To) second)
    {
        var fromStart = Predicates.Cross(second.From, second.To, first.From);
        var fromEnd = Predicates.Cross(second.From, second.To, first.To);
        var (part, whole) = ((Int128)fromStart, (Int128)fromStart - fromEnd);

        return new Mm2(
            first.From.X + (int)Exact.Rounded(((long)first.To.X - first.From.X) * part, whole),
            first.From.Z + (int)Exact.Rounded(((long)first.To.Z - first.From.Z) * part, whole));
    }

    private static IEnumerable<(Mm2 From, Mm2 To)> Split((Mm2 From, Mm2 To) side, List<Mm2> cuts)
    {
        var from = side.From;
        foreach (var to in cuts.OrderBy(point => Predicates.Dot(side.From, side.To, point)).Append(side.To))
        {
            if (to != from)
            {
                yield return (from, to);
                from = to;
            }
        }
    }

    // What the even-odd rule sees as boundary: a side walked there and back parts nothing.
    private static List<(Mm2 From, Mm2 To)> WalkedAnOddNumberOfTimes(List<(Mm2 From, Mm2 To)> sides) =>
    [
        .. sides.Select(side => Compare(side.From, side.To) < 0 ? side : (From: side.To, To: side.From))
            .GroupBy(side => side)
            .Where(same => same.Count() % 2 == 1)
            .Select(same => same.Key)
            .Order(Comparer<(Mm2 From, Mm2 To)>.Create((first, second) =>
                Compare(first.From, second.From) is var byFrom && byFrom != 0 ? byFrom : Compare(first.To, second.To))),
    ];

    private static int Compare(Mm2 first, Mm2 second) =>
        first.X != second.X ? first.X.CompareTo(second.X) : first.Z.CompareTo(second.Z);

    // The sides of the boundary and the cuts added to them, as a planar graph. Every loop below goes over sorted
    // arrays and lists, never over a dictionary, so the same trace gives the same pieces in the same order.
    private sealed class Plane
    {
        private readonly List<(Mm2 From, Mm2 To)> _sides = [];
        private readonly HashSet<(Mm2, Mm2)> _boundary = [];
        private readonly Dictionary<Mm2, List<Mm2>> _neighbours = [];
        private readonly Mm2[] _points;

        public Plane(List<(Mm2 From, Mm2 To)> boundary)
        {
            _points = [.. boundary.SelectMany(side => new[] { side.From, side.To }).Distinct()];
            Array.Sort(_points, Compare);
            foreach (var point in _points)
            {
                _neighbours[point] = [];
            }

            foreach (var side in boundary)
            {
                Add(side.From, side.To);
                _boundary.Add((side.From, side.To));
                _boundary.Add((side.To, side.From));
            }
        }

        public Mm2[][] Pieces()
        {
            Connect();
            while (true)
            {
                var (faces, faceOf) = Faces();
                var inside = Inside(faces, faceOf);
                var pinched = Enumerable.Range(0, faces.Count)
                    .FirstOrDefault(i => inside[i] && faces[i].Distinct().Count() < faces[i].Length, -1);
                if (pinched < 0)
                {
                    return [.. faces.Where((_, i) => inside[i])];
                }

                Cut(faces[pinched], pinched, faceOf);
            }
        }

        private void Add(Mm2 from, Mm2 to)
        {
            _sides.Add((from, to));
            Insert(from, to);
            Insert(to, from);
        }

        // Keeps the neighbours of a point anticlockwise from east.
        private void Insert(Mm2 point, Mm2 neighbour)
        {
            var around = _neighbours[point];
            var after = around.FindIndex(other => Predicates.CompareAngularOrder(point, neighbour, other) < 0);
            around.Insert(after < 0 ? around.Count : after, neighbour);
        }

        // Whether a new side between the two points would meet no other side.
        private bool IsClear(Mm2 from, Mm2 to) =>
            from != to && !_neighbours[from].Contains(to)
            && _sides.TrueForAll(side => !JunctionOverlap.Meet(from, to, side.From, side.To));

        // A hole, or any part apart from the rest, is tied to it: each face is then walked in one go.
        private void Connect()
        {
            var reached = new HashSet<Mm2>();
            Reach(_points[0], reached);
            while (reached.Count < _points.Length)
            {
                var (from, to) = _points.Where(reached.Contains)
                    .SelectMany(from => _points.Where(to => !reached.Contains(to)).Select(to => (from, to)))
                    .First(pair => IsClear(pair.from, pair.to));
                Add(from, to);
                Reach(to, reached);
            }
        }

        private void Reach(Mm2 start, HashSet<Mm2> reached)
        {
            var pending = new Stack<Mm2>([start]);
            while (pending.TryPop(out var point))
            {
                if (reached.Add(point))
                {
                    _neighbours[point].ForEach(pending.Push);
                }
            }
        }

        // Each side walked each way belongs to one face, the one on its right as seen on the map. Bounded faces
        // come out with a positive cross product and the outer one with a negative one.
        private (List<Mm2[]> Faces, Dictionary<(Mm2, Mm2), int> FaceOf) Faces()
        {
            var faces = new List<Mm2[]>();
            var faceOf = new Dictionary<(Mm2, Mm2), int>();
            foreach (var start in _points)
            {
                foreach (var next in _neighbours[start])
                {
                    if (!faceOf.ContainsKey((start, next)))
                    {
                        faces.Add(Walk((start, next), faces.Count, faceOf));
                    }
                }
            }

            return (faces, faceOf);
        }

        private Mm2[] Walk((Mm2 From, Mm2 To) first, int face, Dictionary<(Mm2, Mm2), int> faceOf)
        {
            var ring = new List<Mm2>();
            var (from, to) = first;
            do
            {
                faceOf[(from, to)] = face;
                ring.Add(from);
                var around = _neighbours[to];
                (from, to) = (to, around[(around.IndexOf(from) + 1) % around.Count]);
            }
            while ((from, to) != first);

            return [.. ring];
        }

        // Outside at the outer face, and changing with each side of the boundary crossed; a cut changes nothing.
        private bool[] Inside(List<Mm2[]> faces, Dictionary<(Mm2, Mm2), int> faceOf)
        {
            var inside = new bool?[faces.Count];
            var outer = faces.FindIndex(face => StrokeBand.DoubleArea(face) <= 0);
            inside[outer] = false;
            var pending = new Stack<int>([outer]);
            while (pending.TryPop(out var face))
            {
                var ring = faces[face];
                for (var i = 0; i < ring.Length; i++)
                {
                    var (from, to) = (ring[i], ring[(i + 1) % ring.Length]);
                    var beyond = faceOf[(to, from)];
                    if (inside[beyond] is null)
                    {
                        inside[beyond] = inside[face]!.Value ^ _boundary.Contains((from, to));
                        pending.Push(beyond);
                    }
                }
            }

            return [.. inside.Select(value => value!.Value)];
        }

        // One new side across a face that is not a simple ring: any face with more than three sides has a diagonal,
        // and nearly always from one of its first two points, so the search is short.
        private void Cut(Mm2[] ring, int face, Dictionary<(Mm2, Mm2), int> faceOf)
        {
            var (from, to) = ring.SelectMany(from => ring.Select(to => (from, to)))
                .First(pair => IsClear(pair.from, pair.to) && faceOf[(Before(pair.from, pair.to), pair.from)] == face);
            Add(from, to);
        }

        // The neighbour of the point reached last going anticlockwise before the way to the target: the face that
        // comes in from it is the one a side towards the target would cross.
        private Mm2 Before(Mm2 point, Mm2 target)
        {
            var around = _neighbours[point];
            var last = around.FindLastIndex(other => Predicates.CompareAngularOrder(point, other, target) < 0);

            return around[last < 0 ? around.Count - 1 : last];
        }
    }
}
