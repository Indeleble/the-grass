using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using TheGrass.Simulation.Publication;

namespace TheGrass.Presentation.View;

/// <summary>The sizes of a drawn footbridge, which the game reads from data/.</summary>
/// <param name="DeckThicknessMm">From the top of the deck down to its underside.</param>
/// <param name="PierSideMm">The side of the square of a pillar.</param>
/// <param name="DeckLiftMm">How far over the heights of its nodes the deck is drawn.</param>
public readonly record struct FootbridgeShape(int DeckThicknessMm, int PierSideMm, int DeckLiftMm);

/// <summary>The mesh of one footbridge, in metres of the map with y up.</summary>
/// <param name="Vertices">Four per face, so that each face has its own normal.</param>
/// <param name="Triangles">Three indices per triangle, clockwise seen from outside, as Godot
/// takes the front of a face.</param>
public sealed record FootbridgeSectionMesh(long SectionId, ImmutableArray<Vector3> Vertices, ImmutableArray<int> Triangles);

/// <summary>The decks and pillars of the built footbridges of a published network (roads rule 9). The top of a deck
/// is the straight ramp between the heights of its two nodes, by the distance along its axis, raised by the lift of the
/// shape.</summary>
public static class FootbridgeMesh
{
    private const float MillimetresPerMetre = 1_000f;

    // Technical value: a pillar lower than this is rounding of the floats, not a gap under the deck.
    private const float LeastPierHeightM = 0.001f;

    public static ImmutableArray<FootbridgeSectionMesh> Of(
        PublishedRoadNetwork network, int footbridgeTypeId, FootbridgeShape shape, Func<WorldPoint, float> groundHeightM)
    {
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(groundHeightM);

        return
        [
            .. network.Sections
                .Where(section => section.TypeId == footbridgeTypeId && IsStanding(section))
                .Select(section => MeshOf(network, section, shape, groundHeightM)),
        ];
    }

    // What the field would paint as a built road: also one being replaced or dismantled, which is still there.
    private static bool IsStanding(PublishedRoadSection section) =>
        RoadFieldSection.KindOf(section.State, section.HasStarted) == RoadFieldKind.Built;

    private static FootbridgeSectionMesh MeshOf(
        PublishedRoadNetwork network, PublishedRoadSection section, FootbridgeShape shape,
        Func<WorldPoint, float> groundHeightM)
    {
        var axis = new DeckAxis(
            network.Axis(section.Id).Span.ToArray()
                .Select(point => new Vector2(point.X / MillimetresPerMetre, point.Z / MillimetresPerMetre)),
            DeckTopM(network.Node(section.Start), shape),
            DeckTopM(network.Node(section.End), shape));
        var thickness = shape.DeckThicknessMm / MillimetresPerMetre;
        var solids = new Solids();
        solids.Add(
            [.. axis.Stations().Select(station => new Slice(station.Point, station.Across, station.TopM - thickness, station.TopM))],
            section.WidthMm / MillimetresPerMetre);

        foreach (var pier in network.PiersOf(section.Id).Span)
        {
            AddPier(solids, axis, pier.DistanceTenthMm / TerrainHeightSampler.ElevationUnitsPerMetre, shape, groundHeightM);
        }

        return new(section.Id, [.. solids.Vertices], [.. solids.Triangles]);
    }

    // The ground reaches the height of the node, and in the same plane the graphics card would choose either of the two.
    private static float DeckTopM(PublishedRoadNode node, FootbridgeShape shape) =>
        (node.HeightTenthMm / TerrainHeightSampler.ElevationUnitsPerMetre) + (shape.DeckLiftMm / MillimetresPerMetre);

    // A square prism under the deck: its head follows the ramp and its foot is level, on its lowest corner.
    private static void AddPier(
        Solids solids, DeckAxis axis, float distanceM, FootbridgeShape shape, Func<WorldPoint, float> groundHeightM)
    {
        var (sideM, thicknessM) = (shape.PierSideMm / MillimetresPerMetre, shape.DeckThicknessMm / MillimetresPerMetre);
        var (point, along) = axis.At(distanceM);
        var half = sideM / 2;
        var across = new Vector2(-along.Y, along.X);
        Vector2[] ends = [point - (along * half), point + (along * half)];
        var bottom = ends
            .SelectMany(end => new[] { end - (across * half), end + (across * half) })
            .Min(corner => groundHeightM(new(corner.X, corner.Y)));
        var (before, after) = (axis.TopAt(distanceM - half) - thicknessM, axis.TopAt(distanceM + half) - thicknessM);
        if (Math.Min(before, after) - bottom > LeastPierHeightM)
        {
            solids.Add([new(ends[0], across, bottom, before), new(ends[1], across, bottom, after)], sideM);
        }
    }

    /// <summary>A cross section of a solid: where it is in plan, the way its width goes, and its two heights.</summary>
    /// <param name="Across">Unit long on a straight, longer on a bend so that the width is kept at its mitre.</param>
    private readonly record struct Slice(Vector2 Point, Vector2 Across, float BottomM, float TopM)
    {
        public Vector3 Corner(float offsetM, float heightM)
        {
            var plan = Point + (Across * offsetM);

            return new(plan.X, heightM, plan.Y);
        }
    }

    // The axis in plan, in metres, with the height of the deck along it.
    private sealed class DeckAxis
    {
        private readonly Vector2[] _points;
        private readonly float[] _distances;
        private readonly float _startM;
        private readonly float _endM;

        public DeckAxis(IEnumerable<Vector2> points, float startM, float endM)
        {
            // A repeated point would leave a segment with no direction.
            var distinct = new List<Vector2>();
            foreach (var point in points.Where(point => distinct.Count == 0 || point != distinct[^1]))
            {
                distinct.Add(point);
            }

            _points = [.. distinct];
            _distances = new float[_points.Length];
            for (var i = 1; i < _points.Length; i++)
            {
                _distances[i] = _distances[i - 1] + Vector2.Distance(_points[i - 1], _points[i]);
            }

            (_startM, _endM) = (startM, endM);
        }

        public IEnumerable<(Vector2 Point, Vector2 Across, float TopM)> Stations() =>
            _points.Select((point, i) => (point, MitreAt(i), TopAt(_distances[i])));

        public (Vector2 Point, Vector2 Along) At(float distanceM)
        {
            var i = 1;
            while (i < _points.Length - 1 && _distances[i] < distanceM)
            {
                i++;
            }

            var along = Vector2.Normalize(_points[i] - _points[i - 1]);

            return (_points[i - 1] + (along * (distanceM - _distances[i - 1])), along);
        }

        public float TopAt(float distanceM) => _startM + ((_endM - _startM) * distanceM / _distances[^1]);

        private Vector2 MitreAt(int i)
        {
            var before = AcrossOf(Math.Max(1, i));
            var after = AcrossOf(Math.Min(_points.Length - 1, i + 1));
            var spread = 1 + Vector2.Dot(before, after);

            // An axis that turns back on itself has no mitre.
            return spread > float.Epsilon ? (before + after) / spread : before;
        }

        private Vector2 AcrossOf(int segment)
        {
            var along = Vector2.Normalize(_points[segment] - _points[segment - 1]);

            return new(-along.Y, along.X);
        }
    }

    // Closed solids of quadrilateral cross sections, each face with its own four vertices.
    private sealed class Solids
    {
        public List<Vector3> Vertices { get; } = [];

        public List<int> Triangles { get; } = [];

        public void Add(Slice[] slices, float widthM)
        {
            var half = widthM / 2;
            for (var i = 1; i < slices.Length; i++)
            {
                var (a, b) = (slices[i - 1], slices[i]);

                // Top and bottom are split along the same diagonal in plan, so that they stay the thickness apart.
                Face(a.Corner(half, a.TopM), b.Corner(half, b.TopM), b.Corner(-half, b.TopM), a.Corner(-half, a.TopM));
                Face(
                    a.Corner(half, a.BottomM), a.Corner(-half, a.BottomM),
                    b.Corner(-half, b.BottomM), b.Corner(half, b.BottomM));
                Face(a.Corner(half, a.BottomM), b.Corner(half, b.BottomM), b.Corner(half, b.TopM), a.Corner(half, a.TopM));
                Face(
                    a.Corner(-half, a.TopM), b.Corner(-half, b.TopM),
                    b.Corner(-half, b.BottomM), a.Corner(-half, a.BottomM));
            }

            var (first, last) = (slices[0], slices[^1]);
            Face(
                first.Corner(-half, first.BottomM), first.Corner(half, first.BottomM),
                first.Corner(half, first.TopM), first.Corner(-half, first.TopM));
            Face(
                last.Corner(half, last.BottomM), last.Corner(-half, last.BottomM),
                last.Corner(-half, last.TopM), last.Corner(half, last.TopM));
        }

        // The four corners in order, anticlockwise seen from outside; the triangles go clockwise, Godot's front.
        private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var first = Vertices.Count;
            Vertices.AddRange([a, b, c, d]);
            Triangles.AddRange([first, first + 2, first + 1, first, first + 3, first + 2]);
        }
    }
}
